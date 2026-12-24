using System.Runtime.CompilerServices;
using Microsoft.UI.Dispatching;

namespace TubaWinUi3.Services;

/// <summary>One sleeping timer and at most one native sampling worker per UI dispatcher.</summary>
internal sealed class GlassContrastScheduler
{
    private const int BatchLimit=6;
    private static readonly ConditionalWeakTable<DispatcherQueue,GlassContrastScheduler> Shared=new();
    private readonly DispatcherQueueTimer timer;
    private readonly Func<GlassContrastNative.Request[],double?[]> readBatch;
    private readonly List<Subscription> entries=[];
    private long wakeAt=long.MaxValue;
    private bool busy;
    internal bool Sleeping=>!busy&&!timer.IsRunning;

    internal GlassContrastScheduler(DispatcherQueue queue,Func<GlassContrastNative.Request[],double?[]> readBatch)
    {
        this.readBatch=readBatch;
        timer=queue.CreateTimer();timer.IsRepeating=false;timer.Tick+=(_,_)=>Tick();
    }
    internal static Subscription Subscribe(DispatcherQueue queue,Func<bool> eligible,
        Func<GlassContrastNative.Request?> prepare,Action<bool?> apply,GlassContrastMemory? memory=null)
    {
        var scheduler=Shared.GetValue(queue,static q=>new(q,GlassContrastNative.ReadBatch));
        return scheduler.Attach(eligible,prepare,apply,memory);
    }
    internal Subscription Attach(Func<bool> eligible,Func<GlassContrastNative.Request?> prepare,Action<bool?> apply,
        GlassContrastMemory? memory=null)
    {
        var entry=new Subscription(this,eligible,prepare,apply,memory);
        entries.Add(entry);entry.RequestSoon();
        return entry;
    }

    internal sealed class Subscription : IDisposable
    {
        private GlassContrastScheduler? parent;
        internal readonly Func<bool> Eligible;
        internal readonly Func<GlassContrastNative.Request?> Prepare;
        internal readonly Action<bool?> Apply;
        internal readonly GlassContrastPolicy Policy;
        internal long Due=long.MaxValue;
        internal int Version;
        internal bool InitialRetryAvailable=true;
        internal bool Active=>parent!=null;
        internal Subscription(GlassContrastScheduler owner,Func<bool> eligible,Func<GlassContrastNative.Request?> prepare,Action<bool?> apply,GlassContrastMemory? memory)
        {parent=owner;Eligible=eligible;Prepare=prepare;Apply=apply;Policy=new(memory);}
        internal void Suspend()
        {
            if(parent==null||Due==long.MaxValue)return;
            Version++;Policy.CancelConfirmation();Due=long.MaxValue;parent.Arm();
        }
        internal void RequestSoon()
        {
            if(parent==null)return;
            // No new timer for each resize event. An already-earlier wake may run,
            // observe this later deadline, and go straight back to sleep.
            Version++;Policy.CancelConfirmation();Due=Environment.TickCount64+GlassContrastPolicy.SettleMs;
            parent.Arm();
        }
        public void Dispose()
        {
            if(parent is not {} owner)return;
            Version++;parent=null;owner.entries.Remove(this);owner.Arm();
        }
        internal void Deliver(double? result)
        {
            var decision=Policy.Observe(result);
            bool retry=result==null&&InitialRetryAvailable;
            InitialRetryAvailable=false;
            Due=Environment.TickCount64+(decision.Confirm||retry?GlassContrastPolicy.ConfirmationMs:GlassContrastPolicy.StationaryMs);
            Apply(decision.WhiteText);
        }
    }

    private void Arm()
    {
        if(entries.Count==0)
        {
            timer.Stop();wakeAt=long.MaxValue;return;
        }
        if(busy)return;
        long due=entries.Min(e=>e.Due);
        if(due==long.MaxValue){timer.Stop();wakeAt=long.MaxValue;return;}
        if(wakeAt<=due&&timer.IsRunning)return;
        timer.Stop();wakeAt=due;
        timer.Interval=TimeSpan.FromMilliseconds(Math.Max(15,due-Environment.TickCount64));timer.Start();
    }
    private async void Tick()
    {
        timer.Stop();wakeAt=long.MaxValue;
        if(busy||entries.Count==0)return;
        busy=true;
        try
        {
            long now=Environment.TickCount64;
            var batch=new List<(Subscription Entry,int Version,int MemoryRevision,GlassContrastNative.Request Request)>(BatchLimit);
            foreach(var entry in entries.Where(e=>e.Due<=now).OrderBy(e=>e.Due).ToArray())
            {
                if(!entry.Active)continue;
                entry.Due=now+GlassContrastPolicy.StationaryMs;
                // Drag/resize/stack animation: keep last readable theme, do not
                // sample or spin a retry timer. End-of-motion explicitly nudges it.
                if(!entry.Eligible()){entry.Suspend();continue;}
                var plan=entry.Prepare();
                if(plan==null){entry.Deliver(null);continue;}
                batch.Add((entry,entry.Version,entry.Policy.Memory.Revision,plan));
                if(batch.Count==BatchLimit)break;
            }
            if(batch.Count==0)return;
            var requests=batch.Select(x=>x.Request).ToArray();
            var results=await Task.Run(()=>readBatch(requests));
            for(int i=0;i<batch.Count;i++)
            {
                var (entry,version,revision,request)=batch[i];
                // Epoch+geometry validation prevents a late worker switching a
                // closed, reparented, dragged or since-replaced widget's theme.
                if(!entry.Active||version!=entry.Version||revision!=entry.Policy.Memory.Revision)continue;
                if(!entry.Eligible()){entry.Suspend();continue;}
                if(!request.SameGeometry(entry.Prepare()))continue;
                entry.Deliver(results[i]);
            }
        }
        catch(Exception ex){System.Diagnostics.Debug.WriteLine("[GlassContrast] "+ex.GetType().Name);}
        finally{busy=false;Arm();}
    }
}
