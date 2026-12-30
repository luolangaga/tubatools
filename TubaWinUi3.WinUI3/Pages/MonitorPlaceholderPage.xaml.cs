using Microsoft.UI.Xaml.Controls;

namespace TubaWinUi3.Pages;

/// <summary>内嵌 Frame 的占位页：导航到它即触发原内容页的 OnNavigatedFrom 清理。</summary>
public sealed partial class MonitorPlaceholderPage : Page
{
    public MonitorPlaceholderPage() { InitializeComponent(); TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization); }
}