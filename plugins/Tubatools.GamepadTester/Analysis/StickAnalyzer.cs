using System.Diagnostics;

namespace Tubatools.GamepadTester.Analysis;

/// <summary>
/// 单摇杆分析：松手偏移（漂移）与圆度。纯逻辑，不依赖 WinUI，便于单独验证。
/// 阈值沿用玩家社区常用口径：归一化半径 0.10 以上视为疑似漂移。
/// </summary>
internal sealed class StickAnalyzer
{
    public const float DriftThreshold = 0.10f;
    // 静止判定必须比漂移阈值宽：常见漂移就在 12%–30%，若静止上限只有 14%，
    // 这些偏离会被当成「用户还推着」而永远不给结论。上限放到 45% 以覆盖严重漂移。
    private const float RestRadius = 0.45f;
    private const float RimRadius = 0.55f;
    private const int SectorCount = 36;
    private const double RestWindowSeconds = 0.6;

    private readonly float[] _sectorMax = new float[SectorCount];
    private double? _restSince;
    private double _restSum;
    private int _restCount;
    private int _covered;
    private bool _hasPushed;

    public float X { get; private set; }
    public float Y { get; private set; }
    public float CurrentRadius { get; private set; }
    public float MaxRadius { get; private set; }
    public double? RestOffset { get; private set; }
    public double? MaxRestOffset { get; private set; }
    public long Samples { get; private set; }
    public int CoveredSectors => _covered;

    public bool DriftSuspected => RestOffset is > DriftThreshold;

    /// <summary>圆度误差百分比；覆盖不足 24 个扇区时为 null（样本不够，不能下结论）。</summary>
    public double? CircularityError
    {
        get
        {
            if (_covered < 24) return null;
            var min = float.MaxValue;
            var max = 0f;
            foreach (var value in _sectorMax)
            {
                if (value <= 0) continue;
                if (value < min) min = value;
                if (value > max) max = value;
            }
            if (max <= 0) return null;
            return Math.Clamp((max - min) / max * 100, 0, 100);
        }
    }

    public void Feed(float x, float y, long timestamp = 0)
    {
        if (timestamp == 0) timestamp = Stopwatch.GetTimestamp();
        X = x;
        Y = y;
        var radius = MathF.Sqrt(x * x + y * y);
        CurrentRadius = radius;
        Samples++;
        if (radius > MaxRadius) MaxRadius = radius;
        if (radius > RestRadius) _hasPushed = true;

        if (radius >= RimRadius)
        {
            var angle = MathF.Atan2(y, x) * (180f / MathF.PI);
            if (angle < 0) angle += 360f;
            var sector = Math.Clamp((int)(angle / (360f / SectorCount)), 0, SectorCount - 1);
            if (radius > _sectorMax[sector])
            {
                if (_sectorMax[sector] <= 0) _covered++;
                _sectorMax[sector] = radius;
            }
        }

        if (radius < RestRadius)
        {
            var seconds = timestamp / (double)Stopwatch.Frequency;
            if (_restSince is null)
            {
                _restSince = seconds;
                _restSum = 0;
                _restCount = 0;
            }
            _restSum += radius;
            _restCount++;
            if (seconds - _restSince >= RestWindowSeconds && _restCount >= 8 &&
                (_hasPushed || _restSum / _restCount > DriftThreshold))
            {
                var average = _restSum / _restCount;
                RestOffset = RestOffset is { } previous ? previous * 0.65 + average * 0.35 : average;
                if (MaxRestOffset is not { } maxRest || average > maxRest) MaxRestOffset = average;
                _restSince = seconds;
                _restSum = 0;
                _restCount = 0;
            }
        }
        else
        {
            _restSince = null;
            _restSum = 0;
            _restCount = 0;
        }
    }

    public void Reset()
    {
        Array.Clear(_sectorMax);
        _covered = 0;
        _restSince = null;
        _restSum = 0;
        _restCount = 0;
        X = 0;
        Y = 0;
        CurrentRadius = 0;
        MaxRadius = 0;
        RestOffset = null;
        MaxRestOffset = null;
        Samples = 0;
        _hasPushed = false;
    }

    /// <summary>初始状态下的 0/0 读数不算分析样本，避免未连接时显示「回中正常」。</summary>
    public static double Percent(double? value) => value is { } v ? v * 100 : double.NaN;
}
