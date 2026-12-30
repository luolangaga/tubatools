using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.Services;
using TubaWinUi3.Pages;

namespace TubaWinUi3.Controls;

public sealed partial class WidgetOption
{
    internal WidgetOption(ComputerTile tile, string title, string group, Func<UIElement> createIcon)
    {
        Tile = tile;
        Title = title;
        Group = group;
        CreateIcon = createIcon;
    }

    internal ComputerTile Tile { get; }
    public string Title { get; }
    internal string Group { get; }
    private Func<UIElement> CreateIcon { get; }
    public UIElement Icon => CreateIcon();
}

public sealed partial class WidgetPicker : UserControl
{
    private readonly ContentDialog _dialog;
    private readonly ComputerPage _preview;
    private readonly DispatcherTimer _delay = new() { Interval = TimeSpan.FromMilliseconds(150) };
    private bool _filtering;
    private bool _closed;
    private readonly List<WidgetOption> _options;
    internal bool DiscoverRequested { get; private set; }
    internal bool DevelopRequested { get; private set; }
    internal ComputerTile? Selected { get; private set; }
    private static string L(string key) => LocalizationService.L("Dashboard_Picker" + key, key);

    internal WidgetPicker(List<WidgetOption> options, ContentDialog dialog, ComputerPage preview)
    {
        _dialog = dialog;
        _options = options.GroupBy(o => o.Group).SelectMany(g => g).ToList();
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        _preview = preview;
        PreviewHost.Child = preview;
        _delay.Tick += ShowPreview;
        Loaded += PickerLoaded;
        Unloaded += PickerUnloaded;
        Search.PlaceholderText = L("Search");
        AutomationProperties.SetName(Search, Search.PlaceholderText);
        AutomationProperties.SetName(Category, L("Category"));
        AutomationProperties.SetName(Choices, dialog.Title.ToString());
        Empty.Text = L("Empty");
        Discover.Content = L("Discover");
        Develop.Content = L("Develop");
        Discover.Click += (_, _) => { DiscoverRequested = true; dialog.Hide(); };
        Develop.Click += (_, _) => { DevelopRequested = true; dialog.Hide(); };

        Category.Items.Add(L("All"));
        foreach (var group in options.Select(o => o.Group).Distinct())
            Category.Items.Add(group);
        Category.SelectedIndex = 0;
    }

    private void BodySizeChanged(object sender, SizeChangedEventArgs e)
    {
        bool narrow = e.NewSize.Width < 480;
        Grid.SetColumnSpan(Choices, narrow ? 2 : 1);
        Grid.SetColumn(Preview, narrow ? 0 : 1);
        Grid.SetColumnSpan(Preview, narrow ? 2 : 1);
        Grid.SetRow(Preview, narrow ? 1 : 0);
        Preview.Height = narrow ? 156 : double.NaN;
    }

    private void SearchChanged(object sender, TextChangedEventArgs e) => Filter();
    private void CategoryChanged(object sender, SelectionChangedEventArgs e) => Filter();

    private void Filter()
    {
        if (Category.SelectedIndex < 0) return;
        string query = Search.Text.Trim();
        var previous = Choices.SelectedItem as WidgetOption;
        var matches = _options.Where(o =>
            (Category.SelectedIndex == 0 || o.Group == (string)Category.SelectedItem) &&
            (o.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
             o.Tile.Id.Contains(query, StringComparison.OrdinalIgnoreCase))).ToList();
        _filtering = true;
        Choices.ItemsSource = matches;
        bool any = matches.Count > 0;
        Empty.Visibility = any ? Visibility.Collapsed : Visibility.Visible;
        Preview.Visibility = any ? Visibility.Visible : Visibility.Collapsed;
        _dialog.IsPrimaryButtonEnabled = _dialog.IsSecondaryButtonEnabled = any;
        if (any) Choices.SelectedItem = previous != null && matches.Contains(previous) ? previous : matches[0];
        _filtering = false;
        SelectPreview();
        if (any && Choices.IsLoaded) Choices.ScrollIntoView(Choices.SelectedItem);
    }

    private void PickerLoaded(object sender, RoutedEventArgs e)
    {
        if (Selected != null) _delay.Start();
    }

    // ContentDialog may reparent its content while applying the template.
    // Only the end of ShowAsync permanently detaches the preview.
    private void PickerUnloaded(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) return;
        _delay.Stop();
        _preview.ClearPickerTile();
    }

    private void ChoiceChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_filtering) SelectPreview();
    }

    private void SelectPreview()
    {
        var tile = (Choices.SelectedItem as WidgetOption)?.Tile;
        if (_closed || Selected == tile) return;
        Selected = tile;
        _delay.Stop();
        _preview.ClearPickerTile();
        PreviewNote.Text = tile == null ? "" : $"{L("Preview")}  ·  {tile.W} × {tile.H}";
        if (tile != null && IsLoaded) _delay.Start();
    }

    private void ShowPreview(object? sender, object e)
    {
        _delay.Stop();
        if (_closed || !IsLoaded || Selected == null) return;
        try { _preview.ShowPickerTile(Selected); }
        catch (Exception ex)
        {
            _preview.ClearPickerTile();
            PreviewNote.Text = ex.Message;
        }
    }

    internal void ClosePreview()
    {
        if (_closed) return;
        _closed = true;
        _delay.Stop();
        _delay.Tick -= ShowPreview;
        Loaded -= PickerLoaded;
        Unloaded -= PickerUnloaded;
        _preview.ClearPickerTile();
        PreviewHost.Child = null;
    }
}
