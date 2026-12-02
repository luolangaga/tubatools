using SkiaSharp;

namespace TubaWinUi3.Controls;

/// <summary>
/// Skia 文本字体：必须用带中文字形的字体面，否则「秒」「读取」「利用率」等标签会渲染成方框。
/// 先按「中」字做系统字符匹配（任何语言的 Windows 都能命中中文字体），
/// 命中失败再依次试常见中文字体族，最后退回 Segoe UI（此时中文会缺字，但不会崩）。
/// 类型面进程级共享、只读，构造一次即可。
/// </summary>
public static class SkiaFonts
{
    public static SKTypeface UiTypeface { get; } = Resolve();

    private static SKTypeface Resolve()
    {
        try
        {
            var matched = SKFontManager.Default.MatchCharacter('中');
            if (matched is not null) return matched;
        }
        catch { /* 极端精简系统没有字体管理器时继续 */ }

        foreach (var family in new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Segoe UI" })
        {
            try
            {
                var face = SKTypeface.FromFamilyName(family);
                if (face is not null) return face;
            }
            catch { }
        }
        return SKTypeface.Default;
    }
}
