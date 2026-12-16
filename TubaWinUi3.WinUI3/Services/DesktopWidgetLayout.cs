using Windows.Graphics;

namespace TubaWinUi3.Services;

internal static class DesktopWidgetLayout
{
    public static bool Overlaps(RectInt32 a, RectInt32 b) =>
        a.X < b.X + b.Width && b.X < a.X + a.Width &&
        a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    // The closest legal top-left is either the requested coordinate, a work-area
    // boundary, or an edge of another widget. No pixel-by-pixel search is needed.
    public static RectInt32? Place(RectInt32 request, RectInt32 area, IReadOnlyList<RectInt32> occupied,
        RectInt32? contain = null)
    {
        int w = Math.Min(request.Width, area.Width), h = Math.Min(request.Height, area.Height);
        int left = area.X, top = area.Y, right = area.X + area.Width - w, bottom = area.Y + area.Height - h;
        if (contain is { } anchor)
        {
            left = Math.Max(left, anchor.X + anchor.Width - w);
            right = Math.Min(right, anchor.X);
            top = Math.Max(top, anchor.Y + anchor.Height - h);
            bottom = Math.Min(bottom, anchor.Y);
        }
        if (left > right || top > bottom) return null;
        int x = Math.Clamp(request.X, left, right), y = Math.Clamp(request.Y, top, bottom);
        bool Free(RectInt32 candidate)
        {
            for (int i = 0; i < occupied.Count; i++)
                if (Overlaps(candidate, occupied[i])) return false;
            return true;
        }
        var desired = new RectInt32(x, y, w, h);
        if (Free(desired)) return desired;
        var xs = new List<int> { x, left, right };
        var ys = new List<int> { y, top, bottom };
        foreach (var other in occupied)
        {
            xs.Add(other.X - w);
            xs.Add(other.X + other.Width);
            ys.Add(other.Y - h);
            ys.Add(other.Y + other.Height);
        }
        long best = long.MaxValue;
        RectInt32? result = null;
        foreach (int cx in xs)
        foreach (int cy in ys)
        {
            if (cx < left || cx > right || cy < top || cy > bottom) continue;
            long dx = cx - x, dy = cy - y, distance = dx * dx + dy * dy;
            if (distance >= best) continue;
            var candidate = new RectInt32(cx, cy, w, h);
            if (!Free(candidate)) continue;
            best = distance;
            result = candidate;
        }
        return result;
    }

    // Always start from the raw pointer displacement so a snapped edge can be
    // pulled past the guide. Horizontal and vertical guides are independent.
    public static RectInt32 Align(RectInt32 request, RectInt32 area, IReadOnlyList<RectInt32> neighbours, int threshold)
    {
        int? x = null, y = null;
        void Consider(ref int? best, int raw, int candidate)
        {
            int distance = Math.Abs(candidate - raw);
            if (distance <= threshold && (!best.HasValue || distance < Math.Abs(best.Value - raw)))
                best = candidate;
        }

        void Guides(RectInt32 r, bool adjacent)
        {
            Consider(ref x, request.X, r.X);
            Consider(ref x, request.X, r.X + r.Width - request.Width);
            Consider(ref x, request.X, r.X + (r.Width - request.Width) / 2);
            Consider(ref y, request.Y, r.Y);
            Consider(ref y, request.Y, r.Y + r.Height - request.Height);
            Consider(ref y, request.Y, r.Y + (r.Height - request.Height) / 2);
            if (!adjacent) return;
            Consider(ref x, request.X, r.X - request.Width);
            Consider(ref x, request.X, r.X + r.Width);
            Consider(ref y, request.Y, r.Y - request.Height);
            Consider(ref y, request.Y, r.Y + r.Height);
        }

        Guides(area, false);
        foreach (var other in neighbours)
            if (Overlaps(area, other)) Guides(other, true);
        return new RectInt32(
            Math.Clamp(x ?? request.X, area.X, area.X + area.Width - request.Width),
            Math.Clamp(y ?? request.Y, area.Y, area.Y + area.Height - request.Height),
            request.Width, request.Height);
    }
}
