namespace TubaWinUi3.PluginSdk;

public sealed class PluginWidgetDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    /// <summary>Return a new WinUI FrameworkElement or a runtime XAML string on the UI thread.</summary>
    public Func<PluginWidgetContext, object>? CreateContent { get; init; }
    /// <summary>Alternative for a view implementing its own lifecycle and menu. Supply exactly one factory.</summary>
    public Func<PluginWidgetContext, IPluginWidgetView>? CreateView { get; init; }
    /// <summary>Disable to handle all taps in the plugin and call context.Expand explicitly.</summary>
    public bool ExpandOnTap { get; init; } = true;
    /// <summary>Draw behind the host controls in both sizes. Keep the top-right corner free.</summary>
    public bool FullBleed { get; init; }
}

public sealed record PluginWidgetContext(string InstanceId, string DataDirectory, bool IsExpanded)
{
    public bool IsDesktop { get; init; }
    public required Action Expand { get; init; }
    public required Action Collapse { get; init; }
    /// <summary>For CreateContent. Bind events or find names after XAML is loaded.</summary>
    public Action<object>? Initialize { get; set; }
    public Action<bool>? ActivityChanged { get; set; }
    public Action? Closed { get; set; }
    public Func<object, Task>? PopulateMenuAsync { get; set; }
}

/// <summary>UI thread only. Start inactive. Dispose releases all resources permanently.</summary>
public interface IPluginWidgetView : IDisposable
{
    /// <summary>A fresh WinUI FrameworkElement, with no parent.</summary>
    object Content { get; }
    /// <summary>Pause timers, decoding and animations while inactive. Calls may repeat.</summary>
    void SetActive(bool active);
    /// <summary>Optionally append items to the host WinUI MenuFlyout before it opens.</summary>
    Task PopulateMenuAsync(object menu) => Task.CompletedTask;
}
