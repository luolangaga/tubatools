using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

/// <summary>
/// 社区工具安装完成后的「去哪儿找」提示，与 <c>AiAssistantIntroService</c> 同一种做法：
/// 只在用户没勾「不再提示」时弹一次，勾了就永久安静。
/// 入口本身（侧边栏分类、开始菜单搜索、收藏页）不因提示而改变。
/// </summary>
internal static class CommunityInstallHint
{
    internal const string SuppressKey = "CommunityInstallHintSuppressed";

    /// <summary>用户勾了「不再提示」。默认 false：装完第一次就要能看到入口在哪。</summary>
    internal static bool Suppressed => AppSettings.GetBool(SuppressKey, false);

    internal static void Suppress() => AppSettings.Set(SuppressKey, true);
}
