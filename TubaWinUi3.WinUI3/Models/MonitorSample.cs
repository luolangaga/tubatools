namespace TubaWinUi3.Models;

public sealed class MonitorSample
{
    public DateTimeOffset CapturedAt { get; internal set; }
    public string? SensorError { get; internal set; }
    internal MonitorSample Copy()
    {
        var copy = (MonitorSample)MemberwiseClone();
        copy.DiskIo = new List<DiskIoSample>(DiskIo);
        copy.Gpus = new List<GpuSample>(Gpus);
        copy.GpuEngines = new List<GpuEngineSample>(GpuEngines);
        copy.DiskPerf = new List<DiskPerfSample>(DiskPerf);
        copy.CpuCoreLoads = (float[])CpuCoreLoads.Clone();
        return copy;
    }
    public float CpuLoad = -1, CpuTemp = -1, CpuClock = -1, CpuPower = -1;
    public string CpuName = "";
    // Windows Energy Meter, watts. PP0 and PP1 are domains within the package.
    public double? PackageWatts, CoreWatts, GraphicsWatts, DramWatts;
    /// <summary>LHM 每个逻辑处理器的利用率（CPU Core #1 = [0]），无传感器时为空。</summary>
    public float[] CpuCoreLoads = [];
    /// <summary>核心当前最忙进程（按每核心采样估算；无法获取时为空）。</summary>
    public string[] CpuCoreTopProcesses = [];
    /// <summary>传感器库实际创建的 CPU 温度传感器数量（0 = CPU 型号不认识，>0 但无值 = 驱动/ring0 不可用）。</summary>
    public int CpuTempSensors;

    public float GpuLoad = -1, GpuTemp = -1, GpuClock = -1, GpuPower = -1, GpuVramLoad = -1, GpuVramUsedGB = -1, GpuVramTotalGB = -1;
    public string GpuName = "";

    /// <summary>全部物理 GPU（按优先级排序，首项为主 GPU）；多显卡时图表用多条线分别表示占用。</summary>
    public List<GpuSample> Gpus = new();

    /// <summary>GPU 引擎利用率（3D / Copy / Neural / Video Decode 等，来自 PDH），主 GPU。</summary>
    public List<GpuEngineSample> GpuEngines = new();
    /// <summary>共享 GPU 内存当前占用（GB，PDH GPU Adapter Memory）。</summary>
    public float GpuSharedUsedGB = -1;

    public float MemLoad = -1, MemUsedGB = -1, MemTotalGB = -1;

    public float DiskReadMBs = -1, DiskWriteMBs = -1, DiskTemp = -1;

    /// <summary>每块物理盘的读写速率与温度（LHM 存储传感器；无管理员权限时可能为空）。</summary>
    public List<DiskIoSample> DiskIo = new();

    /// <summary>物理磁盘活动时间 / 传输速率 / 平均响应时间（PDH，按物理盘索引）。</summary>
    public List<DiskPerfSample> DiskPerf = new();

    public float NetUpMBs = -1, NetDownMBs = -1;

    public float BatPercent = -1, BatPower = -1;
    public bool BatCharging;

    public float Fps = -1;
    public float FpsLow1 = -1;
    public float FpsLow01 = -1;
    public float FrameTimeMs = -1;
    public float RenderLatencyMs = -1;
    public string FpsProcess = "";
}

public sealed record DiskIoSample(string Name, int? Index, float ReadMBs, float WriteMBs, float Temp);

public sealed record GpuSample(string Name, float Load, float Temp, float Power, float VramUsedGB, float VramTotalGB);

public sealed record GpuEngineSample(string Name, float Load);

public sealed record DiskPerfSample(string Name, int Index, float ActivityPercent, float ReadMBs, float WriteMBs, float ResponseMs);

public sealed class GpuInfo
{
    public int Index { get; init; }
    public string Name { get; init; } = "";
    public string Type { get; init; } = "";
}

public sealed class FurMarkGpuInfo
{
    public int Index { get; init; }
    public string Name { get; init; } = "";
    public string DeviceId { get; init; } = "";
    public string Memory { get; init; } = "";
    public string Driver { get; init; } = "";
}

public sealed class FpsSnapshot
{
    public string ProcessName = "";
    public double CurrentFps;
    public double AvgFps;
    public double MinFps;
    public double MaxFps;
    public double OnePercentLow;
    public double PointOnePercentLow;
    public int TotalFrames;
    public double TotalSeconds;
    public List<double> FrameTimes = [];
}
