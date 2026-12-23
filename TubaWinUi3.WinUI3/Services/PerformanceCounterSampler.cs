using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using TubaWinUi3.Models;

namespace TubaWinUi3.Services;

/// <summary>
/// 直接用 PDH 读取任务管理器同款细项：
/// GPU Engine 各引擎利用率、GPU Adapter Memory 共享显存、
/// PhysicalDisk 活动时间 / 读写速率 / 平均响应时间。
/// 单次 PdhCollectQueryData，避免每秒启动 typeperf 或 WMI。
/// </summary>
internal static class PerformanceCounterSampler
{
    private const uint FmtDouble = 0x00000200;
    private const uint ValidData = 0;
    private const uint NewData = 1;

    private static readonly object Gate = new();
    private static IntPtr _query;
    private static IntPtr _gpuEngine, _gpuShared, _energy;
    private static IntPtr _diskActivity, _diskRead, _diskWrite, _diskResponse;
    private static bool _initFailed;

    public static void Fill(MonitorSample sample)
    {
        lock (Gate)
        {
            EnsureInit();
            if (_query == IntPtr.Zero) return;
            if (PdhCollectQueryData(_query) != 0)
            {
                // 查询句柄被系统回收（例如 WMI/PDH 服务重启）时重建一次。
                CloseQuery();
                EnsureInit();
                if (_query == IntPtr.Zero || PdhCollectQueryData(_query) != 0) return;
            }

            FillEnergy(sample, ReadArray(_energy));
            FillGpu(sample);
            FillDisk(sample);
        }
    }

    private static void EnsureInit()
    {
        if (_query != IntPtr.Zero || _initFailed) return;
        if (PdhOpenQuery(null, IntPtr.Zero, out var query) != 0)
        {
            _initFailed = true;
            return;
        }
        _query = query;
        _energy = Add(query, @"\Energy Meter(*)\Power");
        _gpuEngine = Add(query, @"\GPU Engine(*)\Utilization Percentage");
        _gpuShared = Add(query, @"\GPU Adapter Memory(*)\Shared Usage");
        _diskActivity = Add(query, @"\PhysicalDisk(*)\% Disk Time");
        _diskRead = Add(query, @"\PhysicalDisk(*)\Disk Read Bytes/sec");
        _diskWrite = Add(query, @"\PhysicalDisk(*)\Disk Write Bytes/sec");
        _diskResponse = Add(query, @"\PhysicalDisk(*)\Avg. Disk sec/Transfer");

        if (_energy == IntPtr.Zero && _gpuEngine == IntPtr.Zero && _gpuShared == IntPtr.Zero &&
            _diskActivity == IntPtr.Zero && _diskRead == IntPtr.Zero && _diskWrite == IntPtr.Zero)
        {
            CloseQuery();
            _initFailed = true;
        }
    }

    private static IntPtr Add(IntPtr query, string path)
    {
        try
        {
            return PdhAddEnglishCounter(query, path, IntPtr.Zero, out var counter) == 0
                ? counter : IntPtr.Zero;
        }
        catch { return IntPtr.Zero; }
    }

    private static void CloseQuery()
    {
        if (_query != IntPtr.Zero)
        {
            try { PdhCloseQuery(_query); } catch { }
        }
        _query = IntPtr.Zero;
        _energy = _gpuEngine = _gpuShared = IntPtr.Zero;
        _diskActivity = _diskRead = _diskWrite = _diskResponse = IntPtr.Zero;
    }

    internal static void FillEnergy(MonitorSample sample, IEnumerable<(string Name, double Value)> counters)
    {
        // Energy Meter reports interval averages in mW. Keep domains from the same socket.
        foreach (var (name, milliwatts) in counters)
        {
            if (!double.IsFinite(milliwatts) || milliwatts < 0) continue;
            double watts = milliwatts / 1000;
            switch (name.ToUpperInvariant())
            {
                case "RAPL_PACKAGE0_PKG" when watts > 0: sample.PackageWatts = watts; break;
                case "RAPL_PACKAGE0_PP0": sample.CoreWatts = watts; break;
                case "RAPL_PACKAGE0_PP1": sample.GraphicsWatts = watts; break;
                case "RAPL_PACKAGE0_DRAM": sample.DramWatts = watts; break;
            }
        }
    }

    private static void FillGpu(MonitorSample sample)
    {
        if (_gpuEngine == IntPtr.Zero && _gpuShared == IntPtr.Zero) return;

        var byLuid = new Dictionary<string, Dictionary<string, double>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in ReadArray(_gpuEngine))
        {
            string engine = EngineTypeOf(name);
            if (engine.Length == 0) continue;
            string luid = LuidKeyOf(name);
            if (luid.Length == 0) continue;
            var group = byLuid.TryGetValue(luid, out var existing) ? existing : byLuid[luid] = new(StringComparer.OrdinalIgnoreCase);
            group[engine] = group.TryGetValue(engine, out var sum) ? sum + value : value;
        }

        string? primaryLuid = null;
        double best = -1;
        foreach (var (luid, engines) in byLuid)
        {
            double total = 0;
            foreach (var v in engines.Values) total += v;
            if (total > best) { best = total; primaryLuid = luid; }
        }

        if (primaryLuid is not null)
        {
            var group = byLuid[primaryLuid];
            foreach (var name in new[] { "3D", "Copy", "Neural", "Video Decode", "Video Processing" })
            {
                if (!group.TryGetValue(name, out var load)) continue;
                sample.GpuEngines.Add(new GpuEngineSample(name, (float)Math.Clamp(load, 0, 100)));
            }
        }

        if (_gpuShared == IntPtr.Zero) return;
        double sharedMax = -1;
        double sharedForPrimary = -1;
        foreach (var (name, value) in ReadArray(_gpuShared))
        {
            if (value < 0) continue;
            if (value > sharedMax) sharedMax = value;
            if (primaryLuid is not null && name.Contains(primaryLuid, StringComparison.OrdinalIgnoreCase))
                sharedForPrimary = Math.Max(sharedForPrimary, value);
        }
        double shared = sharedForPrimary >= 0 ? sharedForPrimary : sharedMax;
        if (shared >= 0) sample.GpuSharedUsedGB = (float)(shared / (1024d * 1024d * 1024d));
    }

    private static string EngineTypeOf(string instance)
    {
        const string marker = "engtype_";
        int at = instance.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (at < 0) return "";
        string raw = instance[(at + marker.Length)..];
        return raw switch
        {
            "VideoDecode" => "Video Decode",
            "VideoProcessing" => "Video Processing",
            "3D" => "3D",
            "Copy" => "Copy",
            "Neural" => "Neural",
            _ => ""
        };
    }

    private static string LuidKeyOf(string instance)
    {
        int at = instance.IndexOf("_luid_", StringComparison.OrdinalIgnoreCase);
        if (at < 0) return "";
        int end = instance.IndexOf("_eng_", at, StringComparison.OrdinalIgnoreCase);
        string luid = end > at ? instance[at..end] : instance[at..];
        return luid.TrimStart('_');
    }

    private static void FillDisk(MonitorSample sample)
    {
        var activity = ReadArray(_diskActivity);
        var read = ReadArray(_diskRead);
        var write = ReadArray(_diskWrite);
        var response = ReadArray(_diskResponse);
        if (activity.Count == 0 && read.Count == 0 && write.Count == 0) return;

        var readMap = ToMap(read);
        var writeMap = ToMap(write);
        var responseMap = ToMap(response);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, _) in activity) names.Add(name);
        foreach (var (name, _) in read) names.Add(name);
        foreach (var (name, _) in write) names.Add(name);

        var list = new List<DiskPerfSample>();
        foreach (var name in names)
        {
            int index = DiskIndex(name);
            float act = (float)Math.Clamp(ValueOf(activity, name), 0, 100);
            float r = (float)Math.Max(0, readMap.GetValueOrDefault(name) / (1024d * 1024d));
            float w = (float)Math.Max(0, writeMap.GetValueOrDefault(name) / (1024d * 1024d));
            float ms = (float)Math.Clamp(responseMap.GetValueOrDefault(name) * 1000d, 0, 100000);
            list.Add(new DiskPerfSample(name.Trim(), index, act, r, w, ms));
        }
        list.Sort((a, b) => a.Index.CompareTo(b.Index));
        sample.DiskPerf = list;
    }

    private static int DiskIndex(string instance)
    {
        string s = instance.Trim();
        if (s.Equals("_Total", StringComparison.OrdinalIgnoreCase)) return -1;
        int i = 0;
        while (i < s.Length && char.IsDigit(s[i])) i++;
        return i > 0 && int.TryParse(s[..i], out var index) ? index : -2;
    }

    private static Dictionary<string, double> ToMap(List<(string Name, double Value)> values)
    {
        var map = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in values) map[name] = value;
        return map;
    }

    private static double ValueOf(List<(string Name, double Value)> values, string name)
    {
        foreach (var (n, v) in values)
            if (string.Equals(n, name, StringComparison.OrdinalIgnoreCase)) return v;
        return 0;
    }

    private static List<(string Name, double Value)> ReadArray(IntPtr counter)
    {
        var list = new List<(string, double)>();
        if (counter == IntPtr.Zero) return list;
        uint size = 0;
        uint count = 0;
        uint status = PdhGetFormattedCounterArray(counter, FmtDouble, ref size, out count, IntPtr.Zero);
        if (size == 0)
        {
            // 实例暂时不存在；下次采样再试。
            return list;
        }

        IntPtr buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            uint needed = size;
            size = needed;
            status = PdhGetFormattedCounterArray(counter, FmtDouble, ref size, out count, buffer);
            if (status != 0 && status != 0x800007D2) return list;

            int itemSize = Marshal.SizeOf<CounterValueItem>();
            for (int i = 0; i < count; i++)
            {
                IntPtr at = buffer + i * itemSize;
                var item = Marshal.PtrToStructure<CounterValueItem>(at);
                if (item.Value.Status != ValidData && item.Value.Status != NewData) continue;
                string name = Marshal.PtrToStringUni(item.Name) ?? "";
                if (name.Length == 0) continue;
                list.Add((name, item.Value.DoubleValue));
            }
        }
        catch { }
        finally { Marshal.FreeHGlobal(buffer); }
        return list;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CounterValue
    {
        public uint Status;
        public double DoubleValue;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CounterValueItem
    {
        public IntPtr Name;
        public CounterValue Value;
    }

    [DllImport("pdh.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint PdhOpenQuery(string? dataSource, IntPtr userData, out IntPtr query);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint PdhAddEnglishCounter(IntPtr query, string path, IntPtr userData, out IntPtr counter);

    [DllImport("pdh.dll", SetLastError = true)]
    private static extern uint PdhCollectQueryData(IntPtr query);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint PdhGetFormattedCounterArray(IntPtr counter, uint format, ref uint bufferSize, out uint itemCount, IntPtr buffer);

    [DllImport("pdh.dll", SetLastError = true)]
    private static extern uint PdhCloseQuery(IntPtr query);
}
