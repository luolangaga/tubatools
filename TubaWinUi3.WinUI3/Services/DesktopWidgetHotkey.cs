using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using TubaWinUi3.Pages;

namespace TubaWinUi3.Services;

// Lives with the main HWND, including its existing tray-resident lifetime.
internal static class DesktopWidgetHotkey
{
    internal const string SettingKey = "DesktopWidgetHotkey";
    private static NativeDesktopHotkey? _native;
    private static int _generation;
    internal static int StartupError { get; private set; }
    internal static event Action? StatusChanged;
    internal static int ConfiguredBinding
    {
        get
        {
            int value = AppSettings.GetInt(SettingKey, NativeDesktopHotkey.DefaultBinding);
            return NativeDesktopHotkey.IsValid(value) ? value : NativeDesktopHotkey.DefaultBinding;
        }
    }
    internal static int RegisteredBinding => _native?.Binding ?? 0;

    internal static void Attach(Window window)
    {
        if (_native?.IsAttached == true || App.IsExiting) return;
        try
        {
            var queue = window.DispatcherQueue;
            _native = new(WinRT.Interop.WindowNative.GetWindowHandle(window), () =>
            {
                int generation = _generation;
                // Do not reparent or animate XAML inside the native subclass callback.
                queue.TryEnqueue(DispatcherQueuePriority.High, () =>
                {
                    if (generation == _generation && !App.IsExiting && RegisteredBinding != 0)
                        ToggleWidgetsNow();
                });
            });
            StartupError = _native.TrySet(ConfiguredBinding, out int error) ? 0 : error;
        }
        catch (Exception ex)
        {
            StartupError = NativeDesktopHotkey.ErrorUnavailable;
            System.Diagnostics.Debug.WriteLine(ex);
        }
        StatusChanged?.Invoke();
    }

    internal static bool TrySet(int binding, out int error)
    {
        if (_native?.IsAttached != true)
        {
            // Disabling is always safe, even when the owner could not register.
            if (binding != 0) { error = NativeDesktopHotkey.ErrorUnavailable; return false; }
            error = 0;
        }
        else if (!_native.TrySet(binding, out error)) return false;
        ++_generation;
        StartupError = 0;
        AppSettings.Set(SettingKey, binding);
        // A user disabling the shortcut while cards are hidden should never
        // be stranded with no shortcut to restore them.
        if (binding == 0 && ComputerPage.DesktopWidgetsHidden)
            ComputerPage.ToggleDesktopWidgets();
        StatusChanged?.Invoke();
        return true;
    }

    internal static void ToggleWidgetsNow()
    {
        if (App.IsExiting) return;
        ComputerPage.ToggleDesktopWidgets();
        StatusChanged?.Invoke();
    }

    internal static void Detach()
    {
        ++_generation;
        _native?.Dispose();
        _native = null;
    }
}
