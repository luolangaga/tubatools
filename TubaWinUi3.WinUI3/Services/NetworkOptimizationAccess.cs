using Microsoft.Win32;
using System.Globalization;
using System.Text.Json;

namespace TubaWinUi3.Services;

// Read only the explicitly named field. Disabled in an unrelated line and
// ambiguous/missing/unsupported fields are never interpreted as our setting.
internal static class NetworkTcpFields
{
    internal static string? Read(string output, string feature)
    {
        string[] labels = feature switch
        {
            "tcp-congestion" => ["Congestion Provider","TCP Congestion Provider","拥塞提供程序","拥塞控制提供程序","拥塞控制算法","拥塞提供者"],
            "chimney-offload" => ["Chimney Offload State","Chimney 卸载状态","Chimney 脱机状态"],
            "tcp-autotuning" => ["Receive Window Auto-Tuning Level","接收窗口自动调节级别","接收窗口自动调谐级别","接收窗口自动调整级别"],
            _ => []
        };
        var values = new List<string>();
        foreach (var line in output.Split(['\r','\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            int sep=line.IndexOfAny([':', '：']);
            if(sep<=0||!labels.Contains(line[..sep].Trim(),StringComparer.OrdinalIgnoreCase))continue;
            var value=Normalize(feature,line[(sep+1)..]);
            if(value is null)return null;
            values.Add(value);
        }
        return values.Count>0&&values.All(v=>v==values[0])?values[0]:null;
    }

    internal static string? Normalize(string feature,string text)
    {
        string v=text.Trim().ToLowerInvariant();
        return feature switch
        {
            "tcp-congestion" => v switch
            {
                "default" or "none" or "newreno" or "ctcp" or "cubic" or "dctcp" or "bbr2" => v,
                "默认" => "default",
                "无" => "none",
                _ => null
            },
            "chimney-offload" => v switch
            {
                "enabled" or "启用" or "已启用" or "开启" or "已开启" => "enabled",
                "disabled" or "禁用" or "已禁用" or "关闭" or "已关闭" => "disabled",
                "automatic" or "自动" => "automatic",
                _ => null
            },
            "tcp-autotuning" => v switch
            {
                "disabled" or "禁用" or "已禁用" or "关闭" or "已关闭" => "disabled",
                "normal" or "正常" => "normal",
                "restricted" or "受限" => "restricted",
                "highlyrestricted" or "高度受限" => "highlyrestricted",
                "experimental" or "实验性" => "experimental",
                _ => null
            },
            _ => null
        };
    }
}

internal static class NetworkRegistryValues
{
    private const string Prefix="registry:";
    internal static NetworkSettingValue Capture(RegistryValueKind kind,object value)
    {
        string data=kind switch
        {
            RegistryValueKind.DWord when value is int i=>i.ToString(CultureInfo.InvariantCulture),
            RegistryValueKind.QWord when value is long l=>l.ToString(CultureInfo.InvariantCulture),
            RegistryValueKind.String or RegistryValueKind.ExpandString when value is string s=>s,
            RegistryValueKind.MultiString when value is string[] a=>JsonSerializer.Serialize(a),
            RegistryValueKind.Binary or RegistryValueKind.None when value is byte[] bytes=>Convert.ToBase64String(bytes),
            _=>throw new InvalidDataException($"无法精确保留注册表类型 {kind}。")
        };
        return NetworkSettingValue.Text(Prefix+kind,data);
    }

    internal static NetworkSettingValue Dword(uint v)=>Capture(RegistryValueKind.DWord,unchecked((int)v));
    internal static uint ReadDword(NetworkSettingValue value)
    {
        if(!value.Exists)return 0;
        if(value.Kind!=Prefix+RegistryValueKind.DWord)throw new InvalidDataException("当前值不是 DWORD，未擅自转换。");
        return unchecked((uint)int.Parse(value.Data,CultureInfo.InvariantCulture));
    }

    internal static (RegistryValueKind Kind,object Data) Unpack(NetworkSettingValue value)
    {
        if(!value.Exists||!value.Kind.StartsWith(Prefix,StringComparison.Ordinal)||
            !Enum.TryParse<RegistryValueKind>(value.Kind[Prefix.Length..],out var kind))
            throw new InvalidDataException("注册表备份类型无效。");
        object data=kind switch
        {
            RegistryValueKind.DWord=>int.Parse(value.Data,CultureInfo.InvariantCulture),
            RegistryValueKind.QWord=>long.Parse(value.Data,CultureInfo.InvariantCulture),
            RegistryValueKind.String or RegistryValueKind.ExpandString=>value.Data,
            RegistryValueKind.MultiString=>JsonSerializer.Deserialize<string[]>(value.Data)??throw new InvalidDataException("多字符串备份无效。"),
            RegistryValueKind.Binary or RegistryValueKind.None=>Convert.FromBase64String(value.Data),
            _=>throw new InvalidDataException("不支持的注册表备份类型。")
        };
        return (kind,data);
    }
}

// Production-only boundary. Constructors and tests do not read or change the
// machine. Restore validates every address and adapter identity again.
internal sealed class NetworkOptimizationAccess(Func<string[],string> runNetsh) : INetworkSettingAccess
{
    internal const string NicClassPath=@"SYSTEM\CurrentControlSet\Control\Class\{4d36e972-e325-11ce-bfc1-08002be10318}";
    internal const string TcpipParameters=@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters";
    internal const string TcpipInterfaces=TcpipParameters+@"\Interfaces";
    private const string Profile=@"Software\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";

    internal static bool Tcp(string feature)=>feature is "tcp-congestion" or "chimney-offload" or "tcp-autotuning";
    internal static NetworkSettingAddress TcpTarget(string feature)=>new(feature,feature=="tcp-congestion"?"Internet":"Global",feature);
    internal static NetworkSettingAddress GlobalNagle=>new("nagle-algorithm","Parameters","TcpAckFrequency");
    internal static NetworkSettingAddress Throttle=>new("network-throttling","SystemProfile","NetworkThrottlingIndex");

    public NetworkSettingValue Read(NetworkSettingAddress target)
    {
        if(Tcp(target.Feature))
        {
            ValidateTcp(target);
            var output=target.Feature=="tcp-congestion"
                ?runNetsh(["int","tcp","show","supplemental","template=Internet"])
                :runNetsh(["int","tcp","show","global"]);
            string value=NetworkTcpFields.Read(output,target.Feature)
                ??throw new InvalidOperationException("系统未返回可确认的该项状态，未修改。");
            return NetworkSettingValue.Text("netsh",value);
        }
        using var key=Open(target,false);
        if(key==null || !key.GetValueNames().Contains(target.Name,StringComparer.OrdinalIgnoreCase))
            return NetworkSettingValue.Missing;
        var kind=key.GetValueKind(target.Name);
        var valueObject=key.GetValue(target.Name,null,RegistryValueOptions.DoNotExpandEnvironmentNames)
            ??throw new InvalidDataException("无法读取已有注册表值。");
        return NetworkRegistryValues.Capture(kind,valueObject);
    }

    public void Write(NetworkSettingAddress target,NetworkSettingValue value)
    {
        if(Tcp(target.Feature))
        {
            ValidateTcp(target);
            if(!value.Exists||value.Kind!="netsh"||NetworkTcpFields.Normalize(target.Feature,value.Data)!=value.Data)
                throw new InvalidDataException("TCP 备份值无效。");
            string[] args=target.Feature switch
            {
                "tcp-congestion"=>["int","tcp","set","supplemental","Internet","congestionprovider="+value.Data],
                "chimney-offload"=>["int","tcp","set","global","chimney="+value.Data],
                _=>["int","tcp","set","global","autotuninglevel="+value.Data]
            };
            runNetsh(args);
            return;
        }
        using var key=Open(target,true,value.Exists);
        if(key==null)
        {
            if(value.Exists)throw new InvalidOperationException("网络注册表项不存在。");
            return; // restoring an originally absent user-profile entry
        }
        if(!value.Exists)key.DeleteValue(target.Name,throwOnMissingValue:false);
        else
        {
            var (kind,data)=NetworkRegistryValues.Unpack(value);
            key.SetValue(target.Name,data,kind);
        }
        key.Flush();
    }

    private static void ValidateTcp(NetworkSettingAddress target)
    {
        if(target!=TcpTarget(target.Feature))throw new InvalidOperationException("非法 TCP 修改目标。");
    }

    private static RegistryKey? Open(NetworkSettingAddress target,bool writable,bool createProfile=false)
    {
        switch(target.Feature)
        {
            case "nagle-algorithm":
                if(target==GlobalNagle)
                    return Registry.LocalMachine.OpenSubKey(TcpipParameters,writable)??throw new InvalidOperationException("TCP 参数项不存在。");
                if(Guid.TryParseExact(target.Key,"B",out _) && target.Name is ("TCPNoDelay" or "TcpAckFrequency" or "TcpDelAckTicks"))
                    return Registry.LocalMachine.OpenSubKey(TcpipInterfaces+"\\"+target.Key,writable)
                        ??throw new InvalidOperationException("原 TCP 接口已不存在。");
                break;
            case "adapter-power":
                string[] parts=target.Key.Split('|');
                if(parts.Length==2&&parts[0].Length==4&&parts[0].All(char.IsAsciiDigit)&&Guid.TryParse(parts[1],out var identity)&&target.Name=="PnPCapabilities")
                {
                    var key=Registry.LocalMachine.OpenSubKey(NicClassPath+"\\"+parts[0],writable)
                        ??throw new InvalidOperationException("原网卡已不存在。");
                    try
                    {
                        if(key.GetValue("DriverDesc") is null || !Guid.TryParse(key.GetValue("NetCfgInstanceId") as string,out var actual)||actual!=identity)
                            throw new InvalidOperationException("原网卡标识发生变化，未修改新设备。");
                        return key;
                    }
                    catch {key.Dispose();throw;}
                }
                break;
            case "network-throttling":
                if(target==Throttle)
                    return writable&&createProfile?Registry.CurrentUser.CreateSubKey(Profile):Registry.CurrentUser.OpenSubKey(Profile,writable);
                break;
        }
        throw new InvalidOperationException("非法网络注册表目标。");
    }
}