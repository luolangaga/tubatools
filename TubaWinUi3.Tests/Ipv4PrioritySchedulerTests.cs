using System.Net;
using System.Net.NetworkInformation;
using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

public class Ipv4PrioritySchedulerTests
{
    private readonly Guid _a=Guid.Parse("46bb050c-11fc-4df8-91bb-efe99c6cc150"),_b=Guid.Parse("23d410e2-ac6f-4d44-ac11-87db6d9a504c");
    private sealed class FakeBackend : IIpv4MetricBackend
    {
        public Dictionary<Guid,Ipv4MetricState> Values=[];
        public Guid? IgnoreWrite,FailRead;
        public int Writes;
        public Ipv4MetricState Read(Guid id)=>id==FailRead?throw new IOException("adapter removed"):Values[id];
        public Ipv4MetricState Set(Guid id,Ipv4MetricState desired)
        {
            Writes++;if(id!=IgnoreWrite)Values[id]=desired.Automatic?new(true,42):desired;
            return Read(id);
        }
    }
    private AdapterInfo Adapter(Guid id,int index)=>new(){Id=id.ToString("B"),Index=index,Name=$"test-{index}",Speed=100_000_000,Status=OperationalStatus.Up,Addresses=[IPAddress.Parse("192.0.2.2")],Gateways=[IPAddress.Parse("192.0.2.1")]};
    private static AdapterStats Stats(int index)=>new(){Index=index,SpeedDownload=index==1?5_000_000:1000};
    private FakeBackend Backend()=>new(){Values=new(){[_a]=new(false,37),[_b]=new(true,25)}};
    [Fact] public void SingleAdapterOrMissingMeasurementsDoesNotCreateNewWrites()
    {
        var b=Backend();var store=new NetworkChangeJournalTests.MemoryBackup();var sut=new Ipv4PriorityScheduler(b,store);
        Assert.True(sut.Apply([Adapter(_a,1)],Stats).Success);Assert.True(sut.Apply([Adapter(_a,1),Adapter(_b,2)],_=>null).Success);Assert.Equal(0,b.Writes);Assert.Empty(store.Records);
    }
    [Fact] public void VerifiedPriorityAndRestorationPreserveManualValueAndOriginalAutomaticMode()
    {
        var b=Backend();var store=new NetworkChangeJournalTests.MemoryBackup();var sut=new Ipv4PriorityScheduler(b,store);
        var r=sut.Apply([Adapter(_a,1),Adapter(_b,2)],Stats);Assert.True(r.Success);Assert.Equal(2,r.Entries.Count);Assert.Equal(new(false,20),b.Values[_a]);Assert.Equal(new(false,10),b.Values[_b]);
        int writes=b.Writes;Assert.True(sut.Apply([Adapter(_a,1),Adapter(_b,2)],Stats).Success);Assert.Equal(writes,b.Writes);
        Assert.True(sut.Restore().Success);Assert.Equal(new(false,37),b.Values[_a]);Assert.True(b.Values[_b].Automatic);Assert.Empty(store.Records);
    }
    [Fact] public void BackendMismatchReportedInsteadOfSuccess()
    {
        var b=Backend();b.IgnoreWrite=_a;var store=new NetworkChangeJournalTests.MemoryBackup();var sut=new Ipv4PriorityScheduler(b,store);
        var r=sut.Apply([Adapter(_a,1),Adapter(_b,2)],Stats);Assert.False(r.Success);Assert.NotEmpty(r.Errors);Assert.Equal(37,r.Entries.Single(e=>e.Index==1).Metric);Assert.Equal(2,store.Records.Count);
        b.IgnoreWrite=null;Assert.True(sut.Restore().Success);Assert.Empty(store.Records);
    }
    [Fact] public void DisappearedAdapterRetainsOnlyUnrestoredRecord()
    {
        var b=Backend();var store=new NetworkChangeJournalTests.MemoryBackup();var sut=new Ipv4PriorityScheduler(b,store);
        Assert.True(sut.Apply([Adapter(_a,1),Adapter(_b,2)],Stats).Success);b.FailRead=_a;Assert.False(sut.Restore().Success);Assert.Equal(_a.ToString("D"),Assert.Single(store.Records).Target.Key);Assert.True(b.Values[_b].Automatic);
        b.FailRead=null;Assert.True(sut.Restore().Success);Assert.Empty(store.Records);
    }
    [Fact] public void GeneratedCommandIsGuidAndIPv4ScopedAndParseRequiresEvidence()
    {
        string script=WindowsIpv4MetricBackend.BuildScript(_a,new(false,21));Assert.Contains(_a.ToString("D"),script);Assert.Contains("-AddressFamily IPv4",script);Assert.Contains("-InterfaceMetric 21",script);Assert.DoesNotContain("IPv6",script);Assert.DoesNotContain("Remove-NetRoute",script);
        Assert.Equal(new Ipv4MetricState(false,21),WindowsIpv4MetricBackend.ParseOutput("TUBA_IPV4_METRIC|Disabled|21"));Assert.Throws<InvalidOperationException>(()=>WindowsIpv4MetricBackend.ParseOutput("disabled"));Assert.Throws<InvalidOperationException>(()=>WindowsIpv4MetricBackend.ParseOutput("TUBA_IPV4_METRIC|Disabled|21\nTUBA_IPV4_METRIC|Enabled|8"));
    }
}
