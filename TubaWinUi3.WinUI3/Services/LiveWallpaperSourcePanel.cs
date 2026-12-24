using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace TubaWinUi3.Services;

/// <summary>Authorize one wallpaper source on first use; automatically restore its verified provider on restart.</summary>
internal static class LiveWallpaperSourcePanel
{
    internal static StackPanel Create(Func<string,string> caption)
    {
        var panel=new StackPanel{Spacing=8};
        var service=LiveWallpaperCaptureService.Get(panel.DispatcherQueue);
        var status=new TextBlock{TextWrapping=TextWrapping.Wrap};
        var hint=new TextBlock{Text=caption("LiveRefractionHint"),TextWrapping=TextWrapping.Wrap,Opacity=.82};
        var find=new Button();AutomationProperties.SetAutomationId(find,"LiveRefractionFindSource");
        var select=new ComboBox{Header=caption("LiveRefractionSource"),HorizontalAlignment=HorizontalAlignment.Stretch,IsEnabled=false,Visibility=Visibility.Collapsed};
        AutomationProperties.SetAutomationId(select,"LiveRefractionSourceSelector");
        var confirm=new Button{Content=caption("LiveRefractionConfirm"),IsEnabled=false,Visibility=Visibility.Collapsed};
        AutomationProperties.SetAutomationId(confirm,"LiveRefractionConfirmSource");
        var stop=new Button{Content=caption("LiveRefractionStop")};AutomationProperties.SetAutomationId(stop,"LiveRefractionStopSource");
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,Spacing=8,Children={find,stop}};
        IReadOnlyList<LiveWallpaperSource> candidates=[];
        bool choosing=false,busy=false;
        panel.Children.Add(status);panel.Children.Add(hint);panel.Children.Add(buttons);panel.Children.Add(select);panel.Children.Add(confirm);
        void Update()
        {
            bool remembered=service.HasRememberedAuthorization;
            bool authorized=service.Selected!=null||remembered;
            find.Content=caption(authorized?"LiveRefractionChange":"LiveRefractionFind");
            find.IsEnabled=!busy;
            stop.Visibility=authorized||service.AuthorizationSaveFailed?Visibility.Visible:Visibility.Collapsed;stop.IsEnabled=!busy;
            select.Visibility=choosing?Visibility.Visible:Visibility.Collapsed;
            confirm.Visibility=choosing?Visibility.Visible:Visibility.Collapsed;
            select.IsEnabled=choosing&&!busy&&candidates.Count>0;
            confirm.IsEnabled=choosing&&!busy&&select.SelectedIndex>=0&&select.SelectedIndex<candidates.Count;
            string key=service.IsRestoringSource?"LiveRefractionRestoring":service.Status switch
            {LiveWallpaperCaptureService.State.NotSelected=>remembered?"LiveRefractionRemembered":"LiveRefractionUnselected",
                LiveWallpaperCaptureService.State.WaitingVisible=>"LiveRefractionWaiting",LiveWallpaperCaptureService.State.Preparing=>"LiveRefractionPreparing",
                LiveWallpaperCaptureService.State.Active=>"LiveRefractionActive",LiveWallpaperCaptureService.State.SourceChanged=>"LiveRefractionSourceChanged",_=>"LiveRefractionUnavailable"};
            if(choosing&&!busy)key=candidates.Count>0?"LiveRefractionChoose":"LiveRefractionNoSource";
            status.Text=caption(key);
            if(service.Selected is{} source&&!choosing)status.Text+="\n"+source.DisplayName;
            if(service.Selected!=null&&!remembered&&!choosing)status.Text+="\n"+caption("LiveRefractionSessionOnly");
            if(service.AuthorizationSaveFailed)status.Text+="\n"+caption("LiveRefractionSaveFailed");
        }
        long visibilityToken=0;
        void LoadStatusIfVisible(){if(panel.Visibility==Visibility.Visible)service.LoadAuthorizationStatus();}
        panel.Loaded+=(_,_)=>{service.Changed+=Update;visibilityToken=panel.RegisterPropertyChangedCallback(UIElement.VisibilityProperty,(_,_)=>LoadStatusIfVisible());LoadStatusIfVisible();Update();};
        panel.Unloaded+=(_,_)=>{service.Changed-=Update;if(visibilityToken!=0){panel.UnregisterPropertyChangedCallback(UIElement.VisibilityProperty,visibilityToken);visibilityToken=0;}};
        select.SelectionChanged+=(_,_)=>Update();
        find.Click+=async (_,_) =>
        {
            choosing=true;busy=true;select.Items.Clear();select.SelectedIndex=-1;candidates=[];Update();
            try
            {
                // Window identity and physical geometry only, never content.
                candidates=await Task.Run(LiveWallpaperSource.Discover);
                foreach(var source in candidates)select.Items.Add(source.DisplayName);
                if(candidates.Count==1)select.SelectedIndex=0;
            }
            catch{candidates=[];}
            finally{busy=false;Update();}
        };
        confirm.Click+=async (_,_) =>
        {
            int index=select.SelectedIndex;if(index<0||index>=candidates.Count)return;
            busy=true;Update();
            try{if(await service.SelectRememberedSourceAsync(candidates[index])){choosing=false;candidates=[];select.Items.Clear();select.SelectedIndex=-1;}}
            finally{busy=false;Update();}
        };
        stop.Click+=async (_,_)=>{busy=true;choosing=false;candidates=[];select.Items.Clear();select.SelectedIndex=-1;Update();try{await service.RevokeRememberedSourceAsync();}finally{busy=false;Update();}};
        Update();return panel;
    }
}
