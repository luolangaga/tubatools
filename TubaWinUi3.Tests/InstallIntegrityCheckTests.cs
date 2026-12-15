using System.Text.RegularExpressions;
using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

/// <summary>
/// Issue #281：XamlParseException 的根因是安装目录里「半套文件」——资源包、
/// 运行时 DLL 中任意一个缺失或只剩空壳。这里锁死检查逻辑：能点名出问题的文件，
/// 且对完整目录保持安静（不能给正常安装误报）。
/// 当前 WinUI 构建不再生成独立 *.xbf（已并入 PRI/主程序集），所以清单里也不要求它们。
/// </summary>
public class InstallIntegrityCheckTests
{
    private static string NewTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "TubaIntegrityTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void Write(string dir, string name, int bytes, byte fill = 0x4D)
    {
        var path = Path.Combine(dir, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, Enumerable.Repeat(fill, bytes).ToArray());
    }

    private static void WriteCompleteInstall(string dir)
    {
        Write(dir, "TubaWinUi3.exe", 350_000);
        Write(dir, "TubaWinUi3.dll", 400_000);
        Write(dir, "TubaWinUi3.pri", 1_100_000);
        Write(dir, "Microsoft.ui.xaml.dll", 2_000_000);
        Write(dir, "Microsoft.WindowsAppRuntime.dll", 500_000);
    }

    /// <summary>测试用的版本读取器：默认假装所有文件来自同一次构建。</summary>
    private static string? SameVersion(string _) => "1.9.2+testbuild";

    [Fact]
    public void Inspect_CompleteInstall_ReportsNothing()
    {
        var dir = NewTempDir();
        try
        {
            WriteCompleteInstall(dir);
            Assert.Empty(InstallIntegrityCheck.Inspect(dir, SameVersion));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Inspect_ExeAndDllFromDifferentBuilds_AreReported()
    {
        var dir = NewTempDir();
        try
        {
            WriteCompleteInstall(dir);
            // 半新半旧：文件都在、体积也正常，但 exe 与主程序集不是同一次构建 → XAML/资源版本对不上
            var problems = InstallIntegrityCheck.Inspect(dir, path =>
                Path.GetFileName(path).Equals("TubaWinUi3.exe", StringComparison.OrdinalIgnoreCase)
                    ? "1.9.2+build-new"
                    : "1.8.1+build-old");

            var dll = Assert.Single(problems);
            Assert.Equal("TubaWinUi3.dll", dll.Name);
            Assert.Contains("版本与主程序不一致", dll.Reason);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Inspect_VersionMismatch_NotReportedWhenFileIsAlreadyMissing()
    {
        var dir = NewTempDir();
        try
        {
            WriteCompleteInstall(dir);
            File.Delete(Path.Combine(dir, "TubaWinUi3.dll"));

            var problems = InstallIntegrityCheck.Inspect(dir, _ => "1.9.2+build");

            var dll = Assert.Single(problems);
            Assert.Equal("TubaWinUi3.dll", dll.Name);
            Assert.Contains("缺失", dll.Reason);
            Assert.DoesNotContain("版本与主程序不一致", dll.Reason);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Inspect_MissingResourcePri_IsReportedByName()
    {
        var dir = NewTempDir();
        try
        {
            WriteCompleteInstall(dir);
            File.Delete(Path.Combine(dir, "TubaWinUi3.pri"));

            var problems = InstallIntegrityCheck.Inspect(dir, SameVersion);

            Assert.Single(problems);
            Assert.Equal("TubaWinUi3.pri", problems[0].Name);
            Assert.Contains("缺失", problems[0].Reason);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Inspect_TruncatedPri_IsReportedAsIncomplete()
    {
        var dir = NewTempDir();
        try
        {
            WriteCompleteInstall(dir);
            Write(dir, "TubaWinUi3.pri", 128); // 只剩一个空壳

            var problems = InstallIntegrityCheck.Inspect(dir, SameVersion);

            var pri = Assert.Single(problems);
            Assert.Equal("TubaWinUi3.pri", pri.Name);
            Assert.Contains("不完整", pri.Reason);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Inspect_EmptyFile_IsReported()
    {
        var dir = NewTempDir();
        try
        {
            WriteCompleteInstall(dir);
            Write(dir, "TubaWinUi3.dll", 0);

            var problems = InstallIntegrityCheck.Inspect(dir, SameVersion);

            var dll = Assert.Single(problems);
            Assert.Equal("TubaWinUi3.dll", dll.Name);
            Assert.Contains("为空", dll.Reason);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Inspect_EmptyDirectory_ReportsEveryRequiredFile()
    {
        var dir = NewTempDir();
        try
        {
            var problems = InstallIntegrityCheck.Inspect(dir, SameVersion);
            Assert.Equal(InstallIntegrityCheck.RequiredFiles.Length, problems.Count);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    /// <summary>
    /// Issue #281 现场最常见、也最难查的形态：文件齐全、体积正常、exe 与 dll 版本号还一致，
    /// 但 TubaWinUi3.pri 还是上一个版本的——只有构建时间能证明它们不是同一次 publish。
    /// </summary>
    [Fact]
    public void Inspect_StaleResourcePack_IsReported()
    {
        var dir = NewTempDir();
        try
        {
            WriteCompleteInstall(dir);
            File.SetLastWriteTimeUtc(Path.Combine(dir, "TubaWinUi3.dll"), DateTime.UtcNow);
            File.SetLastWriteTimeUtc(Path.Combine(dir, "TubaWinUi3.pri"), DateTime.UtcNow.AddDays(-4));

            var problems = InstallIntegrityCheck.Inspect(dir, SameVersion);

            var pri = Assert.Single(problems);
            Assert.Equal("TubaWinUi3.pri", pri.Name);
            Assert.Contains("同一次构建", pri.Reason);
            Assert.Contains("早于", pri.Reason);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Inspect_ResourcePackNewerThanAssembly_IsAlsoReported()
    {
        var dir = NewTempDir();
        try
        {
            WriteCompleteInstall(dir);
            File.SetLastWriteTimeUtc(Path.Combine(dir, "TubaWinUi3.dll"), DateTime.UtcNow.AddDays(-3));
            File.SetLastWriteTimeUtc(Path.Combine(dir, "TubaWinUi3.pri"), DateTime.UtcNow);

            var problems = InstallIntegrityCheck.Inspect(dir, SameVersion);

            var pri = Assert.Single(problems);
            Assert.Equal("TubaWinUi3.pri", pri.Name);
            Assert.Contains("晚于", pri.Reason);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Inspect_MissingPri_DoesNotAlsoReportBuildTime()
    {
        var dir = NewTempDir();
        try
        {
            WriteCompleteInstall(dir);
            File.Delete(Path.Combine(dir, "TubaWinUi3.pri"));

            var problems = InstallIntegrityCheck.Inspect(dir, SameVersion);

            var pri = Assert.Single(problems);
            Assert.Contains("缺失", pri.Reason);
            Assert.DoesNotContain("同一次构建", pri.Reason);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Inspect_InvalidBaseDirectory_DoesNotThrow()
    {
        var problems = InstallIntegrityCheck.Inspect(string.Empty);
        Assert.Single(problems);
        Assert.Contains("无法解析", problems[0].Reason);
    }

    [Fact]
    public void Describe_NoProblems_ReturnsEmpty()
    {
        Assert.Equal(string.Empty, InstallIntegrityCheck.Describe(Array.Empty<InstallIntegrityCheck.MissingFile>()));
    }

    [Fact]
    public void Describe_ListsFileNamesAndRepairGuidance()
    {
        var problems = new List<InstallIntegrityCheck.MissingFile>
        {
            new("MainWindow.xbf", "文件缺失"),
            new("TubaWinUi3.pri", "文件为空"),
        };

        var text = InstallIntegrityCheck.Describe(problems);

        Assert.Contains("MainWindow.xbf", text);
        Assert.Contains("TubaWinUi3.pri", text);
        Assert.Contains("重新运行安装包", text);
        Assert.Contains("彻底退出工具箱", text);
        Assert.Contains("releases/latest", text);
    }

    /// <summary>查不出具体文件也必须给出可照做的步骤，否则用户只拿到一句「XAML parsing failed.」。</summary>
    [Fact]
    public void DescribeXamlFailure_WithoutEvidence_StillGivesRepairSteps()
    {
        var text = InstallIntegrityCheck.DescribeXamlFailure(Array.Empty<InstallIntegrityCheck.MissingFile>());

        Assert.Contains("XAML parsing failed", text);
        Assert.Contains("彻底退出", text);
        Assert.Contains("重新下载", text);
        Assert.Contains("releases/latest", text);
        Assert.DoesNotContain("文件缺失", text);
    }

    [Fact]
    public void DescribeXamlFailure_WithEvidence_NamesTheFile()
    {
        var problems = new List<InstallIntegrityCheck.MissingFile> { new("TubaWinUi3.pri", "文件缺失") };

        var text = InstallIntegrityCheck.DescribeXamlFailure(problems);

        Assert.Contains("TubaWinUi3.pri", text);
        Assert.Contains("重新运行安装包", text);
        Assert.DoesNotContain("没有检出具体缺失", text);
    }

    [Fact]
    public void RequiredFiles_CoverStartupCriticalArtifacts()
    {
        Assert.Contains("TubaWinUi3.pri", InstallIntegrityCheck.RequiredFiles);
        Assert.Contains("Microsoft.ui.xaml.dll", InstallIntegrityCheck.RequiredFiles);
        Assert.Contains("TubaWinUi3.dll", InstallIntegrityCheck.RequiredFiles);
        Assert.DoesNotContain("MainWindow.xbf", InstallIntegrityCheck.RequiredFiles);
        Assert.DoesNotContain("App.xbf", InstallIntegrityCheck.RequiredFiles);
    }

    /// <summary>安装器脚本（installer*.iss）的检查清单必须与这里同源，不能一边加文件另一边漏掉。</summary>
    [Fact]
    public void InstallerScripts_CheckTheSameCriticalFiles()
    {
        var expected = InstallIntegrityCheck.RequiredFiles
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        foreach (var name in new[] { "installer.iss", "installer-x64.iss", "installer-x86.iss", "installer-arm64.iss" })
        {
            var path = Path.Combine(TestPaths.RepoRoot, "packaging", "inno", name);
            Assert.True(File.Exists(path), $"{name} 不存在");
            var script = File.ReadAllText(path);

            Assert.Contains("AppMutex=TubaWinUi3.MainInstance", script);
            Assert.Contains("if not TubaCloseRunningApp then", script);
            Assert.Contains("taskkill /IM TubaWinUi3.exe", script);

            var declared = Regex.Matches(script, @"TubaRequireFile\('([^']+)'")
                .Select(match => match.Groups[1].Value)
                .OrderBy(file => file, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            Assert.Equal(expected, declared);
        }
    }
}
