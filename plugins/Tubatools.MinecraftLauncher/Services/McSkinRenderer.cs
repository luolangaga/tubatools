using System.Numerics;

namespace Tubatools.MinecraftLauncher.Services;

/// <summary>
/// Minecraft 人形皮肤的软件 3D 渲染器：盒子模型 + 正交投影 + z-buffer，
/// 不依赖 Direct3D / Win2D，插件里可以直接跑。输出同时带一张「屏幕像素 → 皮肤像素」
/// 的命中表，供「直接在 3D 模型上涂色」反查。
/// </summary>
internal sealed class McSkinRenderer
{
    public const int Width = 480;
    public const int Height = 600;

    private const float ModelCenterY = 16f;
    private static readonly string[] PartNames =
    [
        "头", "身体", "右臂", "左臂", "右腿", "左腿",
        "帽子层", "外套层", "右袖层", "左袖层", "右裤层", "左裤层"
    ];

    private readonly byte[] _pixels = new byte[Width * Height * 4];
    private readonly float[] _depth = new float[Width * Height];
    private readonly float[] _guideDepth = new float[Width * Height];
    private readonly int[] _hit = new int[Width * Height];
    private readonly List<Box> _boxes = new(24);
    private byte[]? _backgroundCache;
    private bool _backgroundDark;
    private float _backgroundZoom;

    public byte[] Pixels => _pixels;

    /// <summary>每个屏幕像素命中的皮肤像素与部件；-1 表示背景。</summary>
    public int[] HitMap => _hit;

    public static string PartName(int partId) =>
        partId >= 0 && partId < PartNames.Length ? PartNames[partId] : "皮肤";

    /// <summary>把命中表编码还原成皮肤像素坐标。</summary>
    public static bool TryDecodeHit(int hit, out int x, out int y, out int partId)
    {
        if (hit < 0)
        {
            x = y = partId = -1;
            return false;
        }

        partId = hit & 0xFF;
        var index = hit >> 8;
        x = index % McSkinDocument.Grid;
        y = index / McSkinDocument.Grid;
        return true;
    }

    public void Render(McSkinDocument skin, float yawDegrees, float pitchDegrees, float zoom, bool darkTheme)
    {
        EnsureBackground(darkTheme, zoom);
        Array.Copy(_backgroundCache!, _pixels, _pixels.Length);
        Array.Fill(_depth, float.NegativeInfinity);
        Array.Fill(_hit, -1);

        var yaw = yawDegrees * MathF.PI / 180f;
        var pitch = Math.Clamp(pitchDegrees, -80f, 80f) * MathF.PI / 180f;
        var rotation = Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateRotationX(-pitch);
        var centerX = Width * 0.5f;
        var centerY = Height * 0.5f;

        BuildBoxes(skin.Model, skin.Legacy);
        if (Coverage(skin) < 0.35f)
        {
            Array.Fill(_guideDepth, float.NegativeInfinity);
            foreach (var box in _boxes)
            {
                if (box.Overlay) continue;
                DrawGuideBox(skin, box, rotation, centerX, centerY, zoom, darkTheme);
            }
        }

        foreach (var box in _boxes)
        {
            if (box.Overlay) continue;
            DrawBox(skin, box, rotation, centerX, centerY, zoom);
        }

        foreach (var box in _boxes)
        {
            if (!box.Overlay) continue;
            DrawBox(skin, box, rotation, centerX, centerY, zoom);
        }
    }

    private void BuildBoxes(McSkinModel model, bool legacy)
    {
        _boxes.Clear();
        var arm = model == McSkinModel.Slim && !legacy ? 3f : 4f;

        AddBox(-4, 24, -4, 4, 32, 4, 0, 0, 8, 8, 8, 0, 0);                // 头
        AddBox(-4, 12, -2, 4, 24, 2, 16, 16, 8, 12, 4, 1, 0);             // 身体
        AddBox(-4 - arm, 12, -2, -4, 24, 2, 40, 16, (int)arm, 12, 4, 2, 0); // 右臂
        AddBox(4, 12, -2, 4 + arm, 24, 2, legacy ? 40 : 32, legacy ? 16 : 48,
            (int)arm, 12, 4, 3, 0);                                        // 左臂
        AddBox(-4, 0, -2, 0, 12, 2, 0, 16, 4, 12, 4, 4, 0);                // 右腿
        AddBox(0, 0, -2, 4, 12, 2, legacy ? 0 : 16, legacy ? 16 : 48,
            4, 12, 4, 5, 0);                                               // 左腿

        if (legacy) return;

        AddBox(-4, 24, -4, 4, 32, 4, 32, 0, 8, 8, 8, 6, 0.5f);             // 帽子层
        AddBox(-4, 12, -2, 4, 24, 2, 16, 32, 8, 12, 4, 7, 0.5f);           // 外套层
        AddBox(-4 - arm, 12, -2, -4, 24, 2, 40, 32, (int)arm, 12, 4, 8, 0.5f);
        AddBox(4, 12, -2, 4 + arm, 24, 2, 48, 48, (int)arm, 12, 4, 9, 0.5f);
        AddBox(-4, 0, -2, 0, 12, 2, 0, 32, 4, 12, 4, 10, 0.5f);
        AddBox(0, 0, -2, 4, 12, 2, 0, 48, 4, 12, 4, 11, 0.5f);
    }

    private void AddBox(float x0, float y0, float z0, float x1, float y1, float z1,
        int u, int v, int w, int h, int d, int partId, float inflate)
    {
        _boxes.Add(new Box(x0 - inflate, y0 - inflate, z0 - inflate,
            x1 + inflate, y1 + inflate, z1 + inflate, u, v, w, h, d, partId, inflate > 0));
    }

    private void DrawBox(McSkinDocument skin, in Box box, in Matrix4x4 rotation,
        float centerX, float centerY, float zoom)
    {
        var x0 = box.X0;
        var y0 = box.Y0;
        var z0 = box.Z0;
        var x1 = box.X1;
        var y1 = box.Y1;
        var z1 = box.Z1;
        var u = box.U;
        var v = box.V;
        var w = box.W;
        var h = box.H;
        var d = box.D;

        // 六个面：背面剔除在每面内部按旋转后的法线判断。
        AddFace(skin, rotation, centerX, centerY, zoom, box.PartId, 1.00f,
            new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1),
            new Vector2(u + d, v), new Vector2(u + d + w, v), new Vector2(u + d + w, v + d), new Vector2(u + d, v + d),
            new Vector3(0, 1, 0));

        AddFace(skin, rotation, centerX, centerY, zoom, box.PartId, 0.55f,
            new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), new Vector3(x1, y0, z0), new Vector3(x0, y0, z0),
            new Vector2(u + d + w, v), new Vector2(u + d + 2 * w, v), new Vector2(u + d + 2 * w, v + d), new Vector2(u + d + w, v + d),
            new Vector3(0, -1, 0));

        AddFace(skin, rotation, centerX, centerY, zoom, box.PartId, 0.78f,
            new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1), new Vector3(x0, y0, z0),
            new Vector2(u, v + d), new Vector2(u + d, v + d), new Vector2(u + d, v + d + h), new Vector2(u, v + d + h),
            new Vector3(-1, 0, 0));

        AddFace(skin, rotation, centerX, centerY, zoom, box.PartId, 0.92f,
            new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), new Vector3(x0, y0, z1),
            new Vector2(u + d, v + d), new Vector2(u + d + w, v + d), new Vector2(u + d + w, v + d + h), new Vector2(u + d, v + d + h),
            new Vector3(0, 0, 1));

        AddFace(skin, rotation, centerX, centerY, zoom, box.PartId, 0.85f,
            new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1),
            new Vector2(u + d + w, v + d), new Vector2(u + d + w + d, v + d), new Vector2(u + d + w + d, v + d + h), new Vector2(u + d + w, v + d + h),
            new Vector3(1, 0, 0));

        AddFace(skin, rotation, centerX, centerY, zoom, box.PartId, 0.68f,
            new Vector3(x1, y1, z0), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0), new Vector3(x1, y0, z0),
            new Vector2(u + 2 * d + w, v + d), new Vector2(u + 2 * d + 2 * w, v + d),
            new Vector2(u + 2 * d + 2 * w, v + d + h), new Vector2(u + 2 * d + w, v + d + h),
            new Vector3(0, 0, -1));
    }

    private void AddFace(McSkinDocument skin, in Matrix4x4 rotation, float centerX, float centerY, float zoom,
        int partId, float light, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
        Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD, Vector3 normal)
    {
        var rotatedNormal = Vector3.TransformNormal(normal, rotation);
        if (rotatedNormal.Z <= 0.0001f) return;

        var pa = Project(a, rotation, centerX, centerY, zoom);
        var pb = Project(b, rotation, centerX, centerY, zoom);
        var pc = Project(c, rotation, centerX, centerY, zoom);
        var pd = Project(d, rotation, centerX, centerY, zoom);

        // 纹理边界向内收 0.01，避免面边缘采样到相邻 UV 区域。
        const float epsilon = 0.01f;
        var ta = new Vector2(uvA.X + epsilon, uvA.Y + epsilon);
        var tb = new Vector2(uvB.X - epsilon, uvB.Y + epsilon);
        var tc = new Vector2(uvC.X - epsilon, uvC.Y - epsilon);
        var td = new Vector2(uvD.X + epsilon, uvD.Y - epsilon);

        Rasterize(skin, pa, pb, pc, ta, tb, tc, light, partId);
        Rasterize(skin, pa, pc, pd, ta, tc, td, light, partId);
    }

    private static float Coverage(McSkinDocument skin)
    {
        var total = skin.Width * skin.Height;
        if (total <= 0) return 1;
        var opaque = 0;
        for (var index = 3; index < skin.Pixels.Length; index += 4)
        {
            if (skin.Pixels[index] != 0) opaque++;
        }

        return (float)opaque / total;
    }

    /// <summary>空白皮肤时画一层很淡的人形底稿，让用户知道头、手臂和腿的位置。</summary>
    private void DrawGuideBox(McSkinDocument skin, in Box box, in Matrix4x4 rotation,
        float centerX, float centerY, float zoom, bool dark)
    {
        var x0 = box.X0;
        var y0 = box.Y0;
        var z0 = box.Z0;
        var x1 = box.X1;
        var y1 = box.Y1;
        var z1 = box.Z1;
        var u = box.U;
        var v = box.V;
        var w = box.W;
        var h = box.H;
        var d = box.D;
        var red = dark ? 226 : 60;
        var green = dark ? 230 : 64;
        var blue = dark ? 242 : 76;
        var alpha = dark ? 34 : 26;

        AddGuideFace(skin, rotation, centerX, centerY, zoom, box.PartId, red, green, blue, alpha,
            new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1),
            new Vector2(u + d, v), new Vector2(u + d + w, v), new Vector2(u + d + w, v + d), new Vector2(u + d, v + d),
            new Vector3(0, 1, 0));
        AddGuideFace(skin, rotation, centerX, centerY, zoom, box.PartId, red, green, blue, alpha,
            new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), new Vector3(x1, y0, z0), new Vector3(x0, y0, z0),
            new Vector2(u + d + w, v), new Vector2(u + d + 2 * w, v), new Vector2(u + d + 2 * w, v + d), new Vector2(u + d + w, v + d),
            new Vector3(0, -1, 0));
        AddGuideFace(skin, rotation, centerX, centerY, zoom, box.PartId, red, green, blue, alpha,
            new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1), new Vector3(x0, y0, z0),
            new Vector2(u, v + d), new Vector2(u + d, v + d), new Vector2(u + d, v + d + h), new Vector2(u, v + d + h),
            new Vector3(-1, 0, 0));
        AddGuideFace(skin, rotation, centerX, centerY, zoom, box.PartId, red, green, blue, alpha,
            new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), new Vector3(x0, y0, z1),
            new Vector2(u + d, v + d), new Vector2(u + d + w, v + d), new Vector2(u + d + w, v + d + h), new Vector2(u + d, v + d + h),
            new Vector3(0, 0, 1));
        AddGuideFace(skin, rotation, centerX, centerY, zoom, box.PartId, red, green, blue, alpha,
            new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1),
            new Vector2(u + d + w, v + d), new Vector2(u + d + w + d, v + d), new Vector2(u + d + w + d, v + d + h), new Vector2(u + d + w, v + d + h),
            new Vector3(1, 0, 0));
        AddGuideFace(skin, rotation, centerX, centerY, zoom, box.PartId, red, green, blue, alpha,
            new Vector3(x1, y1, z0), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0), new Vector3(x1, y0, z0),
            new Vector2(u + 2 * d + w, v + d), new Vector2(u + 2 * d + 2 * w, v + d),
            new Vector2(u + 2 * d + 2 * w, v + d + h), new Vector2(u + 2 * d + w, v + d + h),
            new Vector3(0, 0, -1));
    }

    private void AddGuideFace(McSkinDocument skin, in Matrix4x4 rotation, float centerX, float centerY, float zoom,
        int partId, int red, int green, int blue, int alpha,
        Vector3 a, Vector3 b, Vector3 c, Vector3 d,
        Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD, Vector3 normal)
    {
        var rotatedNormal = Vector3.TransformNormal(normal, rotation);
        if (rotatedNormal.Z <= 0.0001f) return;
        var pa = Project(a, rotation, centerX, centerY, zoom);
        var pb = Project(b, rotation, centerX, centerY, zoom);
        var pc = Project(c, rotation, centerX, centerY, zoom);
        var pd = Project(d, rotation, centerX, centerY, zoom);
        RasterizeGuide(skin, pa, pb, pc, uvA, uvB, uvC, partId, red, green, blue, alpha);
        RasterizeGuide(skin, pa, pc, pd, uvA, uvC, uvD, partId, red, green, blue, alpha);
    }

    private void RasterizeGuide(McSkinDocument skin, Vector3 p0, Vector3 p1, Vector3 p2,
        Vector2 uv0, Vector2 uv1, Vector2 uv2, int partId, int red, int green, int blue, int alpha)
    {
        var minX = Math.Max(0, (int)MathF.Floor(MathF.Min(p0.X, MathF.Min(p1.X, p2.X))));
        var maxX = Math.Min(Width - 1, (int)MathF.Ceiling(MathF.Max(p0.X, MathF.Max(p1.X, p2.X))));
        var minY = Math.Max(0, (int)MathF.Floor(MathF.Min(p0.Y, MathF.Min(p1.Y, p2.Y))));
        var maxY = Math.Min(Height - 1, (int)MathF.Ceiling(MathF.Max(p0.Y, MathF.Max(p1.Y, p2.Y))));
        if (minX > maxX || minY > maxY) return;

        var area = (p1.X - p0.X) * (p2.Y - p0.Y) - (p2.X - p0.X) * (p1.Y - p0.Y);
        if (MathF.Abs(area) < 0.0001f) return;
        var inverse = 1f / area;
        var positive = area > 0;

        for (var y = minY; y <= maxY; y++)
        {
            var py = y + 0.5f;
            for (var x = minX; x <= maxX; x++)
            {
                var px = x + 0.5f;
                var w0 = ((p1.X - px) * (p2.Y - py) - (p2.X - px) * (p1.Y - py)) * inverse;
                var w1 = ((p2.X - px) * (p0.Y - py) - (p0.X - px) * (p2.Y - py)) * inverse;
                var w2 = 1f - w0 - w1;
                if (positive)
                {
                    if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                }
                else
                {
                    if (w0 > 0 || w1 > 0 || w2 > 0) continue;
                }

                var depth = w0 * p0.Z + w1 * p1.Z + w2 * p2.Z;
                var index = y * Width + x;
                if (depth <= _guideDepth[index]) continue;
                _guideDepth[index] = depth;

                // 空白皮肤也需要能在 3D 上涂色：底稿把屏幕位置反查到对应部件的 UV。
                // 之后绘制的不透明皮肤会覆盖这里的命中；透明处则保留底稿命中。
                var u = w0 * uv0.X + w1 * uv1.X + w2 * uv2.X;
                var v = w0 * uv0.Y + w1 * uv1.Y + w2 * uv2.Y;
                var scale = Math.Max(1, skin.Scale);
                var sx = Math.Clamp((int)(u * scale), 0, skin.Width - 1);
                var sy = Math.Clamp((int)(v * scale), 0, skin.Height - 1);
                _hit[index] = (((sy / scale) * McSkinDocument.Grid + (sx / scale)) << 8) | partId;

                var offset = index * 4;
                var inverseAlpha = 255 - alpha;
                _pixels[offset] = (byte)(blue * alpha / 255 + _pixels[offset] * inverseAlpha / 255);
                _pixels[offset + 1] = (byte)(green * alpha / 255 + _pixels[offset + 1] * inverseAlpha / 255);
                _pixels[offset + 2] = (byte)(red * alpha / 255 + _pixels[offset + 2] * inverseAlpha / 255);
                _pixels[offset + 3] = 255;
            }
        }
    }

    private static Vector3 Project(Vector3 point, in Matrix4x4 rotation, float centerX, float centerY, float zoom)
    {
        var local = new Vector3(point.X, point.Y - ModelCenterY, point.Z);
        var rotated = Vector3.Transform(local, rotation);
        return new Vector3(centerX + rotated.X * zoom, centerY - rotated.Y * zoom, rotated.Z);
    }

    private void Rasterize(McSkinDocument skin, in Vector3 p0, in Vector3 p1, in Vector3 p2,
        in Vector2 uv0, in Vector2 uv1, in Vector2 uv2, float light, int partId)
    {
        var minX = Math.Max(0, (int)MathF.Floor(MathF.Min(p0.X, MathF.Min(p1.X, p2.X))));
        var maxX = Math.Min(Width - 1, (int)MathF.Ceiling(MathF.Max(p0.X, MathF.Max(p1.X, p2.X))));
        var minY = Math.Max(0, (int)MathF.Floor(MathF.Min(p0.Y, MathF.Min(p1.Y, p2.Y))));
        var maxY = Math.Min(Height - 1, (int)MathF.Ceiling(MathF.Max(p0.Y, MathF.Max(p1.Y, p2.Y))));
        if (minX > maxX || minY > maxY) return;

        var area = (p1.X - p0.X) * (p2.Y - p0.Y) - (p2.X - p0.X) * (p1.Y - p0.Y);
        if (MathF.Abs(area) < 0.0001f) return;
        var inverse = 1f / area;
        var positive = area > 0;

        var scale = Math.Max(1, skin.Scale);
        var width = skin.Width;
        var height = skin.Height;
        var pixels = skin.Pixels;

        for (var y = minY; y <= maxY; y++)
        {
            var py = y + 0.5f;
            for (var x = minX; x <= maxX; x++)
            {
                var px = x + 0.5f;

                var w0 = ((p1.X - px) * (p2.Y - py) - (p2.X - px) * (p1.Y - py)) * inverse;
                var w1 = ((p2.X - px) * (p0.Y - py) - (p0.X - px) * (p2.Y - py)) * inverse;
                var w2 = 1f - w0 - w1;
                if (positive)
                {
                    if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                }
                else
                {
                    if (w0 > 0 || w1 > 0 || w2 > 0) continue;
                }

                var depth = w0 * p0.Z + w1 * p1.Z + w2 * p2.Z;
                var index = y * Width + x;
                if (depth <= _depth[index]) continue;

                var u = w0 * uv0.X + w1 * uv1.X + w2 * uv2.X;
                var v = w0 * uv0.Y + w1 * uv1.Y + w2 * uv2.Y;
                var sx = Math.Clamp((int)(u * scale), 0, width - 1);
                var sy = Math.Clamp((int)(v * scale), 0, height - 1);
                var pixelIndex = (sy * width + sx) * 4;
                var alpha = pixels[pixelIndex + 3];
                if (alpha == 0) continue;

                var r = (int)(pixels[pixelIndex] * light);
                var g = (int)(pixels[pixelIndex + 1] * light);
                var b = (int)(pixels[pixelIndex + 2] * light);
                Blend(index, r, g, b, alpha, depth);
                var grid = McSkinDocument.Grid;
                _hit[index] = (((sy / scale) * grid + (sx / scale)) << 8) | partId;
            }
        }
    }

    private void Blend(int index, int r, int g, int b, int alpha, float depth)
    {
        var offset = index * 4;
        if (alpha >= 255)
        {
            _pixels[offset] = (byte)b;
            _pixels[offset + 1] = (byte)g;
            _pixels[offset + 2] = (byte)r;
            _pixels[offset + 3] = 255;
        }
        else
        {
            var inverse = 255 - alpha;
            _pixels[offset] = (byte)(b * alpha / 255 + _pixels[offset] * inverse / 255);
            _pixels[offset + 1] = (byte)(g * alpha / 255 + _pixels[offset + 1] * inverse / 255);
            _pixels[offset + 2] = (byte)(r * alpha / 255 + _pixels[offset + 2] * inverse / 255);
            _pixels[offset + 3] = (byte)(alpha + _pixels[offset + 3] * inverse / 255);
        }

        _depth[index] = depth;
    }

    private void EnsureBackground(bool dark, float zoom)
    {
        if (_backgroundCache is not null && _backgroundDark == dark && Math.Abs(_backgroundZoom - zoom) < 0.01f)
            return;
        _backgroundDark = dark;
        _backgroundZoom = zoom;
        _backgroundCache ??= new byte[Width * Height * 4];
        BuildBackground(_backgroundCache, dark, zoom);
    }

    private static void BuildBackground(byte[] target, bool dark, float zoom)
    {
        var colorA = dark ? (B: (byte)42, G: (byte)42, R: (byte)46) : (B: (byte)247, G: (byte)247, R: (byte)250);
        var colorB = dark ? (B: (byte)49, G: (byte)49, R: (byte)54) : (B: (byte)238, G: (byte)238, R: (byte)243);
        const int cell = 12;
        for (var y = 0; y < Height; y++)
        {
            var row = y / cell;
            for (var x = 0; x < Width; x++)
            {
                var color = ((x / cell + row) & 1) == 0 ? colorA : colorB;
                var offset = (y * Width + x) * 4;
                target[offset] = color.B;
                target[offset + 1] = color.G;
                target[offset + 2] = color.R;
                target[offset + 3] = 255;
            }
        }

        // 脚下的柔和阴影，让角色不像浮在空中。
        var centerX = Width * 0.5f;
        var centerY = Height * 0.5f + ModelCenterY * zoom + 10f;
        var radiusX = 5.5f * zoom;
        var radiusY = 1.1f * zoom;
        for (var y = Math.Max(0, (int)(centerY - radiusY)); y < Math.Min(Height, (int)(centerY + radiusY)); y++)
        {
            for (var x = Math.Max(0, (int)(centerX - radiusX)); x < Math.Min(Width, (int)(centerX + radiusX)); x++)
            {
                var dx = (x - centerX) / radiusX;
                var dy = (y - centerY) / radiusY;
                var distance = dx * dx + dy * dy;
                if (distance > 1) continue;
                var strength = (1 - distance) * 0.22f;
                var offset = (y * Width + x) * 4;
                target[offset] = (byte)(target[offset] * (1 - strength));
                target[offset + 1] = (byte)(target[offset + 1] * (1 - strength));
                target[offset + 2] = (byte)(target[offset + 2] * (1 - strength));
            }
        }
    }

    private readonly record struct Box(float X0, float Y0, float Z0, float X1, float Y1, float Z1,
        int U, int V, int W, int H, int D, int PartId, bool Overlay);
}
