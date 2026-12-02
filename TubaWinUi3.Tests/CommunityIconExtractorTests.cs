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
