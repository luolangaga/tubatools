using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using TubaWinUi3.Services;
using Windows.UI;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private nint PickerOwner()
    {
        if (_pin != null && App.MainWindow is { } main)
            return WinRT.Interop.WindowNative.GetWindowHandle(main);
        return Microsoft.UI.Win32Interop.GetWindowFromWindowId(XamlRoot.ContentIslandEnvironment.AppWindowId);
    }

    private void ApplyPalette()
    {
        var rgb = AppSettings.GetInt("Computer.Accent", 0x168C99);
        _highlight.Color = Color.FromArgb(255, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        byte gray = ActualTheme == ElementTheme.Dark ? (byte)40 : (byte)255;
        _surface.Color = Color.FromArgb((byte)(Math.Clamp(AppSettings.GetInt("Computer.Opacity", 90), 20, 100) * 255 / 100), gray, gray, gray);
        Customize.Foreground = _highlight;
        ApplyCardColors();
    }

    private string? _dashboardWallpaperPath;
    private int _dashboardWallpaperRevision;
    private void SetWallpaper(string? path,bool force=false)
    {
        if(!force&&path==_dashboardWallpaperPath&&DashboardBackdropPlane.Background!=null)return;
        if(force&&path!=null){LiquidLightMaps.Remove(path);_liquidLightPath=null;_liquidLight=null;}
        _dashboardWallpaperPath=path;
        _dashboardWallpaperRevision++;
        if(string.IsNullOrEmpty(path))
        {
            DashboardBackdropPlane.Background=null;
            foreach(var id in _tiles.Keys)QueueMaterial(id);
            RefreshLiquidText();return;
        }
        try
        {
            if(!System.IO.File.Exists(path))throw new FileNotFoundException();
            var image=new BitmapImage{DecodePixelWidth=1920};
            image.ImageFailed+=(_,_)=>ShowStatus(Caption("ImageError"),"",InfoBarSeverity.Warning);
            image.UriSource=new Uri(path);
            // Never clear and reassign the exact same scrolling scene. The
            // optics use an independent owned texture, not this live visual.
            DashboardBackdropPlane.Background=new ImageBrush{ImageSource=image,Stretch=Stretch.UniformToFill,Opacity=.65};
            foreach(var id in _tiles.Keys)QueueMaterial(id);
            RefreshLiquidText();
        }
        catch(Exception){DashboardBackdropPlane.Background=null;foreach(var id in _tiles.Keys)QueueMaterial(id);ShowStatus(Caption("ImageError"),"",InfoBarSeverity.Warning);}
    }

    private void Customize_Click(object sender, RoutedEventArgs e)
    {
        var panel = new StackPanel { Width = 265, Spacing = 8 };
        var color = new ColorPicker { Color = _highlight.Color, IsAlphaEnabled = false, IsMoreButtonVisible = false,
            IsColorChannelTextInputVisible = false, IsHexInputVisible = true, IsColorSliderVisible = true };
        var accent = new Button { Content = Caption("Accent"), Foreground = _highlight, Flyout = new Flyout { Content = SettingsScroll(color, 68) } };
        color.ColorChanged += (_, args) =>
        {
            var c = args.NewColor;
            AppSettings.Set("Computer.Accent", (c.R << 16) | (c.G << 8) | c.B);
        };
        var opacity = new Slider { Minimum = 20, Maximum = 100, Header = Caption("Opacity"),
            Value = AppSettings.GetInt("Computer.Opacity", 90) };
        opacity.ValueChanged += (_, args) =>
        {
            AppSettings.Set("Computer.Opacity", (int)args.NewValue);
        };
        var pick = new Button { Content = Caption("Wallpaper") };
        pick.Click += async (_, _) =>
        {
            try
            {
                var picker = new Windows.Storage.Pickers.FileOpenPicker();
                foreach (string ext in new[] { ".jpg", ".jpeg", ".png", ".bmp" }) picker.FileTypeFilter.Add(ext);
                WinRT.Interop.InitializeWithWindow.Initialize(picker, PickerOwner());
                if (await picker.PickSingleFileAsync() is { } file)
                {
                    AppSettings.Set("Computer.Image", file.Path);
                    SetWallpaper(file.Path,force:true);
                }
            }
            catch (Exception ex) { ShowStatus(Caption("ImageError"), ex.Message, InfoBarSeverity.Warning); }
        };
        var clear = new Button { Content = Caption("ClearImage") };
        clear.Click += (_, _) => { AppSettings.Remove("Computer.Image"); SetWallpaper(null); };
        panel.Children.Add(accent);
        var material = MaterialSelector();
        material.SelectionChanged += (_, _) =>
        {
            if (material.SelectedIndex >= 0) AppSettings.Set(GlobalMaterial, material.SelectedIndex);
        };
        panel.Children.Add(material);
        panel.Children.Add(LiveRefractionSourceOptions(material,perCard:false));
        panel.Children.Add(opacity);
        int scaleValue = Math.Clamp(AppSettings.GetInt(CardScaleKey, DefaultCardScale), MinCardScale, MaxCardScale);
        var scalePercent = new TextBlock { Text = $"{scaleValue}%", HorizontalAlignment = HorizontalAlignment.Right, Opacity = .65 };
        var scaleHeader = new Grid();
        scaleHeader.ColumnDefinitions.Add(new());
        scaleHeader.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        scaleHeader.Children.Add(new TextBlock { Text = Caption("CardScale") });
        Grid.SetColumn(scalePercent, 1);
        scaleHeader.Children.Add(scalePercent);
        var cardScale = new Slider
        {
            Header = scaleHeader, Minimum = MinCardScale, Maximum = MaxCardScale,
            StepFrequency = 5, Value = scaleValue
        };
        cardScale.ValueChanged += (_, args) =>
        {
            int value = Math.Clamp((int)Math.Round(args.NewValue), MinCardScale, MaxCardScale);
            scalePercent.Text = $"{value}%";
            AppSettings.Set(CardScaleKey, value);
        };
        panel.Children.Add(cardScale);
        var spacing = new Slider
        {
            Header = Caption("CardSpacing"), Minimum = MinSpacing, Maximum = MaxSpacing,
            StepFrequency = 1, Value = Gap
        };
        spacing.ValueChanged += (_, args) => AppSettings.Set(SpacingKey, (int)args.NewValue);
        panel.Children.Add(spacing);
        var watts = new NumberBox { Header = Caption("Watts"), Minimum = 0, Maximum = 10000,
            Value = AppSettings.GetDouble("Computer.Watts"), SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
        watts.ValueChanged += (_, args) => AppSettings.Set("Computer.Watts", double.IsFinite(args.NewValue) ? args.NewValue : 0);
        panel.Children.Add(watts);
        panel.Children.Add(pick);
        panel.Children.Add(clear);
        panel.Children.Add(new TextBlock { Text = Caption("Move"), TextWrapping = TextWrapping.Wrap });
        new Flyout { Content = SettingsScroll(panel, 68) }.ShowAt(Customize);
    }
}
