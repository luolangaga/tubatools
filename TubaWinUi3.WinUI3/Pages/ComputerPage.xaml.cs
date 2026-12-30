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
    private string? _pin; // A live desktop stack may elect a new root when its host member is detached.
    private readonly Dictionary<string, PluginXamlTool> _plugins = [];
    private List<ComputerTile> _available = [];
    private IReadOnlyList<ToolItem>? _catalog;
    private static string Caption(string id) => LocalizationService.L("Dashboard_" + id, id);

    public ComputerPage() : this(null) {
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
         }

    internal ComputerPage(string? pin) : this(pin, false) {
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
         }

    private ComputerPage(string? pin, bool pickerPreview)
    {
        _pin = pin;
        _boardHidden = pin != null && DesktopWidgetsHidden;
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        _pickerPreview = pickerPreview;
        if(pin==null&&!pickerPreview)Scroller.ViewChanged+=LiquidViewChanged;
        if (pickerPreview)
        {
            Toolbar.Visibility = Visibility.Collapsed;
            ComputerPanel.Padding = new(0);
            Scroller.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            ActualThemeChanged += (_, _) => ApplyPalette();
            return;
        }
        PageRoot.SizeChanged += (_,e) =>
        {
            if (e.NewSize==e.PreviousSize) return;
            WidgetGuideText.Visibility = e.NewSize.Width < 525 ? Visibility.Collapsed : Visibility.Visible;
            QueueFanReflow();
            if (_insertPreview is { Finishing:false } s && s.Target==this)
                s.Source.ClearMergePreview(); // Drop rectangles belong to the old viewport.
        };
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
            EnsureWidgetDrop();
            LaunchHistoryService.HistoryChanged += HistoryChanged;
            AppSettings.SettingChanged += WidgetSettingChanged;
            ApplyLocalization();
            QueueWidgetGuide();
        };
        Unloaded += (_, _) => { _stepPending=null; FlushSelection(); DetachFromTab(); };
    }

    private void EnsureWidgetDrop()
    {
        if (_pin != null && !DesktopMembers(_pin).Any(id => Kind(id) is "Folder" or "Locks")) return;
        if (_dropHost == 0)
        {
            _dropHost = _pin == null ? PickerOwner() : WidgetHandle;
            Win32DropHelper.EnsureInstalled(_dropHost);
            if (_pin != null)
            {
                _dropIsland = DesktopWidgetHost.ContentIsland(_dropHost);
                Win32DropHelper.EnsureInstalled(_dropIsland);
            }
            Win32DropHelper.WindowFilesDropped += OnWidgetDrop;
        }
        if (!_boardHidden && (_pin == null || DesktopMembers(_pin).Any(id => Kind(id) == "Folder")) && App.IsRunningAsAdmin())
            WatchFolderDrag();
    }

    internal void DetachFromTab()
    {
        CancelWidgetGuideVisit();
        bool releaseBackground=_pin!=null&&(_openDesktopWidget==this||_insertPreview?.Target==_openDesktopWidget&&_insertPreview!=null);
        CancelDesktopCloseHandoff(false);
        EndDesktopRules(); EndBoardRules();
        EndDesktopFlight();
        ClearMergePreview();
        if(releaseBackground)HideExpandedDesktopBackground(false);
        StopWatchingCoverage();
        ReleaseWidgetViews();
        StopFolderDrag();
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
        ApplyGeneratedLocalization();
        if (_pickerPreview) return;
        ComputerTitle.Text = Caption("Computer");
        HostName.Text = Environment.MachineName;
        AddText.Text = Caption("AddWidget");
        WidgetGuideText.Text = Caption("GuideButton");
        WidgetGuideText.Visibility = ActualWidth > 0 && ActualWidth < 525 ? Visibility.Collapsed : Visibility.Visible;
        ToolTipService.SetToolTip(WidgetGuideButton, Caption("GuideButton"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(WidgetGuideButton, Caption("GuideButton"));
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
        if (_pin == null) _boardStacks = WidgetStack.Read(AppSettings.Get(BoardStacksKey), _positions.Select(t => t.Id));
        else LoadDesktopMembers();
        BuildBoard();
    }

    private string TitleFor(string id) => AppSettings.Get("Computer.Name." + id) ?? TypeTitle(Kind(id));

    private string TypeTitle(string id) => _widgets.GetValueOrDefault(id)?.Definition.Name ?? _plugins.GetValueOrDefault(id)?.Name ??
        (id is "Cpu" or "Gpu" ? id.ToUpperInvariant() : Caption(id));

    private void SaveBoard()
    {
        AppSettings.Set(LayoutKey, JsonSerializer.Serialize(_positions));
        ReflowBoard();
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
        var group = StackFor(id);
        if (group != null) AddStackActions(menu, group);
        var root = group?.Root ?? id;
        var desktop = DesktopStacks.Find(s => s.Members.Contains(root));
        bool pinned = PinnedIds.Contains(root);
        var pin = new MenuFlyoutItem
        {
            Text = Caption(pinned ? desktop != null ? "UnpinStack" : "Unpin" : "Pin"),
            Icon = new SymbolIcon(pinned ? Symbol.UnPin : Symbol.Pin)
        };
        pin.Click += (_, _) => AfterWidgetMenu(menu, () =>
        {
            if (!IsLoaded || _closing || App.IsExiting || pinned != PinnedIds.Contains(root)) return;
            try
            {
                if (pinned) UnpinDesktop(root);
                else if (_tiles.TryGetValue(id, out var card))
                    PinDesktop(group, root, card.Width * CardZoom, card.Height * CardZoom);
            }
            catch (Exception ex) { ShowStatus(Caption("WidgetError"), ex.Message, InfoBarSeverity.Error); }
        });
        menu.Items.Add(pin);
        if (_pin == null && group == null)
        {
            var remove = new MenuFlyoutItem { Text = Caption("RemoveWidget"), Icon = new SymbolIcon(Symbol.Delete) };
            remove.Click += (_, _) => AfterWidgetMenu(menu, () =>
            {
                if (!IsLoaded || StackFor(id) != null) return;
                RemoveBoardWithMotion(id);
            });
            menu.Items.Add(remove);
        }
        menu.ShowAt(button);
    }

    // Closing the owner inside MenuFlyoutItem.Click destroys the XAML input
    // target while WinUI is still dispatching the click (native access violation).
    private void AfterWidgetMenu(MenuFlyout menu, Action action)
    {
        var queue = DispatcherQueue;
        void Schedule() => queue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () => action());
        if (menu.IsOpen) menu.Closed += (_, _) => Schedule();
        else Schedule();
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
        var token = PickerToken;
        try
        {
            if (_boardHidden || _links.Count == 0) return;
            var catalog = _catalog ?? await ToolCatalog.GetAllToolsAsync().WaitAsync(token);
            if (token.IsCancellationRequested) return;
            _catalog = catalog;
            if (IsLoaded) RefreshShortcuts();
        }
        catch (Exception) when (token.IsCancellationRequested) { }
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
