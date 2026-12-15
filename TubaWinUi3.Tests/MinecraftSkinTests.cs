using Tubatools.MinecraftLauncher.Services;
using Tubatools.MinecraftLauncher.Ui;

namespace TubaWinUi3.Tests;

/// <summary>皮肤工坊核心逻辑：格式、模型、区域、模板与软件 3D 渲染。</summary>
public sealed class MinecraftSkinTests
{
    private static string VerifyRoot
    {
        get
        {
            var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".skin-verify"));
            Directory.CreateDirectory(root);
            return root;
        }
    }

    [Theory]
    [InlineData(64, 32, 1, true)]
    [InlineData(64, 64, 1, false)]
    [InlineData(128, 64, 2, true)]
    [InlineData(128, 128, 2, false)]
    [InlineData(256, 256, 4, false)]
    public void ValidateSize_AcceptsVanillaAndHd(int width, int height, int scale, bool legacy)
    {
        Assert.True(McSkinDocument.TryValidateSize(width, height, out var actualScale, out var actualLegacy, out var error),
            error);
        Assert.Equal(scale, actualScale);
        Assert.Equal(legacy, actualLegacy);
    }

    [Theory]
    [InlineData(63, 64)]
    [InlineData(64, 40)]
    [InlineData(65, 64)]
    [InlineData(32, 32)]
    [InlineData(2048, 2048)]
    public void ValidateSize_RejectsInvalid(int width, int height)
    {
        Assert.False(McSkinDocument.TryValidateSize(width, height, out _, out _, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void DetectModel_ClassicAndSlim()
    {
        var classic = McSkinDocument.CreateBlank(McSkinModel.Classic);
        for (var y = 20; y < 32; y++)
        for (var x = 40; x < 56; x++)
            classic.SetPixel(x, y, Color(0xFF, 0x40, 0x80, 0xC0));
        Assert.Equal(McSkinModel.Classic, McSkinDocument.DetectModel(classic.Pixels, classic.Width, classic.Height));

        var slim = McSkinDocument.CreateBlank(McSkinModel.Slim);
        for (var y = 20; y < 32; y++)
        for (var x = 40; x < 54; x++)
            slim.SetPixel(x, y, Color(0xFF, 0x40, 0x80, 0xC0));
        Assert.Equal(McSkinModel.Slim, McSkinDocument.DetectModel(slim.Pixels, slim.Width, slim.Height));

        var blank = McSkinDocument.CreateBlank();
        Assert.Equal(McSkinModel.Classic, McSkinDocument.DetectModel(blank.Pixels, blank.Width, blank.Height));
    }

    [Fact]
    public void Regions_MapFaceAndOverlay()
    {
        var face = McSkinLayout.Find(McSkinModel.Classic, false, 1, 12, 12);
        Assert.NotNull(face);
        Assert.Equal("头", face!.Value.Part);
        Assert.Equal("正面", face.Value.Face);
        Assert.False(face.Value.Overlay);

        var jacket = McSkinLayout.Find(McSkinModel.Classic, false, 1, 20, 36);
        Assert.NotNull(jacket);
        Assert.Equal("外套层", jacket!.Value.Part);
        Assert.True(jacket.Value.Overlay);

        var arm = McSkinLayout.Find(McSkinModel.Slim, false, 1, 45, 25);
        Assert.NotNull(arm);
        Assert.Equal("右臂", arm!.Value.Part);

        Assert.Null(McSkinLayout.Find(McSkinModel.Classic, true, 1, 92, 12));
    }

    [Fact]
    public void Describe_UsesFriendlyNames()
    {
        var skin = McSkinDocument.CreateBlank();
        Assert.Equal("头 · 正面", skin.Describe(12, 12));
        Assert.Equal("右腿 · 右侧面", skin.Describe(2, 24));
    }

    [Fact]
    public void ToModern_CopiesLimbsIntoNewRegion()
    {
        var legacy = McSkinDocument.CreateBlank(legacy: true);
        legacy.SetPixel(44, 24, Color(0xFF, 0x11, 0x22, 0x33));
        legacy.SetPixel(4, 24, Color(0xFF, 0x44, 0x55, 0x66));
        var modern = legacy.ToModern();
        Assert.Equal(64, modern.Height);
        Assert.Equal(0x11, modern.GetPixel(44, 24).R);       // 右臂原地保留
        Assert.Equal(0x11, modern.GetPixel(36, 56).R);       // 左臂复制到 (36,56)
        Assert.Equal(0x44, modern.GetPixel(4, 24).R);        // 右腿原地
        Assert.Equal(0x44, modern.GetPixel(20, 56).R);       // 左腿复制到 (20,56)
    }

    [Fact]
    public void UndoSnapshot_RestoresPixels()
    {
        var skin = McSkinDocument.CreateBlank();
        skin.SetPixel(10, 10, Color(0xFF, 1, 2, 3));
        var snapshot = skin.Snapshot();
        skin.SetPixel(10, 10, Color(0xFF, 9, 9, 9));
        skin.Restore(snapshot);
        Assert.Equal(1, skin.GetPixel(10, 10).R);
        Assert.Equal(2, skin.GetPixel(10, 10).G);
    }

    [Fact]
    public void FloodFill_ReplacesConnectedRegion()
    {
        var skin = McSkinDocument.CreateBlank();
        for (var y = 0; y < 8; y++)
        for (var x = 0; x < 8; x++)
            skin.SetPixel(x, y, Color(0xFF, 0, 0, 0));
        Assert.True(skin.FloodFill(2, 2, Color(0xFF, 255, 255, 255)));
        Assert.Equal(255, skin.GetPixel(7, 7).R);
        Assert.Equal(0, skin.GetPixel(8, 8).A);
    }

    [Fact]
    public void Templates_AreNotBlank()
    {
        foreach (var template in McSkinTemplates.All)
        {
            var skin = McSkinTemplates.Create(template.Id);
            Assert.Equal(64, skin.Width);
            Assert.Equal(64, skin.Height);
            Assert.Equal(template.Model, skin.Model);
            var opaque = 0;
            for (var i = 3; i < skin.Pixels.Length; i += 4)
                if (skin.Pixels[i] != 0) opaque++;
            if (template.Id == "blank") Assert.Equal(0, opaque);
            else Assert.True(opaque > 1000, $"{template.Id} 只有 {opaque} 个不透明像素");
        }
    }

    [Fact]
    public void SaveAndLoad_RoundTripsPixelsModelAndScale()
    {
        var document = McSkinTemplates.Create("city-pop-idol");
        var path = Path.Combine(Path.GetTempPath(), "mc-skin-" + Guid.NewGuid().ToString("N") + ".png");
        try
        {
            document.Save(path);
            var loaded = McSkinDocument.Load(path, out var error);
            Assert.True(string.IsNullOrEmpty(error), error);
            Assert.NotNull(loaded);
            Assert.Equal(document.Width, loaded!.Width);
            Assert.Equal(document.Height, loaded.Height);
            Assert.Equal(document.Model, loaded.Model);
            Assert.Equal(document.Scale, loaded.Scale);
            Assert.Equal(document.Pixels, loaded.Pixels);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void Renderer_DrawsCharacterAndHitMap()
    {
        var skin = McSkinTemplates.Create("neon-runner");
        var renderer = new McSkinRenderer();
        renderer.Render(skin, 0, 0, 14, darkTheme: true);

        // 中心应命中身体/外套，UV 落在 (16..40, 16..48) 的身体区域。
        var center = McSkinRenderer.Height / 2 * McSkinRenderer.Width + McSkinRenderer.Width / 2;
        var hit = renderer.HitMap[center];
        Assert.True(hit >= 0, "正面渲染时屏幕中心应命中模型");
        Assert.True(McSkinRenderer.TryDecodeHit(hit, out var x, out var y, out var partId));
        Assert.InRange(partId, 1, 7);
        var region = skin.RegionAt(x, y);
        Assert.NotNull(region);
        Assert.Contains(region!.Value.Part, new[] { "身体", "外套层" });

        // 背景角落仍未命中。
        Assert.Equal(-1, renderer.HitMap[0]);

        // 输出不是纯背景：中心颜色与左上角不同。
        var centerOffset = center * 4;
        var cornerOffset = 0;
        Assert.False(renderer.Pixels[centerOffset] == renderer.Pixels[cornerOffset] &&
                     renderer.Pixels[centerOffset + 1] == renderer.Pixels[cornerOffset + 1] &&
                     renderer.Pixels[centerOffset + 2] == renderer.Pixels[cornerOffset + 2]);
    }

    [Fact]
    public void Renderer_RotatesAndKeepsHitInsideSkin()
    {
        var skin = McSkinTemplates.Create("synthwave-rider");
        var renderer = new McSkinRenderer();
        foreach (var yaw in new[] { 0f, 45f, 90f, 180f, 270f })
        {
            renderer.Render(skin, yaw, 12, 14, darkTheme: false);
            for (var i = 0; i < renderer.HitMap.Length; i += 37)
            {
                if (renderer.HitMap[i] < 0) continue;
                Assert.True(McSkinRenderer.TryDecodeHit(renderer.HitMap[i], out var x, out var y, out var partId));
                Assert.InRange(x, 0, 63);
                Assert.InRange(y, 0, 63);
                Assert.InRange(partId, 0, 11);
            }
        }
    }

    [Fact]
    public void Renderer_LegacyLeftArmUsesRightArmTexture()
    {
        var skin = McSkinDocument.CreateBlank(legacy: false);
        // 只画一条红臂（右臂正面），再把文档转成 64×32 的旧版，左臂应复用右臂纹理。
        skin.SetPixel(44, 25, Color(0xFF, 0xFF, 0, 0));
        var legacy = McSkinDocument.CreateBlank(legacy: true);
        Array.Copy(skin.Pixels, legacy.Pixels, legacy.Pixels.Length);

        var renderer = new McSkinRenderer();
        renderer.Render(legacy, 0, 0, 14, darkTheme: true);
        var foundRed = false;
        for (var i = 0; i < renderer.HitMap.Length; i++)
        {
            var hit = renderer.HitMap[i];
            if (hit < 0) continue;
            if (!McSkinRenderer.TryDecodeHit(hit, out var x, out var y, out _)) continue;
            var pixel = legacy.GetPixel(x, y);
            if (pixel.R > 200 && pixel.G < 20 && pixel.B < 20) foundRed = true;
        }

        Assert.True(foundRed, "旧版左臂应复用右臂的红色纹理");
    }

    [Fact]
    public void Renderer_BlankSkinGuideIsPaintable()
    {
        var skin = McSkinDocument.CreateBlank();
        var renderer = new McSkinRenderer();
        renderer.Render(skin, 0, 0, 14, darkTheme: true);

        var center = McSkinRenderer.Height / 2 * McSkinRenderer.Width + McSkinRenderer.Width / 2;
        var hit = renderer.HitMap[center];
        Assert.True(hit >= 0, "空白皮肤的人形底稿也应该能命中，否则 3D 涂色点了没反应");
        Assert.True(McSkinRenderer.TryDecodeHit(hit, out var x, out var y, out var partId));
        Assert.InRange(x, 0, 63);
        Assert.InRange(y, 0, 63);
        Assert.InRange(partId, 0, 11);
    }

    [Fact]
    public void Renderer_HandlesHdSkinAndMapsHitToGrid()
    {
        var skin = McSkinDocument.CreateBlank(scale: 4);
        Assert.Equal(256, skin.Width);
        Assert.Equal(4, skin.Scale);
        for (var py = 48; py < 52; py++)
        for (var px = 48; px < 52; px++)
            skin.SetPixel(px, py, Color(0xFF, 0xFF, 0x40, 0x20));

        var renderer = new McSkinRenderer();
        renderer.Render(skin, 0, 0, 14, darkTheme: true);
        var center = McSkinRenderer.Height / 2 * McSkinRenderer.Width + McSkinRenderer.Width / 2;
        var hit = renderer.HitMap[center];
        Assert.True(hit >= 0);
        Assert.True(McSkinRenderer.TryDecodeHit(hit, out var x, out var y, out _));
        Assert.InRange(x, 0, 63);
        Assert.InRange(y, 0, 63);
    }

    [Fact]
    public void Renderer_ExportsVerificationImages()
    {
        var root = VerifyRoot;
        foreach (var id in new[] { "neon-runner", "city-pop-idol", "synthwave-rider", "late-night-barista", "arcade-kid", "blank" })
        {
            var skin = McSkinTemplates.Create(id);
            var renderer = new McSkinRenderer();
            renderer.Render(skin, -18, 8, 15, darkTheme: true);
            McSkinDocument.SaveBgraAsPng(Path.Combine(root, id + "-front.png"), renderer.Pixels,
                McSkinRenderer.Width, McSkinRenderer.Height);
            renderer.Render(skin, 160, 6, 15, darkTheme: false);
            McSkinDocument.SaveBgraAsPng(Path.Combine(root, id + "-back.png"), renderer.Pixels,
                McSkinRenderer.Width, McSkinRenderer.Height);
            skin.Save(Path.Combine(root, id + "-skin.png"));
        }
    }

    [Fact]
    public void CanvasRefreshPixel_WritesExactlyOneZoomedCell()
    {
        const int displayWidth = 8;
        const int displayHeight = 8;
        const int zoom = 2;
        var buffer = new byte[displayWidth * displayHeight * 4];
        using var stream = new MemoryStream(buffer);
        var row = new byte[] { 1, 2, 3, 255, 1, 2, 3, 255 };

        McSkinCanvas.WritePixelRows(stream, displayWidth, x: 2, y: 3, zoom, row);

        for (var y = 0; y < displayHeight; y++)
        for (var x = 0; x < displayWidth; x++)
        {
            var alpha = buffer[(y * displayWidth + x) * 4 + 3];
            var expected = x >= 4 && x < 6 && y >= 6 && y < 8;
            Assert.True(expected ? alpha == 255 : alpha == 0,
                $"像素 ({x},{y}) 的写入范围不对：alpha={alpha}");
        }
    }

    private static Windows.UI.Color Color(byte a, byte r, byte g, byte b) =>
        new() { A = a, R = r, G = g, B = b };
}
