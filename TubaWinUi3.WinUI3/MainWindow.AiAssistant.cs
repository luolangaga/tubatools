using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Animation;
using TubaWinUi3.Pages;
using TubaWinUi3.Services;
using TubaWinUi3.Services.AiAgent;

namespace TubaWinUi3;

public sealed partial class MainWindow
{
    /// <summary>
    /// 设置键：隐藏菜单栏（侧边栏与图标菜单）里的 AI 助手入口。默认显示；
    /// 关闭只影响入口，AI 组件与会话不受影响。
    /// </summary>
    internal const string AiAssistantNavHiddenSettingKey = "AiAssistantNavHidden";

    /// <summary>插件导航定制对 AI 入口的显示结论；默认显示，插件可改。</summary>
    private bool _aiAssistantNavVisibleByCustomization = true;

    internal static bool IsAiAssistantNavHidden =>
        AppSettings.GetBool(AiAssistantNavHiddenSettingKey, false);

    /// <summary>
    /// 按「插件导航定制 + 设置页总开关」重算 AI 入口显隐。总开关只负责隐藏，
    /// 不会把插件定制里主动隐藏的入口重新拉出来。
    /// </summary>
    private void ApplyAiAssistantNavVisibility()
    {
        AiAssistantNavItem.Visibility = _aiAssistantNavVisibleByCustomization && !IsAiAssistantNavHidden
            ? Visibility.Visible
            : Visibility.Collapsed;
        RefreshNavRail();
    }

    /// <summary>The AI conversation page is the visible navigation page.</summary>
    internal bool IsAssistantPageActive => NavFrame.Content is AiAssistantPage;

    public void OpenAssistantInteraction(string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId)) return;
        DispatcherQueue.TryEnqueue(() =>
        {
            RestoreFromTray();
            NavFrame.Navigate(typeof(AiAssistantPage), new AgentAssistantFocusRequest(sessionId), new DrillInNavigationTransitionInfo());
            ActivateFromExternal();
        });
    }
}
