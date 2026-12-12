using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Services;
using TubaWinUi3.Services.ResourceMonitor;

namespace TubaWinUi3.Pages;

/// <summary>
/// 进程表的一项（轻量数据模型）。ListView 只对可见项实例化 ProcessRowView，
/// 不再为 400+ 个进程预先创建整棵 UI 元素树，避免几百 MB 的常驻内存。
/// </summary>
public sealed class ProcessTableItem : INotifyPropertyChanged
{
    public int Pid { get; }
    public bool IsSection { get; }

    public ProcStat? Stat { get; private set; }
    public int Depth { get; private set; }
    public int ChildCount { get; private set; }
    public bool IsExpanded { get; private set; }

    public string Name { get; private set; } = "";
    public string ExeName { get; private set; } = "";
    public string PidText { get; private set; } = "";
    public string CpuText { get; private set; } = "";
    public string MemoryText { get; private set; } = "";
    public string DiskReadText { get; private set; } = "";
    public string DiskWriteText { get; private set; } = "";
    public string NetworkText { get; private set; } = "";
    public string ThreadsText { get; private set; } = "";

    /// <summary>效率模式（任务管理器「状态」列的绿色叶子）。</summary>
    public bool IsEfficiencyMode { get; private set; }

    public Brush CpuHeat { get; private set; } = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
    public Brush MemoryHeat { get; private set; } = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
    public Brush NetworkHeat { get; private set; } = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));

    public ImageSource? IconSource { get; private set; }

    public bool IsGroupRoot => !IsSection && Depth == 0 && ChildCount > 0;
    public bool HasChildren => !IsSection && ChildCount > 0;
    public bool ShowBadge => IsGroupRoot && ChildCount > 1;
    public bool ShowChevron => HasChildren;
    public bool ShowExe => !IsSection && !string.IsNullOrWhiteSpace(ExeName);

    public string BadgeText => ChildCount.ToString(CultureInfo.InvariantCulture);

    public event PropertyChangedEventHandler? PropertyChanged;

    public ProcessTableItem(int pid)
    {
        Pid = pid;
    }

    private ProcessTableItem(bool section)
    {
        IsSection = section;
        Pid = -1;
    }

    public static ProcessTableItem CreateSection(string title, string exeName = "")
        => new(true) { Name = title, ExeName = exeName };

    public void Update(ProcStat stat, int depth, int childCount, bool expanded,
        Brush cpuHeat, Brush memoryHeat, Brush networkHeat)
    {
        Stat = stat;
        Depth = depth;
        ChildCount = childCount;
        IsExpanded = expanded;
        CpuHeat = cpuHeat;
        MemoryHeat = memoryHeat;
        NetworkHeat = networkHeat;

        var display = stat.DisplayName ?? stat.Name;
        var withoutCount = StripTrailingCount(display);
        Name = string.IsNullOrWhiteSpace(withoutCount)
            ? Path.GetFileNameWithoutExtension(stat.Name)
            : Path.GetFileNameWithoutExtension(withoutCount);
        if (string.IsNullOrWhiteSpace(Name)) Name = withoutCount;
        ExeName = stat.Name;
        PidText = depth == 0 && childCount > 0 ? "" : stat.Pid.ToString(CultureInfo.InvariantCulture);
        CpuText = $"{stat.CpuPercent:0.0}%";
        MemoryText = ProcessMonitorLogic.FormatMemory(stat.WorkingSet);
        DiskReadText = ProcessMonitorLogic.FormatRate(stat.DiskReadRate);
        DiskWriteText = ProcessMonitorLogic.FormatRate(stat.DiskWriteRate);
        NetworkText = ProcessMonitorLogic.FormatRate(stat.NetRate);
        ThreadsText = stat.Threads.ToString(CultureInfo.InvariantCulture);
        IsEfficiencyMode = stat.IsEfficiencyMode;

        RaiseAll();
    }

    public void SetIcon(ImageSource? source)
    {
        if (ReferenceEquals(IconSource, source)) return;
        IconSource = source;
        OnPropertyChanged(nameof(IconSource));
    }

    private static string StripTrailingCount(string value)
    {
        var trimmed = value.Trim();
        if (!trimmed.EndsWith(")", StringComparison.Ordinal)) return trimmed;
        int open = trimmed.LastIndexOf(" (", StringComparison.Ordinal);
        if (open <= 0) return trimmed;
        var suffix = trimmed[(open + 2)..^1];
        return int.TryParse(suffix, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)
            ? trimmed[..open]
            : trimmed;
    }

    private void RaiseAll()
    {
        // 可见行只订阅当前项；空属性名让行控件一次性重读全部字段，避免每秒堆小事件。
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }

    private void OnPropertyChanged(string name)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
