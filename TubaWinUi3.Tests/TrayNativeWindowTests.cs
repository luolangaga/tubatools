using System.Runtime.InteropServices;
using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

public sealed class TrayNativeWindowTests
{
    [Fact]
    public async Task NativeOwnerReceivesTrayCallbacksAndDestroysItsWindow()
    {
        var click = new TaskCompletionSource<(TrayNativeWindow.Command, uint)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var restarted = new TaskCompletionSource<uint>(TaskCreationOptions.RunContinuationsAsynchronously);
        var host = new TrayNativeWindow("Tuba.Tray.Test." + Guid.NewGuid().ToString("N"), "",
            command => click.TrySetResult((command, GetCurrentThreadId())),
            () => restarted.TrySetResult(GetCurrentThreadId()), () => { }, _ => { });
        nint hwnd = 0;
        try
        {
            Assert.True(await host.Ready.WaitAsync(TimeSpan.FromSeconds(5)));
            hwnd = host.NativeHandle;
            Assert.NotEqual(0, hwnd);
            uint nativeThread = GetWindowThreadProcessId(hwnd, out _);
            Assert.NotEqual(0u, nativeThread);
            Assert.True(PostMessageW(hwnd, 0x8001, 1, 0x0202)); // real HWND callback, our fixture only
            var result = await click.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(TrayNativeWindow.Command.Open, result.Item1);
            Assert.Equal(nativeThread, result.Item2);
            Assert.True(PostMessageW(hwnd, RegisterWindowMessageW("TaskbarCreated"), 0, 0));
            Assert.Equal(nativeThread, await restarted.Task.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.False(host.IsIconAdded); // no icon registered with the real shell in this test
        }
        finally { await host.StopAsync().WaitAsync(TimeSpan.FromSeconds(5)); }
        Assert.True(host.IsStopped);
        Assert.Equal(0, host.NativeHandle);
        Assert.False(IsWindow(hwnd));
    }

    [Fact]
    public void NativeMenuIncludesStopOnlyForRunningTool()
    {
        foreach (string? stop in new string?[] { null, "Stop test tool" })
        {
            var menu = TrayNativeWindow.CreateContextMenu(new(true, "test", "open", stop, "exit"));
            Assert.NotEqual(0, menu);
            try
            {
                int count = GetMenuItemCount(menu);
                Assert.Equal(stop is null ? 3 : 4, count);
                Assert.Equal((uint)TrayNativeWindow.MenuOpen, GetMenuItemID(menu, 0));
                Assert.Equal((uint)TrayNativeWindow.MenuExit, GetMenuItemID(menu, count - 1));
                if (stop is not null) Assert.Equal((uint)TrayNativeWindow.MenuStop, GetMenuItemID(menu, 1));
            }
            finally { TrayNativeWindow.DestroyMenu(menu); }
        }
        Assert.Equal(TrayNativeWindow.Command.Open, TrayNativeWindow.CommandForMenuSelection(TrayNativeWindow.MenuOpen));
        Assert.Equal(TrayNativeWindow.Command.Stop, TrayNativeWindow.CommandForMenuSelection(TrayNativeWindow.MenuStop));
        Assert.Equal(TrayNativeWindow.Command.Exit, TrayNativeWindow.CommandForMenuSelection(TrayNativeWindow.MenuExit));
        Assert.Null(TrayNativeWindow.CommandForMenuSelection(0));
    }

    [Fact]
    public async Task ImmediateShutdownDoesNotLeaveNativeThreadOrWindow()
    {
        var host = new TrayNativeWindow("Tuba.Tray.Test." + Guid.NewGuid().ToString("N"), "",
            _ => { }, () => { }, () => { }, _ => { });
        await host.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(host.IsStopped);
        Assert.Equal(0, host.NativeHandle);
        Assert.False(host.IsIconAdded);
    }

    [Fact]
    public async Task WindowCreationConflictReportsFailureWithoutLeavingThread()
    {
        string name = "Tuba.Tray.Test." + Guid.NewGuid().ToString("N");
        var first = new TrayNativeWindow(name, "", _ => { }, () => { }, () => { }, _ => { });
        try
        {
            Assert.True(await first.Ready.WaitAsync(TimeSpan.FromSeconds(5)));
            var failed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var duplicate = new TrayNativeWindow(name, "", _ => { }, () => { }, () => failed.TrySetResult(), _ => { });
            try
            {
                Assert.False(await duplicate.Ready.WaitAsync(TimeSpan.FromSeconds(5)));
                await failed.Task.WaitAsync(TimeSpan.FromSeconds(5));
                Assert.False(duplicate.IsIconAdded);
            }
            finally { await duplicate.StopAsync().WaitAsync(TimeSpan.FromSeconds(5)); }
            Assert.True(duplicate.IsStopped);
            Assert.Equal(0, duplicate.NativeHandle);
            Assert.True(IsWindow(first.NativeHandle));
        }
        finally { await first.StopAsync().WaitAsync(TimeSpan.FromSeconds(5)); }
    }

    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32.dll")] private static extern bool IsWindow(nint hwnd);
    [DllImport("user32.dll")] private static extern bool PostMessageW(nint hwnd, uint msg, nint wParam, nint lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterWindowMessageW(string text);
    [DllImport("user32.dll")] private static extern int GetMenuItemCount(nint menu);
    [DllImport("user32.dll")] private static extern uint GetMenuItemID(nint menu, int position);
}
