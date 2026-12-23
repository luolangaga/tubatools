using TubaWinUi3.Services;
using System.Runtime.InteropServices;
using Xunit;

namespace TubaWinUi3.Tests;

public class DesktopWidgetRecoveryTests
{
    [Fact]
    public void PluginLoadCompletionRetriesDesktopPinsOnUiThreadBeforeDeferredNavigation()
    {
        var app = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "App.xaml.cs"));
        int start = app.IndexOf("private async Task CompletePluginLoadingAsync(", StringComparison.Ordinal);
        int end = app.IndexOf("private void ApplyLaunchIntent(", start, StringComparison.Ordinal);
        var completion = app[start..end];
        int loaded = completion.IndexOf("await pluginLoad", StringComparison.Ordinal);
        int hooks = completion.IndexOf("steps.AddRange(StartupTiming.TraceActions(", StringComparison.Ordinal);
        int retry = completion.IndexOf("() => ComputerPage.RestorePendingWidgets()", StringComparison.Ordinal);
        int navigation = completion.IndexOf("if (deferredIntent is not null) ApplyLaunchIntent(deferredIntent)", StringComparison.Ordinal);
        int dispatch = completion.IndexOf("QueueStartupSteps(window, steps.ToArray())", StringComparison.Ordinal);
        Assert.True(loaded >= 0 && loaded < hooks && hooks < retry && retry < navigation && navigation < dispatch);
        Assert.Contains("Services.Plugins.PluginManager.GetStartupSteps()", completion[hooks..retry]);

        int queue = app.IndexOf("private static void QueueStartupSteps(", StringComparison.Ordinal);
        var scheduler = app[queue..app.IndexOf("private async Task StartPluginLoadingAsync(", queue, StringComparison.Ordinal)];
        Assert.Contains("StartupSteps.Schedule(steps, () => IsExiting", scheduler);
        Assert.Contains("window.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () => next())", scheduler);
    }

    [Fact]
    public void VisibleStartupHydratesMembershipButDefersNativePinsUntilStartupRelease()
    {
        var window = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "MainWindow.xaml.cs"));
        Assert.Contains("ComputerPage.RestoreWidgets(deferNativeRestore: !App.IsHiddenStartup && !App.IsTaskManagerLaunch)", window);
        var hidden = window[window.IndexOf("public void StartHidden()", StringComparison.Ordinal)..
            window.IndexOf("public void HideToTrayOnStartup()", StringComparison.Ordinal)];
        Assert.Contains("ComputerPage.RestoreWidgets();", hidden);

        var app = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "App.xaml.cs"));
        var startup = app[app.IndexOf("private void ScheduleStartup(", StringComparison.Ordinal)..
            app.IndexOf("private static void QueueStartupSteps(", StringComparison.Ordinal)];
        Assert.Contains("if (IsExiting) return;", startup);
        Assert.True(startup.IndexOf("ComputerPage.RestoreWidgets();", StringComparison.Ordinal) <
            startup.IndexOf("CompletePluginLoadingAsync(", StringComparison.Ordinal));
        Assert.Contains("QueueStartupSteps(window, Begin);", startup);
        Assert.Contains("if (root.IsLoaded) Release();", startup);
        Assert.Contains("fallback.Interval = TimeSpan.FromSeconds(2)", startup);
        Assert.Contains("void OnTimeout(Microsoft.UI.Dispatching.DispatcherQueueTimer timer, object args) => Release();", startup);

        var desktop = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "Pages", "ComputerPage.Desktop.cs"));
        Assert.Contains("if (!_startupRestoreDeferred || deferNativeRestore) return;", desktop);
        Assert.Contains("_startupRestoreDeferred = false;", desktop);
        int hydration = desktop.IndexOf("PinnedIds.UnionWith(saved.Where", StringComparison.Ordinal);
        int enqueue = desktop.IndexOf("if (!deferNativeRestore) RestorePendingWidgets();", StringComparison.Ordinal);
        Assert.True(hydration >= 0 && enqueue > hydration);
        Assert.Contains("(_startupRestoreDeferred && eagerId == null)", desktop);
        Assert.Contains("if (_startupRestoreDeferred) { _startupRecoveryRequested = true; return; }", desktop);
    }
    [Fact]
    public void StartupTracePreservesInvocationAndException()
    {
        int invocations = 0;
        Action action = () => { invocations++; throw new InvalidOperationException("fixture"); };
        var traced = StartupTiming.TraceAction("fixture callback", action);
        if (!StartupTiming.IsEnabled) Assert.Same(action, traced);
        Assert.Throws<InvalidOperationException>(traced);
        Assert.Equal(1, invocations);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StartupStepsYieldBetweenCallbacksAndRespectExit(bool exitBeforeNavigation)
    {
        var pending = new Queue<Action>();
        var calls = new List<string>();
        bool exiting = false;
        StartupSteps.Schedule([
            () => throw new InvalidOperationException("plugin startup failed"),
            () => calls.Add("restore"),
            () => calls.Add("navigate")
        ], () => exiting, pending.Enqueue);

        Assert.Empty(calls);
        Assert.Single(pending);
        pending.Dequeue()();
        Assert.Empty(calls);
        Assert.Single(pending);
        pending.Dequeue()();
        Assert.Equal(new[] { "restore" }, calls);
        Assert.Single(pending);
        exiting = exitBeforeNavigation;
        pending.Dequeue()();
        Assert.Empty(pending);
        Assert.Equal(exitBeforeNavigation ? new[] { "restore" } : new[] { "restore", "navigate" }, calls);
    }

    [Fact]
    public void DetachesSurvivingChildAndSkipsDestroyedHandle()
    {
        var parent = CreateWindowExW(0, "STATIC", null, 0, 0, 0, 10, 10, 0, 0, 0, 0);
        Assert.NotEqual(0, parent);
        var child = CreateWindowExW(0, "STATIC", null, 0x40000000, 0, 0, 10, 10, parent, 0, 0, 0);
        try
        {
            Assert.Equal(parent, GetParent(child));
            Assert.True(DesktopWidgetHost.PrepareForClose(child));
            Assert.Equal(0, GetParent(child));
        }
        finally
        {
            DestroyWindow(child);
            DestroyWindow(parent);
        }
        Assert.False(DesktopWidgetHost.PrepareForClose(child));
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint CreateWindowExW(int ex, string cls, string? name, int style,
        int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);
    [DllImport("user32.dll")] private static extern nint GetParent(nint hwnd);
    [DllImport("user32.dll")] private static extern bool DestroyWindow(nint hwnd);

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 3)]
    [InlineData(99, 5)]
    public async Task StopsAtSuccessOrRetryLimit(int readyAt, int expected)
    {
        var recovery = new DesktopWidgetRecovery();
        int attempts = 0;
        var delays = new List<int>();
        await recovery.RunAsync(() => ++attempts == readyAt, ms =>
        {
            delays.Add(ms);
            return Task.CompletedTask;
        });
        Assert.Equal(expected, attempts);
        Assert.Equal(expected, delays.Count);
        Assert.All(delays, ms => Assert.True(ms > 0));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ShutdownOrNewBroadcastInvalidatesPendingAttempt(bool shutdown)
    {
        var recovery = new DesktopWidgetRecovery();
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int attempts = 0;
        bool Restore() { attempts++; return true; }
        var first = recovery.RunAsync(Restore, _ => pending.Task);
        if (shutdown) recovery.Cancel();
        else await recovery.RunAsync(Restore, _ => Task.CompletedTask);
        pending.SetResult();
        await first;
        Assert.Equal(shutdown ? 0 : 1, attempts);
    }
}
