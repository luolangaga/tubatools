using System.Drawing;
using TubaWinUi3.Services;
using Xunit;

namespace TubaWinUi3.Tests;

/// <summary>从 exe 提取社区工具图标：产物必须是可解码的方形 PNG；坏输入只返回 null，不抛。</summary>
public class CommunityIconExtractorTests : IDisposable
{
    private readonly string _root;

    public CommunityIconExtractorTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "tubaicon_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, true); } catch { }
    }

    [Fact]
    public void ExtractToPng_ProducesDecodableSquarePng()
    {
        // 用系统自带的可执行文件，保证测试机一定有图标资源
        var source = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "notepad.exe");
        Assert.True(File.Exists(source), $"测试依赖缺失: {source}");

        var output = Path.Combine(_root, "icon.png");
        var result = CommunityIconExtractor.ExtractToPng(source, output);

        Assert.Equal(output, result);
        Assert.True(File.Exists(output));

        using var image = Image.FromFile(output);
        Assert.Equal(256, image.Width);
        Assert.Equal(256, image.Height);
        Assert.True(new FileInfo(output).Length > 512, "PNG 太小，可能没有画上图标");
    }

    [Fact]
    public void InternetShortcutUsesRelativeIconInsteadOfBrowserIcon()
    {
        var shortcut = Path.Combine(_root, "工具.url");
        var output = Path.Combine(_root, "tool.png");
        var images = new List<byte[]>();
        foreach (var (name, icon) in new[] { ("one", SystemIcons.Error), ("two", SystemIcons.Information) })
        {
            using (var stream = File.Create(Path.Combine(_root, name + ".ico"))) icon.Save(stream);
            File.WriteAllText(shortcut, $"[InternetShortcut]\r\nURL=https://example.invalid/\r\nIconFile=\"{name}.ico\"\r\nIconIndex=0\r\n");
            Assert.Equal(output, CommunityIconExtractor.ExtractToPng(shortcut, output, 96));
            images.Add(File.ReadAllBytes(output));
        }
        Assert.False(images[0].SequenceEqual(images[1]));
    }

    [Fact]
    public async Task ConcurrentShortcutRequestsPublishOneCompletePngAndRepairBadCache()
    {
        var shortcut = Path.Combine(_root, "Process Lasso (2).url");
        using (var stream = File.Create(Path.Combine(_root, "app.ico"))) SystemIcons.Information.Save(stream);
        File.WriteAllText(shortcut, "[InternetShortcut]\r\nURL=https://example.invalid/\r\nIconFile=app.ico\r\n");
        var replies = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            Task.Run(() => WidgetShortcutIcon.Read(shortcut))));
        var png = Assert.Single(Directory.GetFiles(Path.Combine(_root, "Icons")));
        var expected = File.ReadAllBytes(png);
        Assert.All(replies, bytes => Assert.Equal(expected, bytes));
        File.WriteAllBytes(png, [0, 1]);
        Assert.Equal(expected, WidgetShortcutIcon.Read(shortcut, rebuild: true));
        using var bitmap = new Bitmap(png);
        Assert.Equal(96, bitmap.Width);
    }

    [Fact]
    public void ExtractToPng_MissingFile_ReturnsNull()
    {
        var output = Path.Combine(_root, "missing.png");
        Assert.Null(CommunityIconExtractor.ExtractToPng(Path.Combine(_root, "nope.exe"), output));
        Assert.False(File.Exists(output));
    }

    [Fact]
    public void ExtractToPng_NonExecutable_ReturnsNullOrEmptyIcon()
    {
        // 文本文件没有图标资源：允许 null，也允许极小的空白 PNG，但不能抛异常
        var path = Path.Combine(_root, "note.txt");
        File.WriteAllText(path, "hello");
        var output = Path.Combine(_root, "note.png");

        var result = CommunityIconExtractor.ExtractToPng(path, output);
        if (result is not null) Assert.True(File.Exists(output));
    }
}
