using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.UI.Dispatching;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private static int _stackWarmScheduled,_stackAnimationUsed;
    private static void MarkStackAnimationUsed()=>Volatile.Write(ref _stackAnimationUsed,1);

    private void ScheduleStackWarmup()
    {
        if(!RuntimeFeature.IsDynamicCodeSupported || Volatile.Read(ref _stackAnimationUsed)!=0 ||
            Interlocked.Exchange(ref _stackWarmScheduled,1)!=0)return;
        // Only a machine with a real stack opts into this. Yield until the UI
        // has become responsive, then compile the few measured animation
        // paths on a worker, not by constructing invisible XAML controls.
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low,()=>
        {
            _=Task.Run(async()=>
            {
                await Task.Delay(1500).ConfigureAwait(false);
                if(_closing || Volatile.Read(ref _stackAnimationUsed)!=0)return;
                const BindingFlags flags=BindingFlags.Static|BindingFlags.Instance|
                    BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly;
                foreach(var type in new[]{typeof(ComputerPage),typeof(FanCutout),typeof(StackFaceRegion)})
                    foreach(var method in type.GetMethods(flags))
                    {
                        if(Volatile.Read(ref _stackAnimationUsed)!=0 || _closing)return;
                        if(method.IsAbstract || method.ContainsGenericParameters ||
                            type==typeof(ComputerPage) && !method.Name.Contains("ArrangeFan",StringComparison.Ordinal) &&
                            !method.Name.Contains("SlideCard",StringComparison.Ordinal))continue;
                        try{RuntimeHelpers.PrepareMethod(method.MethodHandle);}
                        catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
                    }
            });
        });
    }
}
