using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

internal sealed record BackgroundPreset(string Id, string NameZh, string NameEn, Color Color, bool Dark);

/// <summary>
/// 画布背景预设。背景属于白板文档本身（不是某一页），默认仍是纯白；
/// 自定义颜色与图片都写入 whiteboard.json。
/// </summary>
internal static class BoardBackground
{
    public const string WhiteId = "white";
    public const string WarmId = "warm";
    public const string GrayId = "gray";
    public const string GridId = "grid";
    public const string DarkId = "dark";
    public const string ChalkboardId = "chalkboard";
    public const string BlueId = "blue";
    public const string CustomId = "custom";
    public const string ImageId = "image";

    public static readonly Color WhiteColor = ColorHelper.FromArgb(0xFF, 0xFE, 0xFE, 0xFD);
    public static readonly Color ChalkInk = ColorHelper.FromArgb(0xFF, 0xF4, 0xF1, 0xE8);

    public static readonly IReadOnlyList<BackgroundPreset> Presets =
    [
        new(WhiteId, "纯白", "Pure white", WhiteColor, false),
        new(WarmId, "米黄", "Warm paper", ColorHelper.FromArgb(0xFF, 0xF7, 0xF1, 0xE3), false),
        new(GrayId, "浅灰", "Light gray", ColorHelper.FromArgb(0xFF, 0xEE, 0xF1, 0xF5), false),
        new(GridId, "方格纸", "Grid paper", ColorHelper.FromArgb(0xFF, 0xFB, 0xFC, 0xFE), false),
        new(DarkId, "深灰", "Charcoal", ColorHelper.FromArgb(0xFF, 0x24, 0x28, 0x2D), true),
        new(ChalkboardId, "黑板", "Chalkboard", ColorHelper.FromArgb(0xFF, 0x27, 0x3B, 0x32), true),
        new(BlueId, "深蓝", "Deep blue", ColorHelper.FromArgb(0xFF, 0x17, 0x29, 0x3D), true)
    ];

    public static BackgroundPreset? Find(string? id) =>
        Presets.FirstOrDefault(preset => string.Equals(preset.Id, id, StringComparison.OrdinalIgnoreCase));

    public static Color ColorFor(BoardDocument document)
    {
        if (string.Equals(document.BackgroundStyle, CustomId, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(document.BackgroundStyle, ImageId, StringComparison.OrdinalIgnoreCase))
            return document.BackgroundColor;

        return Find(document.BackgroundStyle)?.Color ?? WhiteColor;
    }

    public static bool IsDark(BoardDocument document) =>
        string.Equals(document.BackgroundStyle, CustomId, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(document.BackgroundStyle, ImageId, StringComparison.OrdinalIgnoreCase)
            ? Luminance(document.BackgroundColor) < 0.5
            : Find(document.BackgroundStyle)?.Dark ?? false;

    public static Color ThumbnailColor(BoardDocument document)
    {
        if (string.Equals(document.BackgroundStyle, ImageId, StringComparison.OrdinalIgnoreCase))
            return ColorHelper.FromArgb(0xFF, 0xE7, 0xEB, 0xEF);

        return ColorFor(document);
    }

    public static string DisplayName(BoardDocument document)
    {
        if (string.Equals(document.BackgroundStyle, CustomId, StringComparison.OrdinalIgnoreCase))
            return Loc.T("自定义颜色", "Custom color");
        if (string.Equals(document.BackgroundStyle, ImageId, StringComparison.OrdinalIgnoreCase))
            return Loc.T("自定义图片", "Custom image");
        var preset = Find(document.BackgroundStyle);
        return preset is null ? Loc.T("纯白", "Pure white") : Loc.T(preset.NameZh, preset.NameEn);
    }

    public static ImageBrush? TryCreateImageBrush(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;

        try
        {
            return new ImageBrush
            {
                ImageSource = new BitmapImage(new Uri(path, UriKind.Absolute)),
                Stretch = Stretch.UniformToFill,
                AlignmentX = AlignmentX.Center,
                AlignmentY = AlignmentY.Center
            };
        }
        catch
        {
            return null;
        }
    }

    public static double Luminance(Color color) =>
        (0.2126 * color.R + 0.7152 * color.G + 0.0722 * color.B) / 255.0;

    public static SolidColorBrush InkFor(Color color, bool dark) =>
        new(dark ? ChalkInk : color);
}
