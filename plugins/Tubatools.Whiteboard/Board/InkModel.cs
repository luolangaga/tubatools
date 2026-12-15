using System.Globalization;
using Microsoft.UI;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

/// <summary>插件界面语言。宿主在 Register 时把 Language 传进来，工具页与白板窗口共用。</summary>
internal static class Loc
{
    public static bool Chinese { get; private set; } = true;

    public static void Initialize(string? language) =>
        Chinese = string.IsNullOrWhiteSpace(language) ||
                  language.StartsWith("zh", StringComparison.OrdinalIgnoreCase);

    public static string T(string zh, string en) => Chinese ? zh : en;
}

internal enum BrushKind
{
    Pen,
    Ballpoint,
    Pencil,
    Highlighter,
    Marker,
    Brush,
    Chalk,
    Rainbow
}

/// <summary>一种笔刷的静态描述。宽度单位是页面坐标（1600×900 的画布）。</summary>
internal sealed record BrushSpec(
    BrushKind Kind,
    string NameZh,
    string NameEn,
    string ShortZh,
    string ShortEn,
    double DefaultWidth,
    double TaperStart,
    double TaperEnd,
    double TaperMin,
    double BodyOpacity,
    int GrainLayers,
    bool GrainDashes,
    double SampleWidth)
{
    public bool RoundCap => Kind != BrushKind.Highlighter;

    public string Name => Loc.T(NameZh, NameEn);

    public string ShortName => Loc.T(ShortZh, ShortEn);
}

internal static class BrushCatalog
{
    public static readonly IReadOnlyList<BrushSpec> All =
    [
        new(BrushKind.Pen, "钢笔", "Fountain pen", "钢笔", "Pen", 4.0, 0.05, 0.10, 0.58, 1.00, 0, false, 2.0),
        new(BrushKind.Ballpoint, "中性笔", "Ballpoint", "中性", "Fine", 2.2, 0.02, 0.04, 0.90, 1.00, 0, false, 1.5),
        new(BrushKind.Pencil, "铅笔", "Pencil", "铅笔", "Pencil", 5.0, 0.04, 0.08, 0.68, 0.58, 3, false, 2.8),
        new(BrushKind.Highlighter, "荧光笔", "Highlighter", "荧光", "Glow", 18.0, 0.01, 0.02, 0.96, 0.34, 0, false, 7.0),
        new(BrushKind.Marker, "马克笔", "Marker", "马克", "Marker", 10.0, 0.03, 0.06, 0.82, 0.90, 0, false, 4.6)
    ];

    private static readonly Dictionary<BrushKind, BrushSpec> Lookup = All.ToDictionary(s => s.Kind);

    public static BrushSpec Get(BrushKind kind) => Lookup.TryGetValue(kind, out var spec) ? spec : All[0];

    public static BrushSpec? Find(string? name) =>
        Enum.TryParse<BrushKind>(name, true, out var kind) ? Get(kind) : null;
}

internal static class InkPalette
{
    public static readonly IReadOnlyList<Color> Swatches =
    [
        ColorUtil.FromHex("#1F2329"), // 墨黑
        ColorUtil.FromHex("#5A6472"), // 石墨
        ColorUtil.FromHex("#E5484D"), // 红
        ColorUtil.FromHex("#F76B15"), // 橙
        ColorUtil.FromHex("#F5B700"), // 琥珀
        ColorUtil.FromHex("#2FA36B"), // 绿
        ColorUtil.FromHex("#2F6FED"), // 蓝
        ColorUtil.FromHex("#8E4EC6")  // 紫
    ];

    public static readonly Color Default = Swatches[0];

    /// <summary>深色背景（黑板）上的粉笔白；默认色板不放它，避免浅色纸上看不见。</summary>
    public static readonly Color Chalk = ColorUtil.FromHex("#F4F1E8");
}

internal static class ColorUtil
{
    public static Color FromHex(string hex)
    {
        var value = hex.Trim().TrimStart('#');
        if (value.Length == 6) value = "FF" + value;
        if (value.Length != 8 || !uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var argb))
            return Colors.Black;
        return ColorHelper.FromArgb(
            (byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
    }

    public static uint ToArgb(Color color) =>
        ((uint)color.A << 24) | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B;

    public static Color FromArgb(uint value) =>
        ColorHelper.FromArgb((byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value);

    public static string ToHex(Color color) => $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";

    public static bool SameRgb(Color a, Color b) => a.R == b.R && a.G == b.G && a.B == b.B;

    public static Color Hsv(double hue, double saturation, double value, byte alpha = 255)
    {
        hue = ((hue % 360) + 360) % 360;
        double c = value * saturation;
        double x = c * (1 - Math.Abs(hue / 60 % 2 - 1));
        double m = value - c;
        (double r, double g, double b) = hue switch
        {
            < 60 => (c, x, 0d),
            < 120 => (x, c, 0d),
            < 180 => (0d, c, x),
            < 240 => (0d, x, c),
            < 300 => (x, 0d, c),
            _ => (c, 0d, x)
        };
        return ColorHelper.FromArgb(alpha,
            (byte)Math.Round((r + m) * 255),
            (byte)Math.Round((g + m) * 255),
            (byte)Math.Round((b + m) * 255));
    }

    public static Color Blend(Color a, Color b, double amount)
    {
        amount = Math.Clamp(amount, 0, 1);
        return ColorHelper.FromArgb(
            (byte)Math.Round(a.A + (b.A - a.A) * amount),
            (byte)Math.Round(a.R + (b.R - a.R) * amount),
            (byte)Math.Round(a.G + (b.G - a.G) * amount),
            (byte)Math.Round(a.B + (b.B - a.B) * amount));
    }
}

internal readonly record struct InkPoint(double X, double Y, double Pressure);

/// <summary>一笔。完成后不再修改点集，撤销/橡皮都以整笔或分片替换。</summary>
internal sealed class InkStroke
{
    public required BrushKind Kind { get; init; }
    public required Color Color { get; init; }
    public required double Width { get; init; }
    public required IReadOnlyList<InkPoint> Points { get; init; }
    public int Seed { get; init; }

    /// <summary>
    /// true：按手写轨迹做 Catmull-Rom 平滑；
    /// false：几何图形使用原始折线，三角形/矩形不会被平滑算法拱成圆角甚至扭曲。
    /// </summary>
    public bool Smooth { get; init; } = true;

    /// <summary>
    /// 逻辑分组。函数图像由网格、坐标轴、刻度和曲线等多笔组成，
    /// 但选择、移动、缩放时必须作为一个整体处理。
    /// </summary>
    public string? GroupId { get; init; }

    private IReadOnlyList<InkPoint>? _samples;

    /// <summary>按 2.2px 间距重采样后的绘线点；几何、命中测试和橡皮分片都用这一份。</summary>
    public IReadOnlyList<InkPoint> Samples => Smooth ? _samples ??= InkGeometry.Resample(Points, 2.2) : Points;

    public InkStroke WithPoints(IReadOnlyList<InkPoint> points, int salt = 0) => new()
    {
        Kind = Kind,
        Color = Color,
        Width = Width,
        Points = points,
        Seed = Seed + 131 * (salt + 1),
        Smooth = Smooth,
        GroupId = GroupId
    };

    public InkStroke WithGroup(string? groupId) => new()
    {
        Kind = Kind,
        Color = Color,
        Width = Width,
        Points = Points,
        Seed = Seed,
        Smooth = Smooth,
        GroupId = groupId
    };

    public InkStroke WithSmooth(bool smooth) => new()
    {
        Kind = Kind,
        Color = Color,
        Width = Width,
        Points = Points,
        Seed = Seed,
        Smooth = smooth,
        GroupId = GroupId
    };
}
