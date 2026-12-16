using System.Diagnostics;
using System.Runtime.InteropServices;
using TubaWinUi3.Pages;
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
    [DllImport("kernel32.dll", EntryPoint = "K32EmptyWorkingSet", SetLastError = true)]
    private static extern bool EmptyWorkingSet(IntPtr hProcess);

    private static DispatcherTimer? _idleTimer;

    private static DispatcherTimer? _deferred;
    private static bool _trimmed;
    private static bool _collecting;
    private static int _generation;

    // A hidden main window may coexist with visible tools and pinned widgets.
    // Coalesce close/restore bursts and never page out a running animation.
    public static void OnVisibilityChanged(bool hidden)
    {
        ++_generation;
        _trimmed = false;
        _deferred?.Stop();
        if (hidden) Schedule(TimeSpan.FromSeconds(3));
    }

    public static void AttachIdleWatch()
    {
        if (_idleTimer != null) return;
        _idleTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(45) };
        _idleTimer.Tick += (_, _) => TrimIfAllHidden();
        _idleTimer.Start();
    }

    public static void ScheduleAfterTeardown() => Schedule(TimeSpan.FromSeconds(8));

    private static void Schedule(TimeSpan delay)
    {
        if (_deferred == null)
        {
            _deferred = new DispatcherTimer();
            _deferred.Tick += (_, _) =>
            {
                _deferred.Stop();
                TrimIfAllHidden();
            };
        }
        _deferred.Stop();
        _deferred.Interval = delay;
        _deferred.Start();
    }

    public static async void TrimIfAllHidden()
    {
        if (App.IsExiting || _collecting) return;
        if (AnyWindowVisible()) { _trimmed = false; return; }
        if (_trimmed) return;
        if (ComputerPage.DesktopInMotion) { Schedule(TimeSpan.FromSeconds(5)); return; }

        int generation = _generation;
        _collecting = true;
        try
        {
            App.MainWindow?.ReleaseHiddenViews();
            // Give XAML a turn to detach image controls before collecting unreachable wrappers.
            await Task.Delay(300);
            if (generation != _generation || App.IsExiting || AnyWindowVisible()) return;
            await Task.Run(() => GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized, blocking: false));
            if (generation != _generation || App.IsExiting || AnyWindowVisible()) return;
            if (ComputerPage.DesktopInMotion) { Schedule(TimeSpan.FromSeconds(5)); return; }
            _trimmed = TrimNow();
        }
        catch (Exception ex) { Debug.WriteLine(ex); }
        finally { _collecting = false; }
    }

    private static bool AnyWindowVisible()
    {
        try
        {
            var main = App.MainWindow;
            if (main is not null && main.AppWindow.IsVisible && !IsMinimized(main)) return true;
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

    private static bool TrimNow()
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            return EmptyWorkingSet(process.Handle);
        }
        catch
        {
            return false;
        }
    }
}