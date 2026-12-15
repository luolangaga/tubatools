using Microsoft.UI.Dispatching;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Tubatools.MinecraftLauncher.Services;

namespace Tubatools.MinecraftLauncher.Ui;

/// <summary>下载队列页：多安装任务并发推进，实时进度、速度、取消 / 重试 / 清理。</summary>
internal sealed class McQueuePage : IMcPage
{
    private readonly McLauncherView _shell;
    private readonly McPalette _palette;
    private readonly Grid _root = new();
    private readonly StackPanel _list = new() { Spacing = 10 };
    private readonly TextBlock _summary = new() { FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
    private readonly ComboBox _concurrency = new() { Width = 170, Height = 38 };
    private readonly DispatcherQueueTimer _timer;
    private readonly Dictionary<string, JobRow> _rows = [];
    private FrameworkElement? _empty;

    public McQueuePage(McLauncherView shell)
    {
        _shell = shell;
        _palette = shell.Palette;
        _summary.Foreground = _palette.Secondary;

        for (var i = 1; i <= 6; i++)
            _concurrency.Items.Add(new ComboBoxItem { Content = $"同时安装 {i} 个任务", Tag = i });
        _concurrency.SelectedIndex = Math.Clamp(shell.Settings.InstallConcurrency, 1, 6) - 1;
        _concurrency.SelectionChanged += (_, _) =>
        {
            if (_concurrency.SelectedItem is ComboBoxItem { Tag: int value })
            {
                shell.Settings.InstallConcurrency = value;
                shell.Queue.Concurrency = value;
                shell.SaveSettings();
            }
        };

        _timer = shell.Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(350);
        _timer.Tick += (_, _) => RefreshRows();

        shell.Queue.Changed += RefreshRows;
        BuildLayout();
        RefreshRows();
    }

    public FrameworkElement Root => _root;

    public void OnShown()
    {
        RefreshRows();
        _timer.Start();
    }

    private void BuildLayout()
    {
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _root.Padding = new Thickness(24, 18, 24, 0);

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var titles = new StackPanel { Spacing = 2 };
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 9 };
        titleRow.Children.Add(McUi.GlyphIcon("\uE8FD", 26, _palette.Accent));
        titleRow.Children.Add(McUi.Text("下载队列", 21, FontWeights.SemiBold, _palette.Text));
        titles.Children.Add(titleRow);
        titles.Children.Add(McUi.Text("多个模组 / 版本同时安装；单文件下载走宿主统一队列，支持断点续传。", 12,
            FontWeights.Normal, _palette.Secondary, true));
        header.Children.Add(titles);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center
        };
        actions.Children.Add(_concurrency);
        var cancelAll = McUi.Button("全部取消", _palette, height: 38, glyph: "\uE711", fontSize: 12);
        cancelAll.Click += (_, _) => _shell.Queue.CancelAll();
        actions.Children.Add(cancelAll);
        var clear = McUi.Button("清除已完成", _palette, height: 38, glyph: "\uE74D", fontSize: 12);
        clear.Click += (_, _) => _shell.Queue.ClearFinished();
        actions.Children.Add(clear);
        Grid.SetColumn(actions, 1);
        header.Children.Add(actions);
        _root.Children.Add(header);

        _summary.Margin = new Thickness(0, 12, 0, 10);
        Grid.SetRow(_summary, 1);
        _root.Children.Add(_summary);

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollMode = ScrollMode.Enabled,
            HorizontalScrollMode = ScrollMode.Disabled,
            Padding = new Thickness(0, 0, 0, 16),
            Content = _list
        };
        Grid.SetRow(scroll, 2);
        _root.Children.Add(scroll);
    }

    private void RefreshRows()
    {
        if (!_shell.Dispatcher.HasThreadAccess)
        {
            _shell.Dispatcher.TryEnqueue(RefreshRows);
            return;
        }

        var jobs = _shell.Queue.Snapshot();
        var alive = new HashSet<string>(jobs.Select(job => job.Id), StringComparer.Ordinal);

        foreach (var id in _rows.Keys.Where(id => !alive.Contains(id)).ToList())
        {
            _list.Children.Remove(_rows[id].Card);
            _rows.Remove(id);
        }

        var index = 0;
        foreach (var job in jobs)
        {
            if (!_rows.TryGetValue(job.Id, out var row))
            {
                row = new JobRow(_shell, _palette, job);
                _rows[job.Id] = row;
                _list.Children.Add(row.Card);
                McAnim.Entrance(row.Card, Math.Min(index * 50, 250));
            }

            row.Update(job);
            index++;
        }

        var active = jobs.Count(job => job.IsActive);
        var done = jobs.Count(job => job.State == McJobState.Completed);
        var failed = jobs.Count(job => job.State == McJobState.Failed);
        _summary.Text = jobs.Count == 0
            ? "队列为空。"
            : $"{active} 个进行中 · {done} 个已完成" + (failed > 0 ? $" · {failed} 个失败" : "");

        if (jobs.Count == 0)
        {
            if (_empty is null)
            {
                var panel = new StackPanel
                {
                    Spacing = 12,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 60, 0, 0)
                };
                panel.Children.Add(new FontIcon
                {
                    Glyph = "\uE896",
                    FontSize = 44,
                    Foreground = _palette.Tertiary,
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                panel.Children.Add(McUi.Text("还没有下载任务", 16, FontWeights.SemiBold, _palette.Text));
                var hint = McUi.Text("去「下载」页挑选模组、光影或游戏版本，安装前会自动检查依赖。", 12.5,
                    FontWeights.Normal, _palette.Secondary, true);
                hint.HorizontalAlignment = HorizontalAlignment.Center;
                panel.Children.Add(hint);
                var go = McUi.Button("前往下载页", _palette, accent: true, glyph: "\uE896");
                go.HorizontalAlignment = HorizontalAlignment.Center;
                go.Click += (_, _) => _shell.ShowPage("download");
                panel.Children.Add(go);
                _empty = panel;
            }

            if (!_list.Children.Contains(_empty)) _list.Children.Add(_empty);
        }
        else if (_empty is not null)
        {
            _list.Children.Remove(_empty);
        }
    }

    private sealed class JobRow
    {
        public Border Card { get; }
        private readonly TextBlock _status;
        private readonly TextBlock _speed;
        private readonly TextBlock _stateText;
        private readonly Border _stateChip;
        private readonly ProgressBar _bar;
        private readonly Button _cancel;
        private readonly Button _retry;
        private readonly Button _remove;
        private readonly Button _folder;
        private readonly Button _details;
        private readonly McLauncherView _shell;
        private long _lastBytes;
        private long _lastSampleTicks;
        private double _measuredBps;
        private readonly McPalette _palette;

        public JobRow(McLauncherView shell, McPalette palette, McInstallJob job)
        {
            _shell = shell;
            _palette = palette;
            Card = new Border
            {
                Background = palette.Card,
                BorderBrush = palette.CardStroke,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 12, 14, 12)
            };

            var grid = new Grid { ColumnSpacing = 12 };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var iconHost = new Grid { Width = 44, Height = 44, VerticalAlignment = VerticalAlignment.Top };
            iconHost.Children.Add(McArt.BrandIcon(34));
            if (!string.IsNullOrWhiteSpace(job.IconUrl) && !string.IsNullOrWhiteSpace(job.ProjectId))
            {
                var brush = new ImageBrush { Stretch = Stretch.UniformToFill };
                iconHost.Children.Add(new Border { CornerRadius = new CornerRadius(8), Background = brush });
                _ = LoadIconAsync(brush, job);
            }

            Card.Child = grid;
            grid.Children.Add(new Border
            {
                Width = 44,
                Height = 44,
                CornerRadius = new CornerRadius(8),
                Background = palette.Slot,
                BorderBrush = palette.CardStroke,
                BorderThickness = new Thickness(1),
                Child = iconHost,
                VerticalAlignment = VerticalAlignment.Top
            });

            var info = new StackPanel { Spacing = 5, VerticalAlignment = VerticalAlignment.Center };
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            var title = McUi.Text(job.Title, 14, FontWeights.SemiBold, palette.Text);
            title.TextTrimming = TextTrimming.CharacterEllipsis;
            titleRow.Children.Add(title);
            titleRow.Children.Add(McUi.Chip(job.Kind, palette));
            _stateChip = McUi.Chip(job.StateLabel, palette);
            _stateText = (TextBlock)_stateChip.Child;
            titleRow.Children.Add(_stateChip);
            info.Children.Add(titleRow);

            var statusRow = new Grid { ColumnSpacing = 8 };
            statusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _status = McUi.Text(job.Status, 12, FontWeights.Normal, palette.Secondary, true);
            _status.MaxLines = 2;
            statusRow.Children.Add(_status);
            info.Children.Add(statusRow);

            _speed = McUi.Text("", 11.5, FontWeights.Normal, palette.Tertiary);
            info.Children.Add(_speed);

            _bar = new ProgressBar { Height = 4, Minimum = 0, Maximum = 100 };
            info.Children.Add(_bar);
            Grid.SetColumn(info, 1);
            grid.Children.Add(info);

            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                VerticalAlignment = VerticalAlignment.Center
            };
            _cancel = McUi.Button("取消", palette, height: 34, glyph: "\uE711", fontSize: 12);
            _cancel.Click += (_, _) => shell.Queue.Cancel(job);
            _retry = McUi.Button("继续下载", palette, height: 34, glyph: "\uE72C", fontSize: 12);
            _retry.Click += (_, _) => shell.Queue.Retry(job);
            _details = McUi.Button("详情", palette, height: 34, glyph: "\uE946", fontSize: 12);
            _details.Click += async (_, _) =>
            {
                if (job.Failures is { Count: > 0 } && Card.XamlRoot is not null)
                    await McDialogs.ShowFailuresAsync(Card.XamlRoot, palette, Card.ActualTheme,
                        "部分文件下载失败", job.Failures);
            };
            _folder = McUi.PixelIconButton("icon_folder.png", "打开安装目录", palette, 32);
            _folder.Click += (_, _) => McLauncherView.OpenFolder(job.TargetFolder);
            _remove = McUi.PixelIconButton("icon_trash.png", "从队列移除", palette, 32);
            _remove.Click += (_, _) => shell.Queue.Remove(job);
            actions.Children.Add(_cancel);
            actions.Children.Add(_retry);
            actions.Children.Add(_details);
            actions.Children.Add(_folder);
            actions.Children.Add(_remove);
            Grid.SetColumn(actions, 2);
            grid.Children.Add(actions);
        }

        private async Task LoadIconAsync(ImageBrush brush, McInstallJob job)
        {
            try
            {
                var source = await McIconCache.LoadAsync(McHttp.Client, _shell.DataDirectory,
                    job.ProjectId!, job.IconUrl, CancellationToken.None);
                if (source is not null) brush.ImageSource = source;
            }
            catch
            {
                // 图标失败不影响任务展示。
            }
        }

        /// <summary>卡片右上的实时指标：百分比 · 速度 · 已下/总量 · 剩余 · 已用。</summary>
        private string BuildMetrics(McInstallJob job)
        {
            var parts = new List<string>();
            if (job.IsActive && !job.Indeterminate) parts.Add($"{job.Progress:F0}%");

            var now = Environment.TickCount64;
            if (job.BytesDone > _lastBytes && _lastSampleTicks > 0)
            {
                var elapsed = (now - _lastSampleTicks) / 1000.0;
                if (elapsed >= 0.2)
                {
                    var instant = (job.BytesDone - _lastBytes) / elapsed;
                    _measuredBps = _measuredBps <= 0 ? instant : _measuredBps * 0.7 + instant * 0.3;
                    _lastBytes = job.BytesDone;
                    _lastSampleTicks = now;
                }
            }
            else if (_lastSampleTicks == 0)
            {
                _lastSampleTicks = now;
                _lastBytes = job.BytesDone;
            }

            if (job.IsActive)
            {
                var speed = job.Speed;
                if (string.IsNullOrWhiteSpace(speed) && _measuredBps > 0)
                    speed = McInstallQueue.FormatBytesPerSecond(_measuredBps);
                if (!string.IsNullOrWhiteSpace(speed)) parts.Add(speed);
            }

            if (job.BytesTotal > 0)
                parts.Add($"{McInstallQueue.FormatBytes(job.BytesDone)} / {McInstallQueue.FormatBytes(job.BytesTotal)}");

            if (job.IsActive && job.BytesTotal > job.BytesDone && _measuredBps > 1)
                parts.Add("剩余 " + McInstallQueue.FormatEta((job.BytesTotal - job.BytesDone) / _measuredBps));

            if (job.IsActive && job.Progress > 0 && job.StartedAt != default)
            {
                var used = (DateTime.Now - job.StartedAt).TotalSeconds;
                if (used >= 1)
                    parts.Add(used < 60 ? $"已用 {used:F0} 秒" : $"已用 {(int)(used / 60)} 分 {used % 60:F0} 秒");
            }

            return string.Join(" · ", parts);
        }

        public void Update(McInstallJob job)
        {
            _status.Text = job.Error is { Length: > 0 } && job.State == McJobState.Failed
                ? job.Status + "：" + job.Error
                : job.Status;
            _status.Foreground = job.State == McJobState.Failed ? _palette.Danger : _palette.Secondary;
            _speed.Text = BuildMetrics(job);
            _stateText.Text = job.StateLabel;
            (Brush chipBackground, Brush chipForeground) = job.State switch
            {
                McJobState.Running => ((Brush)_palette.AccentSoft, (Brush)_palette.Accent),
                McJobState.Completed => (new SolidColorBrush(McPalette.Color(0x2E, 0x6F, 0xCF, 0x7A)), (Brush)_palette.Success),
                McJobState.Failed => (new SolidColorBrush(McPalette.Color(0x2E, 0xFF, 0x6B, 0x6B)), (Brush)_palette.Danger),
                McJobState.Cancelled => (new SolidColorBrush(McPalette.Color(0x2E, 0xF5, 0xC4, 0x51)), (Brush)_palette.Warning),
                _ => ((Brush)_palette.Subtle, (Brush)_palette.Secondary)
            };
            _stateChip.Background = chipBackground;
            _stateText.Foreground = chipForeground;

            _bar.IsIndeterminate = job.Indeterminate && job.IsActive;
            if (!job.Indeterminate) _bar.Value = job.Progress;
            _bar.Visibility = job.IsFinished && job.State != McJobState.Failed
                ? Visibility.Collapsed
                : Visibility.Visible;

            _cancel.Visibility = job.IsActive ? Visibility.Visible : Visibility.Collapsed;
            _retry.Visibility = job.State is McJobState.Failed or McJobState.Cancelled
                ? Visibility.Visible
                : Visibility.Collapsed;
            _details.Visibility = job.Failures is { Count: > 0 } ? Visibility.Visible : Visibility.Collapsed;
            _folder.Visibility = job.State == McJobState.Completed && Directory.Exists(job.TargetFolder)
                ? Visibility.Visible
                : Visibility.Collapsed;
            _remove.Visibility = job.IsFinished ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}