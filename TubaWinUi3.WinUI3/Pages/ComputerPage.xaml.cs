using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Text.Json;
using TubaWinUi3.Models;
using TubaWinUi3.Services;
using TubaWinUi3.Services.Plugins;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage : Page, ILocalizablePage
{
    private static string Kind(string id) => ComputerLayout.Kind(id);
    private const string LayoutKey = "Computer.Widgets";
    private readonly string? _pin;
    private readonly Dictionary<string, PluginXamlTool> _plugins = [];
    private List<ComputerTile> _available = [];
    private IReadOnlyList<ToolItem>? _catalog;
    private static string Caption(string id) => LocalizationService.L("Dashboard_" + id, id);

    public ComputerPage() : this(null) { }

    internal ComputerPage(string? pin)
    {
        _pin = pin;
        InitializeComponent();
        EnableDrop(Zoom, "Folder", expandedOnly: true);
        if (pin != null)
        {
            Toolbar.Visibility = Visibility.Collapsed;
            ComputerPanel.Padding = new(0);
            Scroller.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            SizeChanged += (_, _) => PositionTiles();
        }
        SizeChanged += (_, _) => { if (_expanded != null && !_opening && !_closingDetail) SizeDetail(); };
        StatusBar.Closed += (_, _) => StatusBar.Visibility = Visibility.Collapsed;
        ActualThemeChanged += (_, _) => ApplyPalette();
        Loaded += (_, _) =>
        {
            if (_pin == null)
            {
                _boardHidden = App.MainWindow?.AppWindow.IsVisible == false;
                _releasedBoard = false;
            }
            if (_pin == null || Kind(_pin) is "Folder" or "Locks")
            {
                _dropHost = _pin == null ? PickerOwner() : WidgetHandle;
                Win32DropHelper.EnsureInstalled(_dropHost);
                if (_pin != null)
                {
                    // The XAML island covers the compact widget, including its header and buttons.
                    _dropIsland = DesktopWidgetHost.ContentIsland(_dropHost);
                    Win32DropHelper.EnsureInstalled(_dropIsland);
                }
                Win32DropHelper.WindowFilesDropped += OnWidgetDrop;
            }
            LaunchHistoryService.HistoryChanged += HistoryChanged;
            AppSettings.SettingChanged += WidgetSettingChanged;
            ApplyLocalization();
        };
        Unloaded += (_, _) => DetachFromTab();
    }

    internal void DetachFromTab()
    {
        StopWatchingCoverage();
        ReleaseWidgetViews();
        Win32DropHelper.WindowFilesDropped -= OnWidgetDrop;
        if (_dropIsland != 0) Win32DropHelper.Uninstall(_dropIsland);
        _dropHost = _dropIsland = 0;
        LaunchHistoryService.HistoryChanged -= HistoryChanged;
        AppSettings.SettingChanged -= WidgetSettingChanged;
        EndDrag(false);
        CloseDetail(false);
        StopBoard();
    }

    public void ApplyLocalization()
    {
        ComputerTitle.Text = Caption("Computer");
        HostName.Text = Environment.MachineName;
        AddText.Text = Caption("AddWidget");
        Empty.Text = Caption("EmptyBoard");
        ToolTipService.SetToolTip(Customize, Caption("Style"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(Customize, Caption("Style"));
        if (!IsLoaded) return;
        RefreshResidentHint();
        _plugins.Clear();
        _available = ComputerLayout.Available();
        if (!AppSettings.GetBool(LaunchHistoryService.ShowFrequentRecommendationsSettingKey, true) && (_pin == null || Kind(_pin) != "Frequent"))
            _available.RemoveAll(c => c.Id == "Frequent");
        foreach (var plugin in BuiltinToolRegistry.Tools.OfType<PluginXamlTool>())
            if (plugin.Definition.ShowOnDashboard && _plugins.TryAdd(plugin.Id, plugin))
                _available.Add(new(plugin.Id, 0, 3));
        _widgets.Clear();
        foreach (var widget in PluginManager.AvailableWidgets)
            if (_widgets.TryAdd(widget.Id, widget)) _available.Add(new(widget.Id, 0, 4));
        List<ComputerTile>? saved = null;
        try { saved = JsonSerializer.Deserialize<List<ComputerTile>>(AppSettings.Get(LayoutKey) ?? "null"); }
        catch (JsonException) { }
        var source = _pin == null ? (saved ?? _available.Where(t => t.Y < 4).ToList()) : _available.Where(c => c.Id == Kind(_pin)).Select(c => c with { Id = _pin }).ToList();
        _positions = ComputerLayout.Arrange(source.Where(t => t?.Id != null && _available.Any(a => a.Id == Kind(t.Id)))
            .DistinctBy(t => t.Id), 4);
        BuildBoard();
    }

    private string TitleFor(string id) => AppSettings.Get("Computer.Name." + id) ?? TypeTitle(Kind(id));

    private string TypeTitle(string id) => _widgets.GetValueOrDefault(id)?.Definition.Name ?? _plugins.GetValueOrDefault(id)?.Name ??
        (id is "Cpu" or "Gpu" ? id.ToUpperInvariant() : Caption(id));

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var menu = new MenuFlyout();
        foreach (var item in _available)
        {
            var option = new MenuFlyoutItem { Text = TypeTitle(item.Id) };
            option.Click += (_, _) =>
            {
                var instance = ComputerLayout.NewInstance(item, _positions.Select(t => t.Id).Concat(WindowsById.Keys));
                _positions.Add(ComputerLayout.FirstFree(_positions, instance));
                SaveBoard();
                DispatcherQueue.TryEnqueue(() => _tiles.GetValueOrDefault(instance.Id)?.StartBringIntoView());
            };
            menu.Items.Add(option);
        }
        if (menu.Items.Count == 0) menu.Items.Add(new MenuFlyoutItem { Text = Caption("AllAdded"), IsEnabled = false });
        menu.ShowAt(Add);
    }

    private void SaveBoard()
    {
        AppSettings.Set(LayoutKey, JsonSerializer.Serialize(_positions));
        BuildBoard(update: true);
    }

    private async void WidgetMenu(FrameworkElement button, string id)
    {
        var menu = new MenuFlyout();
        if (_widgetViews.TryGetValue(id, out var view))
        {
            try { await view.PopulateMenuAsync(menu); }
            catch (Exception ex) { ShowStatus(Caption("WidgetError"), ex.Message, InfoBarSeverity.Error); }
            if (!button.IsLoaded || _widgetViews.GetValueOrDefault(id) != view) return;
        }
        AddActions(menu, id);
        bool pinned = WindowsById.ContainsKey(id);
        var pin = new MenuFlyoutItem { Text = Caption(pinned ? "Unpin" : "Pin"), Icon = new SymbolIcon(pinned ? Symbol.UnPin : Symbol.Pin) };
        pin.Click += (_, _) =>
        {
            try
            {
                if (WindowsById.TryGetValue(id, out var window)) window.Close();
                else Pin(id, _tiles[id].Width * CardZoom, _tiles[id].Height * CardZoom);
                SavePins();
            }
            catch (Exception ex) { ShowStatus(Caption("WidgetError"), ex.Message, InfoBarSeverity.Error); }
        };
        menu.Items.Add(pin);
        if (_pin == null)
        {
            var remove = new MenuFlyoutItem { Text = Caption("RemoveWidget"), Icon = new SymbolIcon(Symbol.Delete) };
            remove.Click += (_, _) => { _positions.RemoveAll(t => t.Id == id); SaveBoard(); };
            menu.Items.Add(remove);
        }
        menu.ShowAt(button);
    }

    private void ShowStatus(string title, string message, InfoBarSeverity severity)
    {
        StatusBar.Title = title;
        StatusBar.Message = message;
        StatusBar.Severity = severity;
        StatusBar.Visibility = Visibility.Visible;
        StatusBar.IsOpen = true;
    }

    private void HistoryChanged() => DispatcherQueue.TryEnqueue(RefreshShortcuts);

    private async Task LoadLinksAsync()
    {
        try
        {
            if (_links.Count > 0)
                _catalog ??= await ToolCatalog.GetAllToolsAsync();
            if (IsLoaded) RefreshShortcuts();
        }
        catch (Exception ex) { ShowStatus(Caption("WidgetError"), ex.Message, InfoBarSeverity.Warning); }
    }

    private async Task LaunchAsync(string id)
    {
        try
        {
            if (id == "hardware")
            {
                BuiltinToolWindow.Show(typeof(HardwarePage), null, Caption("HardwareTitle"));
                return;
            }
            var tool = BuiltinToolRegistry.GetById(id) ?? throw new InvalidOperationException(Caption("Unavailable"));
            using var detached = BuiltinToolWindow.ForceWindowScope();
            var previous = MainWindow.ActiveToolName;
            try
            {
                MainWindow.ActiveToolName = tool.Name;
                await tool.ExecuteTrackedAsync(new() { XamlRoot = XamlRoot });
            }
            finally { MainWindow.ActiveToolName = previous; }
            LaunchHistoryService.RecordLaunch(ToolCatalog.GetBuiltinFavoriteKey(tool));
        }
        catch (Exception ex) { ShowStatus(Caption("OpenFailed"), ex.Message, InfoBarSeverity.Error); }
    }
}
