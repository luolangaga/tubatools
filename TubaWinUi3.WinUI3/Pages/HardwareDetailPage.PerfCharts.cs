using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Controls;
using TubaWinUi3.Models;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

/// <summary>
/// 性能页细项图表：GPU 引擎 / 共享显存 / 磁盘活动时间与传输速率。
/// 数据来自 PDH；历史缓冲独立于控件，先于图表建立，打开页面就能看到完整时间轴。
/// </summary>
public sealed partial class HardwareDetailPage
{
    private const int PerfHistoryCapacity = 120;
    private readonly Dictionary<string, PerfSeriesHistory> _perfHistories = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ResourceSparkline> _perfSubSparks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TextBlock> _perfSubValues = new(StringComparer.Ordinal);
    private string _perfSubKey = "";

    private sealed class PerfSeriesHistory
    {
        private readonly float[] _s1 = new float[PerfHistoryCapacity];
        private readonly float[] _s2 = new float[PerfHistoryCapacity];
        private readonly bool[] _states = new bool[PerfHistoryCapacity];
        private int _count = PerfHistoryCapacity, _head;
        private bool _has2;

        public int Count => _count;

        public void Push(float value, float value2 = float.NaN)
        {
            _s1[_head] = float.IsFinite(value) ? Math.Max(0, value) : 0;
            if (!float.IsNaN(value2))
            {
                _s2[_head] = float.IsFinite(value2) ? Math.Max(0, value2) : 0;
                _has2 = true;
            }
            else _s2[_head] = 0;
            _states[_head] = true;
            _head = (_head + 1) % PerfHistoryCapacity;
            if (_count < PerfHistoryCapacity) _count++;
        }

        public void CopyTo(ResourceSparkline target)
            => target.ImportSeries(_s1, _s2, _states, _count, _head, _has2);
    }

    private PerfSeriesHistory History(string key)
    {
        if (_perfHistories.TryGetValue(key, out var history)) return history;
        history = new PerfSeriesHistory();
        _perfHistories[key] = history;
        return history;
    }

    /// <summary>每次采样都写入，即使当前不在性能页；这是“打开就有历史”的来源。</summary>
    private void UpdatePerfHistories(MonitorSample? sample)
    {
        if (sample is null) return;

        foreach (var name in GpuEngineNames)
        {
            float load = 0;
            foreach (var engine in sample.GpuEngines)
                if (string.Equals(engine.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    load = engine.Load;
                    break;
                }
            History("Gpu:" + name).Push(load);
        }
        History("Gpu:Shared").Push(Math.Max(0, sample.GpuSharedUsedGB));

        foreach (var disk in sample.DiskPerf)
        {
            History($"Disk:{disk.Index}:Activity").Push(disk.ActivityPercent);
            History($"Disk:{disk.Index}:Transfer").Push(disk.ReadMBs, disk.WriteMBs);
        }
        // PDH 不可用时仍用 LHM / 进程聚合的磁盘速率兜底，避免细项图完全空白。
        foreach (var disk in sample.DiskIo)
        {
            if (disk.Index is not int index) continue;
            string transfer = $"Disk:{index}:Transfer";
            if (!_perfHistories.TryGetValue(transfer, out var existing) || existing.Count == 0)
                History(transfer).Push(Math.Max(0, disk.ReadMBs), Math.Max(0, disk.WriteMBs));
        }
    }

    private static readonly string[] GpuEngineNames = ["3D", "Copy", "Neural", "Video Decode"];

    /// <summary>
    /// 性能页内容至少铺满视口：图表行是 *, 只有容器真的有视口那么高，
    /// 图表才会跟着窗口一起长高，而不是固定 360 的扁图加底下一大片空白。
    /// </summary>
    private void UpdatePerfBodyHeight()
    {
        double viewport = PerfScroll.ViewportHeight > 0 ? PerfScroll.ViewportHeight : PerfScroll.ActualHeight;
        if (viewport <= 0) return;
        double pad = PerfScroll.Padding.Top + PerfScroll.Padding.Bottom;
        double target = Math.Max(0, viewport - pad);
        // 相等就别回写，否则 MinHeight 改动会再触发一次布局，滚动条显隐时来回抖。
        if (Math.Abs(PerfBody.MinHeight - target) < 0.5) return;
        PerfBody.MinHeight = target;
    }

    private void EnsurePerfSubCharts(string key)
    {
        if (string.Equals(_perfSubKey, key, StringComparison.Ordinal)) return;
        _perfSubKey = key;
        _perfSubSparks.Clear();
        _perfSubValues.Clear();
        PerfSubCharts.Children.Clear();
        PerfSubCharts.ColumnDefinitions.Clear();
        PerfSubCharts.RowDefinitions.Clear();

        if (key == "Gpu") BuildGpuSubCharts();
        else if (key.StartsWith("Disk:", StringComparison.Ordinal)) BuildDiskSubCharts(key);
    }

    private void BuildGpuSubCharts()
    {
        // 三段等高拉伸：窗口越高图表越高，不再留一块固定 360 的“扁图 + 大片空白”。
        PerfSubCharts.MinHeight = 360;
        PerfSubCharts.ColumnDefinitions.Add(new ColumnDefinition());
        PerfSubCharts.ColumnDefinitions.Add(new ColumnDefinition());
        for (int i = 0; i < 3; i++)
            PerfSubCharts.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        for (int i = 0; i < GpuEngineNames.Length; i++)
        {
            string name = GpuEngineNames[i];
            var card = CreatePerfCard(
                name,
                "Gpu:" + name,
                ThemeColors.AccentRed,
                100,
                v => $"{v:0}%",
                v => $"{v:0.#}%",
                L("PerfUtilization", "利用率"));
            Grid.SetColumn(card, i % 2);
            Grid.SetRow(card, i / 2);
            PerfSubCharts.Children.Add(card);
        }

        var shared = CreatePerfCard(
            L("PerfSharedGpu", "共享 GPU 内存"),
            "Gpu:Shared",
            ThemeColors.AccentPurple,
            0,
            v => $"{v:0.#} GB",
            v => $"{v:0.#} GB",
            L("PerfSharedGpu", "共享 GPU 内存"));
        Grid.SetColumn(shared, 0);
        Grid.SetColumnSpan(shared, 2);
        Grid.SetRow(shared, 2);
        PerfSubCharts.Children.Add(shared);
    }

    private void BuildDiskSubCharts(string key)
    {
        PerfSubCharts.MinHeight = 250;
        PerfSubCharts.ColumnDefinitions.Add(new ColumnDefinition());
        PerfSubCharts.ColumnDefinitions.Add(new ColumnDefinition());
        PerfSubCharts.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var activity = CreatePerfCard(
            L("PerfDiskActivity", "活动时间"),
            "Disk:" + key[5..] + ":Activity",
            ThemeColors.AccentGreen,
            100,
            v => $"{v:0}%",
            v => $"{v:0.#}%",
            L("PerfDiskActivity", "活动时间"));
        Grid.SetColumn(activity, 0);
        PerfSubCharts.Children.Add(activity);

        var transfer = CreatePerfCard(
            L("PerfDiskTransfer", "磁盘传输速率"),
            "Disk:" + key[5..] + ":Transfer",
            ThemeColors.Series1,
            0,
            v => $"{v:0.#} MB/s",
            v => $"{v:0.0} MB/s",
            L("LegendRead", "读取"),
            L("LegendWrite", "写入"));
        Grid.SetColumn(transfer, 1);
        PerfSubCharts.Children.Add(transfer);
    }

    private Border CreatePerfCard(string title, string historyKey, Windows.UI.Color color,
        float fixedMax, Func<float, string> axisFormat, Func<float, string> valueFormat,
        string seriesLabel, string? series2Label = null)
    {
        var value = new TextBlock
        {
            FontSize = 12,
            HorizontalAlignment = HorizontalAlignment.Right,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText)
        };
        _perfSubValues[historyKey] = value;

        var head = new Grid { ColumnSpacing = 8 };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 11.5,
            Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
            VerticalAlignment = VerticalAlignment.Center
        });
        Grid.SetColumn(value, 1);
        head.Children.Add(value);

        var chart = new ResourceSparkline
        {
            ShowAxes = true,
            FixedMax = fixedMax,
            SeriesColor = color,
            AxisLabelFormat = axisFormat,
            ValueFormat = valueFormat,
            SeriesLabel = seriesLabel,
            Series2Label = series2Label ?? ""
        };
        _perfSubSparks[historyKey] = chart;

        var root = new Grid { RowSpacing = 2 };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.Children.Add(head);
        Grid.SetRow(chart, 1);
        root.Children.Add(chart);

        var card = new Border
        {
            Background = new SolidColorBrush(ThemeColors.CardBg),
            BorderBrush = new SolidColorBrush(ThemeColors.BorderColor),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8, 5, 8, 2),
            Child = root
        };
        return card;
    }

    private void UpdatePerfSubCharts(MonitorSample? sample)
    {
        if (_perfSubKey.Length == 0) return;
        foreach (var (key, chart) in _perfSubSparks)
        {
            var history = History(key);
            history.CopyTo(chart);
            var value = _perfSubValues.GetValueOrDefault(key);
            if (value is null) continue;
            value.Text = PerfSubValueText(key, sample);
        }
    }

    private string PerfSubValueText(string key, MonitorSample? sample)
    {
        if (key == "Gpu:Shared")
            return sample is { GpuSharedUsedGB: >= 0 } ? $"{sample.GpuSharedUsedGB:0.0} GB" : "--";

        if (key.StartsWith("Gpu:", StringComparison.Ordinal))
        {
            string engineName = key[4..];
            foreach (var engine in sample?.GpuEngines ?? [])
                if (string.Equals(engine.Name, engineName, StringComparison.OrdinalIgnoreCase))
                    return $"{engine.Load:0.#}%";
            return "0%";
        }

        if (key.EndsWith(":Activity", StringComparison.Ordinal))
        {
            int index = DiskIndexFromKey(key);
            foreach (var disk in sample?.DiskPerf ?? [])
                if (disk.Index == index) return $"{disk.ActivityPercent:0.#}%";
            return "--";
        }

        if (key.EndsWith(":Transfer", StringComparison.Ordinal))
        {
            int index = DiskIndexFromKey(key);
            foreach (var disk in sample?.DiskPerf ?? [])
                if (disk.Index == index)
                    return $"R {disk.ReadMBs:0.0} · W {disk.WriteMBs:0.0} MB/s";
            foreach (var disk in sample?.DiskIo ?? [])
                if (disk.Index == index)
                    return $"R {disk.ReadMBs:0.0} · W {disk.WriteMBs:0.0} MB/s";
            return "0.0 MB/s";
        }
        return "--";
    }

    private static int DiskIndexFromKey(string key)
    {
        // Disk:0:Activity / Disk:0:Transfer
        string body = key[5..];
        int colon = body.IndexOf(':');
        return int.TryParse(colon > 0 ? body[..colon] : body, out var index) ? index : 0;
    }
}
