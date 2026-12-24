namespace TubaWinUi3.Services;

// One owner for a listening server. UI callers only enqueue work. A stop
// revokes authorization immediately and owns cleanup even if a page unloads,
// a startup is in progress, or another stop arrives before cleanup finishes.
internal sealed class LanShareLifecycle<T> where T : class, IAsyncDisposable
{
    private enum State { Stopped, Starting, Running, Stopping }
    private sealed class StartupCleanupException(Exception cause)
        : IOException("The cancelled listener could not be completely closed.",cause);
    private readonly object _gate = new();
    private readonly Func<CancellationToken, Task<T>> _start;
    private readonly Action _authorize, _revoke, _stateChanged;
    private volatile State _state;
    private T? _server;
    private Task? _startTask, _stopTask;
    private CancellationTokenSource? _startCancellation;
    private long _generation;

    internal LanShareLifecycle(Func<CancellationToken, Task<T>> start, Action authorize,
        Action revoke, Action stateChanged)
    {
        _start = start; _authorize = authorize; _revoke = revoke; _stateChanged = stateChanged;
    }

    internal bool IsRunning => _state == State.Running;
    internal bool IsStarting => _state == State.Starting;
    internal bool IsStopping => _state == State.Stopping;

    internal bool TryConfigure(Action update)
    {
        lock (_gate)
        {
            if (_state != State.Stopped) return false;
            update();
            return true;
        }
    }

    internal Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
        Task task;
        bool started = false, afterStop = false;
        lock (_gate)
        {
            if (_state == State.Running) return Task.CompletedTask;
            if (_state == State.Stopping) { task = _stopTask!; afterStop = true; }
            else if (_state == State.Starting) task = _startTask!;
            else
            {
                var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                _startCancellation = cancellation;
                var generation = ++_generation;
                _state = State.Starting;
                task = _startTask = Task.Run(() => StartCoreAsync(generation, cancellation));
                started = true;
            }
        }
        if (afterStop) return StartAfterStopAsync(task, cancellationToken);
        if (started) Notify();
        return task.WaitAsync(cancellationToken);
    }

    private async Task StartAfterStopAsync(Task stop, CancellationToken cancellationToken)
    {
        await stop.WaitAsync(cancellationToken).ConfigureAwait(false);
        await StartAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task StartCoreAsync(long generation, CancellationTokenSource cancellation)
    {
        T? opened = null;
        try
        {
            lock (_gate)
            {
                if (generation != _generation) throw new OperationCanceledException();
                cancellation.Token.ThrowIfCancellationRequested();
                _authorize();
            }
            opened = await _start(cancellation.Token).ConfigureAwait(false);
            lock (_gate)
            {
                if (generation != _generation) throw new OperationCanceledException();
                cancellation.Token.ThrowIfCancellationRequested();
                _server = opened;
                opened = null; // ownership transfers once, to StopCoreAsync
                _state = State.Running;
            }
        }
        finally
        {
            try
            {
                // If Stop raced startup, its task waits for this local listen
                // handle to be disposed; a stale start cannot publish the server.
                if (opened != null)
                {
                    try { await opened.DisposeAsync().ConfigureAwait(false); }
                    catch (Exception ex) { throw new StartupCleanupException(ex); }
                }
            }
            finally
            {
                bool disposeCancellation;
                lock (_gate)
                {
                    // A started Stop owns its captured source through CancelAsync
                    // and the awaited startup. Never dispose it concurrently.
                    disposeCancellation = generation == _generation;
                    if (ReferenceEquals(_startCancellation, cancellation)) _startCancellation = null;
                    if (generation == _generation && _state == State.Starting)
                    {
                        _revoke();
                        _state = State.Stopped;
                    }
                }
                if (disposeCancellation) cancellation.Dispose();
                Notify();
            }
        }
    }

    internal Task StopAsync()
    {
        Task task;
        lock (_gate)
        {
            if (_state == State.Stopping) return _stopTask!;
            _revoke(); // Reject new requests before any asynchronous cleanup.
            if (_state == State.Stopped) return Task.CompletedTask;
            ++_generation;
            _state = State.Stopping;
            var starting = _startTask;
            var cancellation = _startCancellation;
            var server = _server;
            _server = null;
            task = _stopTask = Task.Run(() => StopCoreAsync(starting, cancellation, server));
        }
        Notify();
        return task;
    }

    private async Task StopCoreAsync(Task? starting, CancellationTokenSource? cancellation, T? server)
    {
        try
        {
            if (cancellation != null)
            {
                try { await cancellation.CancelAsync().ConfigureAwait(false); }
                catch (ObjectDisposedException) { } // startup already finished
                catch (AggregateException ex) { System.Diagnostics.Debug.WriteLine(ex.GetType().Name); }
            }
            if (starting != null)
            {
                // Shutdown still owns its listening handle if initiation failed.
                try { await starting.ConfigureAwait(false); }
                catch (StartupCleanupException) { throw; }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.GetType().Name); }
            }
            if (server != null) await server.DisposeAsync().ConfigureAwait(false);
        }
        finally
        {
            cancellation?.Dispose();
            lock (_gate) _state = State.Stopped;
            Notify();
        }
    }

    private void Notify()
    {
        try { _stateChanged(); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.GetType().Name); }
    }
}
