using System.Diagnostics;

namespace TubaWinUi3.Services;

/// <summary>
/// 启动期安装完整性自查（Issue #281）：便携版通过「打开文件夹 → 手动解压覆盖」更新，
/// 安装器又没有 AppMutex（程序还在托盘跑也能覆盖），一旦中途被占用/被杀软隔离/更新中断，
/// 安装目录就会留下「旧版本 exe + 新版本 XBF/DLL」或某几个文件缺失的半套文件。
/// 这时 MainWindow.InitializeComponent() 只会抛一句 XAML parsing failed.，用户无从下手。
/// 这里只做零依赖的静态检查（文件是否存在、可读、非空、exe 与主程序集是否同一次构建），把可疑文件点名出来。
/// </summary>
internal static class InstallIntegrityCheck
{
    /// <summary>主窗口 XAML 编译产物。缺失/损坏会让 MainWindow 构造直接 XamlParseException。</summary>
    internal const string MainWindowXbf = "MainWindow.xbf";

    /// <summary>应用级 XAML 编译产物（含 App.xaml 合并的 Styles 字典）。</summary>
    internal const string AppXbf = "App.xbf";

    /// <summary>资源包：Styles/*.xaml、Assets 与本地化资源的索引。</summary>
    internal const string ResourcePri = "TubaWinUi3.pri";

    internal static readonly string[] RequiredFiles =
    [
        "TubaWinUi3.exe",
        "TubaWinUi3.dll",
        MainWindowXbf,
        AppXbf,
        ResourcePri,
        "Microsoft.ui.xaml.dll",
        "Microsoft.WindowsAppRuntime.dll",
    ];

    /// <summary>疑似被截断的文件：编译产物/资源包不可能只有几百字节。</summary>
    private static readonly Dictionary<string, long> MinimumBytes = new(StringComparer.OrdinalIgnoreCase)
    {
        [MainWindowXbf] = 1024,
        [AppXbf] = 256,
        [ResourcePri] = 64 * 1024,
        ["TubaWinUi3.dll"] = 256 * 1024,
        ["Microsoft.ui.xaml.dll"] = 1024 * 1024,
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

            // XAML 编译产物必须是合法二进制；读到 XML 头说明有人把源文件误拷进安装目录。
            if (name.EndsWith(".xbf", StringComparison.OrdinalIgnoreCase) && LooksLikeXml(path))
                problems.Add(new MissingFile(name, "是 XML 源文件而不是编译产物"));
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

    private static bool LooksLikeXml(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            Span<byte> head = stackalloc byte[5];
            var read = stream.Read(head);
            if (read < 5) return false;
            // UTF-8 BOM 或直接以 '<' 开头
            return (head[0] == 0xEF && head[1] == 0xBB && head[2] == 0xBF && head[3] == (byte)'<')
                || head[0] == (byte)'<';
        }
        catch
        {
            return false;
        }
    }
}
