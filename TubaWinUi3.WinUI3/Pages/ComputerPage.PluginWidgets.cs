using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.PluginSdk;
using TubaWinUi3.Services;
using TubaWinUi3.Services.Plugins;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private readonly Dictionary<string, PluginManager.WidgetRegistration> _widgets = [];
    private readonly Dictionary<string, IPluginWidgetView> _widgetViews = [];
    private IPluginWidgetView? _expandedView;
    private readonly HashSet<string> _widgetPlaceholders = [];

    // A desktop host can predate plugin loading by minutes. Resolve new members
    // against the live registry before reusing any tiles from that host.
    private bool RefreshStackWidgets()
    {
        if (_pin == null || !_positions.Any(t => Kind(t.Id).StartsWith("plugin:", StringComparison.Ordinal)
            && !_widgets.ContainsKey(Kind(t.Id)))) return false;
        foreach (var widget in PluginManager.AvailableWidgets)
        {
            if (!_positions.Any(t => Kind(t.Id) == widget.Id) || !_widgets.TryAdd(widget.Id, widget)) continue;
            if (!_available.Any(t => t.Id == widget.Id)) _available.Add(new(widget.Id, 0, 4));
        }
        return _widgetPlaceholders.Any(id => _widgets.ContainsKey(Kind(id)));
    }

    private sealed class InlineWidget(PluginWidgetContext context, object content) : IPluginWidgetView
    {
        public object Content => content;
        public void SetActive(bool active) => context.ActivityChanged?.Invoke(active);
        public Task PopulateMenuAsync(object menu) => context.PopulateMenuAsync?.Invoke(menu) ?? Task.CompletedTask;
        public void Dispose()
        {
            try { context.Closed?.Invoke(); }
            finally { (content as IDisposable)?.Dispose(); }
        }
    }

    private bool UsesFullSurface(string id) => _widgets.GetValueOrDefault(Kind(id))?.Definition.FullBleed == true;

    private FrameworkElement CreateWidget(string id, PluginManager.WidgetRegistration registration, bool expanded)
    {
        IPluginWidgetView? view = null;
        PluginWidgetContext? context = null;
        try
        {
            var directory = new PluginSettingsStore(registration.PackageId).DirectoryPath;
            Directory.CreateDirectory(directory);
            // Keep the preview distinct from a live instance of the same plugin.
            var instanceId = _pickerPreview ? $"{id}~{Guid.Empty:N}" : id;
            context = new PluginWidgetContext(instanceId, directory, expanded)
            {
                IsDesktop = _pin != null,
                Expand = _pickerPreview ? static () => { } : () =>
                {
                    // A plugin explicitly asks for its own large view. Defer until
                    // its input callback finishes, and ignore a stale or hidden face.
                    DispatcherQueue.TryEnqueue(() =>
                    {
                        if (!expanded && view != null && _widgetViews.GetValueOrDefault(id) == view &&
                            !_closing && !_moving && _gesture == null && SelectedId(id) == id &&
                            (_fan == null || _fan.Selected == id))
                            ExpandCardDetails(id);
                    });
                },
                Collapse = _pickerPreview ? static () => { } : () =>
                {
                    if (expanded && view != null && _expandedView == view && !_opening && !_closingDetail)
                        CloseDetail(true);
                }
            };
            if (registration.Definition.CreateContent is { } factory)
            {
                var content = factory(context);
                if (content is string xaml)
                {
                    PluginToolRules.ValidateXaml(xaml);
                    content = Microsoft.UI.Xaml.Markup.XamlReader.Load(xaml);
                }
                view = new InlineWidget(context, content);
            }
            else view = registration.Definition.CreateView!(context);
            if (view.Content is not FrameworkElement { Parent: null } root) throw new InvalidOperationException(registration.Id);
            if (view is InlineWidget) context.Initialize?.Invoke(root);
            if (expanded) _expandedView = view;
            else _widgetViews.Add(id, view);
            return root;
        }
        catch (Exception ex)
        {
            if (view == null && context?.Closed is { } close)
            {
                try { close(); }
                catch (Exception cleanupError) { System.Diagnostics.Debug.WriteLine(cleanupError); }
            }
            ReleaseView(view);
            return new TextBlock { Text = ex.Message, TextWrapping = TextWrapping.Wrap };
        }
    }

    private void UpdateWidgetActivity()
    {
        bool visible = IsLoaded && !PauseSampling();
        foreach (var (id, view) in _widgetViews)
        {
            bool selected = SelectedId(id) == id;
            bool preview = false;
            if (_fan is { } fan)
            {
                int i = Array.IndexOf(fan.Members, id);
                preview = i >= 0 && Math.Abs(WidgetStack.Slot(i, Array.IndexOf(fan.Members, fan.Selected), fan.Members.Length)) <= 1;
            }
            else if (_insertPreview is { } insertion && insertion.Target == this)
            {
                int member = Array.IndexOf(insertion.Members, id);
                preview = member >= 0 && (member == insertion.Index || member == insertion.Index - 1);
            }
            var definition = _widgets.GetValueOrDefault(Kind(id));
            // A neighbouring video's retained frame is enough; hovering must not start its player.
            if (!selected && UsesMediaDragStrip(definition) && definition!.Definition.Id == "video-card") preview = false;
            SetWidgetActive(view, visible && id != _expanded && (selected || preview));
        }
        if (_expandedView != null) SetWidgetActive(_expandedView, visible);
        PaintDirtyCharts();
    }

    private readonly HashSet<IPluginWidgetView> _activeViews = new(ReferenceEqualityComparer.Instance);

    private void SetWidgetActive(IPluginWidgetView view, bool active)
    {
        if (active ? !_activeViews.Add(view) : !_activeViews.Remove(view)) return;
        try { view.SetActive(active); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
    }

    private void ReleaseView(IPluginWidgetView? view)
    {
        if (view == null) return;
        SetWidgetActive(view, false);
        try { view.Dispose(); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
    }

    private void ReleaseWidgetViews()
    {
        ReleaseView(_expandedView);
        _expandedView = null;
        foreach (var view in _widgetViews.Values) ReleaseView(view);
        _widgetViews.Clear();
    }
}
