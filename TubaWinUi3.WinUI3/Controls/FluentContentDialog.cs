using Microsoft.UI.Xaml.Controls;

namespace TubaWinUi3.Controls;

/// <summary>Native ContentDialog with the toolbox's shared responsive presentation.</summary>
public partial class FluentContentDialog : ContentDialog
{
    public FluentContentDialog()
    {
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        
        DefaultStyleKey = typeof(ContentDialog);
        Services.FluentDialogLayout.Attach(this);
    }
}
