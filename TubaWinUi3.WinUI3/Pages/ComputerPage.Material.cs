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
            else UpdateDesktopBackgroundForMaterial();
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

    private static readonly Dictionary<string,Task<WidgetMaterial.LightMap?>> LiquidLightMaps=new(StringComparer.OrdinalIgnoreCase);
    private string? _liquidLightPath;
    private WidgetMaterial.LightMap? _liquidLight;

    private async void QueueLiquidContrast(string id,string? path)
    {
        if(path!=_liquidLightPath){_liquidLightPath=path;_liquidLight=null;}
        if(path==null)
        {
            if(_tiles.TryGetValue(id,out var tile)&&tile.Background is LiquidGlassBrush optical)optical.ApplyLocalText(null);
            if(_expanded==id&&ZoomTint.Background is LiquidGlassBrush zoom)zoom.ApplyLocalText(null);
            return;
        }
        if(_liquidLight!=null)return;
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
        if(_moving || _liquidLight is not {} map || w<=0||h<=0||aw<=0||ah<=0)return;
        double scale=Math.Max(aw/map.Width,ah/map.Height);
        double iw=map.Width*scale,ih=map.Height*scale;
        if(!optical.AllowsAdaptiveText)return;
        double luminance=GlassContrastPolicy.ImageMedian(map.Pixels,map.Width,map.Height,(x-(aw-iw)/2)/iw,
            (y-(ah-ih)/2)/ih,w/iw,h/ih,opacity,ActualTheme==ElementTheme.Dark?(byte)32:(byte)244);
        bool? white=tile.RequestedTheme switch {ElementTheme.Dark=>true,ElementTheme.Light=>false,_=>null};
        bool useWhite=GlassContrastPolicy.LocalWhite(luminance,white);
        optical.ApplyLocalText(useWhite);
        if(_expanded==id&&ZoomTint.Background is LiquidGlassBrush zoom)zoom.ApplyLocalText(useWhite);
    }

    private Brush? _nonGlassZoomBase;
    private bool _liquidZoomBase;

    private void SetLiquidMaterial(string id, Microsoft.UI.Xaml.Controls.Border target, FrameworkElement input, bool compact)
    {
        var dark=ActualTheme==ElementTheme.Dark;
        var amount=Math.Clamp(AppSettings.GetInt("Computer.Opacity."+id,AppSettings.GetInt("Computer.Opacity",90)),20,100)/100d;
        if (target.Background is LiquidGlassBrush optical) optical.Configure(dark,amount);
        else target.Background = new LiquidGlassBrush(target,input,dark,amount,
            liveExternal: _pin!=null && !_pickerPreview,
            canSampleContrast: ()=>CanSampleLiquidText(id,target,compact));
    }

    private bool CanSampleLiquidText(string id,Microsoft.UI.Xaml.Controls.Border target,bool compact)
    {
        if(_pin==null||_pickerPreview||_closing||App.IsExiting||_desktopDragging||_moving||
            _flightTick!=null||_tear!=null||_tearCommitting||_opening||_closingDetail||
            PauseSampling()||MaterialMode(id)!=WidgetMaterial.LiquidGlass)return false;
        // Full-bleed media has no promised transparent margins.
        if(_widgets.TryGetValue(Kind(id),out var plugin)&&plugin.Definition.FullBleed)return false;
        if(!compact)return _expanded==id && ReferenceEquals(target,ZoomTint) && Shade.Visibility==Visibility.Visible;
        if(!_tiles.TryGetValue(id,out var current)||!ReferenceEquals(current,target))return false;
        if(_expanded!=null)return false;
        if(_fan!=null)return _fan.Selected==id && _fanMotion==null;
        if(StackFor(id)is{} group)
        {
            if(group.Selected!=id)return false;
            if(_stackFrames.TryGetValue(group.Root,out var frame)&&frame.Slide!=null)return false;
        }
        return true;
    }
    private void RefreshLiquidText(string? id=null)
    {
        if(_pin==null)return;
        id??=SelectedId(_pin);
        if(_tiles.TryGetValue(id,out var tile)&&tile.Background is LiquidGlassBrush optical)
            optical.RefreshContrastAfterMotion();
        if(ZoomTint.Background is LiquidGlassBrush zoom)zoom.RefreshContrastAfterMotion();
    }

    private static void RefreshAllDesktopLiquidText()
    {
        foreach(var window in WindowsById.Values)
            if(window.Content is ComputerPage page)page.RefreshLiquidText();
    }

    private void SetZoomMaterial(string id, Microsoft.UI.Xaml.Controls.Border card)
    {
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
        if (!IsLoaded || !_tiles.TryGetValue(id, out var tile)) return;
        if (_pin!=null) UpdateDesktopBackgroundForMaterial();
        if (tile.Background is LiquidGlassBrush optical)
        {
            if(_pin!=null && !_desktopDragging && _flightTick==null)optical.RefreshContrastAfterMotion();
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
            return;
        }
        PositionDesktopBackdrop(desktop);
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
        if (_desktopBackdrop==null || !ReferenceEquals(PageRoot.Background,_desktopBackdrop) ||
            _desktopBackdrop.ImageSource is not BitmapImage { PixelWidth: > 0, PixelHeight: > 0 } bitmap ||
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
