using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using System.Diagnostics;
using System.Numerics;
using TubaWinUi3.Services;
using Windows.Foundation;
using Windows.Graphics;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private Visual? _zoomMaskOwner;
    private CompositionClip? _zoomPreviousClip;
    private CompositionRoundedRectangleGeometry? _zoomRoundGeometry;
    private CompositionGeometricClip? _zoomRoundClip;
    private ShapeVisual? _zoomStrokeVisual;
    private CompositionSpriteShape? _zoomStroke;
    private CompositionColorBrush? _zoomStrokeBrush;
    private Visual? _zoomPreviousChild;
    private Brush? _zoomSavedBorderBrush;
    private CornerRadius _zoomSavedSurfaceRadius,_zoomSavedTintRadius;
    private bool _zoomFlatSurface;
    private ZoomCornerPose _zoomRestPose;
    private EventHandler<object>? _zoomRegionTick;
    private StackFacePixels? _zoomPreviousFace;
    private RectInt32 _zoomRegionFrame;
    private uint _zoomRegionGeneration;
    private double _zoomDpiX,_zoomDpiY;
    private bool _zoomResizeQueued;

    private ZoomCornerPose CompactCornerPose(string id,Rect bounds)
    {
        var card=_tiles[id];
        double radius=card.CornerRadius.TopLeft;
        // Dashboard cards have a real zoom transform; the native compact
        // desktop window uses the host's physical 20-DIP radius.
        double sx=_pin==null?bounds.Width/Math.Max(1,card.ActualWidth):1;
        double sy=_pin==null?bounds.Height/Math.Max(1,card.ActualHeight):1;
        return ZoomCornerPose.At(bounds.X,bounds.Y,bounds.Width,bounds.Height,radius*sx,radius*sy);
    }

    private ZoomCornerPose ExpandedCornerPose(Rect bounds)
    {
        double radius=(_zoomFlatSurface?_zoomSavedSurfaceRadius:ZoomSurface.CornerRadius).TopLeft;
        return ZoomCornerPose.At(bounds.X,bounds.Y,bounds.Width,bounds.Height,radius,radius);
    }

    private void EnsureZoomMask(ZoomCornerPose initial)
    {
        var visual=ElementCompositionPreview.GetElementVisual(MotionBounds);
        if(_zoomRoundGeometry==null || _zoomMaskOwner!=visual)
        {
            ClearZoomMask();
            _zoomMaskOwner=visual;
            _zoomPreviousClip=visual.Clip;
            _zoomRoundGeometry=visual.Compositor.CreateRoundedRectangleGeometry();
            _zoomRoundClip=visual.Compositor.CreateGeometricClip(_zoomRoundGeometry);
            visual.Clip=_zoomRoundClip;
        }
        SetZoomMaskPose(initial);
    }

    private void SetZoomMaskPose(ZoomCornerPose pose)
    {
        var geometry=_zoomRoundGeometry;
        if(geometry==null)return;
        geometry.StopAnimation("Offset");geometry.StopAnimation("Size");geometry.StopAnimation("CornerRadius");
        geometry.Offset=new((float)pose.X,(float)pose.Y);
        geometry.Size=new((float)pose.Width,(float)pose.Height);
        geometry.CornerRadius=new((float)pose.RadiusX,(float)pose.RadiusY);
    }

    // The moving outer mask owns the corner shape; a scaled inner Border
    // must not carve a second, differently elliptic corner out of it.
    private CompositionSpriteShape? BeginFlatZoomSurface()
    {
        if(_zoomFlatSurface)return _zoomStroke;
        _zoomFlatSurface=true;
        _zoomSavedSurfaceRadius=ZoomSurface.CornerRadius;
        _zoomSavedTintRadius=ZoomTint.CornerRadius;
        ZoomSurface.CornerRadius=ZoomTint.CornerRadius=new(0);
        var brush=ZoomSurface.BorderBrush;
        if(ZoomSurface.BorderThickness.Left<=0 || brush is not SolidColorBrush solid || _zoomRoundGeometry==null)
            return null;

        // A 1-DIP dashboard rim needs a genuine rounded edge rather than a
        // clipped rectangular Border stroke. The geometry is shared with the mask.
        var compositor=_zoomRoundGeometry.Compositor;
        _zoomPreviousChild=ElementCompositionPreview.GetElementChildVisual(MotionBounds);
        if(_zoomPreviousChild!=null)return null; // respect another owner's visual
        _zoomSavedBorderBrush=brush;
        ZoomSurface.BorderBrush=null;
        var color=solid.Color;
        color.A=(byte)Math.Clamp(Math.Round(color.A*solid.Opacity),0,255);
        _zoomStroke=compositor.CreateSpriteShape(_zoomRoundGeometry);
        _zoomStroke.StrokeBrush=_zoomStrokeBrush=compositor.CreateColorBrush(color);
        _zoomStroke.StrokeThickness=(float)(2*ZoomSurface.BorderThickness.Left);
        _zoomStrokeVisual=compositor.CreateShapeVisual();
        _zoomStrokeVisual.Size=new((float)MotionBounds.ActualWidth,(float)MotionBounds.ActualHeight);
        _zoomStrokeVisual.Shapes.Add(_zoomStroke);
        ElementCompositionPreview.SetElementChildVisual(MotionBounds,_zoomStrokeVisual);
        return _zoomStroke;
    }

    private void RestoreZoomSurface()
    {
        if(!_zoomFlatSurface)return;
        _zoomFlatSurface=false;
        ZoomSurface.CornerRadius=_zoomSavedSurfaceRadius;
        ZoomTint.CornerRadius=_zoomSavedTintRadius;
        if(_zoomStrokeVisual!=null)
        {
            ElementCompositionPreview.SetElementChildVisual(MotionBounds,_zoomPreviousChild);
            if(ZoomSurface.BorderBrush==null)ZoomSurface.BorderBrush=_zoomSavedBorderBrush;
            _zoomStroke?.StopAnimation("StrokeThickness");
            _zoomStrokeVisual.Shapes.Clear();
            _zoomStrokeVisual.Dispose();
            _zoomStroke?.Dispose();
            _zoomStrokeBrush?.Dispose();
        }
        _zoomStrokeVisual=null;_zoomStroke=null;_zoomStrokeBrush=null;_zoomPreviousChild=null;_zoomSavedBorderBrush=null;
    }

    private void AnimateZoomMask(ZoomCornerPose[] frames,TimeSpan duration)
    {
        var geometry=_zoomRoundGeometry!;
        var compositor=geometry.Compositor;
        var linear=compositor.CreateLinearEasingFunction();
        void Vector(string property,Func<ZoomCornerPose,Vector2> value)
        {
            var animation=compositor.CreateVector2KeyFrameAnimation();
            animation.Duration=duration;
            for(int i=0;i<frames.Length;i++)
                animation.InsertKeyFrame(i/(float)ZoomCornerTrack.Segments,value(frames[i]),linear);
            geometry.StartAnimation(property,animation);
        }
        Vector("Offset",p=>new((float)p.X,(float)p.Y));
        Vector("Size",p=>new((float)p.Width,(float)p.Height));
        Vector("CornerRadius",p=>new((float)p.RadiusX,(float)p.RadiusY));
    }

    private bool CaptureZoomRegion()
    {
        _zoomPreviousFace=null;
        if(_pin==null||_detailHost==null||_openDesktopWidget!=this||Shade.Width<=0||Shade.Height<=0)return false;
        try { _zoomRegionFrame=DesktopWidgetHost.ClientFrame(DetailHandle); }
        catch (System.ComponentModel.Win32Exception ex) { Debug.WriteLine(ex); return false; }
        _zoomRegionGeneration=_detailGeneration;
        _zoomDpiX=_largeBounds.Width/Shade.Width;
        _zoomDpiY=_largeBounds.Height/Shade.Height;
        return _zoomDpiX>0&&_zoomDpiY>0;
    }

    private bool ZoomRegionCurrent()=>_pin!=null&&_detailHost!=null&&_openDesktopWidget==this&&
        _zoomRegionGeneration==_detailGeneration;

    private void PaintZoomRegion(ZoomCornerPose pose)
    {
        if(!ZoomRegionCurrent())return;
        var face=pose.NativeFace(_zoomDpiX,_zoomDpiY);
        if(_zoomPreviousFace==face)return;
        Span<StackFacePixels> faces=stackalloc StackFacePixels[1]{face};
        if(StackFaceRegion.Apply(DetailHandle,_zoomRegionFrame.X,_zoomRegionFrame.Y,_largeBounds.Width,_largeBounds.Height,faces))
            _zoomPreviousFace=face;
    }

    private void BeginZoomRegionTrack(ZoomCornerPose[] frames,TimeSpan duration)
    {
        StopZoomRegionTrack();
        if(!CaptureZoomRegion())return;
        PaintZoomRegion(frames[0]);
        // Same sampled keyframes/clock as the compositor. Only integer
        // shape changes reach GDI; no HWND motion or pixel capture is involved.
        _zoomRegionTick=(_,_) =>
        {
            if(!ZoomRegionCurrent()||_expanded==null){StopZoomRegionTrack();return;}
            double t=Math.Clamp(Stopwatch.GetElapsedTime(_startTick).TotalMilliseconds/Math.Max(1,duration.TotalMilliseconds),0,1);
            PaintZoomRegion(ZoomCornerTrack.Sample(frames,t));
            if(t>=1)StopZoomRegionTrack();
        };
        CompositionTarget.Rendering+=_zoomRegionTick;
    }

    private void StopZoomRegionTrack()
    {
        if(_zoomRegionTick!=null)CompositionTarget.Rendering-=_zoomRegionTick;
        _zoomRegionTick=null;
    }

    private void SettleZoomMask(ZoomCornerPose pose)
    {
        StopZoomRegionTrack();
        _zoomRestPose=pose;
        EnsureZoomMask(pose);
        if(CaptureZoomRegion())PaintZoomRegion(pose);
    }

    private void ClearZoomMask()
    {
        StopZoomRegionTrack();
        RestoreZoomSurface();
        if(_zoomRoundGeometry!=null)
        {
            if(_zoomMaskOwner!=null)_zoomMaskOwner.Clip=_zoomPreviousClip;
            _zoomRoundClip?.Dispose();
            _zoomRoundGeometry.Dispose();
        }
        _zoomMaskOwner=null;_zoomPreviousClip=null;_zoomRoundGeometry=null;_zoomRoundClip=null;
        _zoomPreviousFace=null;
    }

    private void EndZoomCorners(bool keep)
    {
        StopZoomRegionTrack();
        RestoreZoomSurface();
        if(keep)
        {
            SettleZoomMask(_zoomRestPose);
            return;
        }
        ClearZoomMask();
        // Shade has already become transparent, so no stale rectangular detail
        // HWND can intercept a new card or expose its backing on the next frame.
        if(ZoomRegionCurrent())StackFaceRegion.Apply(DetailHandle,0,0,0,0,[]);
    }

    private void QueueSettledZoomMask()
    {
        if(_zoomResizeQueued||_zoomRoundGeometry==null||_expanded==null||_opening||_closingDetail)return;
        _zoomResizeQueued=DispatcherQueue.TryEnqueue(()=>
        {
            _zoomResizeQueued=false;
            if(_expanded==null||_opening||_closingDetail||!ZoomSurface.IsLoaded)return;
            var bounds=RelativeBounds(ZoomSurface);
            if(bounds.Width>0&&bounds.Height>0)SettleZoomMask(ExpandedCornerPose(bounds));
        });
    }
}
