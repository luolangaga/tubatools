namespace TubaWinUi3.Services;

// UI thread only. A new shell broadcast supersedes any pending retry.
internal sealed class DesktopWidgetRecovery
{
    private int _generation;
    internal void Cancel() => _generation++;

    internal async Task RunAsync(Func<bool> restore, Func<int, Task> delay)
    {
        int generation = ++_generation;
        foreach (int milliseconds in new[] { 300, 600, 1200, 2400, 4800 })
        {
            await delay(milliseconds);
            if (generation != _generation || restore()) return;
        }
    }
}
