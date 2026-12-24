using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

public class WifiPasswordTests
{
    private static string Profile(string auth, string cipher, string key = "", bool protect = false) => $"""
        <WLANProfile xmlns="http://www.microsoft.com/networking/WLAN/profile/v1">
          <name>配置文件</name><SSIDConfig><SSID><name>中文 WiFi</name></SSID><nonBroadcast>true</nonBroadcast></SSIDConfig>
          <connectionMode>auto</connectionMode><MSM><security><authEncryption><authentication>{auth}</authentication><encryption>{cipher}</encryption></authEncryption>
          <sharedKey><protected>{protect.ToString().ToLowerInvariant()}</protected><keyMaterial>{key}</keyMaterial></sharedKey>
          </security></MSM>
        </WLANProfile>
        """;

    [Fact] public void ReadsChineseProfileAndConnectionPreferences()
    {
        var n = WifiPasswordService.ParseProfile(Profile("WPA2PSK", "AES", "a&amp;b:;"));
        Assert.Equal("中文 WiFi", n.Ssid);
        Assert.Null(typeof(WifiNetwork).GetProperty("Password"));
        Assert.True(n.HasPassword);
        Assert.True(n.Hidden);
        Assert.True(n.AutoConnect);
        Assert.False(n.IsOpen);
    }
    [Fact] public void ProtectedKeyIsNeverDisplayedAsPassword()
    {
        var n = WifiPasswordService.ParseProfile(Profile("WPA2PSK", "AES", "encrypted", true));
        Assert.True(n.HasPassword); // existence, never a decrypted value
        Assert.False(n.IsOpen);
        Assert.True(n.CanShare); // subject to explicit successful read
        Assert.Throws<InvalidOperationException>(() => n.QrPayload());
        Assert.Throws<InvalidOperationException>(() => WifiPasswordService.ReadSelectedPassword(
            Metadata(Profile("WPA2PSK", "AES", "encrypted", true)),
            (_,_,_) => Profile("WPA2PSK", "AES", "encrypted", true)));
    }
    [Fact] public void EnterpriseWithoutKeyIsNotOpen()
    {
        var n = WifiPasswordService.ParseProfile(Profile("WPA2", "AES"));
        Assert.False(n.IsOpen);
        Assert.False(n.CanShare);
    }
    [Fact] public void OpenNetworkSharesWithoutKey()
    {
        var n = WifiPasswordService.ParseProfile(Profile("open", "none"));
        Assert.True(n.IsOpen);
        Assert.Equal("WIFI:T:nopass;S:中文 WiFi;P:;H:true;;", n.QrPayload());
    }
    [Fact] public void QrEscapesReservedCharacters()
    {
        var n = new WifiNetwork { Ssid = "a;b,c:d\\e\"f", HasPassword = true, Authentication = "WPA2PSK" };
        Assert.Equal("WIFI:T:WPA;S:a\\;b\\,c\\:d\\\\e\\\"f;P:p\\;\\\\;H:false;;", n.QrPayload("p;\\"));
    }
    [Fact] public void SaeDoesNotProduceIncompatibleWpaQr()
    {
        var n = WifiPasswordService.ParseProfile(Profile("WPA3SAE", "AES", "password"));
        Assert.False(n.CanShare);
        Assert.Throws<InvalidOperationException>(() => n.QrPayload("password"));
    }

    private static Guid AdapterId => new("0f95074a-494c-4bf0-af9b-f19d87829209");
    private static WifiNetwork Metadata(string xml) =>
        WifiPasswordService.ReadMetadata(AdapterId, "配置文件", "self-created adapter", false, (id, name, flags) =>
        {
            Assert.Equal(AdapterId,id);
            Assert.Equal("配置文件",name);
            Assert.Equal(0u,flags);
            return xml;
        });

    [Fact]
    public void MetadataRequestsNeverReadPlaintextAndSelectionTargetsExactlyOneAdapterProfile()
    {
        int reads = 0;
        string xml = Profile("WPA2PSK", "AES", "ciphertext", protect:true);
        var first = Metadata(xml);
        var second = WifiPasswordService.ReadMetadata(Guid.NewGuid(), "另一配置", "second", false,
            (_, _, flags) => { Assert.Equal(0u,flags); return xml; });
        Assert.Equal(first.Ssid, second.Ssid);
        Assert.NotEqual(first.InterfaceId, second.InterfaceId);
        Assert.Equal("mock-selected-only", WifiPasswordService.ReadSelectedPassword(first, (id, name, flags) =>
        {
            reads++;
            Assert.Equal(AdapterId,id);
            Assert.Equal("配置文件",name);
            Assert.Equal(4u,flags);
            return Profile("WPA2PSK","AES","mock-selected-only");
        }));
        Assert.Equal(1,reads);
    }

    [Fact]
    public void CancellationPreventsReadAndRejectsLateSecret()
    {
        var network = Metadata(Profile("WPA2PSK","AES","protected",true));
        using var cts = new CancellationTokenSource();
        var cancelled = cts.Token;
        Assert.Throws<OperationCanceledException>(() => WifiPasswordService.ReadSelectedPassword(network,
            (_,_,_) => { cts.Cancel(); return Profile("WPA2PSK","AES","mock-stale"); }, cancelled));
        int reads = 0;
        Assert.Throws<OperationCanceledException>(() => WifiPasswordService.ReadSelectedPassword(network,
            (_,_,_) => { reads++; return ""; }, cancelled));
        Assert.Equal(0,reads);
    }

    [Fact]
    public void ChangedProfileAndPermissionFailureNeverReturnASecretOrFallback()
    {
        var network = Metadata(Profile("WPA2PSK","AES","protected",true));
        Assert.Throws<InvalidOperationException>(() => WifiPasswordService.ReadSelectedPassword(network,
            (_,_,_) => Profile("WPA2PSK","AES","mock-other").Replace("中文 WiFi","changed")));
        int reads = 0;
        Assert.Throws<System.ComponentModel.Win32Exception>(() => WifiPasswordService.ReadSelectedPassword(network,
            (_,_,flags) => { reads++; Assert.Equal(4u,flags); throw new System.ComponentModel.Win32Exception(5); }));
        Assert.Equal(1,reads);
    }

    [Fact]
    public void OpenAndNoKeyProfilesCannotTriggerPlaintextRequests()
    {
        foreach(var network in new[] { Metadata(Profile("open","none")), Metadata(Profile("WPA2","AES")) })
            Assert.Throws<InvalidOperationException>(() => WifiPasswordService.ReadSelectedPassword(network,
                (_,_,_) => throw new Exception("must not read")));
    }

    [Fact]
    public void NewActionHideCloseAndReopenRejectAllOldRequests()
    {
        var gate = new WifiSecretRequests();
        var first = gate.Begin();
        Assert.True(gate.IsCurrent(first));
        var second = gate.Begin();
        Assert.True(first.IsCancellationRequested);
        Assert.False(gate.IsCurrent(first));
        Assert.True(gate.IsCurrent(second));
        gate.Cancel();
        Assert.True(second.IsCancellationRequested);
        Assert.False(gate.IsCurrent(second));
        var third = gate.Begin();
        Assert.False(gate.IsCurrent(first));
        Assert.False(gate.IsCurrent(second));
        Assert.True(gate.IsCurrent(third));
        gate.Cancel();
    }
}
