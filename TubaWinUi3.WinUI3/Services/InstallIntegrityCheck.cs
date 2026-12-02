using System.Diagnostics;

namespace TubaWinUi3.Services;

/// <summary>
/// 启动期安装完整性自查（Issue #281）：便携版通过「打开文件夹 → 手动解压覆盖」更新，
/// 安装器又没有 AppMutex（程序还在托盘跑也能覆盖），一旦中途被占用/被杀软隔离/更新中断，
/// 安装目录就会留下「旧版本 exe + 新版本 DLL/PRI」或某几个文件缺失的半套文件。
/// 这时 MainWindow.InitializeComponent() 只会抛一句 XAML parsing failed.，用户无从下手。
/// 这里只做零依赖的静态检查（文件是否存在、可读、非空、exe 与主程序集是否同一次构建），把可疑文件点名出来。
/// 注意：当前 WinUI 构建把 MainWindow/App 的 XAML 编译产物并入 PRI 与主程序集，publish 目录
/// 不再生成独立的 *.xbf，因此清单里不能要求这两个文件，否则正常安装会被误判成半套文件。
/// </summary>
internal static class InstallIntegrityCheck
{
    /// <summary>资源包：XAML 编译产物、Styles 与 Assets 的索引。</summary>
    internal const string ResourcePri = "TubaWinUi3.pri";

    /// <summary>WinUI XAML 运行时。Windows App SDK 自包含发布会把它放在 Microsoft.UI.Xaml 子目录。</summary>
    internal const string XamlRuntime = @"Microsoft.UI.Xaml\Microsoft.ui.xaml.dll";

    internal static readonly string[] RequiredFiles =
    [
        "TubaWinUi3.exe",
        "TubaWinUi3.dll",
        ResourcePri,
        XamlRuntime,
        "Microsoft.WindowsAppRuntime.dll",
    ];

    /// <summary>疑似被截断的文件：编译产物/资源包不可能只有几百字节。</summary>
    private static readonly Dictionary<string, long> MinimumBytes = new(StringComparer.OrdinalIgnoreCase)
    {
        [ResourcePri] = 1024 * 1024,
        ["TubaWinUi3.dll"] = 256 * 1024,
        [XamlRuntime] = 1024 * 1024,
        ["Microsoft.WindowsAppRuntime.dll"] = 256 * 1024,
    };

    /// <summary>
    /// 同一次构建产出的 exe 与主程序集版本必然相同（csproj 的 &lt;Version&gt; + 提交哈希）。
    /// 更新只覆盖了其中一部分时两者会不一致；这类半新半旧的安装体积正常，靠大小/存在性查不出来。
    /// </summary>
    internal static readonly string[] VersionPairedFiles = ["TubaWinUi3.exe", "TubaWinUi3.dll"];

    internal sealed record MissingFile(string Name, string Reason);

    /// <summary>
    /// 在给定目录里检查必备文件，返回有问题的文件（空列表 = 看起来完整）。
    /// <paramref name="readVersion"/> 仅用于测试注入；生产环境读 PE 的 ProductVersion。
    /// </summary>
    internal static List<MissingFile> Inspect(string baseDirectory, Func<string, string?>? readVersion = null)
    {
        var problems = new List<MissingFile>();
        if (string.IsNullOrWhiteSpace(baseDirectory))
        {
            problems.Add(new MissingFile("(安装目录)", "无法解析程序所在目录"));
            return problems;
        }

        foreach (var name in RequiredFiles)
        {
            var path = Path.Combine(baseDirectory, name);
            if (!File.Exists(path))
            {
                problems.Add(new MissingFile(name, "文件缺失"));
                continue;
            }

            long length;
            try { length = new FileInfo(path).Length; }
            catch (Exception ex) { problems.Add(new MissingFile(name, "无法读取：" + ex.Message)); continue; }

            if (length == 0) { problems.Add(new MissingFile(name, "文件为空")); continue; }

            if (MinimumBytes.TryGetValue(name, out var minimum) && length < minimum)
            {
                problems.Add(new MissingFile(name, $"文件疑似不完整（{length} 字节，小于 {minimum}）"));
                continue;
            }
        }

        // 两个文件都通过了存在性/大小检查时，再核对它们是否来自同一次构建。
        if (!problems.Any(p => VersionPairedFiles.Contains(p.Name, StringComparer.OrdinalIgnoreCase)))
        {
            var versionOf = readVersion ?? ReadProductVersion;
            var exeVersion = versionOf(Path.Combine(baseDirectory, "TubaWinUi3.exe"));
            var dllVersion = versionOf(Path.Combine(baseDirectory, "TubaWinUi3.dll"));
            if (exeVersion is not null && dllVersion is not null
                && !string.Equals(exeVersion, dllVersion, StringComparison.OrdinalIgnoreCase))
            {
                problems.Add(new MissingFile("TubaWinUi3.dll",
                    $"版本与主程序不一致（exe {exeVersion} / dll {dllVersion}），更新只覆盖了部分文件"));
            }
        }

        return problems;
    }

    private static string? ReadProductVersion(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            var info = FileVersionInfo.GetVersionInfo(path);
            return string.IsNullOrWhiteSpace(info.ProductVersion) ? info.FileVersion : info.ProductVersion;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>把问题列表渲染成给用户看的说明（错误窗口 / 崩溃日志共用）。</summary>
    internal static string Describe(IReadOnlyList<MissingFile> problems)
    {
        if (problems.Count == 0) return string.Empty;

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("检测到安装目录文件不完整，这通常是「更新中途被打断 / 覆盖安装时程序仍在运行 / 杀毒软件隔离了文件」造成的：");
        foreach (var problem in problems)
            sb.AppendLine($"  · {problem.Name}：{problem.Reason}");
        sb.AppendLine();
        sb.AppendLine("修复方法：关闭本程序（含托盘图标）后，重新运行安装包，或把完整便携版压缩包重新解压覆盖到当前目录；");
        sb.AppendLine("便携版更新请先彻底退出工具箱再解压，避免新旧文件混用。");
        return sb.ToString().TrimEnd();
    }
}
