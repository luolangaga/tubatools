using System.Text;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.PluginSdk;

namespace Tubatools.HardwareProbe;

/// <summary>
/// Diagnostic page: runs each hardware read step on its own so the last log line
/// written to disk identifies which call kills the process.
/// </summary>
internal sealed class ProbePage
{
    private readonly PluginExecutionContext _ctx;
    private readonly ProbeLog _log;
    private readonly DispatcherQueue _dispatcher;
    private readonly Grid _root = new();
    private readonly StackPanel _stepList = new() { Spacing = 6 };
    private readonly TextBox _output = new()
    {
        IsReadOnly = true,
        AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap,
        FontFamily = new FontFamily("Consolas"),
        FontSize = 12,
        MinHeight = 240
    };

    private readonly Button _runAll = new() { Content = "开始诊断" };
    private readonly Button _runOne = new() { Content = "只跑选中项" };
    private readonly Button _openFolder = new() { Content = "打开日志目录" };
    private readonly Button _copy = new() { Content = "复制结果" };
    private readonly ProgressBar _progress = new() { IsIndeterminate = true, Visibility = Visibility.Collapsed };
    private readonly InfoBar _notice = new() { IsOpen = false, IsClosable = true };
    private readonly ComboBox _stepPicker = new() { MinWidth = 260 };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };

    private bool _running;
    private CancellationTokenSource? _cts;

    private ProbePage(PluginExecutionContext ctx)
    {
        _ctx = ctx;
        _dispatcher = DispatcherQueue.GetForCurrentThread();
        var dir = Path.Combine(ctx.Services.DataDirectory, "probe");
        Directory.CreateDirectory(dir);
        _log = new ProbeLog(Path.Combine(dir, "hardware-probe.log"));
    }

    public static object Create(PluginExecutionContext ctx) => new ProbePage(ctx).Build();

    private FrameworkElement Build()
    {
        _root.Padding = new Thickness(24, 18, 24, 12);
        _root.RowSpacing = 12;
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        Grid.SetRow(_notice, 0);
        _root.Children.Add(_notice);

        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        toolbar.Children.Add(_runAll);
        toolbar.Children.Add(_stepPicker);
        toolbar.Children.Add(_runOne);
        toolbar.Children.Add(_openFolder);
        toolbar.Children.Add(_copy);
        toolbar.Children.Add(_progress);

        var toolbarRow = new StackPanel { Spacing = 8 };
        toolbarRow.Children.Add(toolbar);
        toolbarRow.Children.Add(_status);
        Grid.SetRow(toolbarRow, 1);
        _root.Children.Add(toolbarRow);

        foreach (var (_, title, note) in HardwareProbeRunner.Steps)
            _stepPicker.Items.Add($"{title} — {note}");
        _stepPicker.SelectedIndex = 0;

        var body = new Grid { ColumnSpacing = 12 };
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(300) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        body.Children.Add(Card(_stepList));
        var outputCard = Card(_output);
        Grid.SetColumn(outputCard, 1);
        body.Children.Add(outputCard);
        Grid.SetRow(body, 2);
        _root.Children.Add(body);

        ResetStepList();

        _runAll.Click += async (_, _) => await RunAsync(all: true);
        _runOne.Click += async (_, _) => await RunAsync(all: false);
        _openFolder.Click += async (_, _) =>
        {
            try { await _ctx.Services.OpenUriAsync(new Uri(Path.GetDirectoryName(_log.Path)!)); } catch { }
        };
        _copy.Click += async (_, _) =>
        {
            try { await _ctx.Services.CopyTextAsync(_output.Text); } catch { }
        };

        _notice.Title = "怎么用";
        _notice.Severity = InfoBarSeverity.Informational;
        _notice.Message =
            "逐项执行「硬件信息」页读取的每一步。如果某一步导致蓝屏或卡死，日志最后一行就是那一步。"
            + $" 日志随时落盘：{_log.Path}";
        _notice.IsOpen = true;

        _output.Text = "等待开始…";
        _ctx.CancellationToken.Register(() => _cts?.Cancel());
        _root.Unloaded += (_, _) => { _cts?.Cancel(); _cts?.Dispose(); _cts = null; };
        return _root;
    }

    private Border Card(UIElement child) => new()
    {
        Background = Brush("CardBackgroundFillColorDefaultBrush"),
        BorderBrush = Brush("ControlStrokeColorDefaultBrush"),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(10),
        Padding = new Thickness(16),
        Child = new ScrollViewer { Content = child, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }
    };

    private static Brush Brush(string key)
    {
        try
        {
            if (Application.Current.Resources.TryGetValue(key, out var value) && value is Brush brush)
                return brush;
        }
        catch { }
        return new SolidColorBrush(Colors.Transparent);
    }

    private void ResetStepList()
    {
        _stepList.Children.Clear();
        for (var i = 0; i < HardwareProbeRunner.Steps.Length; i++)
            _stepList.Children.Add(new TextBlock
            {
                Text = $"{i:D2}  {HardwareProbeRunner.Steps[i].Title}",
                FontFamily = new FontFamily("Consolas"),
                Opacity = 0.85
            });
    }

    /// <summary>Must run on the UI thread.</summary>
    private void MarkStep(ProbeStep step)
    {
        if (step.Index < 0 || step.Index >= _stepList.Children.Count) return;
        if (_stepList.Children[step.Index] is not TextBlock text) return;

        text.Text = $"{step.Index:D2}  {HardwareProbeRunner.Steps[step.Index].Title}  {(step.Ok ? "OK" : "FAIL")}  {step.ElapsedMs:F0} ms";
        text.Opacity = 1;
        text.Foreground = new SolidColorBrush(step.Ok ? Colors.LightGreen : Colors.OrangeRed);
    }

    private void Post(Action action) => _dispatcher.TryEnqueue(() => action());

    private async Task RunAsync(bool all)
    {
        if (_running) return;
        _running = true;
        _runAll.IsEnabled = false;
        _runOne.IsEnabled = false;
        _stepPicker.IsEnabled = false;
        _progress.Visibility = Visibility.Visible;
        _status.Text = "正在执行，请勿关闭窗口…";
        ResetStepList();

        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        try
        {
            // The probe calls are synchronous and can block for seconds; keep them off
            // the UI thread and marshal only the per-step updates back.
            if (all)
            {
                await Task.Run(() => HardwareProbeRunner.RunAll(_log, s => Post(() => MarkStep(s)), ct), ct);
                _status.Text = "全部步骤执行完毕。";
            }
            else
            {
                var index = Math.Max(0, _stepPicker.SelectedIndex);
                var step = await Task.Run(() => HardwareProbeRunner.RunSingle(index, _log, ct), ct);
                MarkStep(step);
                _status.Text = step.Ok ? "该步骤执行完毕。" : "该步骤失败（见右侧日志）。";
            }

            _output.Text = _log.Snapshot();
        }
        catch (OperationCanceledException)
        {
            _status.Text = "已取消。";
        }
        catch (Exception ex)
        {
            _status.Text = $"执行异常：{ex.GetType().Name}: {ex.Message}";
            _output.Text = _log.Snapshot();
        }
        finally
        {
            _progress.Visibility = Visibility.Collapsed;
            _runAll.IsEnabled = true;
            _runOne.IsEnabled = true;
            _stepPicker.IsEnabled = true;
            _running = false;
            _cts?.Dispose();
            _cts = null;
        }
    }
}
