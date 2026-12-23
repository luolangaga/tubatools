using System.Text.Json;
using TubaWinUi3.Services;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using Windows.Graphics;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private void CommitTear(WidgetStack expected, string id, string? target, Point point, double gripX, double gripY, bool before)
    {
        // Validate immediately before making a single model transaction. Hover,
        // a full stack, Esc, outside-window drops and capture loss do not persist.
        if (_closing || App.IsExiting || !IsLoaded || _fan != null || _insertPreview != null ||
            StackFor(id) is not { } source || source.Root != expected.Root ||
            !source.Members.SequenceEqual(expected.Members) || source.Members.Contains(target)) return;
        ComputerPage? other = null;
        if (target != null)
        {
            if (StackFor(target) is { } to && (to.Members.Length >= WidgetStack.Capacity || to.Root != target)) return;
            if (_pin == null && !_tiles.ContainsKey(target)) return;
            if (_pin != null)
            {
                other = WindowsById.GetValueOrDefault(target)?.Content as ComputerPage;
                if (other == null || !other.IsLoaded || other._expanded != null || other._fan != null ||
                    other._insertPreview != null || _desktopDragging) return;
            }
        }
        var plan=WidgetStack.PlanTear(Stacks,expected,id,target,before);
        if(plan==null) return;
        var newRoot=plan.RemainingRoot;
        var merged=plan.Destination;
        int columns = Columns;
        var layouts = new Dictionary<int, List<ComputerTile>>();
        RectInt32 hostBox = default;
        if (_pin == null)
        {
            layouts[4] = _positions.Where(t => StackFor(t.Id) is not { } s || s.Root == t.Id).ToList();
            layouts[columns] = ViewLayout();
        }
        else
        {
            if (_pin != source.Root || WindowsById.GetValueOrDefault(_pin)?.Content != this ||
                (_pin != newRoot && WindowsById.ContainsKey(newRoot))) return;
            hostBox = DesktopWidgetHost.Bounds(WidgetHandle);
        }

        void ApplyPlan() { Stacks.Clear(); Stacks.AddRange(plan.Groups); }
        if (_pin == null)
        {
            if (merged != null)
                foreach (var (cols, cells) in layouts)
                    foreach (var t in cells.Where(t => merged.Members.Contains(t.Id)))
                        merged.BoardHomes.TryAdd(cols + ":" + t.Id, t);
            var pos = PageRoot.TransformToVisual(Board).TransformPoint(point);
            double unit = ComputerLayout.ColumnUnit(Board.ActualWidth, Gap, columns, CardZoom);
            var canonical = _positions.ToArray();
            var saves=new Dictionary<int,List<ComputerTile>>();
            foreach (var (cols, previous) in layouts)
            {
                // Electing a new root must not move the remainder. Only this card and
                // cells intersected by its new footprint may change position.
                var arranged = previous.Select(t => t.Id == source.Root ? t with { Id = newRoot } : t).ToList();
                if (target == null)
                {
                    var home = source.BoardHomes.GetValueOrDefault(cols + ":" + id) ?? canonical.First(t => t.Id == id);
                    int width = Math.Clamp(home.W, 1, cols);
                    var requested = home with { W = width,
                        X = Math.Clamp((int)Math.Round(pos.X / (unit * CardZoom) * cols / columns - width * gripX), 0, cols - width),
                        Y = Math.Max(0, (int)Math.Round(pos.Y / (Row * CardZoom) - home.H * gripY)) };
                    // Start the detached tile off-grid; Drop can then resolve a
                    // genuine collision even when its saved home is the destination.
                    arranged.Add(requested with { Y = arranged.Max(t => t.Y + t.H) + requested.H + 1 });
                    arranged = ComputerLayout.Drop(arranged, requested, cols);
                }
                if (cols == 4)
                {
                    var visible = arranged.Select(t => t.Id).ToHashSet();
                    saves[4] = [.. arranged, .. canonical.Where(t => !visible.Contains(t.Id))];
                }
                else saves[cols]=arranged;
            }
            ApplyPlan();
            _positions=saves[4];
            foreach(var (cols,layout) in saves)
                AppSettings.Set(cols==4?LayoutKey:LayoutKey+"."+cols,JsonSerializer.Serialize(layout));
            SaveStacks();
            RetainTearFrame(source.Root,newRoot,id);
            if (target != null) ReleaseStackFrame(target);
            BuildStackFrames();
            PositionTiles();
            UpdateWidgetActivity();
            if (target == null && Motion)
            {
                var b = _tiles[id];
                FlyBoardHome(b, pos.X - b.Width * CardZoom * gripX, pos.Y - b.Height * CardZoom * gripY,
                    b.Width * CardZoom, b.Height * CardZoom);
            }
            return;
        }

        if (merged != null)
        {
            foreach (var m in merged.Members)
            {
                var k = "Computer.Pin." + m;
                if (AppSettings.Get(k + ".X") != null && AppSettings.Get(k + ".Y") != null)
                    merged.DesktopHomes.TryAdd(m, new(AppSettings.GetInt(k + ".X",0), AppSettings.GetInt(k + ".Y",0)));
            }
        }
        ApplyPlan();
        if (_pin != newRoot)
        {
            // Remap the existing source HWND instead of closing and recreating it.
            // Widgets which stayed in that window retain their live plugin views.
            var host = WindowsById[_pin];
            WindowsById.Remove(_pin);
            WindowsById.Add(newRoot, host);
            _pin = newRoot;
            AppSettings.Set("Computer.Pin." + newRoot + ".X", hostBox.X);
            AppSettings.Set("Computer.Pin." + newRoot + ".Y", hostBox.Y);
            // Keep the elected member's saved detached size. Its existing HWND
            // still uses the old stack bounds for this session.
            if (AppSettings.Get("Computer.Pin." + newRoot + ".Width") == null) SaveCompactSize();
        }
        if (target == null)
        {
            var k = "Computer.Pin." + id;
            double sourceScale=XamlRoot?.RasterizationScale??1;
            double dpi=DesktopWidgetHost.MonitorScale(new((int)point.X,(int)point.Y),sourceScale), zoom=ReadCardScale();
            var (width,height)=DesktopWidgetSize.Limit(
                AppSettings.GetDouble(k+".Width",hostBox.Width/(sourceScale*zoom))*zoom*dpi,
                AppSettings.GetDouble(k+".Height",hostBox.Height/(sourceScale*zoom))*zoom*dpi,dpi);
            var place = DesktopWidgetHost.Fit(new((int)Math.Round(point.X - width * gripX),
                (int)Math.Round(point.Y - height * gripY), width, height));
            AppSettings.Set(k + ".X", place.X);
            AppSettings.Set(k + ".Y", place.Y);
        }
        SaveDesktopStacks();
        RetainTearFrame(source.Root,newRoot,id);
        RefreshTearHost(retainRemainder:true);
        other?.RefreshTearHost();
        if (target == null) RestorePendingWidgets(eagerId:id);
    }

    // Retain the visible remaining face and the navigation/input host. Only
    // the torn member leaves the deck. A 2→1 transition promotes the survivor.
    private void RetainTearFrame(string oldRoot,string newRoot,string removed)
    {
        if(!_stackFrames.TryGetValue(oldRoot,out var frame))return;
        var keep=StackFor(newRoot);
        if(keep==null){ReleaseStackFrame(oldRoot);return;}
        var tile=_tiles[removed];
        if(tile.Parent==frame.Deck)
        {
            frame.Deck.Children.Remove(tile);
            tile.Visibility=Visibility.Visible;tile.IsHitTestVisible=true;tile.Opacity=1;
            ResetTileTransform(tile,CardZoom);Board.Children.Add(tile);
        }
        if(oldRoot!=newRoot)
        {
            _stackFrames.Remove(oldRoot);
            _stackFrames[newRoot]=frame;
            frame.Root=newRoot;
        }
        while(frame.Dots.Children.Count>keep.Members.Length)
            frame.Dots.Children.RemoveAt(frame.Dots.Children.Count-1);
        FinishSlide(frame,keep.Selected);
        ResetRotation(keep);
    }

    private void RefreshTearHost(bool retainRemainder=false)
    {
        if (_pin == null) return;
        var members = DesktopMembers(_pin);
        _positions = members.Select(id => (_available.Find(t => t.Id == Kind(id)) ?? new ComputerTile(id,0,0)) with { Id = id }).ToList();
        // Only this desktop host is updated. Existing retained IDs keep the same
        // card/view objects; unrelated desktop HWNDs and the dashboard are untouched.
        if(retainRemainder){RemoveTiles(true);PositionTiles();UpdateWidgetActivity();}
        else BuildBoard(true);
        if (!members.Any(id => Kind(id) == "Folder")) StopFolderDrag();
        if (members.Any(id => Kind(id) is "Folder" or "Locks")) EnsureWidgetDrop();
        else if (_dropHost != 0)
        {
            Win32DropHelper.WindowFilesDropped -= OnWidgetDrop;
            if (_dropIsland != 0) Win32DropHelper.Uninstall(_dropIsland);
            Win32DropHelper.Uninstall(_dropHost);
            _dropHost = _dropIsland = 0;
        }
    }
}
