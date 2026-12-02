using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

/// <summary>
/// Issue #281 的便携版更新路径：旧流程在程序运行时打开文件夹让用户解压，留下半套文件。
/// 这里锁定替代方案：zip 解压到暂存目录、拒绝越界条目、找出真正的程序根目录、
/// 以及「等进程退出 → robocopy 覆盖 → 重启」脚本本身能正常执行。
/// </summary>
public class SafePortableUpdateTests
{
    private static string NewTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "TubaPortableUpdateTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void AddEntry(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static MemoryStream CreatePortableArchive(string layoutRoot)
    {
        var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var prefix = layoutRoot.Length == 0 ? string.Empty : layoutRoot + "/";
            AddEntry(zip, prefix + "TubaWinUi3.exe", "MZ");
            AddEntry(zip, prefix + "TubaWinUi3.dll", "dll");
            AddEntry(zip, prefix + "MainWindow.xbf", "xbf");
            AddEntry(zip, prefix + "App.xbf", "xbf");
            AddEntry(zip, prefix + "TubaWinUi3.pri", "pri");
            AddEntry(zip, prefix + "Microsoft.ui.xaml.dll", "dll");
            AddEntry(zip, prefix + "Microsoft.WindowsAppRuntime.dll", "dll");
            AddEntry(zip, prefix + "Tools/CPUZ/cpuz.exe", "tool");
        }
        stream.Position = 0;
        return stream;
    }

    [Theory]
    [InlineData("")]
    [InlineData("src")]
    public void ExtractArchive_FindsApplicationRootForFlatAndSrcLayouts(string layoutRoot)
    {
        var dir = NewTempDir();
        try
        {
            using var archive = CreatePortableArchive(layoutRoot);
            SafePortableUpdate.ExtractArchive(archive, dir);

            var expected = layoutRoot.Length == 0 ? dir : Path.Combine(dir, layoutRoot);
            Assert.Equal(expected, SafePortableUpdate.FindApplicationRoot(dir));
            Assert.True(File.Exists(Path.Combine(expected, "TubaWinUi3.exe")));
            Assert.True(File.Exists(Path.Combine(expected, "Tools", "CPUZ", "cpuz.exe")));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void FindApplicationRoot_ThrowsWhenNoExecutableIsPresent()
    {
        var dir = NewTempDir();
        try
        {
            Assert.Throws<InvalidDataException>(() => SafePortableUpdate.FindApplicationRoot(dir));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Theory]
    [InlineData("../escape.txt")]
    [InlineData("src/../../escape.txt")]
    [InlineData("C:/Windows/evil.txt")]
    [InlineData("\\\\server\\share\\evil.txt")]
    [InlineData("/absolute/path.txt")]
    [InlineData("./relative.txt")]
    public void NormalizeEntry_RejectsEscapingAndAbsolutePaths(string entry)
    {
        Assert.Throws<InvalidDataException>(() => SafePortableUpdate.NormalizeEntry(entry));
    }

    [Fact]
    public void NormalizeEntry_KeepsLegalRelativePaths()
    {
        Assert.Equal(Path.Combine("src", "Tools", "CPUZ", "cpuz.exe"),
            SafePortableUpdate.NormalizeEntry("src/Tools/CPUZ/cpuz.exe"));
    }

    [Fact]
    public void BuildScript_IsAsciiOnlyAndCoversWaitCopyRestart()
    {
        var script = SafePortableUpdate.BuildScript();

        // cmd 的代码页随系统变化，脚本里出现非 ASCII 字符就可能变成乱码。
        Assert.All(script.ToCharArray(), c => Assert.True(c < 128, $"脚本含非 ASCII 字符: {c}"));

        Assert.Contains("TUBA_UPDATE_SRC", script);
        Assert.Contains("TUBA_UPDATE_DST", script);
        Assert.Contains("TUBA_UPDATE_LOG", script);
        Assert.Contains("TUBA_UPDATE_PID", script);
        Assert.Contains("TUBA_UPDATE_WAIT_SECONDS", script);
        Assert.Contains("tasklist", script);
        Assert.Contains("robocopy", script);
        Assert.Contains("start \"\" \"%DST%\\TubaWinUi3.exe\"", script);
    }

    /// <summary>
    /// 真正执行一遍生成脚本（PID 设成不存在的值，跳过等待），确认覆盖与保留旧文件都符合预期。
    /// 只在 Windows 上跑；CI 与开发机都带 tasklist/robocopy。
    /// </summary>
    [Fact]
    public void ApplyScript_CopiesPayloadAndPreservesDestinationExtras()
    {
        if (!OperatingSystem.IsWindows()) return;

        var root = NewTempDir();
        var source = Path.Combine(root, "payload");
        var destination = Path.Combine(root, "app");
        Directory.CreateDirectory(Path.Combine(source, "Tools", "CPUZ"));
        Directory.CreateDirectory(destination);

        File.WriteAllText(Path.Combine(source, "TubaWinUi3.exe"), "new exe");
        File.WriteAllText(Path.Combine(source, "MainWindow.xbf"), "new xbf");
        File.WriteAllText(Path.Combine(source, "Tools", "CPUZ", "cpuz.exe"), "new tool");
        File.WriteAllText(Path.Combine(destination, "keep.txt"), "keep");
        File.WriteAllText(Path.Combine(destination, "TubaWinUi3.exe"), "old exe");

        var scriptPath = Path.Combine(root, "apply-update.cmd");
        File.WriteAllText(scriptPath, SafePortableUpdate.BuildScript(), new UTF8Encoding(false));
        var logPath = Path.Combine(root, "apply.log");

        var startInfo = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe"),
            Arguments = $"/d /s /c \"\"{scriptPath}\"\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = root
        };
        startInfo.Environment["TUBA_UPDATE_SRC"] = source;
        startInfo.Environment["TUBA_UPDATE_DST"] = destination;
        startInfo.Environment["TUBA_UPDATE_LOG"] = logPath;
        startInfo.Environment["TUBA_UPDATE_PID"] = "999999";
        startInfo.Environment["TUBA_UPDATE_WAIT_SECONDS"] = "1";
        startInfo.Environment["TUBA_UPDATE_RESTART"] = "0";

        try
        {
            using var process = Process.Start(startInfo);
            Assert.NotNull(process);
            Assert.True(process!.WaitForExit(30_000), "更新脚本未在 30 秒内结束");
            Assert.Equal(0, process.ExitCode);

            Assert.Equal("new exe", File.ReadAllText(Path.Combine(destination, "TubaWinUi3.exe")));
            Assert.Equal("new xbf", File.ReadAllText(Path.Combine(destination, "MainWindow.xbf")));
            Assert.Equal("new tool", File.ReadAllText(Path.Combine(destination, "Tools", "CPUZ", "cpuz.exe")));
            Assert.Equal("keep", File.ReadAllText(Path.Combine(destination, "keep.txt")));

            var log = File.ReadAllText(logPath);
            Assert.Contains("copy finished", log);
            Assert.False(Directory.Exists(source), "覆盖完成后应清理解压暂存目录");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
