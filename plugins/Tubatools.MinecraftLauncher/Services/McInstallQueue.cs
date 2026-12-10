using Microsoft.UI.Dispatching;

namespace Tubatools.MinecraftLauncher.Services;

internal enum McJobState
{
    Queued,
    Running,
    Completed,
    Failed,
    Cancelled
}

internal sealed record McJobProgress(double Percent, string Status, bool Indeterminate = false, string? Speed = null,
    long BytesDone = 0, long BytesTotal = 0);

/// <summary>一个安装任务（模组 / 光影 / 资源包 / 整合包 / 游戏版本 / 修复）。</summary>
internal sealed class McInstallJob
{
    public string Id { get; } = Guid.NewGuid().ToString("N")[..8];
    public required string Title { get; init; }
    public required string Kind { get; init; }
    public string? IconUrl { get; init; }
    public string? ProjectId { get; init; }
    public string TargetFolder { get; init; } = "";
    public DateTime CreatedAt { get; } = DateTime.Now;

    public McJobState State { get; internal set; } = McJobState.Queued;
    public double Progress { get; internal set; }
    public bool Indeterminate { get; internal set; } = true;
    public string Status { get; internal set; } = "排队中…";
    public string? Speed { get; internal set; }
    public long BytesDone { get; internal set; }
    public long BytesTotal { get; internal set; }
    public string? Error { get; internal set; }
    public DateTime FinishedAt { get; internal set; }
    public DateTime StartedAt { get; internal set; }
    public IReadOnlyList<McDownloadFailure>? Failures { get; internal set; }

    internal CancellationTokenSource Cts = new();
    internal Func<IProgress<McJobProgress>, CancellationToken, Task>? Work;
    internal Action? OnCompleted;

    public bool IsActive => State is McJobState.Queued or McJobState.Running;
    public bool IsFinished => State is McJobState.Completed or McJobState.Failed or McJobState.Cancelled;

    public string StateLabel => State switch
    {
        McJobState.Queued => "排队中",
        McJobState.Running => "进行中",
        McJobState.Completed => "已完成",
        McJobState.Failed => "失败",
        McJobState.Cancelled => "已取消",
        _ => ""
    };
}

/// <summary>
/// 插件安装队列：多个安装任务并发推进（默认 3，可在设置调整），
/// 单文件下载仍走宿主统一下载队列（分块 / 断点续传 / 暂停）。
/// 这里负责解析、依赖、多文件编排与任务级进度 / 取消 / 重试。
/// </summary>
internal sealed class McInstallQueue
{
    private readonly object _gate = new();
    private readonly List<McInstallJob> _jobs = [];
    private readonly DispatcherQueue _dispatcher;
    private int _running;

    public McInstallQueue(DispatcherQueue dispatcher, int concurrency)
    {
        _dispatcher = dispatcher;
        Concurrency = Math.Clamp(concurrency, 1, 6);
    }

    public int Concurrency { get; set; }
    public event Action? Changed;

    public IReadOnlyList<McInstallJob> Snapshot()
    {
        lock (_gate) return _jobs.ToArray();
    }

    public int ActiveCount
    {
        get { lock (_gate) return _jobs.Count(job => job.IsActive); }
    }

    public bool HasActiveProject(string projectId, string folder)
    {
        lock (_gate)
            return _jobs.Any(job => job.IsActive &&
                                    string.Equals(job.ProjectId, projectId, StringComparison.OrdinalIgnoreCase) &&
                                    string.Equals(job.TargetFolder, folder, StringComparison.OrdinalIgnoreCase));
    }

    public McInstallJob Enqueue(string title, string kind, string? iconUrl, string? projectId,
        string targetFolder, Func<IProgress<McJobProgress>, CancellationToken, Task> work,
        Action? onCompleted = null)
    {
        var job = new McInstallJob
        {
            Title = title,
            Kind = kind,
            IconUrl = iconUrl,
            ProjectId = projectId,
            TargetFolder = targetFolder,
            Work = work,
            OnCompleted = onCompleted
        };
        lock (_gate) _jobs.Insert(0, job);
        Pump();
        RaiseChanged();
        return job;
    }

    public void Cancel(McInstallJob job)
    {
        lock (_gate)
        {
            if (job.State == McJobState.Queued)
            {
                job.State = McJobState.Cancelled;
                job.Status = "已取消";
                job.FinishedAt = DateTime.Now;
            }
        }

        try { job.Cts.Cancel(); } catch (ObjectDisposedException) { }
        RaiseChanged();
    }

    public void CancelAll()
    {
        foreach (var job in Snapshot().Where(job => job.IsActive))
            Cancel(job);
    }

    public void Retry(McInstallJob job)
    {
        lock (_gate)
        {
            if (job.IsActive) return;
            job.Cts.Dispose();
            job.Cts = new CancellationTokenSource();
            job.State = McJobState.Queued;
            job.Progress = 0;
            job.Indeterminate = true;
            job.Status = "排队中…";
            job.Speed = null;
            job.Error = null;
            job.Failures = null;
        }

        Pump();
        RaiseChanged();
    }

    public void Remove(McInstallJob job)
    {
        if (job.IsActive) Cancel(job);
        lock (_gate) _jobs.Remove(job);
        RaiseChanged();
    }

    public void ClearFinished()
    {
        lock (_gate) _jobs.RemoveAll(job => job.IsFinished);
        RaiseChanged();
    }

    private void Pump()
    {
        List<McInstallJob> starters = [];
        lock (_gate)
        {
            while (_running < Math.Max(1, Concurrency))
            {
                var next = _jobs.LastOrDefault(job => job.State == McJobState.Queued);
                if (next is null) break;
                next.State = McJobState.Running;
                next.Status = "准备中…";
                next.StartedAt = DateTime.Now;
                _running++;
                starters.Add(next);
            }
        }

        foreach (var job in starters)
            _ = RunAsync(job);
    }

    private async Task RunAsync(McInstallJob job)
    {
        // 无论从哪个线程 Report，字段更新都收敛到界面线程，供队列页直接读取。
        var progress = new Progress<McJobProgress>(value =>
        {
            void Apply()
            {
                job.Progress = Math.Clamp(value.Percent, 0, 100);
                job.Indeterminate = value.Indeterminate;
                job.Status = value.Status;
                job.Speed = value.Speed;
                if (value.BytesTotal > 0) job.BytesTotal = value.BytesTotal;
                if (value.BytesDone > 0) job.BytesDone = value.BytesDone;
            }

            if (_dispatcher.HasThreadAccess) Apply();
            else _dispatcher.TryEnqueue(Apply);
        });

        try
        {
            if (job.Work is null) throw new InvalidOperationException("任务没有可执行内容。");
            await job.Work(progress, job.Cts.Token);
            job.State = McJobState.Completed;
            job.Progress = 100;
            job.Indeterminate = false;
            job.Speed = null;
            if (job.Failures is null || job.Failures.Count == 0) job.Status = "安装完成";
            job.FinishedAt = DateTime.Now;
            if (job.OnCompleted is not null)
                _dispatcher.TryEnqueue(() => job.OnCompleted());
        }
        catch (OperationCanceledException)
        {
            job.State = McJobState.Cancelled;
            job.Status = "已取消";
            job.Speed = null;
            job.FinishedAt = DateTime.Now;
        }
        catch (Exception ex)
        {
            job.State = McJobState.Failed;
            job.Status = "安装失败";
            job.Error = ex.Message;
            job.Speed = null;
            job.FinishedAt = DateTime.Now;
        }
        finally
        {
            lock (_gate) _running--;
            try { job.Cts.Dispose(); } catch (ObjectDisposedException) { }
            Pump();
            RaiseChanged();
        }
    }

    private void RaiseChanged()
    {
        if (_dispatcher.HasThreadAccess) Changed?.Invoke();
        else _dispatcher.TryEnqueue(() => Changed?.Invoke());
    }

    /// <summary>字节速率格式化（B/s → KB/s、MB/s、GB/s）。</summary>
    public static string FormatBytesPerSecond(double bytesPerSecond)
    {
        if (bytesPerSecond <= 0) return "—";
        if (bytesPerSecond >= 1_073_741_824) return $"{bytesPerSecond / 1_073_741_824:F2} GB/s";
        if (bytesPerSecond >= 1_048_576) return $"{bytesPerSecond / 1_048_576:F1} MB/s";
        if (bytesPerSecond >= 1024) return $"{bytesPerSecond / 1024:F0} KB/s";
        return $"{bytesPerSecond:F0} B/s";
    }

    /// <summary>字节量格式化（用于「已下载 / 总量」）。</summary>
    public static string FormatBytes(long bytes)
    {
        if (bytes <= 0) return "0 B";
        if (bytes >= 1_073_741_824) return $"{bytes / 1_073_741_824.0:F2} GB";
        if (bytes >= 1_048_576) return $"{bytes / 1_048_576.0:F1} MB";
        if (bytes >= 1024) return $"{bytes / 1024.0:F0} KB";
        return $"{bytes} B";
    }

    /// <summary>剩余时间格式化为 m:ss / h:mm:ss。</summary>
    public static string FormatEta(double seconds)
    {
        if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds <= 0) return "—";
        if (seconds > 24 * 3600) return "> 1 天";
        var span = TimeSpan.FromSeconds(seconds);
        return span.TotalHours >= 1
            ? $"{(int)span.TotalHours}:{span.Minutes:00}:{span.Seconds:00}"
            : $"{span.Minutes}:{span.Seconds:00}";
    }

    /// <summary>宿主队列速度单位为 Mbps（兆比特/秒），换算成用户熟悉的 MB/s 展示。</summary>
    public static string FormatSpeed(double megabitsPerSecond)
    {
        var bytesPerSecond = megabitsPerSecond * 1_000_000 / 8;
        return FormatBytesPerSecond(bytesPerSecond);
    }
}