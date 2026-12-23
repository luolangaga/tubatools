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
        var old = Stat;
        Stat = stat; // Always retain the latest details, including fields not drawn in the row.
        bool changed = old is null || Depth != depth || ChildCount != childCount || IsExpanded != expanded ||
            !ReferenceEquals(CpuHeat, cpuHeat) || !ReferenceEquals(MemoryHeat, memoryHeat) ||
            !ReferenceEquals(NetworkHeat, networkHeat) || IsEfficiencyMode != stat.IsEfficiencyMode;
        bool groupRoot = depth == 0 && childCount > 0;
        bool oldGroupRoot = Depth == 0 && ChildCount > 0;
        Depth = depth; ChildCount = childCount; IsExpanded = expanded;
        CpuHeat = cpuHeat; MemoryHeat = memoryHeat; NetworkHeat = networkHeat;
        IsEfficiencyMode = stat.IsEfficiencyMode;
        if (old is null || old.DisplayName != stat.DisplayName || old.Name != stat.Name)
        {
            var display = stat.DisplayName ?? stat.Name;
            var withoutCount = StripTrailingCount(display);
            var name = Path.GetFileNameWithoutExtension(string.IsNullOrWhiteSpace(withoutCount) ? stat.Name : withoutCount);
            if (string.IsNullOrWhiteSpace(name)) name = withoutCount;
            changed |= name != Name || stat.Name != ExeName;
            Name = name; ExeName = stat.Name;
        }
        if (old is null || old.Pid != stat.Pid || groupRoot != oldGroupRoot)
            PidText = groupRoot ? "" : stat.Pid.ToString(CultureInfo.InvariantCulture);
        if (old is null || old.CpuPercent != stat.CpuPercent)
        { string value = $"{stat.CpuPercent:0.0}%"; changed |= CpuText != value; CpuText = value; }
        if (old is null || old.WorkingSet != stat.WorkingSet)
        { string value = ProcessMonitorLogic.FormatMemory(stat.WorkingSet); changed |= MemoryText != value; MemoryText = value; }
        if (old is null || old.DiskReadRate != stat.DiskReadRate)
        { string value = ProcessMonitorLogic.FormatRate(stat.DiskReadRate); changed |= DiskReadText != value; DiskReadText = value; }
        if (old is null || old.DiskWriteRate != stat.DiskWriteRate)
        { string value = ProcessMonitorLogic.FormatRate(stat.DiskWriteRate); changed |= DiskWriteText != value; DiskWriteText = value; }
        if (old is null || old.NetRate != stat.NetRate)
        { string value = ProcessMonitorLogic.FormatRate(stat.NetRate); changed |= NetworkText != value; NetworkText = value; }
        if (old is null || old.Threads != stat.Threads)
        { ThreadsText = stat.Threads.ToString(CultureInfo.InvariantCulture); changed = true; }
        if (changed) RaiseAll();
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
