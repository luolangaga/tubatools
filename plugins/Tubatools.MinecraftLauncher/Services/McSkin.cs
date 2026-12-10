using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Color = Windows.UI.Color;

namespace Tubatools.MinecraftLauncher.Services;

/// <summary>Minecraft 皮肤模型类型：经典（4 像素手臂）与纤细（3 像素手臂，Alex）。</summary>
internal enum McSkinModel
{
    Classic,
    Slim
}

/// <summary>64 网格下的矩形区域。</summary>
internal readonly record struct McSkinRect(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;
    public bool Contains(int x, int y) => x >= X && x < Right && y >= Y && y < Bottom;
    public McSkinRect Scale(int factor) => new(X * factor, Y * factor, Width * factor, Height * factor);
}

/// <summary>皮肤上一块可命名的 UV 区域（某个部位的某个面，或它的外层）。</summary>
internal readonly record struct McSkinRegion(string Part, string Face, bool Overlay, McSkinRect Rect)
{
    public string DisplayName => Overlay ? $"{Part} · {Face}（外层）" : $"{Part} · {Face}";
}

/// <summary>
/// Minecraft 皮肤 UV 布局。坐标一律使用 64×64 网格，实际高清皮肤按 scale 放大。
/// 展开公式与游戏一致：顶部在 (u+d, v)，底部在 (u+d+w, v)，右侧 (u, v+d)，
/// 正面 (u+d, v+d)，左侧 (u+d+w, v+d)，背面 (u+2d+w, v+d)。
/// </summary>
internal static class McSkinLayout
{
    public const int Grid = 64;

    public static IReadOnlyList<McSkinRegion> Regions(McSkinModel model, bool legacy)
    {
        var list = new List<McSkinRegion>(48);
        AddBox(list, "头", "帽子层", 0, 0, 8, 8, 8, 32, 0, !legacy);
        AddBox(list, "身体", "外套层", 16, 16, 8, 12, 4, 16, 32, !legacy);
        var arm = model == McSkinModel.Slim ? 3 : 4;
        AddBox(list, "右臂", "右袖层", 40, 16, arm, 12, 4, 40, 32, !legacy);
        AddBox(list, "右腿", "右裤层", 0, 16, 4, 12, 4, 0, 32, !legacy);
        if (!legacy)
        {
            AddBox(list, "左臂", "左袖层", 32, 48, arm, 12, 4, 48, 48, true);
            AddBox(list, "左腿", "左裤层", 16, 48, 4, 12, 4, 0, 48, true);
        }

        return list;
    }

    /// <summary>在 64 网格坐标中查找区域；<paramref name="x"/>/<paramref name="y"/> 为实际像素坐标。</summary>
    public static McSkinRegion? Find(McSkinModel model, bool legacy, int scale, int x, int y)
    {
        if (scale <= 0) scale = 1;
        var gx = x / scale;
        var gy = y / scale;
        foreach (var region in Regions(model, legacy))
        {
            if (region.Rect.Contains(gx, gy)) return region;
        }

        return null;
    }

    private static void AddBox(List<McSkinRegion> list, string part, string overlayPart,
        int u, int v, int w, int h, int d, int ou, int ov, bool hasOverlay)
    {
        AddFaces(list, part, false, u, v, w, h, d);
        if (hasOverlay) AddFaces(list, overlayPart, true, ou, ov, w, h, d);
    }

    private static void AddFaces(List<McSkinRegion> list, string part, bool overlay,
        int u, int v, int w, int h, int d)
    {
        list.Add(new McSkinRegion(part, "头顶", overlay, new McSkinRect(u + d, v, w, d)));
        list.Add(new McSkinRegion(part, "脚底", overlay, new McSkinRect(u + d + w, v, w, d)));
        list.Add(new McSkinRegion(part, "右侧面", overlay, new McSkinRect(u, v + d, d, h)));
        list.Add(new McSkinRegion(part, "正面", overlay, new McSkinRect(u + d, v + d, w, h)));
        list.Add(new McSkinRegion(part, "左侧面", overlay, new McSkinRect(u + d + w, v + d, d, h)));
        list.Add(new McSkinRegion(part, "背面", overlay, new McSkinRect(u + 2 * d + w, v + d, w, h)));
    }
}

/// <summary>
/// 一张可编辑的 Minecraft 皮肤：64 网格的 RGBA 像素缓冲，支持 64×32 / 64×64 与 128、256 等整倍高清尺寸。
/// 所有修改都只改内存，落盘由页面决定（保存 / 自动草稿 / 导出）。
/// </summary>
internal sealed class McSkinDocument
{
    public const int Grid = McSkinLayout.Grid;
    public const int LegacyHeight = 32;

    public int Width { get; }
    public int Height { get; }
    public byte[] Pixels { get; }
    public McSkinModel Model { get; set; }
    public string? FilePath { get; set; }
    public bool Dirty { get; set; }
    public int Revision { get; private set; }

    public McSkinDocument(int width, int height, byte[] pixels, McSkinModel model = McSkinModel.Classic,
        string? filePath = null)
    {
        Width = width;
        Height = height;
        Pixels = pixels;
        Model = model;
        FilePath = filePath;
    }

    public int Scale => Math.Max(1, Width / Grid);
    public bool Legacy => Height * 2 == Width;
    public string FormatLabel => Legacy
        ? $"旧版 {Width}×{Height}"
        : Scale > 1 ? $"高清 {Width}×{Height}" : $"现代 {Width}×{Height}";
    public string ModelLabel => Model == McSkinModel.Slim ? "纤细手臂" : "经典手臂";
    public string DisplayName => string.IsNullOrWhiteSpace(FilePath)
        ? "未命名皮肤"
        : Path.GetFileNameWithoutExtension(FilePath);

    /// <summary>新建透明皮肤。默认现代 64×64；旧版 64×32 便于兼容老服务器。</summary>
    public static McSkinDocument CreateBlank(McSkinModel model = McSkinModel.Classic, bool legacy = false, int scale = 1)
    {
        scale = Math.Clamp(scale, 1, 16);
        var width = Grid * scale;
        var height = (legacy ? LegacyHeight : Grid) * scale;
        return new McSkinDocument(width, height, new byte[width * height * 4], model);
    }

    /// <summary>校验尺寸：64×32、64×64 或它们的整倍。返回缩放倍数。</summary>
    public static bool TryValidateSize(int width, int height, out int scale, out bool legacy, out string error)
    {
        scale = 0;
        legacy = false;
        error = "";
        if (width <= 0 || height <= 0)
        {
            error = "图片尺寸无效。";
            return false;
        }

        if (width < Grid || height < LegacyHeight)
        {
            error = $"图片太小了：Minecraft 皮肤至少需要 64×32 像素（当前 {width}×{height}）。";
            return false;
        }

        if (width % Grid != 0)
        {
            error = $"宽度必须是 64 的整倍数（当前 {width}）。常见尺寸：64×64、64×32、128×128。";
            return false;
        }

        scale = width / Grid;
        if (scale > 16)
        {
            error = $"图片太大了：最大支持 1024×1024（当前 {width}×{height}）。";
            return false;
        }

        if (height == width)
        {
            legacy = false;
            return true;
        }

        if (height * 2 == width)
        {
            legacy = true;
            return true;
        }

        error = $"尺寸不匹配：应为 64×64、64×32，或它们的整倍（如 128×128、128×64）。当前 {width}×{height}。";
        return false;
    }

    /// <summary>
    /// 读取 PNG/JPG/BMP/WebP。第三方皮肤站下载的图片经常是 JPG，ImageSharp 统一解码。
    /// 导入失败时返回 null，并给出可直接展示给用户的中文原因。
    /// </summary>
    public static McSkinDocument? Load(string path, out string error)
    {
        error = "";
        try
        {
            using var image = SixLabors.ImageSharp.Image.Load<Rgba32>(path);
            if (!TryValidateSize(image.Width, image.Height, out _, out _, out error)) return null;
            var pixels = new byte[image.Width * image.Height * 4];
            image.CopyPixelDataTo(pixels);
            var model = DetectModel(pixels, image.Width, image.Height);
            return new McSkinDocument(image.Width, image.Height, pixels, model, path);
        }
        catch (Exception ex)
        {
            error = "无法读取图片：" + ex.Message;
            return null;
        }
    }

    /// <summary>保存为 PNG（先写临时文件再替换，避免写一半留下坏图）。</summary>
    public void Save(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
        var temp = path + ".tmp";
        using (var image = SixLabors.ImageSharp.Image.LoadPixelData<Rgba32>(Pixels, Width, Height))
        {
            image.SaveAsPng(temp);
        }

        File.Move(temp, path, true);
        FilePath = path;
        Dirty = false;
    }

    /// <summary>把当前的 BGRA 渲染缓冲保存为 PNG（分享 3D 预览用）。</summary>
    public static void SaveBgraAsPng(string path, byte[] bgra, int width, int height)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
        var temp = path + ".tmp";
        using (var image = SixLabors.ImageSharp.Image.LoadPixelData<Bgra32>(bgra, width, height))
        {
            image.SaveAsPng(temp);
        }

        File.Move(temp, path, true);
    }

    /// <summary>
    /// 自动判断纤细（Alex）模型：纤细手臂只占 14 列，经典布局的最后一列（54–56）会留空。
    /// 手臂整块都没画时按经典处理，避免空白皮肤被误判。
    /// </summary>
    public static McSkinModel DetectModel(byte[] pixels, int width, int height)
    {
        if (width <= 0 || height <= 0 || height * 2 == width) return McSkinModel.Classic;
        var scale = width / Grid;
        if (scale <= 0) return McSkinModel.Classic;

        var hasArm = false;
        for (var y = 20; y < 32 && !hasArm; y++)
        {
            for (var x = 40; x < 56; x++)
            {
                if (pixels[((y * scale) * width + x * scale) * 4 + 3] != 0)
                {
                    hasArm = true;
                    break;
                }
            }
        }

        if (!hasArm) return McSkinModel.Classic;

        for (var y = 20; y < 32; y++)
        {
            for (var x = 54; x < 56; x++)
            {
                if (pixels[((y * scale) * width + x * scale) * 4 + 3] != 0) return McSkinModel.Classic;
            }
        }

        return McSkinModel.Slim;
    }

    public Color GetPixel(int x, int y)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) return default;
        var index = (y * Width + x) * 4;
        return new Color
        {
            A = Pixels[index + 3],
            R = Pixels[index],
            G = Pixels[index + 1],
            B = Pixels[index + 2]
        };
    }

    /// <summary>写入一个像素；坐标越界时静默忽略。</summary>
    public void SetPixel(int x, int y, Color color)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) return;
        var index = (y * Width + x) * 4;
        if (Pixels[index] == color.R && Pixels[index + 1] == color.G &&
            Pixels[index + 2] == color.B && Pixels[index + 3] == color.A) return;
        Pixels[index] = color.R;
        Pixels[index + 1] = color.G;
        Pixels[index + 2] = color.B;
        Pixels[index + 3] = color.A;
        Revision++;
        Dirty = true;
    }

    /// <summary>以 (x,y) 为中心画一个 size×size 的实心方块（画笔大小 1–4）。</summary>
    public void PaintBlock(int x, int y, int size, Color color)
    {
        size = Math.Clamp(size, 1, 8);
        var start = size / 2;
        for (var dy = -start; dy < size - start; dy++)
        for (var dx = -start; dx < size - start; dx++)
            SetPixel(x + dx, y + dy, color);
    }

    public bool IsOpaque(int x, int y) =>
        (uint)x < (uint)Width && (uint)y < (uint)Height && Pixels[(y * Width + x) * 4 + 3] != 0;

    /// <summary>油漆桶：把与点击处颜色完全相同的四连通区域换成新颜色。</summary>
    public bool FloodFill(int x, int y, Color color)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) return false;
        var index = (y * Width + x) * 4;
        var target = Pack(Pixels, index);
        var replacement = Pack(color.A, color.R, color.G, color.B);
        if (target == replacement) return false;

        var stack = new Stack<int>();
        stack.Push(y * Width + x);
        var visited = new bool[Width * Height];
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (visited[current]) continue;
            visited[current] = true;
            var pixel = current * 4;
            if (Pack(Pixels, pixel) != target) continue;
            Pixels[pixel] = color.R;
            Pixels[pixel + 1] = color.G;
            Pixels[pixel + 2] = color.B;
            Pixels[pixel + 3] = color.A;

            var px = current % Width;
            var py = current / Width;
            if (px > 0) stack.Push(current - 1);
            if (px < Width - 1) stack.Push(current + 1);
            if (py > 0) stack.Push(current - Width);
            if (py < Height - 1) stack.Push(current + Width);
        }

        Revision++;
        Dirty = true;
        return true;
    }

    public byte[] Snapshot() => (byte[])Pixels.Clone();

    public void Restore(byte[] snapshot)
    {
        if (snapshot.Length != Pixels.Length) return;
        Array.Copy(snapshot, Pixels, Pixels.Length);
        Revision++;
        Dirty = true;
    }

    /// <summary>旧版 64×32 升级到现代 64×64：把右臂/右腿复制到左臂/左腿，overlay 一同带上。</summary>
    public McSkinDocument ToModern()
    {
        if (!Legacy) return this;
        var scale = Scale;
        var upgraded = new McSkinDocument(Width, Width, new byte[Width * Width * 4], Model);
        Array.Copy(Pixels, upgraded.Pixels, Pixels.Length);

        CopyRegion(this, upgraded, 40, 16, 16, 16, 32, 48);
        CopyRegion(this, upgraded, 0, 16, 16, 16, 16, 48);
        upgraded.Dirty = true;
        return upgraded;
    }

    /// <summary>悬停/点击时把像素坐标翻译成「右臂 · 正面」这类可读名称。</summary>
    public string Describe(int x, int y)
    {
        var region = McSkinLayout.Find(Model, Legacy, Scale, x, y);
        return region?.DisplayName ?? "空白区域";
    }

    public McSkinRegion? RegionAt(int x, int y) => McSkinLayout.Find(Model, Legacy, Scale, x, y);

    private static void CopyRegion(McSkinDocument source, McSkinDocument target,
        int sx, int sy, int width, int height, int tx, int ty)
    {
        var scale = source.Scale;
        for (var y = 0; y < height * scale; y++)
        {
            var srcOffset = ((sy * scale + y) * source.Width + sx * scale) * 4;
            var dstOffset = ((ty * scale + y) * target.Width + tx * scale) * 4;
            Array.Copy(source.Pixels, srcOffset, target.Pixels, dstOffset, width * scale * 4);
        }
    }

    private static uint Pack(byte[] pixels, int index) =>
        (uint)((pixels[index + 3] << 24) | (pixels[index] << 16) | (pixels[index + 1] << 8) | pixels[index + 2]);

    private static uint Pack(byte a, byte r, byte g, byte b) =>
        (uint)((a << 24) | (r << 16) | (g << 8) | b);
}
