using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Xml.Linq;

namespace TubaWinUi3.Services;

/// <summary>Read saved profiles through WLAN, independent of Windows display language.</summary>
public static class WifiPasswordService
{
    private const uint MetadataOnly = 0;
    private const uint PlaintextKey = 4; // WLAN_PROFILE_GET_PLAINTEXT_KEY, explicit single-profile actions only.

    public static Task<List<WifiNetwork>> GetNetworksAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => ReadNetworks(cancellationToken), cancellationToken);
    public static async Task<WifiNetwork?> GetCurrentNetworkAsync() =>
        (await GetNetworksAsync()).FirstOrDefault(n => n.IsConnected);

    private static List<WifiNetwork> ReadNetworks(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Check(WlanOpenHandle(2, IntPtr.Zero, out _, out var handle));
        try
        {
            Check(WlanEnumInterfaces(handle, IntPtr.Zero, out var interfaces));
            try
            {
                var result = new List<WifiNetwork>();
                int count = Marshal.ReadInt32(interfaces);
                for (int i = 0; i < count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var info = Marshal.PtrToStructure<InterfaceInfo>(IntPtr.Add(interfaces, 8 + i * Marshal.SizeOf<InterfaceInfo>()));
                    var id = info.Id;
                    string? connectedProfile = null;
                    if (WlanQueryInterface(handle, ref id, 7, IntPtr.Zero, out _, out var connection, out _) == 0)
                    {
                        try { connectedProfile = Marshal.PtrToStringUni(IntPtr.Add(connection, 8)); }
                        finally { WlanFreeMemory(connection); }
                    }
                    Check(WlanGetProfileList(handle, ref id, IntPtr.Zero, out var profiles));
                    try
                    {
                        for (int j = 0; j < Marshal.ReadInt32(profiles); j++)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            var name = Marshal.PtrToStringUni(IntPtr.Add(profiles, 8 + j * 516))!;
                            result.Add(ReadMetadata(id, name, info.Description, name == connectedProfile,
                                (adapter, profile, flags) => ReadProfileXml(handle, adapter, profile, flags)));
                        }
                    }
                    finally { WlanFreeMemory(profiles); }
                }
                cancellationToken.ThrowIfCancellationRequested();
                return result;
            }
            finally { WlanFreeMemory(interfaces); }
        }
        finally { WlanCloseHandle(handle, IntPtr.Zero); }
    }

    private static string ReadProfileXml(IntPtr handle, Guid id, string profile, uint flags)
    {
        Check(WlanGetProfile(handle, ref id, profile, IntPtr.Zero, out var xml, ref flags, out _));
        try { return Marshal.PtrToStringUni(xml) ?? ""; }
        finally { WlanFreeMemory(xml); }
    }

    internal static WifiNetwork ReadMetadata(Guid id, string profile, string adapter, bool connected,
        Func<Guid,string,uint,string> readXml)
    {
        // Never request a plaintext key while enumerating or selecting a list item.
        var network = ParseProfile(readXml(id, profile, MetadataOnly));
        network.InterfaceId = id;
        network.ProfileName = profile;
        network.Adapter = adapter;
        network.IsConnected = connected;
        return network;
    }

    public static Task<string> GetPasswordAsync(WifiNetwork network, CancellationToken cancellationToken = default) =>
        Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            Check(WlanOpenHandle(2, IntPtr.Zero, out _, out var handle));
            try
            {
                return ReadSelectedPassword(network, (id, profile, flags) =>
                    ReadProfileXml(handle, id, profile, flags), cancellationToken);
            }
            finally { WlanCloseHandle(handle, IntPtr.Zero); }
        }, cancellationToken);

    internal static string ReadSelectedPassword(WifiNetwork network, Func<Guid,string,uint,string> readXml,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!network.HasPassword || network.IsOpen || network.InterfaceId == Guid.Empty || network.ProfileName.Length == 0)
            throw new InvalidOperationException("所选网络没有可请求的共享密钥。");

        // WlanGetProfile addresses exactly one interface and named profile. Do not
        // fall back to enumerating profiles or retry with encrypted data as a password.
        var root = XElement.Parse(readXml(network.InterfaceId, network.ProfileName, PlaintextKey));
        cancellationToken.ThrowIfCancellationRequested();
        var ns = root.Name.Namespace;
        var now = ParseProfileMetadata(root);
        if (!string.Equals(root.Element(ns + "name")?.Value, network.ProfileName, StringComparison.Ordinal)
            || now.Ssid != network.Ssid || now.Authentication != network.Authentication || now.Cipher != network.Cipher)
            throw new InvalidOperationException("网络配置已变化，请刷新后重试。");

        var key = root.Element(ns + "MSM")?.Element(ns + "security")?.Element(ns + "sharedKey");
        // A service may deny plaintext but return a protected key. Never display it.
        if (!string.Equals(key?.Element(ns + "protected")?.Value, "false", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("无法读取明文共享密钥。");
        var password = key?.Element(ns + "keyMaterial")?.Value;
        if (string.IsNullOrEmpty(password)) throw new InvalidOperationException("未找到可读的共享密钥。");
        cancellationToken.ThrowIfCancellationRequested();
        return password;
    }

    internal static WifiNetwork ParseProfile(string xml) => ParseProfileMetadata(XElement.Parse(xml));

    private static WifiNetwork ParseProfileMetadata(XElement root)
    {
        var ns = root.Name.Namespace;
        var security = root.Element(ns + "MSM")?.Element(ns + "security");
        var auth = security?.Element(ns + "authEncryption");
        var material = security?.Element(ns + "sharedKey")?.Element(ns + "keyMaterial");
        return new WifiNetwork
        {
            Ssid = root.Element(ns + "SSIDConfig")?.Element(ns + "SSID")?.Element(ns + "name")?.Value
                ?? root.Element(ns + "name")?.Value ?? "",
            Authentication = auth?.Element(ns + "authentication")?.Value ?? "未知",
            Cipher = auth?.Element(ns + "encryption")?.Value ?? "未知",
            // Indicates that a shared key exists, not that the user has permission to read it.
            HasPassword = material?.Nodes().Any(node => node is XText text && text.Value.Length > 0) == true,
            AutoConnect = root.Element(ns + "connectionMode")?.Value == "auto",
            Hidden = root.Element(ns + "SSIDConfig")?.Element(ns + "nonBroadcast")?.Value == "true"
        };
    }

    private static void Check(uint error)
    {
        if (error != 0) throw new Win32Exception((int)error);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct InterfaceInfo
    {
        public Guid Id;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Description;
        public int State;
    }
    [DllImport("wlanapi.dll")] private static extern uint WlanOpenHandle(uint version, IntPtr reserved, out uint negotiated, out IntPtr handle);
    [DllImport("wlanapi.dll")] private static extern uint WlanCloseHandle(IntPtr handle, IntPtr reserved);
    [DllImport("wlanapi.dll")] private static extern uint WlanEnumInterfaces(IntPtr handle, IntPtr reserved, out IntPtr list);
    [DllImport("wlanapi.dll")] private static extern uint WlanGetProfileList(IntPtr handle, ref Guid id, IntPtr reserved, out IntPtr list);
    [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)] private static extern uint WlanGetProfile(IntPtr handle, ref Guid id, string name, IntPtr reserved, out IntPtr xml, ref uint flags, out uint access);
    [DllImport("wlanapi.dll")] private static extern uint WlanQueryInterface(IntPtr handle, ref Guid id, int opcode, IntPtr reserved, out uint size, out IntPtr data, out int type);
    [DllImport("wlanapi.dll")] private static extern void WlanFreeMemory(IntPtr memory);
}

public sealed class WifiNetwork
{
    public string Ssid { get; set; } = "";
    public string ProfileName { get; set; } = "";
    public string Adapter { get; set; } = "";
    internal Guid InterfaceId { get; set; }
    public bool HasPassword { get; set; }
    public string Authentication { get; set; } = "";
    public string Cipher { get; set; } = "";
    public bool IsConnected { get; set; }
    public bool AutoConnect { get; set; }
    public bool Hidden { get; set; }
    public bool IsOpen => Authentication.Equals("open", StringComparison.OrdinalIgnoreCase) && Cipher.Equals("none", StringComparison.OrdinalIgnoreCase);
    public override string ToString() => $"{Ssid}，{Status}，{SecurityLabel}";
    public string Status => IsConnected ? "已连接" : "已保存";
    public string SecurityLabel => IsOpen ? "开放网络 · 无需密码" : Authentication + (HasPassword ? " · 已保存共享密钥" : " · 无已知共享密钥");
    public bool CanShare => IsOpen || (HasPassword && (Authentication.StartsWith("WPA", StringComparison.OrdinalIgnoreCase) || Authentication.Equals("shared", StringComparison.OrdinalIgnoreCase)) && !Authentication.Contains("SAE", StringComparison.OrdinalIgnoreCase));
    internal string QrPayload(string? password = null)
    {
        if (!CanShare || (!IsOpen && string.IsNullOrEmpty(password)))
            throw new InvalidOperationException("此网络没有可用于通用 WiFi 二维码的密钥。");
        static string Escape(string value) => value.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace(":", "\\:").Replace("\"", "\\\"");
        var type = IsOpen ? "nopass" : Authentication.Equals("shared", StringComparison.OrdinalIgnoreCase) ? "WEP" : "WPA";
        return $"WIFI:T:{type};S:{Escape(Ssid)};P:{Escape(IsOpen ? "" : password!)};H:{Hidden.ToString().ToLowerInvariant()};;";
    }
}


// UI-thread request lifetime. Pending reads become invalid on selection, hide,
// close, refresh or another explicit action; a stale completion cannot publish.
internal sealed class WifiSecretRequests
{
    private CancellationTokenSource? _source;
    internal CancellationToken Begin()
    {
        Cancel();
        _source = new CancellationTokenSource();
        return _source.Token;
    }

    internal bool IsCurrent(CancellationToken token) =>
        _source is not null && token == _source.Token && !token.IsCancellationRequested;

    internal void Cancel()
    {
        var previous = _source;
        _source = null;
        if (previous is null) return;
        previous.Cancel();
        previous.Dispose();
    }
}
