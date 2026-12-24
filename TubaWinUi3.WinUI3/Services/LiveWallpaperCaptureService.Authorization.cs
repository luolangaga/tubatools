namespace TubaWinUi3.Services;

internal sealed partial class LiveWallpaperCaptureService
{
    // The shipping app binds a dedicated authorization store without backup recovery. Test fixtures may
    // supply an isolated store instead; no static disk I/O or capture at startup.
    private static Func<string?> readAuthorization=()=>null;
    private static Action<string?> writeAuthorization=_=>{};
    internal static void ConfigureAuthorizationStore(Func<string?> read,Action<string?> write)
    {readAuthorization=read;writeAuthorization=write;}

    private bool authorizationKnown,restoreInFlight,restoreRetryPending;
    private string? authorizationValue;
    private int restoreAttempts;
    private long authorizationRevision;
    private Task authorizationWrite=Task.CompletedTask;
    internal bool IsRestoringSource=>restoreInFlight;
    internal bool AuthorizationSaveFailed {get;private set;}
    internal bool HasRememberedAuthorization=>authorizationKnown&&LiveWallpaperRememberedSource.Parse(authorizationValue)!=null;
    private bool loadingAuthorizationStatus;
    internal async void LoadAuthorizationStatus()
    {
        if(authorizationKnown||loadingAuthorizationStatus)return;
        loadingAuthorizationStatus=true;long revision=authorizationRevision;
        string? value=null;try{value=await Task.Run(readAuthorization);}catch{}
        loadingAuthorizationStatus=false;
        if(revision!=authorizationRevision||authorizationKnown)return;
        authorizationKnown=true;authorizationValue=value;Changed?.Invoke();
    }
    private bool VisibleLiveClient()
    {
        // Only live-refraction brushes attach. Do not enumerate or hash a
        // wallpaper provider while there are no actual visible mode-5 clients.
        foreach(var c in clients.ToArray())
            try{if(c.Region() is{} r&&r.Bounds.Valid&&LiveWallpaperSource.VisibleForRememberedDiscovery(r))return true;}catch{}
        return false;
    }
    private void CancelRememberedRestore()
    {authorizationRevision++;restoreAttempts=3;restoreInFlight=false;restoreRetryPending=false;}

    private async Task StoreRemembered(string? value)
    {
        AuthorizationSaveFailed=false;authorizationKnown=true;authorizationValue=value;Changed?.Invoke();
        // UI remains responsive during durable writes. Sequence explicit
        // selection/revocation writes in invocation order so a slow old write
        // cannot overwrite a later revocation.
        Task previous=authorizationWrite;
        authorizationWrite=Task.Run(async ()=>
        {try{await previous.ConfigureAwait(false);}catch{}writeAuthorization(value);});
        try{await authorizationWrite;}catch
        {
            // An unknown durable state must not trigger an automatic new selection
            // in this process. Explicit session selection stays available.
            if(authorizationValue==value){AuthorizationSaveFailed=true;authorizationValue=null;Changed?.Invoke();}
        }
    }

    /// <summary>Only the user's Confirm action remembers a provider identity.</summary>
    internal async Task<bool> SelectRememberedSourceAsync(LiveWallpaperSource source)
    {
        CancelRememberedRestore();long revision=authorizationRevision;
        LiveWallpaperRememberedSource? identity=await Task.Run(()=>LiveWallpaperRememberedSource.Identify(source));
        if(revision!=authorizationRevision)return false;
        bool selectedNow=Select(source,10);
        await StoreRemembered(selectedNow?identity?.Serialize():null);
        return selectedNow;
    }
    /// <summary>Explicit Stop revokes across restarts; ordinary app exit Stop does not.</summary>
    internal async Task RevokeRememberedSourceAsync()
    {
        CancelRememberedRestore();Stop();
        await StoreRemembered(null);
    }

    // Called only by Refresh on the UI queue. A bounded retry accommodates
    // Wallpaper Engine starting shortly after the app. Every attempt requires
    // a visible mode-5 client; there is no continuous polling or source probing.
    private async void TryRestoreRememberedSource()
    {
        if(selected!=null||restoreInFlight||restoreRetryPending||restoreAttempts>=3||!VisibleLiveClient())return;
        long revision=authorizationRevision;
        restoreAttempts++;restoreInFlight=true;Changed?.Invoke();
        LiveWallpaperRememberedSource.LocateResult result=default;
        string? serialized=null;
        try
        {
            bool known=authorizationKnown;string? saved=authorizationValue;
            (serialized,result)=await Task.Run(()=>
            {
                string? value=known?saved:readAuthorization();
                return (value,LiveWallpaperRememberedSource.Locate(value));
            });
        }
        catch{result=new(LiveWallpaperRememberedSource.LocateKind.Changed,null);}
        if(revision!=authorizationRevision)return;
        restoreInFlight=false;authorizationKnown=true;authorizationValue=serialized;Changed?.Invoke();
        if(selected!=null)return;
        if(!VisibleLiveClient())
        {
            // An asynchronously resolved candidate is never applied to a hidden board.
            restoreAttempts=Math.Max(0,restoreAttempts-1);return;
        }
        if(result.Kind==LiveWallpaperRememberedSource.LocateKind.Found&&result.Source is{} candidate)
        {
            restoreAttempts=3;
            // Re-run the existing strict live HWND/PID/creation-time and scene
            // authorization before beginning the ordinary visible capture path.
            Select(candidate,10);return;
        }
        if(result.Kind==LiveWallpaperRememberedSource.LocateKind.NoAuthorization)
        {restoreAttempts=3;return;}
        SetStatus(State.SourceChanged);
        if(result.Kind!=LiveWallpaperRememberedSource.LocateKind.Missing||restoreAttempts>=3)
        {restoreAttempts=3;return;}

        restoreRetryPending=true;
        await Task.Delay(restoreAttempts==1?1800:4000);
        if(revision!=authorizationRevision)return;
        restoreRetryPending=false;
        if(VisibleLiveClient())TryRestoreRememberedSource();
    }
}
