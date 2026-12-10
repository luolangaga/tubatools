using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.UI;
using XamlPath = Microsoft.UI.Xaml.Shapes.Path;

namespace Tubatools.Whiteboard.Board;

/// <summary>
/// 书写中的实时笔迹：增量追加几何，而不是每帧把整笔重采样 + 重建全部四边形。
/// 旧实现每帧 O(整笔点数)，长笔画越写越卡；这里每帧只处理新增的原始点，
/// 已生成的笔身四边形永久保留，只有笔尖一小段每帧替换。收笔时仍由
/// StrokeRenderer 生成带 taper/颗粒的最终笔迹。
///
/// 三条不能破的规矩（都是实机踩过的）：
/// 1) 每个小四边形/圆必须同向绕行，否则 Nonzero 会把重叠区抵消成白色椭圆洞；
/// 2) 相邻四边形的截面法线必须来自同一个 <see cref="InkGeometry.NormalAt"/>，
///    一条段尾用“原始点方向”、下一段头用平滑法线，接缝处就会裂出一道白缝；
/// 3) 四边形 i→i+1 的两端法线依赖 i+2 已到达才稳定，所以永久落几何要滞后两个采样点。
/// </summary>
internal sealed class LiveStrokeRenderer
{
    private const double Spacing = 2.2;

    private readonly BrushKind _kind;
    private readonly BrushSpec _spec;
    private readonly double _baseWidth;
    private readonly SolidColorBrush _brush;
    private readonly PathGeometry _geometry = new() { FillRule = FillRule.Nonzero };
    private readonly List<InkPoint> _samples = [];
    private readonly List<double> _widths = [];

    /// <summary>下一个待重采样的原始线段下标。线段 i 依赖 raw[i-1..i+2]。</summary>
    private int _nextRawSegment;

    /// <summary>下一个待永久落几何的采样下标（四边形 index → index + 1）。</summary>
    private int _nextSample;

    private int _permanentFigures;
    private int _lastRawCount;
    private double _length;

    public LiveStrokeRenderer(BrushKind kind, Color color, double width)
    {
        _kind = kind;
        _spec = BrushCatalog.Get(kind);
        _baseWidth = Math.Max(0.7, width);
        _brush = new SolidColorBrush(color);
        Shape = new XamlPath
        {
            Data = _geometry,
            Fill = _brush,
            Opacity = _spec.BodyOpacity,
            IsHitTestVisible = false
        };
    }

    public XamlPath Shape { get; }

    /// <summary>raw 为只增不改的原始点列（InkPage._raw / TouchInkState.Raw）。</summary>
    public void Append(IReadOnlyList<InkPoint> raw)
    {
        if (raw.Count == 0) return;

        // 合成器每帧都会回调一次；没有新的原始点就什么都不用做。
        // 每改一次 Figures，WinUI 都会把整条几何重新实现一遍，静止帧的重复重算纯属白烧。
        if (raw.Count == _lastRawCount) return;
        _lastRawCount = raw.Count;

        ResampleNewSegments(raw);
        if (_samples.Count == 0) return;

        CommitStableQuads();
        DrawTail(raw[^1]);

        if (_kind == BrushKind.Rainbow)
            _brush.Color = ColorUtil.Hsv(Math.Clamp(_length / 260.0, 0.8, 3.2) * 360, 0.78, 0.96);
    }

    /// <summary>把新到达的原始线段重采样成密集点列（只追加点，不碰几何）。</summary>
    private void ResampleNewSegments(IReadOnlyList<InkPoint> raw)
    {
        if (_samples.Count == 0)
        {
            _samples.Add(raw[0]);
            _widths.Add(WidthFor(raw[0].Pressure));
            AddCircle(_samples[0], Math.Max(0.3, _widths[0] / 2), permanent: true);
        }

        // 稳定段：i+2 已存在 → Catmull-Rom 结果不再变化。
        int lastStable = raw.Count - 3;
        for (int i = _nextRawSegment; i <= lastStable; i++)
        {
            var p0 = raw[Math.Max(0, i - 1)];
            var p1 = raw[i];
            var p2 = raw[i + 1];
            var p3 = raw[Math.Min(raw.Count - 1, i + 2)];
            int steps = Math.Clamp((int)Math.Ceiling(InkGeometry.Distance(p1, p2) / Spacing), 1, 96);
            for (int s = 1; s <= steps; s++)
            {
                var point = InkGeometry.CatmullRom(p0, p1, p2, p3, s / (double)steps);
                if (InkGeometry.Distance(_samples[^1], point) < 0.05) continue;
                _length += InkGeometry.Distance(_samples[^1], point);
                _samples.Add(point);
                _widths.Add(WidthFor(point.Pressure));
            }
        }
        if (lastStable >= _nextRawSegment) _nextRawSegment = lastStable + 1;
    }

    /// <summary>永久落几何：只有采样 i+2 已存在，四边形 i→i+1 的两端法线才稳定。</summary>
    private void CommitStableQuads()
    {
        while (_nextSample <= _samples.Count - 3)
        {
            AddBodyQuad(_nextSample, permanent: true);
            if (NeedsJointAt(_nextSample))
                AddCircle(_samples[_nextSample], Math.Max(0.3, _widths[_nextSample] / 2), permanent: true);
            _nextSample++;
        }
    }

    /// <summary>笔尖：先撤掉上一帧的临时段，再用同样的截面规则重画未稳定的那两段。</summary>
    private void DrawTail(InkPoint tip)
    {
        RemoveTail();

        for (int i = _nextSample; i <= _samples.Count - 2; i++)
            AddBodyQuad(i, permanent: false);

        var last = _samples[^1];
        double lastWidth = _widths[^1];
        double tipWidth = WidthFor(tip.Pressure);
        double dx = tip.X - last.X, dy = tip.Y - last.Y;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        if (dist > 0.05)
        {
            // 起点用平滑法线接住上一段，终点用实时方向跟着光标走。
            var (nx0, ny0) = InkGeometry.NormalAt(_samples, _samples.Count - 1);
            double nx1 = -dy / dist, ny1 = dx / dist;
            AddQuad(last, lastWidth, tip, tipWidth, nx0, ny0, nx1, ny1, permanent: false);
        }

        AddCircle(tip, Math.Max(0.3, tipWidth / 2), permanent: false);
    }

    private double WidthFor(double pressure)
    {
        double p = Math.Clamp(pressure, 0, 1);
        return Math.Max(0.55, _baseWidth * StrokeRenderer.WidthFactor(_kind, p));
    }

    private void AddBodyQuad(int index, bool permanent)
    {
        var a = _samples[index];
        var b = _samples[index + 1];
        var (nx0, ny0) = InkGeometry.NormalAt(_samples, index);
        var (nx1, ny1) = InkGeometry.NormalAt(_samples, index + 1);
        AddQuad(a, _widths[index], b, _widths[index + 1], nx0, ny0, nx1, ny1, permanent);
    }

    /// <summary>
    /// 沿切向把线段两端各外扩一点。相邻线段只「精确共享一条边」时，抗锯齿会在共边处
    /// 各算一半覆盖率，屏幕上就是一道垂直于笔迹的白缝 —— 采样越密（写越慢）缝越多。
    /// 让它真正重叠，接缝就落在实心区域里，怎么也看不见了。
    /// </summary>
    private static (InkPoint A, InkPoint B) Overlap(InkPoint a, InkPoint b)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y;
        double len = Math.Sqrt(dx * dx + dy * dy);
        if (len < 1e-6) return (a, b);

        double ext = Math.Min(0.6, len * 0.35);
        double tx = dx / len * ext, ty = dy / len * ext;
        return (new InkPoint(a.X - tx, a.Y - ty, a.Pressure), new InkPoint(b.X + tx, b.Y + ty, b.Pressure));
    }

    /// <summary>转角过大或宽度突变时补一个圆关节，避免外侧楔形缺口。</summary>
    private bool NeedsJointAt(int index)
    {
        if (index <= 0) return false;

        var (nx0, ny0) = InkGeometry.NormalAt(_samples, index - 1);
        var (nx1, ny1) = InkGeometry.NormalAt(_samples, index);
        if (nx0 * nx1 + ny0 * ny1 < 0.985) return true; // 约 10° 以上的转角

        double a = Math.Max(0.55, _widths[index - 1]);
        double b = Math.Max(0.55, _widths[index]);
        return Math.Abs(b - a) / Math.Min(a, b) > 0.18;
    }

    private void AddQuad(InkPoint a, double wa, InkPoint b, double wb,
        double nx0, double ny0, double nx1, double ny1, bool permanent)
    {
        (a, b) = Overlap(a, b);
        double ha = Math.Max(0.3, wa / 2), hb = Math.Max(0.3, wb / 2);
        Span<Point> quad =
        [
            new Point(a.X + nx0 * ha, a.Y + ny0 * ha),
            new Point(b.X + nx1 * hb, b.Y + ny1 * hb),
            new Point(b.X - nx1 * hb, b.Y - ny1 * hb),
            new Point(a.X - nx0 * ha, a.Y - ny0 * ha)
        ];
        // 必须走 StrokeRenderer 同一个入口：绕向在那里归一，否则四边形与圆关节
        // 重叠处会被 Nonzero 抵消成一串白色椭圆洞。
        StrokeRenderer.AppendFigure(_geometry, quad);
        if (permanent) _permanentFigures = _geometry.Figures.Count;
    }

    private void AddCircle(InkPoint center, double radius, bool permanent)
    {
        const int steps = 12;
        Span<Point> circle = stackalloc Point[steps];
        for (int i = 0; i < steps; i++)
        {
            double angle = Math.PI * 2 * i / steps;
            circle[i] = new Point(center.X + Math.Cos(angle) * radius, center.Y + Math.Sin(angle) * radius);
        }
        StrokeRenderer.AppendFigure(_geometry, circle);
        if (permanent) _permanentFigures = _geometry.Figures.Count;
    }

    private void RemoveTail()
    {
        var figures = _geometry.Figures;
        while (figures.Count > _permanentFigures) figures.RemoveAt(figures.Count - 1);
    }
}
