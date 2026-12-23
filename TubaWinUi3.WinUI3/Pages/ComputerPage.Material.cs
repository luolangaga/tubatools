using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using TubaWinUi3.Services;
using Windows.Graphics;
using Windows.UI;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private readonly record struct SurfaceKey(int Mode, string? Image, Color Accent, bool Dark);
    private static readonly Dictionary<SurfaceKey, Task<WriteableBitmap?>> Surfaces = [];
    private readonly Dictionary<string, SurfaceKey> _materials = [];
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<WriteableBitmap, byte[]> GlassPixels = new();
    private ImageBrush? _desktopBackdrop;
    private RectInt32 _materialMonitor;
    private long _materialMonitorTick;
    private RectInt32 MaterialMonitor(RectInt32 rect)
    {
        int x=rect.X+rect.Width/2,y=rect.Y+rect.Height/2;
        long now=Environment.TickCount64;
        var monitor=_materialMonitor;
        // A gesture has a coherent monitor coordinate system. Reuse its bounds
        // for both the wallpaper and texture for brief bursts, re-querying as
        // soon as the pointer crosses a monitor or on the final persisted move.
        if(_desktopDragging && now-_materialMonitorTick<500 && x>=monitor.X &&
            x<monitor.X+monitor.Width && y>=monitor.Y && y<monitor.Y+monitor.Height)
            return monitor;
        _materialMonitor=DisplayArea.GetFromPoint(new(x,y),DisplayAreaFallback.Nearest).OuterBounds;
        _materialMonitorTick=now;
        return _materialMonitor;
    }

    private static int MaterialMode(string id) => MaterialOverride(id) is >= 0 and var mode
        ? mode : DefaultMaterial;

    private Brush? CardEdge(string id)
    {
        if (!WidgetMaterial.IsGlass(MaterialMode(id)))
            return _pin == null ? new SolidColorBrush(Color.FromArgb(36, 128, 128, 128)) : null;

        // The wallpaper sample supplies the material edge. A separate white
        // stroke is especially conspicuous against a dark, high-contrast backdrop.
        return null;
    }

    private static async Task<WriteableBitmap?> MakeTexture(SurfaceKey key)
    {
        var result = await Task.Run(() => WidgetMaterial.Render(key.Mode, key.Image, key.Accent, key.Dark));
        if (result is not { } image) return null;
        var bitmap = new WriteableBitmap(image.Width, image.Height);
        using (var stream = bitmap.PixelBuffer.AsStream()) stream.Write(image.Pixels);
        if (key.Mode == WidgetMaterial.ClearGlass) GlassPixels.Add(bitmap, image.Pixels);
        bitmap.Invalidate();
        return bitmap;
    }

    private async void QueueMaterial(string id)
    {
        if (!_tiles.TryGetValue(id, out var tile)) return;
        int mode = MaterialMode(id);
        if (mode == WidgetMaterial.LiquidGlass)
        {
            _materials.Remove(id); // cancels a late completion from a previous wallpaper material
            SetLiquidMaterial(id,tile,tile,compact:true);
            if (_pin == null)
            {
                QueueLiquidContrast(id,AppSettings.Get("Computer.Image"));
                PositionMaterial(id);
            }
            if (_pin != null)
            {
                _liquidDesktopPath ??= Task.Run(() =>
                {
                    try {return DesktopWallpaperService.CurrentPath();}
                    catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex); return null;}
                });
                var path = await _liquidDesktopPath;
                if(tile.Background is not LiquidGlassBrush || MaterialMode(id)!=WidgetMaterial.LiquidGlass ||
                    _tiles.GetValueOrDefault(id)!=tile)return;
                _liquidDesktopSource=path;
                QueueLiquidContrast(id,path);
                PositionMaterial(id);
            }
            return;
        }
        if (mode == 0) { _materials.Remove(id); return; }
        var key = new SurfaceKey(mode, _pin == null ? AppSettings.Get("Computer.Image") : null,
            WidgetColor(id), ActualTheme == ElementTheme.Dark);
        _materials[id] = key;
        try
        {
            if (!Surfaces.TryGetValue(key, out var task))
            {
                if (Surfaces.Count >= 6) Surfaces.Remove(Surfaces.Keys.First());
                Surfaces[key] = task = MakeTexture(key);
            }
            var bitmap = await task;
            if (bitmap == null || _materials.GetValueOrDefault(id) != key || _tiles.GetValueOrDefault(id) != tile) return;
            if (tile.Background is not ImageBrush brush || brush.ImageSource != bitmap)
            {
                brush = new ImageBrush { ImageSource = bitmap, Stretch = Stretch.Fill, RelativeTransform = new MatrixTransform() };
                tile.Background = brush;
            }
            brush.Opacity = Math.Clamp(AppSettings.GetInt("Computer.Opacity." + id,
                AppSettings.GetInt("Computer.Opacity", 90)), 20, 100) / 100d;
            PositionMaterial(id);
            if (_expanded == id) ZoomTint.Background = brush;
        }
        catch (Exception ex) { Surfaces.Remove(key); System.Diagnostics.Debug.WriteLine(ex); }
    }

    private Task<string?>? _liquidDesktopPath;
    private string? _liquidDesktopSource;
    private static readonly Dictionary<string,Task<WidgetMaterial.LightMap?>> LiquidLightMaps=new(StringComparer.OrdinalIgnoreCase);
    private string? _liquidLightPath;
    private WidgetMaterial.LightMap? _liquidLight;
    private nint _liquidExplorer;
    private long _liquidExplorerAt;

    private bool OnShellWallpaper(Microsoft.UI.Xaml.Controls.Border target)
    {
        if(_pin==null || !WindowsById.TryGetValue(_pin,out var window) || target.XamlRoot==null || target.XamlRoot!=PageRoot.XamlRoot)return false;
        long now=Environment.TickCount64;
        if(_liquidExplorer==0 || now-_liquidExplorerAt>1500)
        {
            _liquidExplorer=DesktopWidgetHost.FindDesktop();_liquidExplorerAt=now;
        }
        return _liquidExplorer!=0 && DesktopWidgetHost.IsAttached(WinRT.Interop.WindowNative.GetWindowHandle(window),_liquidExplorer);
    }

    private async void QueueLiquidContrast(string id,string? path)
    {
        if(path!=_liquidLightPath){_liquidLightPath=path;_liquidLight=null;}
        if(path==null || _liquidLight!=null)return;
        try
        {
            if(!LiquidLightMaps.TryGetValue(path,out var load))
            {
                if(LiquidLightMaps.Count>=3)LiquidLightMaps.Remove(LiquidLightMaps.Keys.First());
                LiquidLightMaps[path]=load=Task.Run(()=>WidgetMaterial.ReadLightMap(path));
            }
            var map=await load;
            if(path==_liquidLightPath && map!=null && MaterialMode(id)==WidgetMaterial.LiquidGlass)
            {
                _liquidLight=map;PositionMaterial(id);
            }
        }
        catch(Exception ex){LiquidLightMaps.Remove(path);System.Diagnostics.Debug.WriteLine(ex);}
    }

    private void SetLiquidContrast(string id,Microsoft.UI.Xaml.Controls.Border tile,LiquidGlassBrush optical,
        double x,double y,double w,double h,double aw,double ah,double opacity)
    {
        if(_liquidLight is not {} map || w<=0||h<=0||aw<=0||ah<=0)return;
        double scale=Math.Max(aw/map.Width,ah/map.Height);
        double iw=map.Width*scale,ih=map.Height*scale;
        int lum=WidgetMaterial.GlassBrightness(map.Pixels,map.Width,map.Height,(x-(aw-iw)/2)/iw,
            (y-(ah-ih)/2)/ih,w/iw,h/ih);
        lum=(int)(lum*opacity+(ActualTheme==ElementTheme.Dark?32:244)*(1-opacity));
        int crossover=tile.RequestedTheme switch {ElementTheme.Dark=>138,ElementTheme.Light=>114,_=>126};
        var theme=lum<crossover?ElementTheme.Dark:ElementTheme.Light;
        if(tile.RequestedTheme!=theme)tile.RequestedTheme=theme;
        optical.ConfigureTheme(theme==ElementTheme.Dark);
        if(_expanded==id)
        {
            Zoom.RequestedTheme=theme;
            if(ZoomTint.Background is LiquidGlassBrush zoom)zoom.ConfigureTheme(theme==ElementTheme.Dark);
        }
    }

    private Brush? _nonGlassZoomBase;
    private bool _liquidZoomBase;

    private void SetLiquidMaterial(string id, Microsoft.UI.Xaml.Controls.Border target, FrameworkElement input, bool compact)
    {
        var dark=ActualTheme==ElementTheme.Dark;
        var amount=Math.Clamp(AppSettings.GetInt("Computer.Opacity."+id,AppSettings.GetInt("Computer.Opacity",90)),20,100)/100d;
        if (target.Background is LiquidGlassBrush optical) optical.Configure(dark,amount);
        else target.Background = new LiquidGlassBrush(target,input,dark,amount,
            compact && _pin!=null ? ()=>OnShellWallpaper(target) : null);
    }

    private void SetZoomMaterial(string id, Microsoft.UI.Xaml.Controls.Border card)
    {
        if(_pin!=null && ReferenceEquals(_openDesktopWidget,this))UpdateDetailBackdrop(id);
        if(MaterialMode(id)==WidgetMaterial.LiquidGlass)
        {
            if(!_liquidZoomBase){_nonGlassZoomBase=ZoomSurface.Background; _liquidZoomBase=true;}
            ZoomSurface.Background=null;
            SetLiquidMaterial(id,ZoomTint,Zoom,compact:false);
            ((LiquidGlassBrush)ZoomTint.Background).LocalPlane(_pin==null && DashboardBackdropPlane.Background!=null ? DashboardBackdropPlane : null);
        }
        else
        {
            if(_liquidZoomBase){ZoomSurface.Background=_nonGlassZoomBase; _nonGlassZoomBase=null; _liquidZoomBase=false;}
            ZoomTint.Background=card.Background;
        }
    }

    // Move the sampling rectangle, never decode or rasterize on pointer movement.
    private void PositionMaterial(string id, RectInt32? desktop = null)
    {
        PositionDesktopBackdrop(desktop);
        if (!IsLoaded || !_tiles.TryGetValue(id, out var tile)) return;
        if (tile.Background is LiquidGlassBrush optical)
        {
            if(_pin==null)
            {
                bool known=DashboardBackdropPlane.Background!=null;
                optical.LocalPlane(known?DashboardBackdropPlane:null);
                if(known && _liquidLight!=null)
                {
                    var t=tile.TransformToVisual(DashboardBackdropPlane);var start=t.TransformPoint(default);
                    var end=t.TransformPoint(new(tile.ActualWidth,tile.ActualHeight));
                    SetLiquidContrast(id,tile,optical,start.X,start.Y,end.X-start.X,end.Y-start.Y,
                        DashboardBackdropPlane.ActualWidth,DashboardBackdropPlane.ActualHeight,.65);
                }
            }
            if(_pin!=null && _liquidDesktopSource!=null && tile.XamlRoot==PageRoot.XamlRoot)
            {
                var r=desktop??_smallBounds??DesktopWidgetHost.Bounds(WidgetHandle);
                var a=MaterialMonitor(r);
                optical.DesktopPlane(_liquidDesktopSource,r.X-a.X,r.Y-a.Y,r.Width,r.Height,a.Width,a.Height);
                if(OnShellWallpaper(tile))SetLiquidContrast(id,tile,optical,r.X-a.X,r.Y-a.Y,r.Width,r.Height,a.Width,a.Height,1);
            }
            return;
        }
        if (tile.Background is not ImageBrush { ImageSource: WriteableBitmap bitmap, RelativeTransform: MatrixTransform transform }) return;
        double x, y, width, height, aw, ah, tileScale = 1;
        if (_pin != null)
        {
            var rect = desktop ?? _smallBounds ?? DesktopWidgetHost.Bounds(WidgetHandle);
            var area = MaterialMonitor(rect);
            x = rect.X - area.X; y = rect.Y - area.Y;
            width = rect.Width; height = rect.Height;
            aw = area.Width; ah = area.Height;
        }
        else
        {
            var pos = tile.TransformToVisual(ComputerPanel).TransformPoint(default);
            x = pos.X; y = pos.Y;
            width = tile.ActualWidth; height = tile.ActualHeight;
            aw = ComputerPanel.ActualWidth; ah = ComputerPanel.ActualHeight;
            tileScale = CardZoom;
        }
        if (width <= 0 || height <= 0 || aw <= 0 || ah <= 0) return;
        double fill = Math.Max(aw / bitmap.PixelWidth, ah / bitmap.PixelHeight);
        double w = bitmap.PixelWidth * fill, h = bitmap.PixelHeight * fill;
        double inv = 1 / tileScale;
        transform.Matrix = new Matrix(w * inv / width, 0, 0, h * inv / height,
            (((aw - w) / 2 - x) * inv) / width, (((ah - h) / 2 - y) * inv) / height);
        if (GlassPixels.TryGetValue(bitmap, out var pixels))
        {
            var m = transform.Matrix;
            int brightness = WidgetMaterial.GlassBrightness(pixels, bitmap.PixelWidth, bitmap.PixelHeight,
                -m.OffsetX / m.M11, -m.OffsetY / m.M22, 1 / m.M11, 1 / m.M22);
            // Hysteresis prevents flickering as a card moves across midtones.
            int threshold = tile.RequestedTheme switch { ElementTheme.Dark => 138, ElementTheme.Light => 114, _ => 126 };
            var theme = brightness < threshold ? ElementTheme.Dark : ElementTheme.Light;
            if (tile.RequestedTheme != theme) tile.RequestedTheme = theme;
            if (_expanded == id) Zoom.RequestedTheme = theme;
        }
    }

    private void PositionDesktopBackdrop(RectInt32? desktop = null)
    {
        if (_desktopBackdrop?.ImageSource is not BitmapImage { PixelWidth: > 0, PixelHeight: > 0 } bitmap ||
            _desktopBackdrop.RelativeTransform is not MatrixTransform transform || _pin == null) return;
        var rect = desktop ?? _smallBounds ?? DesktopWidgetHost.Bounds(WidgetHandle);
        var area = MaterialMonitor(rect);
        double x = rect.X - area.X, y = rect.Y - area.Y, width = rect.Width, height = rect.Height;
        double aw = area.Width, ah = area.Height;
        if (width <= 0 || height <= 0 || aw <= 0 || ah <= 0) return;
        double fill = Math.Max(aw / bitmap.PixelWidth, ah / bitmap.PixelHeight);
        double w = bitmap.PixelWidth * fill, h = bitmap.PixelHeight * fill;
        transform.Matrix = new Matrix(w / width, 0, 0, h / height,
            ((aw - w) / 2 - x) / width, ((ah - h) / 2 - y) / height);
    }
}
