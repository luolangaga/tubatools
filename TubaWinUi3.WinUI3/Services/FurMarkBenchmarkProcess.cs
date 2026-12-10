using System.Diagnostics;

namespace TubaWinUi3.Services;

internal static class FurMarkBenchmarkProcess
{
    // FurMark keeps its score window open for an arbitrary while and some machines never exit by
    // themselves, so wait for a natural exit and terminate whatever is left once the timeout passes.
    // Before that, a watchdog can watch the run log and stop the process shortly after a complete
    // score block appears (the furmark-vk demo keeps rendering forever after writing it).
    // The exit code is deliberately never inspected: an otherwise perfect run may still report a
    // nonzero code, and treating that as a crash produces false "abnormal exit" failures.
    // Returns true when we had to terminate the process ourselves.
    internal static bool WaitForExit(Process process, TimeSpan timeout, CancellationToken ct,
        Action<TimeSpan>? reportElapsed = null, Func<bool>? resultReady = null,
        TimeSpan? resultGrace = null)
    {
        var elapsed = Stopwatch.StartNew();
        TimeSpan nextReport = TimeSpan.Zero, nextProbe = TimeSpan.Zero;
        TimeSpan? readySince = null;
        while (!process.WaitForExit(250))
        {
            ct.ThrowIfCancellationRequested();
            var now = elapsed.Elapsed;
            if (readySince is null && resultReady is not null && now >= nextProbe)
            {
                // Once a second is enough for the score block; reading the log four times a second
                // would only add I/O while the engine is writing it.
                nextProbe = now + TimeSpan.FromSeconds(1);
                if (resultReady()) readySince = now;
            }
            if (readySince is { } since && now - since >= (resultGrace ?? TimeSpan.Zero))
            {
                if (!process.HasExited) process.Kill(entireProcessTree: true);
                process.WaitForExit();
                ct.ThrowIfCancellationRequested();
                return true;
            }
            if (now > timeout)
            {
                if (!process.HasExited) process.Kill(entireProcessTree: true);
                process.WaitForExit();
                ct.ThrowIfCancellationRequested();
                return true;
            }
            if (reportElapsed is not null && now >= nextReport)
            {
                nextReport = now + TimeSpan.FromSeconds(1);
                reportElapsed(now);
            }
        }
        // A cancelled run kills the process, so a natural exit here may still mean "cancelled".
        ct.ThrowIfCancellationRequested();
        return false;
    }
}
