namespace TubaWinUi3.Services;

internal sealed record ComputerTile(string Id, int X, int Y, int W = 1, int H = 1)
{
    public bool Intersects(ComputerTile b) =>
        X < b.X + b.W && b.X < X + W && Y < b.Y + b.H && b.Y < Y + H;
}

internal static class ComputerLayout
{
    // The original instance keeps its historical key. Extra instances add a stable
    // suffix so existing layouts, widget settings and desktop pins need no migration.
    internal static string Kind(string id) =>
        id.Length > 33 && id[^33] == '~' && Guid.TryParseExact(id.AsSpan(id.Length - 32), "N", out _)
            ? id[..^33] : id;

    internal static bool OpensTaskManager(string id) => Kind(id) is
        "Cpu" or "Gpu" or "Memory" or "Disk" or "Network" or "Temperature" or "Battery";

    internal static ComputerTile NewInstance(ComputerTile template, IEnumerable<string> occupied) =>
        occupied.Contains(template.Id)
            ? template with { Id = $"{template.Id}~{Guid.NewGuid():N}" }
            : template;

    internal readonly record struct FolderLayout(int Columns, int Rows, int SlotWidth, int SlotHeight, int Capacity);

    internal static List<string> PrependFolderItems(IEnumerable<string> existing, IEnumerable<string> incoming) =>
        [.. incoming, .. existing];

    internal static int FolderInsertCount<T>(IReadOnlyList<T> before, IReadOnlyList<T> after)
    {
        int added = after.Count - before.Count;
        return added > 0 && after.Skip(added).SequenceEqual(before) ? added : 0;
    }

    internal const int FolderMoveMs = 135;
    internal static TimeSpan FolderArrivalDelay(int index, bool movingItems) =>
        TimeSpan.FromMilliseconds((movingItems ? FolderMoveMs : 0) + index * 100d);

    public static FolderLayout Folder(double width, double height, int count, bool full)
    {
        int w = full ? 94 : 58;
        int h = full ? 100 : 54;
        int columns = Math.Max(1, (int)(width / w));
        int rows = full ? (count + columns - 1) / columns : Math.Max(1, (int)(height / h));
        return new(columns, rows, Math.Min(w + 12, (int)(width / columns)), h, columns * rows);
    }

    public static (double Width, double Height) ExpandedFolder(double previewWidth, double previewHeight,
        int count, double maxWidth, double maxHeight)
    {
        // The expanded grid has 26 DIP padding on each side. The same cell calculation
        // drives both the requested size and the actual button layout.
        double width = Math.Min(maxWidth, Math.Max(previewWidth, Math.Clamp(count, 4, 6) * 100 + 60));
        var layout = Folder(width - 52, 0, Math.Max(count, 1), true);
        double height = Math.Max(previewHeight, 106 + layout.SlotHeight * layout.Rows);
        return (Math.Max(1, width), Math.Max(1, Math.Min(height, maxHeight)));
    }

    public static List<ComputerTile> Default() =>
        [new("Model",0,0,2,2), new("Cpu",2,0), new("Gpu",3,0),
         new("Memory",2,1), new("Disk",3,1), new("Session",0,2), new("Quick",1,2),
         new("Recent",2,2), new("Frequent",3,2)];

    public static List<ComputerTile> Available() => [.. Default(), new("Folder", 0, 3), new("Locks", 1, 3),
        new("Network", 2, 3), new("Temperature", 3, 3), new("Drives", 0, 4, 2), new("Battery", 2, 4), new("Time", 3, 4),
        new("GameMonitor", 0, 5, 2, 2)];

    public static int Columns(double width, double gap, double scale)
    {
        int baseColumns = width >= 800 ? 4 : width >= 396 ? 2 : 1;
        if (width <= 0 || scale <= 0 || Math.Abs(scale - 1) < 1e-9) return baseColumns;
        double unit = (width + gap) / baseColumns;
        int fit = (int)Math.Round((width / scale + gap + 0.01) / unit);
        return Math.Clamp(fit, 1, 8);
    }

    /// <summary>列宽按卡片缩放后的目标密度铺满可用宽度，避免整组居中产生左右留白。</summary>
    public static double ColumnUnit(double width, double gap, int columns, double scale) =>
        columns > 0 && scale > 0 ? (width / scale + gap) / columns : 0;

    public static List<ComputerTile> Project(List<ComputerTile> source, int columns)
    {
        if (columns == 4) return source;
        var result = new List<ComputerTile>(source.Count);
        foreach (var item in source.OrderBy(t => t.Y).ThenBy(t => t.X))
        {
            var tile = item with { W = Math.Clamp(item.W, 1, columns), H = Math.Max(1, item.H) };
            ComputerTile next = tile with { X = 0, Y = 0 };
            for (int y = 0; ; y++)
            {
                bool placed = false;
                for (int x = 0; x <= columns - tile.W; x++)
                {
                    var candidate = tile with { X = x, Y = y };
                    if (result.Any(candidate.Intersects)) continue;
                    next = candidate;
                    placed = true;
                    break;
                }
                if (placed) break;
            }
            result.Add(next);
        }
        return result;
    }

    public static List<ComputerTile> Drop(List<ComputerTile> source, ComputerTile target, int columns)
    {
        var original = source.Single(t => t.Id == target.Id);
        if (target == original) return source;
        var result = source.Where(t => t.Id != target.Id && !t.Intersects(target)).ToList();
        result.Add(target);
        // Only displaced cards may move. Prefer the vacated cells, then the closest free spot.
        foreach (var hit in source.Where(t => t.Id != target.Id && t.Intersects(target)).OrderBy(t => t.Y).ThenBy(t => t.X))
        {
            var swap = hit with { X = original.X + hit.X - target.X, Y = original.Y + hit.Y - target.Y };
            if (swap.X >= 0 && swap.Y >= 0 && swap.X + swap.W <= columns && !result.Any(swap.Intersects))
                result.Add(swap);
            else
            {
                // A tall canvas can have very large empty regions. Only card edges can
                // constrain the nearest valid Y for a particular column.
                var rows = result.SelectMany(t => new[] { t.Y + t.H, t.Y - hit.H })
                    .Append(0).Append(hit.Y).Where(y => y >= 0).Distinct();
                result.Add((from y in rows
                            from x in Enumerable.Range(0, columns - hit.W + 1)
                            let candidate = hit with { X = x, Y = y }
                            where !result.Any(candidate.Intersects)
                            orderby Math.Abs(x - hit.X) + Math.Abs(y - hit.Y), y, x
                            select candidate).First());
            }
        }
        return result;
    }

    public static ComputerTile FirstFree(List<ComputerTile> cards, ComputerTile item)
    {
        for (int y = 0; ; y++)
            for (int x = 0; x <= 4 - item.W; x++)
            {
                var candidate = item with { X = x, Y = y };
                if (!cards.Any(candidate.Intersects)) return candidate;
            }
    }

    // Place the dragged card first. Other cards retain their columns and move down only on collision.
    public static List<ComputerTile> Arrange(IEnumerable<ComputerTile> source, int columns)
    {
        var result = new List<ComputerTile>();
        foreach (var tile in source)
        {
            int w = Math.Clamp(tile.W, 1, columns);
            var next = tile with { X = Math.Clamp(tile.X, 0, columns - w), Y = Math.Max(tile.Y, 0),
                W = w, H = Math.Max(1, tile.H) };
            while (result.FirstOrDefault(next.Intersects) is { } blocker)
                next = next with { Y = blocker.Y + blocker.H };
            result.Add(next);
        }
        return result;
    }
}
