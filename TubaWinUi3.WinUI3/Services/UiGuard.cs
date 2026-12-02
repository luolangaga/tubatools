using System.Diagnostics;

namespace TubaWinUi3.Services;

/// <summary>
/// UI 回调护栏：XAML 事件处理器、布局虚方法、绑定 getter 都可能在 ABI 边界上被系统直接调用。
/// 这里逃出去的异常不会被页面内的 try/catch 拦住，会变成 stowed exception（0xc000027b）直接终止进程。
/// 因此这类入口的异常必须就地吞掉并记日志，让界面降级而不是闪退。
/// </summary>
internal static class UiGuard
{
    /// <summary>执行一个 UI 回调；异常只记日志，不向外抛。</summary>
    public static void Run(string context, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Report(context, ex);
        }
    }

    /// <summary>执行并返回结果；异常时返回 <paramref name="fallback"/>。</summary>
    public static T Run<T>(string context, Func<T> action, T fallback)
    {
        try
        {
            return action();
        }
        catch (Exception ex)
        {
            Report(context, ex);
            return fallback;
        }
    }

    private static void Report(string context, Exception ex)
    {
        Debug.WriteLine($"[UiGuard] {context} 失败: {ex}");
        try
        {
            LogService.Warn(LogService.App, $"[UI] {context} 失败: {ex.GetType().Name}: {ex.Message}");
        }
        catch
        {
            // 记日志本身失败不能再升级成崩溃。
        }
    }
}
