using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;

namespace TubaWinUi3.Services;

/// <summary>Durable authorization of the explicitly confirmed executable, never a window, PID, or wallpaper path.</summary>
internal sealed record LiveWallpaperRememberedSource(int Version,string Provider,string ExecutablePath,string IdentityKind,string IdentitySha256)
{
    private const string WallpaperEngine="WallpaperEngine.Video";
    internal const string SettingKey="Computer.LiveRefractionProviderAuthorization.v1";
    internal enum LocateKind { NoAuthorization, Missing, Changed, Ambiguous, Found }
    internal readonly record struct LocateResult(LocateKind Kind,LiveWallpaperSource? Source);

    private static string? ProviderFor(LiveWallpaperSource source)
    {
        if(source.ClassName=="WPEVideoWallpaper")return WallpaperEngine;
#if LIVE_WALLPAPER_PROBE
        if(source.ClassName.StartsWith("TubaGpuSource-",StringComparison.Ordinal)&&source.ClassName.Length==46)return "Probe.GpuLayeredSource";
#endif
        return null;
    }
    private static bool KnownProvider(string provider)=>provider==WallpaperEngine
#if LIVE_WALLPAPER_PROBE
        ||provider=="Probe.GpuLayeredSource"
#endif
        ;
    private static bool ValidExecutable(string provider,string path)
    {
        if(path.Length is <4 or >1024||!Path.IsPathFullyQualified(path)||path[1]!=':'||path[2]!='\\')return false;
        string name=Path.GetFileName(path);
        if(provider==WallpaperEngine)return name.Equals("wallpaper64.exe",StringComparison.OrdinalIgnoreCase)||name.Equals("wallpaper32.exe",StringComparison.OrdinalIgnoreCase);
#if LIVE_WALLPAPER_PROBE
        if(provider=="Probe.GpuLayeredSource")return name.Equals("GpuLayeredSource.exe",StringComparison.OrdinalIgnoreCase);
#endif
        return false;
    }
    internal static LiveWallpaperRememberedSource? Parse(string? text)
    {
        if(string.IsNullOrEmpty(text)||text.Length>4096)return null;
        try
        {
            using var json=JsonDocument.Parse(text);
            if(json.RootElement.ValueKind!=JsonValueKind.Object)return null;
            var fields=new HashSet<string>(new[]{"Version","Provider","ExecutablePath","IdentityKind","IdentitySha256"},StringComparer.Ordinal);
            foreach(var field in json.RootElement.EnumerateObject())if(!fields.Remove(field.Name))return null;
            if(fields.Count!=0)return null;
            var value=JsonSerializer.Deserialize<LiveWallpaperRememberedSource>(text);
            if(value is null||value.Version!=1||!KnownProvider(value.Provider)||
                !ValidExecutable(value.Provider,value.ExecutablePath)||!Path.GetFullPath(value.ExecutablePath).Equals(value.ExecutablePath,StringComparison.OrdinalIgnoreCase)||
                value.IdentityKind is not ("AuthenticodeLeafSha256" or "ExactExecutableSha256")||
                value.IdentitySha256.Length!=64||!value.IdentitySha256.All(Uri.IsHexDigit))return null;
            return value;
        }
        catch{return null;}
    }
    internal string Serialize()=>JsonSerializer.Serialize(this);
    private bool SameIdentity(LiveWallpaperRememberedSource other)=>
        Provider==other.Provider&&ExecutablePath.Equals(other.ExecutablePath,StringComparison.OrdinalIgnoreCase)&&
        IdentityKind==other.IdentityKind&&IdentitySha256.Equals(other.IdentitySha256,StringComparison.OrdinalIgnoreCase);

    // Read executable metadata only on an explicit authorization or a visible-mode5 restoration worker.
    // No process command line, media pathname, window title, captured data or HWND is persisted.
    internal static LiveWallpaperRememberedSource? Identify(LiveWallpaperSource source)
    {
        try
        {
            if(!LiveWallpaperSource.TryValidate(source)||ProviderFor(source) is not{} provider)return null;
            using var process=Process.GetProcessById(source.ProcessId);
            if(process.StartTime.ToUniversalTime().Ticks!=source.StartTimeUtcTicks||process.MainModule?.FileName is not{} path)return null;
            // Keep the executable open without sharing write/delete, so validation and identity
            // refer to the same file rather than a replaceable path. Local fixed paths only.
            using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,64*1024,FileOptions.SequentialScan);
            string? canonical=FinalPath(stream.SafeFileHandle);
            if(canonical==null||!ValidExecutable(provider,canonical)||stream.Length<=0||stream.Length>512L*1024*1024)return null;
            string kind;string digest;
            if(VerifiedSigner(canonical,stream.SafeFileHandle) is{} signer)
            {kind="AuthenticodeLeafSha256";digest=signer;}
            else
            {
                // Some Wallpaper Engine renderer builds lack stable Authenticode signing,
                // and offline revocation may also prevent a trust verdict. Never infer issuer
                // trust from an embedded certificate alone: pin the exact executable bytes.
                // In this case a binary update requires explicit re-authorization.
                kind="ExactExecutableSha256";stream.Position=0;digest=Convert.ToHexString(SHA256.HashData(stream));
            }
            if(!LiveWallpaperSource.TryValidate(source))return null;
            return new(1,provider,canonical,kind,digest);
        }
        catch{return null;}
    }

    internal static LocateResult Locate(string? serialized)
    {
        LiveWallpaperRememberedSource? remembered=Parse(serialized);
        if(remembered==null)return new(LocateKind.NoAuthorization,null);
        IReadOnlyList<LiveWallpaperSource> candidates=LiveWallpaperSource.Discover();
        var matches=new List<LiveWallpaperSource>();
        bool providerPresent=false;
        foreach(var source in candidates)
        {
            if(ProviderFor(source)!=remembered.Provider)continue;
            providerPresent=true;
            var actual=Identify(source);
            if(actual!=null&&remembered.SameIdentity(actual)&&LiveWallpaperSource.TryValidate(source))
            {matches.Add(source);if(matches.Count>1)return new(LocateKind.Ambiguous,null);}
        }
        return matches.Count==1?new(LocateKind.Found,matches[0]):new(providerPresent?LocateKind.Changed:LocateKind.Missing,null);
    }

    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,EntryPoint="GetFinalPathNameByHandleW")]
    private static extern uint GetFinalPathNameByHandle(SafeFileHandle handle,StringBuilder path,uint size,uint flags);
    private static string? FinalPath(SafeFileHandle handle)
    {
        var buffer=new StringBuilder(1024);
        uint length=GetFinalPathNameByHandle(handle,buffer,(uint)buffer.Capacity,0);
        if(length==0||length>=buffer.Capacity)return null;
        string value=buffer.ToString();
        if(value.StartsWith("\\\\?\\UNC\\",StringComparison.OrdinalIgnoreCase))return null;
        if(value.StartsWith("\\\\?\\",StringComparison.Ordinal))value=value[4..];
        return Path.GetFullPath(value);
    }
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    private struct TrustFile
    {
        internal uint Size;
        [MarshalAs(UnmanagedType.LPWStr)] internal string Path;
        internal nint File,KnownSubject;
    }
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    private struct TrustData
    {
        internal uint Size;internal nint PolicyCallback,SipClient;
        internal uint UiChoice,RevocationChecks,UnionChoice;
        internal nint FileInfo;
        internal uint StateAction;internal nint StateData,UrlReference;
        internal uint ProvFlags,UiContext;
        internal nint SignatureSettings;
    }
    [DllImport("wintrust.dll",ExactSpelling=true)]
    private static extern int WinVerifyTrust(nint hwnd,in Guid action,ref TrustData data);
    [DllImport("wintrust.dll",ExactSpelling=true)] private static extern nint WTHelperProvDataFromStateData(nint stateData);
    [DllImport("wintrust.dll",ExactSpelling=true)] private static extern nint WTHelperGetProvSignerFromChain(nint provider,uint index,int counterSigner,uint counterSignerIndex);
    [DllImport("wintrust.dll",ExactSpelling=true)] private static extern nint WTHelperGetProvCertFromChain(nint signer,uint index);
    [StructLayout(LayoutKind.Sequential)] private struct ProviderCertPrefix{internal uint Size;internal nint CertContext;}
    [StructLayout(LayoutKind.Sequential)] private struct CertificatePrefix{internal uint Encoding;internal nint Encoded;internal uint Length;}
    private static string? VerifiedSigner(string path,SafeFileHandle handle)
    {
        nint fileInfo=0;bool built=false;
        Guid policy=new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");TrustData data=default;
        try
        {
            var info=new TrustFile{Size=(uint)Marshal.SizeOf<TrustFile>(),Path=path,File=handle.DangerousGetHandle()};
            fileInfo=Marshal.AllocHGlobal(Marshal.SizeOf<TrustFile>());Marshal.StructureToPtr(info,fileInfo,false);built=true;
            // No UI or network. A successful Windows Authenticode verdict permits a provider
            // update under the same verified signer. Pin exact bytes if offline trust cannot
            // be established. Use the cert from the *verified* provider chain, not an arbitrary
            // embedded certificate that could belong to an unverified secondary signature.
            data=new TrustData{Size=(uint)Marshal.SizeOf<TrustData>(),UiChoice=2,RevocationChecks=1,
                UnionChoice=1,FileInfo=fileInfo,StateAction=1,ProvFlags=0x1000|0x80};
            if(WinVerifyTrust(-1,in policy,ref data)!=0||data.StateData==0)return null;
            nint provider=WTHelperProvDataFromStateData(data.StateData);
            if(provider==0)return null;
            nint signer=WTHelperGetProvSignerFromChain(provider,0,0,0);
            if(signer==0)return null;
            nint cert=WTHelperGetProvCertFromChain(signer,0);
            if(cert==0)return null;
            nint context=Marshal.PtrToStructure<ProviderCertPrefix>(cert).CertContext;
            if(context==0)return null;
            var encoded=Marshal.PtrToStructure<CertificatePrefix>(context);
            if(encoded.Encoded==0||encoded.Length is 0 or >1_048_576)return null;
            byte[] bytes=new byte[encoded.Length];Marshal.Copy(encoded.Encoded,bytes,0,bytes.Length);
            return Convert.ToHexString(SHA256.HashData(bytes));
        }
        catch{return null;}
        finally
        {
            if(data.StateData!=0){data.StateAction=2;_ = WinVerifyTrust(-1,in policy,ref data);}
            if(fileInfo!=0){if(built)Marshal.DestroyStructure<TrustFile>(fileInfo);Marshal.FreeHGlobal(fileInfo);}
        }
    }
}