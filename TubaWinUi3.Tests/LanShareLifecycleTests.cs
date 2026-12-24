using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

public sealed class LanShareLifecycleTests
{
    private static TaskCompletionSource Gate() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static TimeSpan Limit => TimeSpan.FromSeconds(3);

    private sealed class FakeServer : IAsyncDisposable
    {
        internal readonly TaskCompletionSource DisposeEntered = Gate();
        internal readonly TaskCompletionSource DisposeRelease = Gate();
        internal int Disposals;
        internal bool Slow, Fail;
        public async ValueTask DisposeAsync()
        {
            Interlocked.Increment(ref Disposals);
            DisposeEntered.TrySetResult();
            if (Slow) await DisposeRelease.Task;
            if (Fail) throw new IOException("simulated dispose failure");
        }
    }

    [Fact]
    public async Task StopReturnsImmediatelyRevokesAndCoalescesWhileCleanupIsPending()
    {
        var server = new FakeServer { Slow = true };
        int authorized = 0, calls = 0;
        var lifecycle = new LanShareLifecycle<FakeServer>(_ =>
        {
            Interlocked.Increment(ref calls);
            return Task.FromResult(server);
        }, () => Volatile.Write(ref authorized, 1), () => Volatile.Write(ref authorized, 0), () => { });
        await lifecycle.StartAsync().WaitAsync(Limit);
        Assert.True(lifecycle.IsRunning);
        Assert.Equal(1, authorized);
        var stop = lifecycle.StopAsync();
        Assert.Equal(0, authorized); // no async wait before revocation
        Assert.True(lifecycle.IsStopping);
        Assert.False(lifecycle.IsRunning);
        await server.DisposeEntered.Task.WaitAsync(Limit);
        Assert.False(stop.IsCompleted);
        Assert.Same(stop, lifecycle.StopAsync()); // button + page unload
        Assert.False(lifecycle.TryConfigure(() => throw new InvalidOperationException()));
        server.DisposeRelease.TrySetResult();
        await stop.WaitAsync(Limit);
        Assert.Equal(1, server.Disposals);
        Assert.Equal(1, calls);
        Assert.False(lifecycle.IsStopping);
        Assert.True(lifecycle.TryConfigure(() => { }));
        await lifecycle.StopAsync();
        Assert.Equal(1, server.Disposals);
    }

    [Fact]
    public async Task StopDuringStartCancelsAndDisposesEvenAnUncooperativeLateServer()
    {
        var startEntered = Gate();
        var releaseStart = Gate();
        var cancellationObserved = Gate();
        var late = new FakeServer { Slow = true };
        int authorized = 0;
        var lifecycle = new LanShareLifecycle<FakeServer>(async token =>
        {
            using var register = token.Register(() => cancellationObserved.TrySetResult());
            startEntered.TrySetResult();
            // Simulate this backend returning a listener despite being cancelled.
            await releaseStart.Task;
            return late;
        }, () => Volatile.Write(ref authorized, 1), () => Volatile.Write(ref authorized, 0), () => { });
        var start = lifecycle.StartAsync();
        await startEntered.Task.WaitAsync(Limit);
        Assert.True(lifecycle.IsStarting);
        var stop = lifecycle.StopAsync();
        Assert.Equal(0, authorized);
        await cancellationObserved.Task.WaitAsync(Limit);
        Assert.False(stop.IsCompleted);
        releaseStart.TrySetResult();
        await late.DisposeEntered.Task.WaitAsync(Limit);
        Assert.True(lifecycle.IsStopping);
        Assert.False(lifecycle.IsRunning);
        Assert.False(stop.IsCompleted);
        late.DisposeRelease.TrySetResult();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => start.WaitAsync(Limit));
        await stop.WaitAsync(Limit);
        Assert.Equal(1, late.Disposals);
        Assert.False(lifecycle.IsRunning);
        Assert.False(lifecycle.IsStarting);
        Assert.False(lifecycle.IsStopping);
    }

    [Fact]
    public async Task LateListenerCleanupFailureIsReportedToStopAndDoesNotRemainStarting()
    {
        var entered = Gate();
        var release = Gate();
        var late = new FakeServer { Fail = true };
        var lifecycle = new LanShareLifecycle<FakeServer>(async _ =>
        {
            entered.TrySetResult();
            await release.Task;
            return late;
        }, () => { }, () => { }, () => { });
        var start = lifecycle.StartAsync();
        await entered.Task.WaitAsync(Limit);
        var stop = lifecycle.StopAsync();
        release.TrySetResult();
        await Assert.ThrowsAnyAsync<IOException>(() => start.WaitAsync(Limit));
        await Assert.ThrowsAnyAsync<IOException>(() => stop.WaitAsync(Limit));
        Assert.Equal(1,late.Disposals);
        Assert.False(lifecycle.IsStarting);
        Assert.False(lifecycle.IsStopping);
        Assert.False(lifecycle.IsRunning);
    }

    [Fact]
    public async Task RestartWaitsForPreviousDisposalAndUsesNewSession()
    {
        var old = new FakeServer { Slow = true };
        var next = new FakeServer();
        int calls = 0, active = 0;
        var lifecycle = new LanShareLifecycle<FakeServer>(_ =>
            Task.FromResult(Interlocked.Increment(ref calls) == 1 ? old : next),
            () => Volatile.Write(ref active, 1), () => Volatile.Write(ref active, 0), () => { });
        await lifecycle.StartAsync().WaitAsync(Limit);
        var stop = lifecycle.StopAsync();
        await old.DisposeEntered.Task.WaitAsync(Limit);
        var restart = lifecycle.StartAsync();
        Assert.False(restart.IsCompleted);
        Assert.Equal(1, calls);
        Assert.Equal(0, active);
        old.DisposeRelease.TrySetResult();
        await stop.WaitAsync(Limit);
        await restart.WaitAsync(Limit);
        Assert.True(lifecycle.IsRunning);
        Assert.Equal(2, calls);
        Assert.Equal(1, active);
        await lifecycle.StopAsync().WaitAsync(Limit);
        Assert.Equal(1, old.Disposals);
        Assert.Equal(1, next.Disposals);
    }

    [Fact]
    public async Task LeavingPageWhileRestartIsQueuedDoesNotReopenListener()
    {
        var old = new FakeServer { Slow = true };
        int calls = 0;
        var lifecycle = new LanShareLifecycle<FakeServer>(_ =>
        {
            Interlocked.Increment(ref calls);
            return Task.FromResult(old);
        }, () => { }, () => { }, () => { });
        await lifecycle.StartAsync().WaitAsync(Limit);
        var stop = lifecycle.StopAsync();
        await old.DisposeEntered.Task.WaitAsync(Limit);
        using var page = new CancellationTokenSource();
        var restart = lifecycle.StartAsync(page.Token);
        await page.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => restart.WaitAsync(Limit));
        old.DisposeRelease.TrySetResult();
        await stop.WaitAsync(Limit);
        Assert.Equal(1, calls);
        Assert.False(lifecycle.IsRunning);
    }

    [Fact]
    public async Task FailureRevokesAuthorizationAndAllowsRetry()
    {
        var recovered = new FakeServer();
        int calls = 0, active = 0;
        var lifecycle = new LanShareLifecycle<FakeServer>(_ =>
            Interlocked.Increment(ref calls) == 1
                ? Task.FromException<FakeServer>(new IOException("simulated start failure"))
                : Task.FromResult(recovered),
            () => Volatile.Write(ref active, 1), () => Volatile.Write(ref active, 0), () => { });
        await Assert.ThrowsAsync<IOException>(() => lifecycle.StartAsync().WaitAsync(Limit));
        Assert.Equal(0, active);
        Assert.False(lifecycle.IsStarting);
        await lifecycle.StartAsync().WaitAsync(Limit);
        Assert.True(lifecycle.IsRunning);
        await lifecycle.StopAsync().WaitAsync(Limit);
        Assert.Equal(1, recovered.Disposals);
    }

    [Fact]
    public async Task DisposalErrorIsObservedAndCannotLeaveLifecycleStuck()
    {
        var server = new FakeServer { Fail = true };
        int active = 0;
        var lifecycle = new LanShareLifecycle<FakeServer>(_ => Task.FromResult(server),
            () => Volatile.Write(ref active, 1), () => Volatile.Write(ref active, 0), () => { });
        await lifecycle.StartAsync().WaitAsync(Limit);
        await Assert.ThrowsAsync<IOException>(() => lifecycle.StopAsync().WaitAsync(Limit));
        Assert.False(lifecycle.IsRunning);
        Assert.False(lifecycle.IsStopping);
        Assert.Equal(0, active);
        Assert.Equal(1, server.Disposals);
    }

    [Fact]
    public async Task ConcurrentStartCoalescesAndDoesNotRunStartupInline()
    {
        var entered = Gate();
        var release = Gate();
        var server = new FakeServer();
        int calls = 0;
        var lifecycle = new LanShareLifecycle<FakeServer>(async _ =>
        {
            Interlocked.Increment(ref calls);
            entered.TrySetResult();
            await release.Task;
            return server;
        }, () => { }, () => { }, () => { });
        var first = lifecycle.StartAsync();
        await entered.Task.WaitAsync(Limit);
        var second = lifecycle.StartAsync();
        Assert.Same(first, second);
        Assert.False(first.IsCompleted);
        Assert.False(lifecycle.TryConfigure(() => throw new InvalidOperationException()));
        release.TrySetResult();
        await Task.WhenAll(first, second).WaitAsync(Limit);
        Assert.Equal(1, calls);
        await lifecycle.StopAsync().WaitAsync(Limit);
    }

    [Fact]
    public async Task CancelledCallerDoesNotCreateSession()
    {
        int calls = 0;
        var lifecycle = new LanShareLifecycle<FakeServer>(_ =>
        {
            Interlocked.Increment(ref calls);
            return Task.FromResult(new FakeServer());
        }, () => { }, () => { }, () => { });
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => lifecycle.StartAsync(cancellation.Token));
        Assert.Equal(0, calls);
        Assert.False(lifecycle.IsRunning);
    }
}
