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
        int end = app.IndexOf("if (deferredIntent is not null)", start, StringComparison.Ordinal);
        var completion = app[start..end];
        int loaded = completion.IndexOf("await pluginLoad", StringComparison.Ordinal);
        int dispatch = completion.IndexOf("window.DispatcherQueue.TryEnqueue", StringComparison.Ordinal);
        int retry = completion.IndexOf("ComputerPage.RestorePendingWidgets();", StringComparison.Ordinal);
        Assert.True(loaded >= 0 && loaded < dispatch && dispatch < retry);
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
