using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace TubaWinUi3.Tests;

/// <summary>
/// issue #310 回归：ATTO 磁盘基准测试被更新成官方 5.0.3 英文原版后界面只剩英文。
/// 修复方案是保留官方 5.0.3 的 .text 机器码不动，对 PE 资源 + .rdata 做原位中文化，
/// 并递增 tools.json 里 ATTO 的独立版本号，让老用户收到在线增量更新。
/// </summary>
public class AttoToolLocalizationTests
{
    private const string AttoMatch = "ATTO";
    private const string AttoDir = "ATTODISKBENCHMARK";
    private const string AttoExeName = "ATTO 磁盘基准测试.exe";
    private const string AttoDownloadUrl = "gc:Tools/硬盘工具/ATTODISKBENCHMARK";
    private const string AttoLaunchX64 = "ATTODISKBENCHMARK/ATTO 磁盘基准测试.exe";

    static AttoToolLocalizationTests()
    {
        // .NET 默认不带 GBK(936)；Program 启动时也会注册，测试项目先行兜底。
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    [Fact]
    public void ToolsJson_Atto_VersionBumpedForIncrementalUpdate()
    {
        var root = FindRepoRoot();
        var toolsJson = Path.Combine(root, "TubaWinUi3.WinUI3", "Metadata", "tools.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(toolsJson));
        var atto = doc.RootElement.GetProperty("tools").EnumerateArray()
            .Single(t => t.TryGetProperty("match", out var m) && m.GetString() == AttoMatch);

        Assert.True(atto.GetProperty("version").GetInt32() >= 2,
            "ATTO 独立版本号必须 >= 2，否则已更新过官方英文版的老用户收不到在线增量更新");
        Assert.Equal(AttoDir, atto.GetProperty("dir").GetString());
        Assert.Equal(AttoDownloadUrl, atto.GetProperty("downloadUrl").GetString());
        Assert.Equal(AttoLaunchX64, atto.GetProperty("launch").GetProperty("x64").GetString());
    }

    [Fact]
    public void BundledExe_WhenPresent_IsChineseLocalizedAtto503()
    {
        var root = FindRepoRoot();
        var exe = Path.Combine(root, "TubaWinUi3.WinUI3", "Tools", "硬盘工具", AttoDir, AttoExeName);
        if (!File.Exists(exe)) return; // CI 未检出 Tools 目录时跳过二进制断言

        var raw = File.ReadAllBytes(exe);
        Assert.True(raw.Length > 5_000_000, "ATTO EXE 体积异常，可能被截断");

        // 1) VERSIONINFO 中文化，版本号保持官方 5.0.3.0
        var vi = FileVersionInfo.GetVersionInfo(exe);
        Assert.Equal("5.0.3.0", vi.FileVersion);
        Assert.Equal("ATTO 磁盘基准测试", vi.FileDescription);
        Assert.Equal("ATTO 磁盘基准测试", vi.ProductName);
        Assert.Contains("版权所有", vi.LegalCopyright);

        // 2) Manifest 提权要求保留
        Assert.True(Utf8Contains(raw, "level=\"requireAdministrator\""), "Manifest requireAdministrator 丢失");

        // 3) RT_STRING 字符串表（UTF-16LE）：应用标题、无标题文档名、动态标签
        foreach (var text in new[]
                 {
                     "ATTO 磁盘基准测试", "无标题", "传输大小(&Z):", "队列深度(&Q):",
                     "测试模式(&P):", "持续运行(&U):",
                 })
        {
            Assert.True(Utf16LeContains(raw, text), $"缺少 UTF-16 字符串表文本：{text}");
        }

        // 4) RT_MENU / RT_DIALOG 资源（UTF-16LE）
        foreach (var text in new[]
                 {
                     "文件(&F)", "帮助(&H)", "新建(&N)\tCtrl+N", "比例因子(&F)...",
                     "关于 ATTO 磁盘基准测试(&A)...", "满标值:", "确定", "取消",
                 })
        {
            Assert.True(Utf16LeContains(raw, text), $"缺少菜单/对话框中文文本：{text}");
        }

        // 5) .rdata 动态 ANSI 字符串与 #240 测试模式下拉项（运行时按 GBK/936 读取）
        var gbk = Encoding.GetEncoding(936);
        foreach (var text in new[]
                 {
                     " - ATTO 磁盘基准测试 ", "自动", "增量", "减量", "随机",
                     "传输速率 - MB/s", "错误已记录到",
                 })
        {
            Assert.True(ByteContains(raw, gbk.GetBytes(text)), $"缺少 GBK 动态字符串：{text}");
        }

        // 6) 已剥离失效的官方 Authenticode 签名表（与旧 4.0 中文版一致，避免“签名被篡改”）
        Assert.False(HasSecurityDirectory(raw), "中文化后的 EXE 不应残留官方签名表");
    }

    private static bool Utf8Contains(byte[] data, string text) =>
        data.AsSpan().IndexOf(Encoding.UTF8.GetBytes(text)) >= 0;

    private static bool Utf16LeContains(byte[] data, string text) =>
        data.AsSpan().IndexOf(Encoding.Unicode.GetBytes(text)) >= 0;

    private static bool ByteContains(byte[] data, byte[] needle) =>
        needle.Length > 0 && data.AsSpan().IndexOf(needle) >= 0;

    private static bool HasSecurityDirectory(byte[] pe)
    {
        if (pe.Length < 0x100) return false;
        var peOff = BitConverter.ToInt32(pe, 0x3C);
        if (peOff <= 0 || peOff + 24 + 96 + 40 > pe.Length) return false;
        if (pe[peOff] != (byte)'P' || pe[peOff + 1] != (byte)'E' || pe[peOff + 2] != 0 || pe[peOff + 3] != 0) return false;
        var opt = peOff + 24;
        var magic = BitConverter.ToUInt16(pe, opt);
        var dataDirectory = opt + (magic == 0x20B ? 112 : 96); // PE32+ 与 PE32 的 DataDirectory 偏移不同
        if (dataDirectory + 5 * 8 > pe.Length) return false;
        var certSize = BitConverter.ToUInt32(pe, dataDirectory + 4 * 8 + 4); // DataDirectory[4] = Security
        return certSize != 0;
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "TubaWinUi3.WinUI3", "Metadata", "tools.json")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("找不到仓库根（TubaWinUi3.WinUI3/Metadata/tools.json）");
    }
}
