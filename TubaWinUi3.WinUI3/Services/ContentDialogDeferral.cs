using System.Runtime.InteropServices;
using Microsoft.UI.Xaml.Controls;

namespace TubaWinUi3.Services;

/// <summary>
/// ContentDialog 按钮点击 deferral 的统一完成入口。
///
/// <para>WinUI 在按钮处理器内部调用 <see cref="ContentDialog.Hide"/> 关闭对话框时，
/// 会代替处理器完成这次按钮点击的 deferral；处理器随后再调用 Complete() 就会抛
/// <c>COMException: Deferral already completed</c>。按钮处理器是 async void，
/// 这个异常没人接住，会作为未处理异常上报并打断用户（Issue #290）。</para>
///
/// <para>所有持有 <c>ContentDialogButtonClickDeferral</c> 的处理器都通过这里收尾：
/// 重复完成按「对话框已经关闭」处理，只写调试日志，不再把异常抛回 UI 线程。</para>
/// </summary>
public static class ContentDialogDeferral
{
    public static void CompleteSafely(ContentDialogButtonClickDeferral? deferral)
    {
        if (deferral is null) return;
        TryComplete(deferral.Complete);
    }

    /// <summary>测试入口：把「完成」动作抽象成委托，验证异常策略而不依赖真实 ContentDialog。</summary>
    internal static void TryComplete(Action complete)
    {
        try
        {
            complete();
        }
        catch (COMException ex)
        {
            // Complete 只是释放 WinUI 的关闭闸门；重复完成说明对话框已经关闭，
            // 没有可回滚的状态，继续抛只会把正常的收尾变成一次崩溃。
            LogService.Debug(LogService.App,
                "ContentDialog 按钮 deferral 已由关闭动作自动完成，忽略重复 Complete：" + ex.Message);
        }
    }
}
