using Microsoft.Win32;
using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

public class NetworkChangeJournalTests
{
    internal sealed class MemoryBackup : INetworkBackupStore
    {
        public List<NetworkBackup> Records = [];
        public bool FailSave;
        public List<NetworkBackup> Load() => [..Records];
        public void Save(IReadOnlyCollection<NetworkBackup> records)
        {
            if (FailSave) throw new IOException("disk full");
            Records = [..records];
        }
    }
    private sealed class FakeAccess : INetworkSettingAccess
    {
        public readonly Dictionary<NetworkSettingAddress,NetworkSettingValue> Values = [];
        public NetworkSettingAddress? FailRead, FailWrite, IgnoreWrite;
        public int Writes;
        public NetworkSettingValue Read(NetworkSettingAddress a) => a == FailRead ? throw new IOException("unavailable") : Values.GetValueOrDefault(a,NetworkSettingValue.Missing);
        public void Write(NetworkSettingAddress a, NetworkSettingValue v)
        {
            Writes++;
            if (a == FailWrite) throw new IOException("access denied");
            if (a != IgnoreWrite) Values[a]=v;
        }
    }
    private static readonly NetworkSettingAddress A = new("nagle", "adapter-A", "ack"), B = new("nagle", "adapter-B", "ack");
    private static NetworkSettingValue D(uint n)=>NetworkRegistryValues.Dword(n);
    [Fact] public void MissingAndTypedExistingValuesRestoreExactly()
    {
        var x=new FakeAccess(); var store=new MemoryBackup(); var original=NetworkRegistryValues.Capture(RegistryValueKind.String,"custom");x.Values[A]=original;
        var sut=new NetworkChangeJournal(x,store);
        Assert.True(sut.Apply("nagle",[new(A,D(1)),new(B,D(2))]).Success);
        Assert.Equal(D(1),x.Values[A]);Assert.Equal(D(2),x.Values[B]);Assert.Equal(2,store.Records.Count);
        Assert.True(sut.Restore("nagle").Success);Assert.Equal(original,x.Values[A]);Assert.Equal(NetworkSettingValue.Missing,x.Values[B]);Assert.Empty(store.Records);
    }
    [Fact] public void DurableBackupFailurePreventsAllWrites()
    {
        var x=new FakeAccess();var store=new MemoryBackup{FailSave=true};var sut=new NetworkChangeJournal(x,store);
        Assert.Throws<IOException>(()=>sut.Apply("nagle",[new(A,D(1)),new(B,D(2))]));Assert.Equal(0,x.Writes);
    }
    [Fact] public void OneUnreadableAdapterPreventsAllWrites()
    {
        var x=new FakeAccess{FailRead=B};var store=new MemoryBackup();var sut=new NetworkChangeJournal(x,store);
        var r=sut.Apply("nagle",[new(A,D(1)),new(B,D(2))]);Assert.False(r.Success);Assert.Equal(0,x.Writes);Assert.Empty(store.Records);
    }
    [Fact] public void PartialWriteAndIgnoredWriteAreReportedAndRecoverable()
    {
        var x=new FakeAccess{IgnoreWrite=B};var store=new MemoryBackup();var sut=new NetworkChangeJournal(x,store);x.Values[A]=D(8);x.Values[B]=D(9);
        var r=sut.Apply("nagle",[new(A,D(1)),new(B,D(2))]);Assert.False(r.Success);Assert.Equal(1,r.Changed);Assert.Equal(2,store.Records.Count);
        x.IgnoreWrite=null;Assert.True(sut.Restore("nagle").Success);Assert.Equal(D(8),x.Values[A]);Assert.Equal(D(9),x.Values[B]);Assert.Empty(store.Records);
    }
    [Fact] public void RepeatApplyKeepsFirstOriginalAndUnownedChangesAreNotOverwritten()
    {
        var x=new FakeAccess();var store=new MemoryBackup();var sut=new NetworkChangeJournal(x,store);x.Values[A]=D(15);
        Assert.True(sut.Apply("nagle",[new(A,D(1))]).Success);Assert.True(sut.Apply("nagle",[new(A,D(2))]).Success);
        Assert.Equal(D(15),Assert.Single(store.Records).Original);
        x.Values[A]=D(77);int count=x.Writes;Assert.False(sut.Restore("nagle").Success);Assert.Equal(count,x.Writes);Assert.Equal(D(77),x.Values[A]);Assert.Single(store.Records);
        x.Values[A]=D(2);Assert.True(sut.Restore("nagle").Success);Assert.Equal(D(15),x.Values[A]);
    }
    [Fact] public void FailedRestorationDoesNotEraseBackup()
    {
        var x=new FakeAccess();var store=new MemoryBackup();var sut=new NetworkChangeJournal(x,store);x.Values[A]=D(10);
        Assert.True(sut.Apply("nagle",[new(A,D(1))]).Success);x.FailWrite=A;Assert.False(sut.Restore("nagle").Success);Assert.Single(store.Records);
        x.FailWrite=null;Assert.True(sut.Restore("nagle").Success);Assert.Equal(D(10),x.Values[A]);Assert.Empty(store.Records);
    }
    [Fact] public void NoBackupMeansNoRestoreWrites()
    {
        var x=new FakeAccess();var sut=new NetworkChangeJournal(x,new MemoryBackup());Assert.True(sut.Restore("nagle").Success);Assert.Equal(0,x.Writes);
    }
    [Theory]
    [InlineData("Receive-Side Scaling State : disabled", "chimney-offload", null)]
    [InlineData("Chimney Offload State : disabled\nReceive-Side Scaling State : enabled", "chimney-offload", "disabled")]
    [InlineData("Chimney Offload State : unknown", "chimney-offload", null)]
    [InlineData("Chimney Offload State : disabled\nChimney Offload State : enabled", "chimney-offload", null)]
    [InlineData("Chimney 卸载状态：已禁用", "chimney-offload", "disabled")]
    [InlineData("Receive Window Auto-Tuning Level : normal\nECN Capability : disabled", "tcp-autotuning", "normal")]
    [InlineData("Congestion Provider : cubic", "tcp-congestion", "cubic")]
    public void ReadsOnlyExactKnownTcpField(string output,string feature,string? expected)=>Assert.Equal(expected,NetworkTcpFields.Read(output,feature));
    [Fact] public void OriginalTypedValuesRoundTripWithoutRegistryAccess()
    {
        foreach(var (kind,data) in new (RegistryValueKind,object)[]{(RegistryValueKind.DWord,-1),(RegistryValueKind.QWord,long.MaxValue),(RegistryValueKind.String,"a"),(RegistryValueKind.ExpandString,"%TEMP%"),(RegistryValueKind.MultiString,new[]{"A","B"}),(RegistryValueKind.Binary,new byte[]{0,1,255})})
        {
            var snapshot=NetworkRegistryValues.Capture(kind,data);var unpacked=NetworkRegistryValues.Unpack(snapshot);Assert.Equal(kind,unpacked.Kind);Assert.Equal(snapshot,NetworkRegistryValues.Capture(unpacked.Kind,unpacked.Data));
        }
    }
}
