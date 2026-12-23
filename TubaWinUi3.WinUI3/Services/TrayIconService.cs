using System.Diagnostics;
using Microsoft.UI.Dispatching;
using TubaWinUi3.Pages;

namespace TubaWinUi3.Services;

/// <summary>
/// Main-thread tray state and callbacks. Native window, Shell IPC, icon files,
/// Explorer broadcasts and menu loops run exclusively on TrayNativeWindow's
/// own STA thread so they cannot stall the WinUI dispatcher.
/// </summary>
public static class TrayIconService
{
    private static volatile bool _residentInTray, _trayEnabled;
    private static volatile string? _backgroundToolName;
    private static Action? _stopAction, _restoreAction;
    private static DispatcherQueue? _uiQueue;
    private static TrayNativeWindow? _native;
    private static bool _disposing, _languageSubscribed;
    private static int _residencyGeneration;

    private static bool ShouldStayInTray => _trayEnabled || _residentInTray || _backgroundToolName is not null;
    public static bool IsVisible => Volatile.Read(ref _native)?.IsIconAdded == true && ShouldStayInTray;
    internal static event Action? TaskbarCreated;

    public static void SetTrayEnabled(bool enabled)
    {
        if (DeferToUi(() => SetTrayEnabled(enabled)) || _disposing) return;
        _trayEnabled = enabled;
        UpdateIcon();
    }

    public static void Show(string toolName = "游戏防晕3D", Action? stopAction = null, Action? restoreAction = null)
    {
        if (DeferToUi(() => Show(toolName, stopAction, restoreAction)) || _disposing) return;
        _backgroundToolName = toolName;
        _stopAction = stopAction ?? AntiMotionSicknessOverlay.CloseOverlay;
        _restoreAction = restoreAction;
        UpdateIcon();
    }

    public static void ShowForCloseToTray()
    {
        if (DeferToUi(ShowForCloseToTray) || _disposing) return;
        _residentInTray = true;
        UpdateIcon();
        int generation = ++_residencyGeneration;
        if (!IsVisible) _ = RecoverHiddenWindowIfIconUnavailableAsync(generation);
    }

    public static void OnMainWindowRestored()
    {
        if (DeferToUi(OnMainWindowRestored) || _disposing) return;
        _residentInTray = false;
        ++_residencyGeneration;
        UpdateIcon();
    }

    public static void Hide()
    {
        if (DeferToUi(Hide) || _disposing) return;
        _trayEnabled = false;
        _residentInTray = false;
        _backgroundToolName = null;
        _stopAction = null;
        _restoreAction = null;
        UpdateIcon();
    }

    // Desktop widgets subscribe to Explorer's TaskbarCreated even with no icon.
    internal static void EnsureWindow()
    {
        if (DeferToUi(EnsureWindow) || _disposing) return;
        if (_native is { IsStopped: false }) return;
        if (!_languageSubscribed)
        {
            LocalizationService.LanguageChanged += OnLanguageChanged;
            _languageSubscribed = true;
        }
        _native = new TrayNativeWindow("TubaWinUi3.TrayMessageWindow",
            Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico"),
            command => PostUi(() => HandleCommand(command)),
            () => PostUi(() => { if (!_disposing) TaskbarCreated?.Invoke(); }),
            () => PostUi(OnRegistrationFailed), Log);
    }

    private static void OnLanguageChanged()
    {
        if (DeferToUi(OnLanguageChanged) || _disposing) return;
        UpdateIcon();
    }

    private static void UpdateIcon()
    {
        if (ShouldStayInTray) EnsureWindow();
        if (_native is not { } native) return;
        // Resolve localized text/tool state on the UI thread. The native thread
        // receives immutable values, never dereferences WinUI or App settings.
        string? stop = _backgroundToolName is { } name
            ? string.Format(LocalizationService.L("Tray_StopToolAndExit", "停止「{0}」并退出"), name) : null;
        native.Publish(new TrayNativeWindow.Presentation(
            ShouldStayInTray, ShouldStayInTray ? BuildTooltip() : "",
            LocalizationService.L("Tray_OpenMainWindow", "打开主窗口"), stop,
            LocalizationService.L("Tray_ExitApp", "退出图吧工具箱")));
    }

    public static void ShowBalloon(string title, string text, int timeoutMs = 5000)
    {
        if (DeferToUi(() => ShowBalloon(title, text, timeoutMs)) || _disposing) return;
        // FIFO: the registration can still be pending when the first hide requests
        // its balloon; the native thread handles the balloon after creating the icon.
        _native?.ShowBalloon(title, text, timeoutMs);
    }

    public static void Dispose()
    {
        if (DeferToUi(Dispose) || _disposing) return;
        _disposing = true;
        if (_languageSubscribed)
        {
            LocalizationService.LanguageChanged -= OnLanguageChanged;
            _languageSubscribed = false;
        }
        var native = _native;
        _native = null;
        _trayEnabled = false;
        _residentInTray = false;
        _backgroundToolName = null;
        _stopAction = null;
        _restoreAction = null;

        // The main window is already closing. Give the independent owner thread
        // a bounded chance to delete the actual shell icon and destroy its HWND.
        // It never waits synchronously on the UI queue, so there is no cross-STA
        // deadlock; on stalled Explorer the background thread cannot keep us alive.
        if (native is not null && !native.StopAsync().Wait(TimeSpan.FromSeconds(1)))
            Debug.WriteLine("[TrayIcon] Native cleanup exceeded the exit allowance.");
    }

    private static bool DeferToUi(Action action)
    {
        var queue = Volatile.Read(ref _uiQueue);
        if (queue is null)
        {
            queue = DispatcherQueue.GetForCurrentThread();
            if (queue is null)
            {
                try { queue = App.MainWindow?.DispatcherQueue; } catch { }
            }
            if (queue is null)
            {
                Debug.WriteLine("[TrayIcon] UI queue not available.");
                return true;
            }
            Interlocked.CompareExchange(ref _uiQueue, queue, null);
            queue = _uiQueue!;
        }
        if (queue.HasThreadAccess) return false;
        if (!queue.TryEnqueue(() => action())) Debug.WriteLine("[TrayIcon] UI queue is closing.");
        return true;
    }

    // Called only by the native tray owner; never execute WinUI callbacks on it,
    // even in the exit/dispatcher-unavailable path.
    private static void PostUi(Action action)
    {
        var queue = Volatile.Read(ref _uiQueue);
        if (queue is null || !queue.TryEnqueue(() => action()))
            Debug.WriteLine("[TrayIcon] UI queue is unavailable for native callback.");
    }

    internal enum TrayMouseAction { None, RestoreMainWindow, ShowMenu }
    internal static TrayMouseAction TrayMouseActionFor(uint mouseMessage) => TrayNativeWindow.MouseActionFor(mouseMessage) switch
    {
        TrayNativeWindow.MouseAction.Restore => TrayMouseAction.RestoreMainWindow,
        TrayNativeWindow.MouseAction.Menu => TrayMouseAction.ShowMenu,
        _ => TrayMouseAction.None
    };

    private static void HandleCommand(TrayNativeWindow.Command command)
    {
        if (_disposing || App.IsExiting) return;
        switch (command)
        {
            case TrayNativeWindow.Command.Open: RestoreMainWindow(); break;
            case TrayNativeWindow.Command.Stop: StopToolAndExit(); break;
            case TrayNativeWindow.Command.Exit: App.RequestExit(); break;
        }
    }

    private static async Task RecoverHiddenWindowIfIconUnavailableAsync(int generation)
    {
        // Explorer can stall without reporting a failure. Do not leave a hidden
        // main window with no notification-area recovery affordance indefinitely.
        await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
        PostUi(() =>
        {
            if (!_disposing && !App.IsExiting && _residentInTray &&
                generation == _residencyGeneration && !IsVisible)
                RestoreMainWindow();
        });
    }

    private static void OnRegistrationFailed()
    {
        if (_disposing || App.IsExiting || !ShouldStayInTray || IsVisible) return;
        // Do not strand a hidden main window when Explorer rejects the new icon.
        if (_residentInTray || App.IsLiteMode) RestoreMainWindow();
    }

    private static string BuildTooltip()
    {
        var title = LocalizationService.L("App_Title", "图吧工具箱CE");
        if (_backgroundToolName is not null)
            return string.Format(LocalizationService.L("Tray_TooltipTool", "{0}：{1} 正在后台运行"), title, _backgroundToolName);
        return _residentInTray
            ? string.Format(LocalizationService.L("Tray_TooltipResident", "{0}：已最小化到系统托盘"), title)
            : string.Format(LocalizationService.L("Tray_TooltipEnabled", "{0}：正在运行，关闭窗口后留在托盘"), title);
    }

    private static void Log(string message)
    {
        try { LogService.Info(LogService.Crash, "[Tray] " + message); } catch { }
    }

    private static void RestoreMainWindow()
    {
        if (App.MainWindow is not { } mainWindow) return;
        bool restored = false;
        try
        {
            App.IsLiteMode = false;
            _restoreAction?.Invoke();
            restored = mainWindow.ActivateFromExternal();
        }
        catch (Exception ex) { Debug.WriteLine($"[TrayIcon] Restore failed: {ex.GetType().Name}"); }
        finally
        {
            if (restored) OnMainWindowRestored();
        }
    }

    private static void StopToolAndExit()
    {
        var stop = _stopAction;
        _backgroundToolName = null;
        _stopAction = null;
        App.IsLiteMode = false;
        try { stop?.Invoke(); }
        catch (Exception ex) { Debug.WriteLine($"[TrayIcon] Stop failed: {ex.GetType().Name}"); }
        App.RequestExit();
    }
}
