using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.UI;

namespace Tubatools.GamepadTester.Ui;

/// <summary>
/// 固定的 Fluent 调色板。所有控件共享同一批 Brush 实例，切主题时只改 Color，
/// 不需要重建整页，也不会在页面切换时闪烁。
/// </summary>
internal sealed class TesterPalette
{
    public SolidColorBrush Card { get; } = Create();
    public SolidColorBrush CardStroke { get; } = Create();
    public SolidColorBrush TextPrimary { get; } = Create();
    public SolidColorBrush TextSecondary { get; } = Create();
    public SolidColorBrush TextTertiary { get; } = Create();
    public SolidColorBrush Accent { get; } = Create();
    public SolidColorBrush AccentSoft { get; } = Create();
    public SolidColorBrush OnAccent { get; } = Create();
    public SolidColorBrush Success { get; } = Create();
    public SolidColorBrush SuccessSoft { get; } = Create();
    public SolidColorBrush Caution { get; } = Create();
    public SolidColorBrush CautionSoft { get; } = Create();
    public SolidColorBrush Critical { get; } = Create();
    public SolidColorBrush CriticalSoft { get; } = Create();
    public SolidColorBrush Track { get; } = Create();
    public SolidColorBrush ControlFill { get; } = Create();
    public SolidColorBrush ControlStroke { get; } = Create();
    public SolidColorBrush PlotGrid { get; } = Create();
    public SolidColorBrush PlotTrace { get; } = Create();
    public SolidColorBrush ChipFill { get; } = Create();
    public SolidColorBrush ChipStroke { get; } = Create();
    public SolidColorBrush PadBodyEdge { get; } = Create();
    public SolidColorBrush PadShadow { get; } = Create();
    public SolidColorBrush PadButtonFill { get; } = Create();
    public SolidColorBrush PadButtonStroke { get; } = Create();
    public SolidColorBrush PadGlyph { get; } = Create();
    public SolidColorBrush PadStick { get; } = Create();
    public SolidColorBrush PadStickStroke { get; } = Create();
    public SolidColorBrush PadWell { get; } = Create();
    public SolidColorBrush PadWellStroke { get; } = Create();
    public SolidColorBrush StageText { get; } = Create();
    public SolidColorBrush StageTextMuted { get; } = Create();
    public SolidColorBrush StageGrid { get; } = Create();
    public SolidColorBrush StageEdge { get; } = Create();

    public LinearGradientBrush PadBodyGradient { get; } = new()
    {
        StartPoint = new Point(0.5, 0),
        EndPoint = new Point(0.5, 1)
    };

    public LinearGradientBrush StageGradient { get; } = new()
    {
        StartPoint = new Point(0.15, 0),
        EndPoint = new Point(0.85, 1)
    };

    private readonly GradientStop _padTop = new() { Offset = 0 };
    private readonly GradientStop _padBottom = new() { Offset = 1 };
    private readonly GradientStop _stageTop = new() { Offset = 0 };
    private readonly GradientStop _stageBottom = new() { Offset = 1 };

    public TesterPalette()
    {
        PadBodyGradient.GradientStops.Add(_padTop);
        PadBodyGradient.GradientStops.Add(_padBottom);
        StageGradient.GradientStops.Add(_stageTop);
        StageGradient.GradientStops.Add(_stageBottom);
        Apply(dark: true);
    }

    public void Apply(bool dark)
    {
        Set(Card, dark ? "#17FFFFFF" : "#FFFFFFFF");
        Set(CardStroke, dark ? "#24FFFFFF" : "#1F000000");
        Set(TextPrimary, dark ? "#FFFFFFFF" : "#E4000000");
        Set(TextSecondary, dark ? "#B3FFFFFF" : "#99000000");
        Set(TextTertiary, dark ? "#80FFFFFF" : "#66000000");
        Set(Accent, dark ? "#60CDFF" : "#0F6CBD");
        Set(AccentSoft, dark ? "#3360CDFF" : "#1F0F6CBD");
        Set(OnAccent, dark ? "#0B1A24" : "#FFFFFFFF");
        Set(Success, dark ? "#6CCB5F" : "#0F7B0F");
        Set(SuccessSoft, dark ? "#336CCB5F" : "#1F0F7B0F");
        Set(Caution, dark ? "#FCE100" : "#9D5D00");
        Set(CautionSoft, dark ? "#33FCE100" : "#1F9D5D00");
        Set(Critical, dark ? "#FF99A4" : "#C42B1C");
        Set(CriticalSoft, dark ? "#33FF99A4" : "#1FC42B1C");
        Set(Track, dark ? "#26FFFFFF" : "#1A000000");
        Set(ControlFill, dark ? "#14FFFFFF" : "#0A000000");
        Set(ControlStroke, dark ? "#26FFFFFF" : "#1A000000");
        Set(PlotGrid, dark ? "#26FFFFFF" : "#1A000000");
        Set(PlotTrace, dark ? "#9960CDFF" : "#990F6CBD");
        Set(ChipFill, dark ? "#0DFFFFFF" : "#0F000000");
        Set(ChipStroke, dark ? "#14FFFFFF" : "#1A000000");
        Set(PadBodyEdge, dark ? "#455362" : "#4C5B6C");
        Set(PadShadow, dark ? "#70000000" : "#55000000");
        Set(PadButtonFill, dark ? "#1C242D" : "#232C37");
        Set(PadButtonStroke, dark ? "#495666" : "#526174");
        Set(PadGlyph, "#E9EFF7");
        Set(PadStick, "#10161D");
        Set(PadStickStroke, dark ? "#697A8F" : "#74869B");
        Set(PadWell, "#0C1118");
        Set(PadWellStroke, "#2A3542");
        Set(StageText, "#F2F6FC");
        Set(StageTextMuted, "#A8B4C4");
        Set(StageGrid, "#10FFFFFF");
        Set(StageEdge, "#26FFFFFF");
        _padTop.Color = Hex(dark ? "#303A46" : "#3A4552");
        _padBottom.Color = Hex(dark ? "#151B22" : "#1B222B");
        _stageTop.Color = Hex(dark ? "#141A22" : "#1C2735");
        _stageBottom.Color = Hex(dark ? "#080B0F" : "#0B1017");
    }

    private static SolidColorBrush Create() => new(Colors.Transparent);

    private static void Set(SolidColorBrush brush, string hex) => brush.Color = Hex(hex);

    private static Color Hex(string hex)
    {
        var text = hex.TrimStart('#');
        var value = uint.Parse(text, System.Globalization.NumberStyles.HexNumber);
        return text.Length >= 8
            ? Color.FromArgb((byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value)
            : Color.FromArgb(255, (byte)(value >> 16), (byte)(value >> 8), (byte)value);
    }
}
