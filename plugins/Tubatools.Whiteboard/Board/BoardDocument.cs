using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

internal sealed class BoardDocument
{
    public List<InkPage> Pages { get; } = [];
    public string Title { get; set; } = "";
    public BrushKind Brush { get; set; } = BrushKind.Pen;
    public Color Color { get; set; } = InkPalette.Default;
    public Dictionary<BrushKind, double> Widths { get; } = [];
    public double EraserSize { get; set; } = 34;
    public ElementTheme Theme { get; set; } = ElementTheme.Default;

    /// <summary>画布背景是白板级设置，不属于单独某一页；默认纯白。</summary>
    public string BackgroundStyle { get; set; } = BoardBackground.WhiteId;
    public Color BackgroundColor { get; set; } = BoardBackground.WhiteColor;
    public string BackgroundImagePath { get; set; } = "";

    /// <summary>视口缩放与平移（屏幕像素）。HasView=false 时由 BoardView 自动居中。</summary>
    public double ViewZoom { get; set; } = 1;
    public double ViewX { get; set; }
    public double ViewY { get; set; }
    public bool HasView { get; set; }
    public bool MigratedFromLegacy { get; set; }

    public int CurrentIndex { get; set; }

    public BoardDocument()
    {
        foreach (var spec in BrushCatalog.All) Widths[spec.Kind] = spec.DefaultWidth;
    }

    public int TotalStrokes => Pages.Sum(page => page.StrokeCount);

    public InkPage CurrentPage =>
        Pages.Count == 0 ? throw new InvalidOperationException("白板至少需要一页。") : Pages[Math.Clamp(CurrentIndex, 0, Pages.Count - 1)];

    public double WidthOf(BrushKind kind) =>
        Widths.TryGetValue(kind, out var width) ? width : BrushCatalog.Get(kind).DefaultWidth;

    public BoardFileDto ToDto()
    {
        var dto = new BoardFileDto
        {
            Version = 2,
            Title = Title,
            Current = CurrentIndex,
            Brush = Brush.ToString(),
            Color = ColorUtil.ToArgb(Color),
            EraserSize = EraserSize,
            BackgroundStyle = BackgroundStyle,
            BackgroundColor = ColorUtil.ToArgb(BackgroundColor),
            BackgroundImagePath = BackgroundImagePath,
            ViewZoom = Math.Round(ViewZoom, 4),
            ViewX = Math.Round(ViewX, 2),
            ViewY = Math.Round(ViewY, 2),
            ViewSet = HasView && ViewZoom > 0,
            Theme = Theme switch
            {
                ElementTheme.Light => 1,
                ElementTheme.Dark => 2,
                _ => 0
            }
        };

        foreach (var pair in Widths) dto.Widths[pair.Key.ToString()] = Math.Round(pair.Value, 2);

        foreach (var page in Pages)
        {
            var pageDto = new PageDto();
            foreach (var stroke in page.Strokes)
            {
                var points = new List<float>(stroke.Points.Count * 3);
                foreach (var point in stroke.Points)
                {
                    points.Add((float)Math.Round(point.X, 1));
                    points.Add((float)Math.Round(point.Y, 1));
                    points.Add((float)Math.Round(point.Pressure, 3));
                }
                pageDto.Strokes.Add(new StrokeDto
                {
                    K = stroke.Kind.ToString(),
                    C = ColorUtil.ToArgb(stroke.Color),
                    W = Math.Round(stroke.Width, 2),
                    S = stroke.Seed,
                    M = stroke.Smooth ? null : false,
                    G = stroke.GroupId,
                    P = points
                });
            }
            dto.Pages.Add(pageDto);
        }

        return dto;
    }

    public static BoardDocument FromDto(BoardFileDto dto)
    {
        bool legacy = dto.Version < 2;
        // 旧版本允许 8%–800%；现在缩放到 25%–400%。如果存档的缩放超出新范围，
        // 旧的 ViewX/ViewY 是按旧倍率算的，继续沿用会把内容放到视口外，改为重新居中。
        bool zoomOutOfRange = !legacy && dto.ViewZoom > 0 && (dto.ViewZoom < 0.25 || dto.ViewZoom > 4.0);
        var document = new BoardDocument
        {
            Title = dto.Title ?? "",
            Brush = BrushCatalog.Find(dto.Brush)?.Kind ?? BrushKind.Pen,
            Color = dto.Color == 0 ? InkPalette.Default : ColorUtil.FromArgb(dto.Color),
            EraserSize = Math.Clamp(dto.EraserSize <= 0 ? 34 : dto.EraserSize, 6, 96),
            Theme = dto.Theme switch { 1 => ElementTheme.Light, 2 => ElementTheme.Dark, _ => ElementTheme.Default },
            BackgroundStyle = string.IsNullOrWhiteSpace(dto.BackgroundStyle) ? BoardBackground.WhiteId : dto.BackgroundStyle,
            BackgroundColor = dto.BackgroundColor == 0 ? BoardBackground.WhiteColor : ColorUtil.FromArgb(dto.BackgroundColor),
            BackgroundImagePath = dto.BackgroundImagePath ?? "",
            MigratedFromLegacy = legacy,
            ViewZoom = legacy ? 0.85 : (dto.ViewZoom > 0 ? Math.Clamp(dto.ViewZoom, 0.25, 4.0) : 1),
            ViewX = dto.ViewX,
            ViewY = dto.ViewY,
            // 1.1.0 之前的 v2 文件没有 ViewSet，用非零平移量识别已经初始化过的视口。
            HasView = !legacy && !zoomOutOfRange && (dto.ViewSet || dto.ViewX != 0 || dto.ViewY != 0)
        };

        // 1.0 的固定纸张坐标 (0,0)-(1600,900) 平移到新的世界中心，旧笔迹保持在视口中央。
        double shiftX = legacy ? InkPage.WorldCenter - InkPage.LegacyPageWidth / 2 : 0;
        double shiftY = legacy ? InkPage.WorldCenter - InkPage.LegacyPageHeight / 2 : 0;

        if (dto.Widths is not null)
        {
            foreach (var pair in dto.Widths)
            {
                if (Enum.TryParse<BrushKind>(pair.Key, true, out var kind) && pair.Value > 0)
                    document.Widths[kind] = Math.Clamp(pair.Value, 1, 64);
            }
        }

        var pages = dto.Pages is { Count: > 0 } ? dto.Pages : new List<PageDto> { new() };
        foreach (var pageDto in pages)
        {
            var strokes = new List<InkStroke>();
            foreach (var strokeDto in pageDto.Strokes ?? new List<StrokeDto>())
            {
                var points = new List<InkPoint>();
                var flat = strokeDto.P ?? new List<float>();
                for (int i = 0; i + 2 < flat.Count; i += 3)
                    points.Add(new InkPoint(flat[i] + shiftX, flat[i + 1] + shiftY, Math.Clamp(flat[i + 2], 0.02f, 1f)));
                if (points.Count == 0) continue;

                strokes.Add(new InkStroke
                {
                    Kind = BrushCatalog.Find(strokeDto.K)?.Kind ?? BrushKind.Pen,
                    Color = ColorUtil.FromArgb(strokeDto.C),
                    Width = Math.Clamp(strokeDto.W <= 0 ? 4 : strokeDto.W, 0.7, 64),
                    Points = points,
                    Seed = strokeDto.S,
                    Smooth = strokeDto.M ?? true,
                    GroupId = string.IsNullOrWhiteSpace(strokeDto.G) ? null : strokeDto.G
                });
            }

            var page = new InkPage();
            NormalizeLegacyShapes(strokes);
            GroupLegacyFunctionStrokes(strokes);
            page.LoadStrokes(strokes);
            document.Pages.Add(page);
        }

        document.CurrentIndex = Math.Clamp(dto.Current, 0, document.Pages.Count - 1);
        return document;
    }

    /// <summary>
    /// 1.3.1 之前插入的三角形/矩形是只有 4–5 个顶点的闭合折线。旧渲染器会把它们
    /// 当手写轨迹做 Catmull-Rom 平滑，尖角会被拱成圆弧甚至外翻。升级后按“闭合且点很少”
    /// 识别为几何图形，改用原始折线渲染；圆形有 97 个点，不受影响。
    /// </summary>
    private static void NormalizeLegacyShapes(List<InkStroke> strokes)
    {
        for (int i = 0; i < strokes.Count; i++)
        {
            var stroke = strokes[i];
            if (!stroke.Smooth || stroke.Points.Count is < 4 or > 8) continue;
            var first = stroke.Points[0];
            var last = stroke.Points[^1];
            double dx = first.X - last.X;
            double dy = first.Y - last.Y;
            if (dx * dx + dy * dy < 1.0) strokes[i] = stroke.WithSmooth(false);
        }
    }

    /// <summary>
    /// 1.3.1 之前的函数图像没有 GroupId。用函数图专用的宽度签名
    /// （网格 1.0 / 刻度 1.3 / 轴 2.1 / 曲线 3.2）把连续的一段旧笔迹补成一组，
    /// 这样升级后既有的函数图也能整体选择、移动和缩放。
    /// </summary>
    private static void GroupLegacyFunctionStrokes(List<InkStroke> strokes)
    {
        int i = 0;
        while (i < strokes.Count)
        {
            if (strokes[i].GroupId is not null || !IsFunctionLike(strokes[i]))
            {
                i++;
                continue;
            }

            var run = new List<InkStroke>();
            bool hasCurve = false;
            bool hasGrid = false;
            int j = i;
            while (j < strokes.Count)
            {
                var stroke = strokes[j];
                if (stroke.GroupId is not null || !IsFunctionLike(stroke)) break;

                // 上一张函数图的曲线已经结束，下一条 1.0 网格线意味着新的一张图。
                if (hasCurve && IsGrid(stroke)) break;

                run.Add(stroke);
                hasGrid |= IsGrid(stroke);
                hasCurve |= IsCurve(stroke);
                j++;
            }

            if (run.Count >= 4 && hasCurve && hasGrid)
            {
                string groupId = $"fn-legacy-{Guid.NewGuid():N}";
                foreach (var stroke in run)
                {
                    int index = strokes.IndexOf(stroke);
                    if (index >= 0) strokes[index] = stroke.WithGroup(groupId);
                }
            }

            i = j > i ? j : i + 1;
        }
    }

    private static bool IsFunctionLike(InkStroke stroke)
    {
        double width = Math.Round(stroke.Width, 2);
        return width is >= 0.95 and <= 1.05
            or >= 1.25 and <= 1.35
            or >= 2.05 and <= 2.15
            or >= 3.15 and <= 3.25;
    }

    private static bool IsGrid(InkStroke stroke)
    {
        if (Math.Round(stroke.Width, 2) is < 0.95 or > 1.05) return false;
        var c = stroke.Color;
        bool lightPaperGrid = c.R == 0xD5 && c.G == 0xDD && c.B == 0xE8;
        bool darkPaperGrid = c.A < 0xF0 && c.R > 0xF0 && c.G > 0xF0 && c.B > 0xF0;
        return lightPaperGrid || darkPaperGrid;
    }

    private static bool IsCurve(InkStroke stroke)
    {
        if (Math.Round(stroke.Width, 2) is < 3.15 or > 3.25) return false;
        var c = stroke.Color;
        return (c.R == 0xD9 && c.G == 0x9A && c.B == 0x00) ||
               (c.R == 0xF5 && c.G == 0xC4 && c.B == 0x51);
    }
}

internal sealed class BoardFileDto
{
    public int Version { get; set; } = 1;
    public string Title { get; set; } = "";
    public int Current { get; set; }
    public string Brush { get; set; } = "Pen";
    public uint Color { get; set; }
    public Dictionary<string, double> Widths { get; set; } = [];
    public double EraserSize { get; set; } = 34;
    public string BackgroundStyle { get; set; } = BoardBackground.WhiteId;
    public uint BackgroundColor { get; set; } = ColorUtil.ToArgb(BoardBackground.WhiteColor);
    public string BackgroundImagePath { get; set; } = "";
    public double ViewZoom { get; set; }
    public double ViewX { get; set; }
    public double ViewY { get; set; }
    public bool ViewSet { get; set; }
    public int Theme { get; set; }
    public List<PageDto> Pages { get; set; } = [];
}

internal sealed class PageDto
{
    public List<StrokeDto> Strokes { get; set; } = [];
}

internal sealed class StrokeDto
{
    public string K { get; set; } = "Pen";
    public uint C { get; set; }
    public double W { get; set; }
    public int S { get; set; }
    /// <summary>false 表示几何折线，不做手写轨迹平滑；旧文件没有此字段时按 true 处理。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? M { get; set; }
    /// <summary>可选逻辑组；函数图像的多笔共用同一个值。旧文件没有此字段。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? G { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<float>? P { get; set; } = [];
}

internal sealed record BoardSummary(int Pages, int Strokes, DateTime? SavedAt);

internal static class BoardStore
{
    public static string FilePath(string dataDirectory) => Path.Combine(dataDirectory, "whiteboard.json");

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    public static BoardDocument Load(string dataDirectory)
    {
        try
        {
            var path = FilePath(dataDirectory);
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                var dto = JsonSerializer.Deserialize<BoardFileDto>(json, Options);
                if (dto is not null)
                {
                    var document = BoardDocument.FromDto(dto);
                    if (document.Pages.Count > 0) return document;
                }
            }
        }
        catch
        {
            // 文件损坏或版本不兼容时回到空白白板，不让打不开页面。
        }

        var blank = new BoardDocument();
        blank.Pages.Add(new InkPage());
        return blank;
    }

    public static void Save(string dataDirectory, BoardFileDto dto)
    {
        Directory.CreateDirectory(dataDirectory);
        var path = FilePath(dataDirectory);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(dto, Options));
        File.Move(temp, path, true);
    }

    public static BoardSummary ReadSummary(string dataDirectory)
    {
        try
        {
            var path = FilePath(dataDirectory);
            if (!File.Exists(path)) return new BoardSummary(0, 0, null);
            var dto = JsonSerializer.Deserialize<BoardFileDto>(File.ReadAllText(path), Options);
            if (dto is null) return new BoardSummary(0, 0, null);
            int pages = dto.Pages?.Count ?? 0;
            int strokes = dto.Pages?.Sum(page => page.Strokes?.Count ?? 0) ?? 0;
            return new BoardSummary(pages, strokes, File.GetLastWriteTime(path));
        }
        catch
        {
            return new BoardSummary(0, 0, null);
        }
    }
}
