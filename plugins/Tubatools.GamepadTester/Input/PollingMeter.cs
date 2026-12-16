using System.Diagnostics;

namespace Tubatools.GamepadTester.Input;

/// <summary>
/// 记录 XInput 状态包的变化时刻。XInput 只在读数变化时推进 packet number，
/// 所以这里统计的是「状态更新率」，不是 USB 物理回报率，界面上必须说清楚。
/// </summary>
internal sealed class PollingMeter
{
    private readonly Queue<long> _changes = new();
    private PollStats _stats = PollStats.Empty;
    private long _totalChanges;

    public PollStats Stats => _stats;
    public long TotalChanges => _totalChanges;

    public void Reset()
    {
        _changes.Clear();
        _stats = PollStats.Empty;
        _totalChanges = 0;
    }

    public void Record(long timestamp)
    {
        _changes.Enqueue(timestamp);
        _totalChanges++;
        Prune(timestamp);
    }

    public void Update(long now)
    {
        Prune(now);
        var second = Stopwatch.Frequency;
        var windowStart = now - second;
        var count = 0;
        var previous = -1L;
        var sum = 0d;
        var min = double.MaxValue;
        var max = 0d;
        var squares = 0d;
        var intervals = 0;

        foreach (var tick in _changes)
        {
            if (tick < windowStart) continue;
            count++;
            if (previous >= 0)
            {
                var ms = (tick - previous) * 1000d / second;
                sum += ms;
                squares += ms * ms;
                intervals++;
                if (ms < min) min = ms;
                if (ms > max) max = ms;
            }
            previous = tick;
        }

        var average = intervals > 0 ? sum / intervals : 0;
        var jitter = intervals > 1
            ? Math.Sqrt(Math.Max(0, squares / intervals - average * average))
            : 0;

        _stats = new PollStats(
            count,
            average,
            intervals > 0 ? min : 0,
            intervals > 0 ? max : 0,
            jitter,
            _totalChanges);
    }

    private void Prune(long now)
    {
        var cutoff = now - Stopwatch.Frequency * 2;
        while (_changes.Count > 0 && _changes.Peek() < cutoff) _changes.Dequeue();
    }
}
