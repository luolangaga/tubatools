using System.Text.Json;

namespace TubaWinUi3.Services;

// A stack references existing instances. Their own layout, plugin data and folder
// contents survive merging, splitting and a temporarily unavailable plugin.
internal sealed record WidgetStack(string[] Members, string Selected, int Seconds = 0, string? Host = null)
{
    internal const int Capacity = 5;
    // Keep first-merge homes even when an entire stack is moved or merged again.
    public Dictionary<string, ComputerTile> BoardHomes { get; init; } = [];
    public Dictionary<string, StackPoint> DesktopHomes { get; init; } = [];
    public sealed record StackPoint(int X, int Y);
    public static bool CanMerge(WidgetStack? target, WidgetStack? source) =>
        (target?.Members.Length ?? 1) + (source?.Members.Length ?? 1) <= Capacity;

    [System.Text.Json.Serialization.JsonIgnore]
    public string Root => Host ?? Members[0];

    public static List<WidgetStack> Read(string? json, IEnumerable<string> instances)
    {
        var available = instances.ToHashSet(StringComparer.Ordinal);
        var result = new List<WidgetStack>();
        try
        {
            foreach (var item in JsonSerializer.Deserialize<List<WidgetStack>>(json ?? "[]") ?? [])
            {
                if (item?.Members is not { Length: >= 2 }) continue;
                var ids = item.Members.Where(available.Contains).Distinct().ToArray();
                if (ids.Length < 2) continue;
                available.ExceptWith(ids);
                result.Add(new(ids, ids.Contains(item.Selected) ? item.Selected : ids[0],
                    item.Seconds is 5 or 10 or 30 or 60 ? item.Seconds : 0,
                    item.Host != null && ids.Contains(item.Host) ? item.Host : null)
                {
                    BoardHomes = (item.BoardHomes ?? []).Where(p => p.Value != null && ids.Contains(p.Value.Id) &&
                        p.Value.X >= 0 && p.Value.Y >= 0 && p.Value.W > 0 && p.Value.H > 0)
                        .ToDictionary(p => p.Key, p => p.Value),
                    DesktopHomes = (item.DesktopHomes ?? []).Where(p => ids.Contains(p.Key) && p.Value != null)
                        .ToDictionary(p => p.Key, p => p.Value)
                });
            }
        }
        catch (JsonException) { }
        return result;
    }

    // Caller validates the destination first. No ID is recreated and homes of the
    // remainder survive root extraction; one remaining member is a normal card.
    public WidgetStack? Without(string id)
    {
        int removed = Array.IndexOf(Members, id);
        if (removed < 0) throw new ArgumentException(nameof(id));
        var rest = Members.Where(m => m != id).ToArray();
        if (rest.Length < 2) return null;
        var selected = Selected == id ? rest[Math.Min(removed, rest.Length - 1)] : Selected;
        return new(rest, selected, Seconds, Root == id ? selected : Root) {
            BoardHomes = BoardHomes.Where(p => p.Value.Id != id).ToDictionary(p => p.Key, p => p.Value),
            DesktopHomes = DesktopHomes.Where(p => p.Key != id).ToDictionary(p => p.Key, p => p.Value)
        };
    }

    internal sealed record TearPlan(List<WidgetStack> Groups,string RemainingRoot,WidgetStack? Destination);
    // Stage on a private list. No visible or persisted layout is touched when the
    // target fills, the original group changes, the gesture is cancelled or replayed.
    internal static TearPlan? PlanTear(List<WidgetStack> groups,WidgetStack expected,string id,string? target,bool before)
    {
        var source=groups.Find(s=>s.Members.Contains(id));
        if(source==null || source.Root!=expected.Root || !source.Members.SequenceEqual(expected.Members) ||
           source.Members.Length<2 || source.Members.Contains(target)) return null;
        var dest=target==null?null:groups.Find(s=>s.Members.Contains(target));
        if(dest!=null && (dest.Members.Length>=Capacity || dest.Root!=target)) return null;
        var next=new List<WidgetStack>(groups);
        next.Remove(source);
        var remainder=source.Without(id);
        if(remainder!=null) next.Add(remainder);
        WidgetStack? merged=null;
        if(target!=null)
        {
            int at=(dest==null?0:Array.IndexOf(dest.Members,dest.Selected))+(before?0:1);
            merged=Merge(next,target,id,at);
            foreach(var (k,v) in source.BoardHomes) if(v.Id==id) merged.BoardHomes.TryAdd(k,v);
            if(source.DesktopHomes.TryGetValue(id,out var home)) merged.DesktopHomes.TryAdd(id,home);
        }
        return new(next,remainder?.Root??source.Members.First(m=>m!=id),merged);
    }

    public WidgetStack Step(int delta)
    {
        int index = Array.IndexOf(Members, Selected);
        return this with { Selected = Members[((index + delta) % Members.Length + Members.Length) % Members.Length] };
    }

    public static WidgetStack Merge(List<WidgetStack> stacks, string target, string source, int index = int.MaxValue)
    {
        var a = stacks.Find(s => s.Members.Contains(target)) ?? new([target], target);
        var b = stacks.Find(s => s.Members.Contains(source)) ?? new([source], source);
        if (a.Root == b.Root || !CanMerge(a, b)) throw new ArgumentException(nameof(source));
        index = Math.Clamp(index, 0, a.Members.Length);
        var merged = new WidgetStack([.. a.Members[..index], .. b.Members, .. a.Members[index..]],
            b.Selected, a.Seconds != 0 ? a.Seconds : b.Seconds, a.Root);
        foreach (var prior in new[] { a, b })
        {
            foreach (var (key, home) in prior.BoardHomes) merged.BoardHomes.TryAdd(key, home);
            foreach (var (key, home) in prior.DesktopHomes) merged.DesktopHomes.TryAdd(key, home);
        }
        stacks.Remove(a);
        stacks.Remove(b);
        stacks.Add(merged);
        return merged;
    }

    // Bias diagonal swipes toward picture navigation. Lock once per press.
    public static int DragAxis(double dx, double dy)
    {
        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) < 12) return 0;
        return Math.Abs(dy) > 1.8 * Math.Abs(dx) ? 1 : -1;
    }

    public static int InsertionIndex(double y, double height, int first, int visible) =>
        first + Math.Clamp((int)Math.Floor(y / height * (visible + 1)), 0, visible);

    public static int ScrollDirection(double y, double height, int first, int visible, int total)
    {
        double edge = Math.Min(56, height * .18);
        return y < edge && first > 0 ? -1 : y >= height - edge && first + visible < total ? 1 : 0;
    }

    public static int Slot(int index, int current, int count)
    {
        int distance = index - current;
        if (distance > count / 2) distance -= count;
        if (distance < -count / 2) distance += count;
        return distance;
    }

    public static bool InMergeZone(double x, double y, double width, double height) =>
        width > 0 && height > 0 && Math.Abs(x / width - .5) <= .28 && Math.Abs(y / height - .5) <= .28;
}
