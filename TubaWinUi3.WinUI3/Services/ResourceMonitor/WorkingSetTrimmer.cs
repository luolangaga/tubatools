using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace TubaWinUi3.Services.ResourceMonitor;

/// <summary>
/// 工作集回收：托管堆本身只有十几 MB，占用大头是 Skia/WinUI 的图形合成表面与解码缓存。
/// 窗口都不可见（最小化/藏托盘）或监视器页销毁后，这些页面不再需要驻留物理内存，
/// 用 EmptyWorkingSet 把它们交还系统（任务管理器「内存」列随之下降），回到前台按需换入。
/// 只在后台触发，前台渲染期间绝不 trim，避免采样卡顿。
/// </summary>
internal static class WorkingSetTrimmer
{
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool EmptyWorkingSet(IntPtr hProcess);

    private static DispatcherTimer? _idleTimer;

    /// <summary>启动后台巡检：每 45 秒检查一次，所有窗口都不可见时回收工作集。</summary>
    public static void AttachIdleWatch()
    {
        if (_idleTimer is not null) return;
        _idleTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(45) };
        _idleTimer.Tick += (_, _) => TrimIfAllHidden();
        _idleTimer.Start();
    }

    /// <summary>监视器页销毁后延迟回收：图形表面已释放，把committed 页面交还系统。</summary>
    public static void ScheduleAfterTeardown()
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            TrimNow();
        };
        timer.Start();
    }

    public static void TrimIfAllHidden()
    {
        if (AnyWindowVisible()) return;
        TrimNow();
    }

    private static bool AnyWindowVisible()
    {
        try
        {
            var main = App.MainWindow;
            if (main is not null && main.Visible && !IsMinimized(main)) return true;
            foreach (var window in BuiltinToolWindow.OpenWindows)
                if (window.Visible && !IsMinimized(window)) return true;
            return false;
        }
        catch
        {
            return true; // 判断失败时保守不 trim
        }
    }

    private static bool IsMinimized(Window window)
    {
        try
        {
            return window.AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter overlapped
                && overlapped.State == Microsoft.UI.Windowing.OverlappedPresenterState.Minimized;
        }
        catch
        {
            return false;
        }
    }

    private static void TrimNow()
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            EmptyWorkingSet(process.Handle);
        }
        catch
        {
            // 回收失败不影响功能
        }
    }
}