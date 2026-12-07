using System.ComponentModel;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Services;

namespace TubaWinUi3.Models;

public sealed class SearchResult : INotifyPropertyChanged
{
    public required string Title { get; init; }
    public required string Subtitle { get; init; }
    public required string Glyph { get; init; }
    public required SearchItemKind Kind { get; init; }
    public required string MatchKey { get; init; }
    private string? _iconPath;
    public string? IconPath { get => _iconPath; init => _iconPath = value; }
    public string? Category { get; init; }
    public double Score { get; init; }

    /// <summary>内置工具 id；有它就优先显示彩色矢量图标。</summary>
    public string? BuiltinToolId { get; init; }

    public bool HasIconPath => !string.IsNullOrEmpty(IconPath);

    internal bool NeedsCachedToolIcon => _iconPath is null &&
        (Kind is SearchItemKind.ExternalTool or SearchItemKind.CustomTool);

    public event PropertyChangedEventHandler? PropertyChanged;

    internal void ApplyCachedToolIcon(string path)
    {
        if (!NeedsCachedToolIcon) return;
        _iconPath = path;
        PropertyChanged?.Invoke(this, new(nameof(IconPath)));
        PropertyChanged?.Invoke(this, new(nameof(HasIconPath)));
        PropertyChanged?.Invoke(this, new(nameof(HasIconSource)));
        PropertyChanged?.Invoke(this, new(nameof(HasGlyphFallback)));
    }

    private ImageSource? _iconSource;
    private bool _iconSourceResolved;

    /// <summary>彩色矢量图标；惰性求值（SvgImageSource 只能在 UI 线程创建）。</summary>
    public ImageSource? IconSource
    {
        get
        {
            if (!_iconSourceResolved)
            {
                _iconSource = BuiltinIconService.Get(BuiltinToolId);
                _iconSourceResolved = true;
            }
            return _iconSource;
        }
    }

    public bool HasIconSource => !HasIconPath && IconSource is not null;

    /// <summary>没有任何图片资源时才回退到字形（快捷操作、设置项走这条）。</summary>
    public bool HasGlyphFallback => !HasIconPath && IconSource is null;

    public string KindText => Kind switch
    {
        SearchItemKind.ExternalTool => LocalizationService.L("Search_KindTool", "工具"),
        SearchItemKind.BuiltinTool => LocalizationService.L("Search_KindBuiltin", "内置"),
        SearchItemKind.Setting => LocalizationService.L("Search_KindSetting", "设置"),
        SearchItemKind.CustomTool => LocalizationService.L("Search_KindCustom", "自定义"),
        SearchItemKind.QuickAction => LocalizationService.L("Search_KindQuick", "快捷"),
        SearchItemKind.CommunityTool => LocalizationService.L("Search_KindCommunity", "社区"),
        _ => ""
    };

    public override string ToString() => Title;
}

public enum SearchItemKind
{
    ExternalTool,
    BuiltinTool,
    Setting,
    CustomTool,
    QuickAction,
    CommunityTool
}

public sealed class SearchNavigationTarget
{
    public string? HighlightToolPath { get; init; }
    public string? HighlightSettingKey { get; init; }
    public string? HighlightBuiltinId { get; init; }

    /// <summary>社区工具名：导航到插件页后自动切到「社区工具」标签并把搜索框填上它。</summary>
    public string? HighlightCommunityToolName { get; init; }

    /// <summary>直接展开并滚动到指定的设置分组（x:Name），用于无需逐项高亮的跳转，如节日彩蛋 → 赞助。</summary>
    public string? ExpandSettingSection { get; init; }
}
