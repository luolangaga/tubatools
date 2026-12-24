using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace TubaWinUi3.Services;

internal sealed record Ipv4MetricState(bool Automatic,int Metric)
{
    internal NetworkSettingValue Encode()=>NetworkSettingValue.Text("ipv4-metric",$"{(Automatic?1:0)}|{Metric.ToString(CultureInfo.InvariantCulture)}");
    internal static Ipv4MetricState Decode(NetworkSettingValue value)
    {
        var parts=value.Data.Split('|');
        if(!value.Exists||value.Kind!="ipv4-metric"||parts.Length!=2||(parts[0]!="0"&&parts[0]!="1")||
            !int.TryParse(parts[1],NumberStyles.None,CultureInfo.InvariantCulture,out int metric)||metric<0||metric>9999)
            throw new InvalidDataException("IPv4 优先级原设置无效。");
        return new(parts[0]=="1",metric);
    }
    // Automatic metric is a system-calculated effective number. Restore the
    // original automatic policy; when manual, the exact original number.
    internal bool Matches(Ipv4MetricState actual)=>Automatic==actual.Automatic&&(Automatic||Metric==actual.Metric);
}

internal interface IIpv4MetricBackend
{
    Ipv4MetricState Read(Guid adapterId);
    Ipv4MetricState Set(Guid adapterId,Ipv4MetricState desired);
}

internal sealed class Ipv4MetricAccess(IIpv4MetricBackend backend) : INetworkSettingAccess
{
    internal const string Feature="ipv4-route-priority";
    internal readonly Dictionary<Guid,Ipv4MetricState> LastObserved=[];
    internal static NetworkSettingAddress Target(Guid id)=>new(Feature,id.ToString("D"),"IPv4Metric");
    private static Guid Validate(NetworkSettingAddress target)
    {
        if(target.Feature!=Feature||target.Name!="IPv4Metric"||!Guid.TryParseExact(target.Key,"D",out var id)||id==Guid.Empty)
            throw new InvalidDataException("IPv4 网卡原标识无效。");
        return id;
    }
    public NetworkSettingValue Read(NetworkSettingAddress address)
    {
        Guid id=Validate(address);
        var current=backend.Read(id);
        LastObserved[id]=current;
        return current.Encode();
    }
    public void Write(NetworkSettingAddress address,NetworkSettingValue value)
    {
        Guid id=Validate(address);
        var desired=Ipv4MetricState.Decode(value);
        var actual=backend.Set(id,desired);
        LastObserved[id]=actual;
        if(!desired.Matches(actual))throw new InvalidOperationException("IPv4 接口优先级读回不匹配。");
    }
    public bool Equivalent(NetworkSettingAddress address,NetworkSettingValue expected,NetworkSettingValue actual)
        => Ipv4MetricState.Decode(expected).Matches(Ipv4MetricState.Decode(actual));
}

// Local Windows cmdlets only. Query a stable adapter GUID, then operate on the
// matching IPv4 interface object, never on IPv6, routes, DNS, proxy or arbitrary
// network names. The value and GUID are the only substituted literals.
internal sealed class WindowsIpv4MetricBackend : IIpv4MetricBackend
{
    private const string Marker="TUBA_IPV4_METRIC|";

    internal static string BuildScript(Guid id,Ipv4MetricState? write=null)
    {
        if(id==Guid.Empty||write is {Metric:<0 or >9999})throw new ArgumentException("IPv4 参数无效。");
        string prefix="""
            $ErrorActionPreference='Stop'
            $guid=[Guid]'__GUID__'
            function ReadAdapterIPv4 {
                $adapter=@(Get-NetAdapter -IncludeHidden | Where-Object { [Guid]$_.InterfaceGuid -eq $guid })
                if($adapter.Count -ne 1) { throw 'Original adapter identity unavailable or ambiguous' }
                $ip=@(Get-NetIPInterface -InterfaceIndex $adapter[0].ifIndex -AddressFamily IPv4)
                if($ip.Count -ne 1) { throw 'IPv4 interface unavailable or ambiguous' }
                return $ip[0]
            }
            $current=ReadAdapterIPv4
            """.Replace("__GUID__",id.ToString("D"),StringComparison.Ordinal);
        string mutate=write switch
        {
            null=>"",
            {Automatic:true}=>"""
                Set-NetIPInterface -InputObject $current -AutomaticMetric Enabled -ErrorAction Stop | Out-Null
                $current=ReadAdapterIPv4
                """,
            _=>$"""
                Set-NetIPInterface -InputObject $current -AutomaticMetric Disabled -InterfaceMetric {write.Metric.ToString(CultureInfo.InvariantCulture)} -ErrorAction Stop | Out-Null
                $current=ReadAdapterIPv4
                """
        };
        return prefix+"\n"+mutate+"\n"+"""
            if([string]$current.AutomaticMetric -notin @('Enabled','Disabled')) { throw 'Unknown automatic metric state' }
            Write-Output ('TUBA_IPV4_METRIC|{0}|{1}' -f [string]$current.AutomaticMetric,[int]$current.InterfaceMetric)
            """;
    }

    internal static Ipv4MetricState ParseOutput(string output)
    {
        var lines=output.Split(['\r','\n'],StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries)
            .Where(line=>line.StartsWith(Marker,StringComparison.Ordinal)).ToArray();
        if(lines.Length!=1)throw new InvalidOperationException("无法确认 IPv4 自动优先级和度量值。");
        var parts=lines[0][Marker.Length..].Split('|');
        if(parts.Length!=2||parts[0] is not ("Enabled" or "Disabled")||
            !int.TryParse(parts[1],NumberStyles.None,CultureInfo.InvariantCulture,out var metric)||metric<0||metric>9999)
            throw new InvalidOperationException("IPv4 接口返回了未知优先级状态。");
        return new(parts[0]=="Enabled",metric);
    }

    public Ipv4MetricState Read(Guid adapterId)=>Run(BuildScript(adapterId));
    public Ipv4MetricState Set(Guid adapterId,Ipv4MetricState desired)=>Run(BuildScript(adapterId,desired));

    private static Ipv4MetricState Run(string script)
    {
        string system=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        string exe=Path.Combine(system,@"System32\WindowsPowerShell\v1.0\powershell.exe");
        if(!File.Exists(exe))throw new InvalidOperationException("系统缺少 Windows PowerShell。");
        var start=new ProcessStartInfo(exe){CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true};
        foreach(var arg in new[]{"-NoLogo","-NoProfile","-NonInteractive","-EncodedCommand",Convert.ToBase64String(Encoding.Unicode.GetBytes(script))})
            start.ArgumentList.Add(arg);
        using var proc=Process.Start(start)??throw new InvalidOperationException("无法读取 IPv4 接口。");
        var output=proc.StandardOutput.ReadToEndAsync();var err=proc.StandardError.ReadToEndAsync();
        if(!proc.WaitForExit(12000))
        {
            try{proc.Kill(entireProcessTree:true);}catch{}
            throw new TimeoutException("IPv4 接口操作超时，原值备份仍保留。");
        }
        if(!Task.WaitAll([output,err],5000))throw new TimeoutException("IPv4 接口读取超时。");
        if(proc.ExitCode!=0)throw new InvalidOperationException((err.Result+" "+output.Result).Trim());
        return ParseOutput(output.Result);
    }
}

internal sealed class Ipv4PriorityScheduler(IIpv4MetricBackend backend,INetworkBackupStore backup)
{
    internal static Guid? Identity(AdapterInfo a)=>Guid.TryParse(a.Id,out var id)&&id!=Guid.Empty?id:null;

    internal AutoScheduleResult Apply(IReadOnlyCollection<AdapterInfo> adapters,Func<int,AdapterStats?> stats)
    {
        var access=new Ipv4MetricAccess(backend);
        var journal=new NetworkChangeJournal(access,backup);
        var available=adapters.Where(a=>a.HasInternet && Identity(a)!=null).DistinctBy(a=>Identity(a)).ToArray();
        var entries=available.Select(a=>
        {
            var st=stats(a.Index);
            long dl=Math.Max(0,st?.SpeedDownload??0),ul=Math.Max(0,st?.SpeedUpload??0);
            double load=a.Speed>0?Math.Min(100,(dl+(double)ul)*8/a.Speed*100):0;
            return (Adapter:a,Stat:st,Entry:new AdapterScheduleEntry
            {
                Index=a.Index,Name=a.Name,LoadPercent=Math.Round(load,1),DownloadSpeed=dl,UploadSpeed=ul,LinkSpeed=a.Speed
            });
        }).ToArray();
        if(available.Length<2)
        {
            // Never set an arbitrary metric on a single interface. If this
            // session previously changed multiple NICs, recover only our originals.
            var result=journal.HasBackup(Ipv4MetricAccess.Feature)
                ?journal.Restore(Ipv4MetricAccess.Feature):new NetworkMutationReport(0,0,[]);
            return new AutoScheduleResult{Success=result.Success,Errors=result.Errors,
                Entries=entries.Select(e=>e.Entry with{Status="不足两块可用 IPv4 网卡，未分配优先级"}).ToList(),
                Summary="不足两块可用 IPv4 网卡，不调整路由优先级。"+(result.Changed+result.Unchanged>0||!result.Success?result.Message:"")};
        }
        if(entries.Any(e=>e.Stat==null||e.Adapter.Speed<=0))
            return new AutoScheduleResult{Success=true,Summary="等待有效网速样本，未改动 IPv4 接口。",Entries=entries.Select(e=>e.Entry with{Status="等待监控样本"}).ToList()};

        // Lower interface metric = preference for equivalent IPv4 routes. This
        // does not merge throughput and cannot force an existing TCP connection
        // onto another interface. Prefer less busy links, then link speed.
        var ordered=entries.OrderBy(e=>e.Entry.LoadPercent).ThenByDescending(e=>e.Adapter.Speed)
            .ThenBy(e=>e.Adapter.Index).ToArray();
        var desired=ordered.Select((e,i)=>(Id:Identity(e.Adapter)!.Value,State:new Ipv4MetricState(false,10+i*10))).ToDictionary(x=>x.Id,x=>x.State);
        NetworkMutationReport report;
        try
        {
            report=journal.Apply(Ipv4MetricAccess.Feature,desired.Select(p=>new NetworkChange(Ipv4MetricAccess.Target(p.Key),p.Value.Encode())).ToArray());
        }
        catch(Exception ex){report=new(0,0,[ex.Message]);}
        List<string> errors=[..report.Errors];
        var rows=new List<AdapterScheduleEntry>();
        foreach(var e in entries)
        {
            Guid id=Identity(e.Adapter)!.Value;
            try
            {
                // A post-operation read is required even when a write threw.
                var actual=Ipv4MetricState.Decode(access.Read(Ipv4MetricAccess.Target(id)));
                bool verified=desired[id].Matches(actual);
                if(!verified)errors.Add($"{e.Adapter.Name}：未达到请求的 IPv4 优先级。");
                rows.Add(e.Entry with{Metric=actual.Metric,AutomaticMetric=actual.Automatic,Status=verified?"已读回确认":"未应用目标值"});
            }
            catch(Exception ex)
            {
                errors.Add($"{e.Adapter.Name}：{ex.Message}");rows.Add(e.Entry with{Status="状态未知"});
            }
        }
        return new AutoScheduleResult{Success=errors.Count==0,Errors=errors,Entries=rows,
            Summary=errors.Count==0?"IPv4 接口优先级已逐一读回确认（非带宽聚合）。":"IPv4 优先级未全部确认："+string.Join("；",errors)};
    }

    internal AutoScheduleResult Restore()
    {
        var access=new Ipv4MetricAccess(backend);var journal=new NetworkChangeJournal(access,backup);
        if(!journal.HasBackup(Ipv4MetricAccess.Feature))
            return new AutoScheduleResult{Success=true,Summary="没有本工具的 IPv4 原值备份，未改动任何网卡。"};
        var result=journal.Restore(Ipv4MetricAccess.Feature);
        return new AutoScheduleResult{Success=result.Success,Errors=result.Errors,
            Summary="恢复原 IPv4 手动度量值或原自动模式。"+result.Message};
    }
}