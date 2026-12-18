using System.Text.RegularExpressions;
using Xunit;

namespace TubaWinUi3.Tests;

/// <summary>
/// Windows App SDK 2.6.4 在多显卡/多显示器（含 RDP 会话的虚拟显示适配器）下会丢失或错位绘制文字与图标字形，
/// 2.6.5 修复；主程序和所有插件保持同一版本，避免插件与宿主引用不一致。
/// </summary>
public class WindowsAppSdkVersionTests
{
    private static readonly Version MinimumVersion = new(2, 6, 5);

    public static IEnumerable<object[]> Projects()
    {
        var root = TestPaths.RepoRoot;
        var files = new[] { Path.Combine(root, "TubaWinUi3.WinUI3", "TubaWinUi3.csproj") }
            .Concat(Directory.EnumerateFiles(Path.Combine(root, "plugins"), "*.csproj", SearchOption.AllDirectories));
        foreach (var file in files.OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            if (File.Exists(file) && File.ReadAllText(file).Contains("Include=\"Microsoft.WindowsAppSDK\"", StringComparison.Ordinal))
                yield return new object[] { Path.GetRelativePath(root, file).Replace('\\', '/') };
        }
    }

    [Fact]
    public void Projects_ReferenceSupportedWindowsAppSdk()
    {
        var entries = Projects().Select(x => (string)x[0]).ToList();
        Assert.Contains("TubaWinUi3.WinUI3/TubaWinUi3.csproj", entries);

        var versions = new HashSet<Version>();
        foreach (var relative in entries)
        {
            var text = File.ReadAllText(Path.Combine(TestPaths.RepoRoot, relative));
            var match = Regex.Match(text, "Include=\"Microsoft\\.WindowsAppSDK\"[^>]*Version=\"(?<v>\\d+\\.\\d+\\.\\d+)\"");
            Assert.True(match.Success, $"未找到 Microsoft.WindowsAppSDK 版本：{relative}");
            var version = Version.Parse(match.Groups["v"].Value);
            Assert.True(version >= MinimumVersion,
                $"{relative} 使用 Windows App SDK {version}，低于 {MinimumVersion}（2.6.4 在 RDP/多显卡下会出现文字与图标渲染丢失，见 #294）");
            versions.Add(version);
        }

        Assert.Single(versions);
    }
}