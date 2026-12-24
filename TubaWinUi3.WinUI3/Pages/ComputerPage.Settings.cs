using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Services;
using Windows.UI;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private static string FolderDoubleClickKey(string id) => $"Computer.{id}.DoubleClick";
    private static bool NeedsDoubleTap(string id) =>
        Kind(id) == "Folder" && AppSettings.GetInt(FolderDoubleClickKey(id), 0) == 1;

    private Color WidgetColor(string id)
    {
        var rgb = AppSettings.GetInt("Computer.Color." + id, -1);
        return rgb < 0 ? _highlight.Color : Color.FromArgb(255, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    }

    private const string GlobalMaterial = "Computer.Material";
    private static int DefaultMaterial => WidgetMaterial.NormalizeDefault(AppSettings.GetInt(GlobalMaterial, 2));
    private static int MaterialOverride(string id) =>
        AppSettings.GetInt(GlobalMaterial + "." + id, -1) is >= 0 and <= WidgetMaterial.LiquidGlassLiveRefraction and var value ? value : -1;

    private static ComboBox MaterialSelector(string? id = null)
    {
        var selector = new ComboBox { Header = Caption("Material"), HorizontalAlignment = HorizontalAlignment.Stretch };
        if (id != null) selector.Items.Add(Caption("InheritMaterial"));
        foreach (var label in WidgetMaterial.LabelKeys) selector.Items.Add(Caption(label));
        selector.SelectedIndex = id == null ? DefaultMaterial : MaterialOverride(id) + 1;
        return selector;
    }

    private FrameworkElement LiveRefractionSourceOptions(ComboBox material,bool perCard)
    {
        var panel=LiveWallpaperSourcePanel.Create(Caption);
        void Update()
        {
            int value=perCard?(material.SelectedIndex==0?DefaultMaterial:material.SelectedIndex-1):material.SelectedIndex;
            panel.Visibility=value==WidgetMaterial.LiquidGlassLiveRefraction?Visibility.Visible:Visibility.Collapsed;
        }
        material.SelectionChanged+=(_,_)=>Update();Update();return panel;
    }
    private void ApplyCardColors(string? only = null)
    {
        UpdateDesktopBackgroundForMaterial();
        foreach (var (id, brush) in _inks) if (only == null || only == id) brush.Color = WidgetColor(id);
        foreach (var (id, card) in _tiles)
        {
            if (only != null && only != id) continue;
            var color = WidgetColor(id);
            if (_charts.TryGetValue(id, out var chart) && chart.Area.Fill is LinearGradientBrush gradient)
            {
                gradient.GradientStops[0].Color = color;
                gradient.GradientStops[1].Color = Color.FromArgb(16, color.R, color.G, color.B);
            }
            byte gray = ActualTheme == ElementTheme.Dark ? (byte)34 : (byte)255;
            byte Tint(byte channel) => (byte)(gray * .93 + channel * .07);
            int opacity = AppSettings.GetInt("Computer.Opacity." + id, AppSettings.GetInt("Computer.Opacity", 90));
            var tint = Color.FromArgb((byte)(Math.Clamp(opacity,20,100)*255/100),
                Tint(color.R), Tint(color.G), Tint(color.B));
            int mode = MaterialMode(id);
            bool glass = WidgetMaterial.IsGlass(mode);
            if (!glass || WidgetMaterial.IsLiquid(mode) && card.Background is not LiquidGlassBrush { AdaptiveTextActive:true })
                card.RequestedTheme = ElementTheme.Default;
            card.BorderBrush = CardEdge(id);
            double edge = _pin == null && !glass ? 1 : 0;
            double inset = card.BorderThickness.Left - edge;
            if (inset != 0)
            {
                // Keep the content and resize handle stationary when changing the desktop rim.
                var pad = card.Padding;
                card.Padding = new(pad.Left + inset, pad.Top + inset, pad.Right + inset, pad.Bottom + inset);
                card.BorderThickness = new(edge);
            }
            if (!WidgetMaterial.IsLiquid(mode) && (mode == 0 || card.Background is not ImageBrush || _materials.GetValueOrDefault(id).Mode != mode))
            {
                if (glass)
                {
                    tint = Color.FromArgb((byte)(tint.A * .16), 25, 30, 38);
                    card.RequestedTheme = ElementTheme.Dark;
                }
                card.Background = new SolidColorBrush(tint);
            }
            QueueMaterial(id);
            if (_expanded == id)
            {
                if(ZoomTint.Background is not LiquidGlassBrush { AdaptiveTextActive:true })Zoom.RequestedTheme = card.RequestedTheme;
                SetZoomMaterial(id, card);
                ZoomSurface.BorderBrush = card.BorderBrush;
                ZoomSurface.BorderThickness = card.BorderThickness;
                if (_largeTrace?.Area.Fill is LinearGradientBrush large)
                {
                    large.GradientStops[0].Color = color;
                    large.GradientStops[1].Color = Color.FromArgb(16, color.R, color.G, color.B);
                }
            }
            _titles[id].Text = TitleFor(id);
            if (_expanded == id) ZoomTitle.Text = _titles[id].Text;
        }
    }

    private void WidgetSettingChanged(string key)
    {
        if (_pin == null && key is AutoStartService.EnabledSettingKey or CloseToTrayService.EnabledSettingKey or HintDismissedKey)
        {
            DispatcherQueue.TryEnqueue(RefreshResidentHint);
            return;
        }
        if (key == SpacingKey)
        {
            DispatcherQueue.TryEnqueue(UpdateSpacing);
            return;
        }
        if (key == CardScaleKey)
        {
            DispatcherQueue.TryEnqueue(UpdateCardScale);
            return;
        }
        if (!key.StartsWith("Computer.")) return;
        if (key.StartsWith("Computer.Items.") || key.StartsWith(FolderNamesKey))
        {
            DispatcherQueue.TryEnqueue(() => { if (IsLoaded) RefreshShortcuts(); });
            return;
        }
        bool global = key is GlobalMaterial or "Computer.Accent" or "Computer.Opacity";
        if (!global && !key.StartsWith("Computer.Name.") && !key.StartsWith("Computer.Color.") &&
            !key.StartsWith("Computer.Material.") && !key.StartsWith("Computer.Opacity.")) return;
        string? id = global ? null : key[(key.IndexOf('.', 9) + 1)..];
        if (_pin != null && id != null && !_tiles.ContainsKey(id)) return;
        lock (_pendingStyles)
        {
            if (!_pendingStyles.Add(id) || _pendingStyles.Count > 1) return;
        }
        DispatcherQueue.TryEnqueue(() =>
        {
            string?[] changed;
            lock (_pendingStyles) { changed = _pendingStyles.ToArray(); _pendingStyles.Clear(); }
            if (!IsLoaded) return;
            if (changed.Contains(null)) ApplyPalette();
            else foreach (var item in changed) ApplyCardColors(item);
        });
    }

    private readonly HashSet<string?> _pendingStyles = [];

    private void AddActions(MenuFlyout menu, string id)
    {
        void Option(string label, Action action)
        {
            var item = new MenuFlyoutItem { Text = Caption(label) };
            item.Click += (_, _) => DispatcherQueue.TryEnqueue(() =>
            {
                if (_pin != null && (label == "Customize" || label == "Edit" && IsFolder(id)))
                {
                    Expand(id, action);
                }
                else action();
            });
            menu.Items.Add(item);
        }
        Option("Expand", () => Expand(id));
        if (Kind(id) == "GameMonitor") Option("Edit", () => _ = LaunchAsync("game-monitor"));
        Option("Customize", () => _ = EditStyleAsync(id));
        if (Kind(id) == "Folder")
            Option("Add", () => _ = ShowAddToolAsync(_tiles[id], id));
        else if (IsFolder(id))
        {
            Option("Edit", () => _ = EditEntriesAsync(id));
            Option("Automatic", () => { AppSettings.Remove(ItemsKey(id)); RefreshShortcuts(); });
        }
        if (Kind(id) is "Folder" or "Locks") Option("ChooseFile", () => _ = PickAsync(id));
        if (Kind(id) == "Drives") Option("Refresh", () => _ = LoadDrivesAsync());
        menu.Items.Add(new MenuFlyoutSeparator());
    }

    private ScrollViewer SettingsScroll(FrameworkElement content, double reserve, double limit = 480)
    {
        var scroll = new ScrollViewer
        {
            Content = content, VerticalScrollMode = ScrollMode.Enabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollMode = ScrollMode.Disabled, Padding = new Thickness(0, 0, 12, 0)
        };
        var root = DetailRoot;
        void MeasureHeight() => scroll.MaxHeight = Math.Clamp(root.Size.Height - reserve, 48, limit);
        void Changed(XamlRoot sender, XamlRootChangedEventArgs args) => MeasureHeight();
        scroll.Loaded += (_, _) => { MeasureHeight(); root.Changed += Changed; };
        scroll.Unloaded += (_, _) => root.Changed -= Changed;
        MeasureHeight();
        return scroll;
    }

    private async Task EditStyleAsync(string id)
    {
        try
        {
            var name = new TextBox { Header = Caption("Name"), Text = TitleFor(id), MaxLength = 48 };
            var custom = new CheckBox { Content = Caption("CustomAccent"), IsChecked = AppSettings.GetInt("Computer.Color." + id,-1) >= 0 };
            var picker = new ColorPicker { Color = WidgetColor(id), IsAlphaEnabled = false, IsMoreButtonVisible = false,
                IsColorChannelTextInputVisible = false, IsHexInputVisible = true };
            var colorButton = new Button { Content = Caption("Accent"), Flyout = new Flyout { Content = SettingsScroll(picker, 68) } };
            picker.ColorChanged += (_, _) => custom.IsChecked = true;
            var opacity = new Slider { Header = Caption("Opacity"), Minimum = 20, Maximum = 100,
                Value = AppSettings.GetInt("Computer.Opacity." + id, AppSettings.GetInt("Computer.Opacity",90)) };
            var form = new StackPanel { Spacing = 10, Children = { name } };
            ComboBox? openMode = null;
            if (Kind(id) == "Folder")
            {
                openMode = new ComboBox
                {
                    Header = Caption("FolderOpenMode"), HorizontalAlignment = HorizontalAlignment.Stretch,
                    Items = { Caption("SingleClick"), Caption("DoubleClick") },
                    SelectedIndex = NeedsDoubleTap(id) ? 1 : 0
                };
                form.Children.Add(openMode);
            }
            var material = MaterialSelector(id);
            form.Children.Add(material);
            form.Children.Add(LiveRefractionSourceOptions(material,perCard:true));
            form.Children.Add(custom);
            form.Children.Add(colorButton);
            form.Children.Add(opacity);
            var dialog = new ContentDialog { XamlRoot = DetailRoot, Title = Caption("Customize"),
                PrimaryButtonText = Caption("Save"), CloseButtonText = Caption("Cancel"), SecondaryButtonText = Caption("Restore"),
                Content = SettingsScroll(form, 190) };
            var result = await dialog.ShowAsync();
            if (result == ContentDialogResult.None) return;
            bool reset = result == ContentDialogResult.Secondary;
            void Store(string key, string? value)
            {
                if (reset) value = null;
                if (AppSettings.Get(key) == value) return;
                if (value == null) AppSettings.Remove(key);
                else AppSettings.Set(key, value);
            }
            Store(GlobalMaterial + "." + id, material.SelectedIndex > 0 ? (material.SelectedIndex - 1).ToString() : null);
            if (openMode != null) Store(FolderDoubleClickKey(id), openMode.SelectedIndex == 1 ? "1" : null);
            if (reset || (!string.IsNullOrWhiteSpace(name.Text) && name.Text.Trim() != TitleFor(id)))
                Store("Computer.Name." + id, name.Text.Trim());
            var c = picker.Color;
            Store("Computer.Color." + id, custom.IsChecked == true ? ((c.R << 16) | (c.G << 8) | c.B).ToString() : null);
            Store("Computer.Opacity." + id, opacity.Value != AppSettings.GetInt("Computer.Opacity", 90)
                ? ((int)opacity.Value).ToString() : null);
        }
        catch (Exception ex) { ShowStatus(Caption("WidgetError"), ex.Message, InfoBarSeverity.Error); }
    }
}
