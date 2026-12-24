using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace TubaWinUi3.Services;

/// <summary>The only production UI that authorizes a session-only wallpaper source.</summary>
internal static class LiveWallpaperSourcePanel
{
    internal static StackPanel Create(Func<string,string> caption)
    {
        var panel=new StackPanel{Spacing=8};
        var service=LiveWallpaperCaptureService.Get(panel.DispatcherQueue);
        var hint=new TextBlock{Text=caption("LiveRefractionHint"),TextWrapping=TextWrapping.Wrap,Opacity=.82};
        var status=new TextBlock{TextWrapping=TextWrapping.Wrap};
        var find=new Button{Content=caption("LiveRefractionFind")};AutomationProperties.SetAutomationId(find,"LiveRefractionFindSource");
        var select=new ComboBox{Header=caption("LiveRefractionSource"),HorizontalAlignment=HorizontalAlignment.Stretch,IsEnabled=false};
        AutomationProperties.SetAutomationId(select,"LiveRefractionSourceSelector");
        var fps=new ComboBox{Header=caption("LiveRefractionRate"),HorizontalAlignment=HorizontalAlignment.Stretch,
            Items={caption("LiveRefractionRate10"),caption("LiveRefractionRate15")},SelectedIndex=service.Rate==15?1:0};
        AutomationProperties.SetAutomationId(fps,"LiveRefractionRateSelector");
        var confirm=new Button{Content=caption("LiveRefractionConfirm"),IsEnabled=false};AutomationProperties.SetAutomationId(confirm,"LiveRefractionConfirmSource");
        var stop=new Button{Content=caption("LiveRefractionStop")};AutomationProperties.SetAutomationId(stop,"LiveRefractionStopSource");
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,Spacing=8,Children={find,stop}};
        IReadOnlyList<LiveWallpaperSource> candidates=[];
        panel.Children.Add(hint);panel.Children.Add(status);panel.Children.Add(buttons);panel.Children.Add(select);panel.Children.Add(fps);panel.Children.Add(confirm);
        void Update()
        {
            string key=service.Status switch
            {LiveWallpaperCaptureService.State.NotSelected=>"LiveRefractionUnselected",LiveWallpaperCaptureService.State.WaitingVisible=>"LiveRefractionWaiting",LiveWallpaperCaptureService.State.Preparing=>"LiveRefractionPreparing",LiveWallpaperCaptureService.State.Active=>"LiveRefractionActive",LiveWallpaperCaptureService.State.SourceChanged=>"LiveRefractionSourceChanged",_=>"LiveRefractionUnavailable"};
            status.Text=caption(key)+(service.Selected is{} source?"\n"+source.DisplayName:"");
            stop.IsEnabled=service.Selected!=null;
            if(service.Selected==null&&service.Status is LiveWallpaperCaptureService.State.SourceChanged or LiveWallpaperCaptureService.State.Unavailable){candidates=[];select.Items.Clear();select.SelectedIndex=-1;select.IsEnabled=false;confirm.IsEnabled=false;}
        }
        panel.Loaded+=(_,_)=>{service.Changed+=Update;Update();};panel.Unloaded+=(_,_)=>service.Changed-=Update;
        select.SelectionChanged+=(_,_)=>confirm.IsEnabled=select.SelectedIndex>=0&&select.SelectedIndex<candidates.Count;
        find.Click+=async (_,_)=>
        {
            find.IsEnabled=false;confirm.IsEnabled=false;select.IsEnabled=false;select.Items.Clear();select.SelectedIndex=-1;
            try
            {
                // Window class/PID and physical bounds only. Finding a source never captures it.
                candidates=await Task.Run(LiveWallpaperSource.Discover);
                foreach(var source in candidates)select.Items.Add(source.DisplayName);
                select.IsEnabled=candidates.Count>0;
                status.Text=candidates.Count>0?caption("LiveRefractionChoose"):caption("LiveRefractionNoSource");
            }
            catch{status.Text=caption("LiveRefractionUnavailable");}
            finally{find.IsEnabled=true;}
        };
        confirm.Click+=(_,_)=>
        {
            int index=select.SelectedIndex;if(index<0||index>=candidates.Count)return;
            // Explicit confirmation required even with exactly one candidate.
            // The selected source is not persisted across restarts.
            service.Select(candidates[index],fps.SelectedIndex==1?15:10);Update();
        };
        stop.Click+=(_,_)=>{service.Stop();select.SelectedIndex=-1;Update();};
        Update();return panel;
    }
}
