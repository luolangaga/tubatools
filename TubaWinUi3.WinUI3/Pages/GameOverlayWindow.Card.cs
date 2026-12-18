using System.Runtime.InteropServices;
using SkiaSharp;
using TubaWinUi3.Models;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

public sealed partial class GameOverlayWindow
{
    // One renderer per sampling loop. No HWND, overlay singleton, ETW session or topmost timer.
    internal sealed class CardRenderer : IDisposable
    {
        private readonly GameOverlayWindow _scene = new();
        private SKBitmap? _frame;
        private byte[] _pixels = [];
        private (string Layout, int Width, int Height, float Opacity, string Font) _config;
        internal int Width => _scene._width;
        internal int Height => _scene._height;
        internal bool Empty => _scene._widgets.Count == 0;
        internal bool NeedsFirstFrame => _frame == null && !Empty;
        internal bool NeedsSample { get; private set; }
        internal bool NeedsFps { get; private set; }

        internal void ReadSettings()
        {
            var layout = AppSettings.Get("GameOverlay_Layout") ?? "";
            int width = Math.Clamp((int)AppSettings.GetDouble("GameOverlay_CanvasW", 600), 200, 2000);
            int height = Math.Clamp((int)AppSettings.GetDouble("GameOverlay_CanvasH", 300), 100, 1500);
            float opacity = Math.Clamp((float)AppSettings.GetDouble("GameOverlay_BgOpacity", 70) / 100, 0.1f, 1);
            string font = AppSettings.Get("GameOverlay_FontFamily") ?? "Microsoft YaHei UI";
            if (_config == (layout, width, height, opacity, font)) return;
            foreach (var w in _scene._widgets)
            {
                w.CachedImage?.Dispose();
                ReleaseWidgetSkia(w);
            }
            _scene._widgets.Clear();
            _scene._chartData.Clear();
            _frame?.Dispose();
            _frame = null;
            _scene._bgCard?.Dispose();
            _scene._bgCard = null;
            _pixels = [];
            _config = (layout, width, height, opacity, font);
            _scene._width = width;
            _scene._height = height;
            _scene._bgOpacity = opacity;
            if (font != _fontFamily) SetFontFamily(font);
            foreach (var item in GameOverlayAutoService.ParseLayout(layout).OrderBy(w => w.Layer))
            {
                if (item.Width <= 0 || item.Height <= 0 || item.Width > 4096 || item.Height > 4096) continue;
                item.Dirty = true;
                _scene._widgets.Add(item);
            }
            NeedsSample = _scene._widgets.Any(w => w.Type is not (OverlayWidgetType.CustomText or
                OverlayWidgetType.ColorBlock or OverlayWidgetType.CustomImage));
            NeedsFps = _scene._widgets.Any(w => w.Type.ToString().StartsWith("Fps", StringComparison.Ordinal));
        }

        internal byte[]? Render(MonitorSample? sample)
        {
            if (Empty) return null;
            if (sample != null) _scene.UpdateData(sample);
            if (_frame != null && !_scene._widgets.Any(w => w.Dirty)) return null;
            if (_frame == null)
            {
                _scene.RenderBackgroundCard();
                _frame = new SKBitmap(Width, Height, SKColorType.Bgra8888, SKAlphaType.Premul);
                _pixels = new byte[_frame.ByteCount];
            }
            using var canvas = new SKCanvas(_frame);
            canvas.Clear(SKColors.Transparent);
            canvas.DrawBitmap(_scene._bgCard!, 0, 0);
            foreach (var item in _scene._widgets)
            {
                if (item.Type == OverlayWidgetType.ColorBlock)
                {
                    using var paint = new SKPaint { Color = new SKColor(item.ColorArgb) };
                    canvas.DrawRect(item.X, item.Y, item.Width, item.Height, paint);
                }
                else
                {
                    if (item.Dirty) _scene.RenderWidget(IntPtr.Zero, item);
                    if (item.RenderBmp != null) canvas.DrawBitmap(item.RenderBmp, item.X, item.Y);
                }
                item.Dirty = false;
            }
            canvas.Flush();
            Marshal.Copy(_frame.GetPixels(), _pixels, 0, _pixels.Length);
            return _pixels;
        }

        public void Dispose()
        {
            _frame?.Dispose();
            _scene.Dispose();
        }
    }
}
