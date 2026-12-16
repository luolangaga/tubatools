namespace Tubatools.GamepadTester.Analysis;

/// <summary>扳机行程统计：最大值、静止值、是否数字扳机、是否按到底。</summary>
internal sealed class TriggerAnalyzer
{
    private int _intermediateSamples;

    public float Current { get; private set; }
    public float Minimum { get; private set; } = 1;
    public float Maximum { get; private set; }
    public bool HasPress { get; private set; }
    public long Samples { get; private set; }

    public bool IsAnalog => _intermediateSamples > 0;
    public bool IsDigital => HasPress && _intermediateSamples == 0;

    public void Feed(float value)
    {
        Current = value;
        if (value < Minimum) Minimum = value;
        if (value > Maximum) Maximum = value;
        if (value > 0.30f) HasPress = true;
        if (value > 0.05f && value < 0.95f) _intermediateSamples++;
        Samples++;
    }

    public void Reset()
    {
        Current = 0;
        Minimum = 1;
        Maximum = 0;
        HasPress = false;
        _intermediateSamples = 0;
        Samples = 0;
    }
}
