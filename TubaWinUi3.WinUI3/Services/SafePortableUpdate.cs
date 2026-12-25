using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace TubaWinUi3.Services;

/// <summary>
/// 便携版「退出后覆盖」更新（Issue #281）。
///
/// 便携版没有安装器：旧流程下载完 zip 后直接用资源管理器打开下载目录，用户往往在程序还在运行时
/// 就把文件解压覆盖进安装目录——被占用的 exe/DLL 换不掉、其余 XBF/PRI 已经换成新版本，安装目录
/// 留下半新半旧的一套，下次启动在 MainWindow.InitializeComponent 直接抛 XamlParseException。
///
/// 这里改成程序自己完成：把已校验的 zip 解压到管理员私有暂存目录 → 用同一份完整性清单确认包
/// 没有缺文件 → 生成一个纯 ASCII 的 cmd 脚本并启动 → 主进程退出 → 脚本等进程消失后用 robocopy
/// 覆盖安装目录 → 重新启动工具箱。所有路径都经环境变量传给脚本，避免中文/引号在命令行上被转义破坏。
/// </summary>
internal static class SafePortableUpdate
{
    internal const string AppFileName = "TubaWinUi3.exe";
    internal const string ScriptFileName = "apply-update.cmd";
    internal const string LogFileName = "apply-update.log";

    /// <summary>更新包解压后的条目数/总体积上限（正常完整包远低于此值，只用于拦截压缩炸弹）。</summary>
    private const int MaxEntries = 200_000;
    private const long MaxTotalBytes = 8L * 1024 * 1024 * 1024;

    /// <summary>等主进程退出的上限：退出清理最多 20 秒，留足余量；超时也继续覆盖，避免永久卡住。</summary>
    private static readonly TimeSpan WaitForExit = TimeSpan.FromSeconds(180);

    internal sealed record PreparedUpdate(
        string PayloadRoot,
        string ScriptPath,
        string LogPath,
        string StagingDirectory);

    /// <summary>
    /// 校验并解压更新包。调用方应在确认后执行，失败时抛异常（消息可直接展示给用户）。
    /// </summary>
    internal static async Task<PreparedUpdate> PrepareAsync(string archivePath, CancellationToken ct)
    {
        // 先走与安装器相同的可信清单校验；句柄在解压期间保持打开，阻止校验后被替换。
        await using var verified = await UpdatePackageTrust.OpenVerifiedAsync(
            archivePath, ct, DownloadIntegrityDialog.ConfirmAsync, DownloadIntegrityDialog.ConfirmUnavailableAsync);

        var staging = CreateStagingDirectory();
        var payload = Path.Combine(staging, "payload");
        Directory.CreateDirectory(payload);
        try
        {
            await Task.Run(() => ExtractArchive(verified, payload, ct), ct);

            var appRoot = FindApplicationRoot(payload);
            var problems = InstallIntegrityCheck.Inspect(appRoot);
            if (problems.Count > 0)
            {
                throw new InvalidDataException(
                    "更新包不完整：" + string.Join("；", problems.Select(p => $"{p.Name}（{p.Reason}）")));
            }

            return new PreparedUpdate(
                appRoot,
                Path.Combine(staging, ScriptFileName),
                Path.Combine(staging, LogFileName),
                staging);
        }
        catch
        {
            TryDeleteDirectory(staging);
            throw;
        }
    }

    /// <summary>
    /// 启动「等本进程退出 → 覆盖 → 重启」脚本。返回 true 表示脚本已在后台运行，调用方必须立刻退出。
    /// 脚本只用环境变量取路径，自身不拼接任何用户路径。
    /// </summary>
    internal static bool Start(PreparedUpdate update)
    {
        try
        {
            File.WriteAllText(update.ScriptPath, BuildScript(), new UTF8Encoding(false));

            var destination = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
            var startInfo = new ProcessStartInfo
            {
                FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
                // /d 跳过 AutoRun，/s 保留引号原样，""..." 是 cmd 处理带空格脚本路径的标准写法。
                Arguments = $"/d /s /c \"\"{update.ScriptPath}\"\"",
                WorkingDirectory = update.StagingDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            startInfo.Environment["TUBA_UPDATE_SRC"] = update.PayloadRoot;
            startInfo.Environment["TUBA_UPDATE_DST"] = destination;
            startInfo.Environment["TUBA_UPDATE_LOG"] = update.LogPath;
            startInfo.Environment["TUBA_UPDATE_PID"] = Environment.ProcessId.ToString(CultureInfo.InvariantCulture);
            startInfo.Environment["TUBA_UPDATE_WAIT_SECONDS"] =
                ((int)WaitForExit.TotalSeconds).ToString(CultureInfo.InvariantCulture);
            startInfo.Environment["TUBA_UPDATE_RESTART"] = "1";

            Process.Start(startInfo);
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[SafePortableUpdate] 更新脚本启动失败: " + ex);
            return false;
        }
    }

    /// <summary>
    /// 覆盖 / 重启脚本。刻意只用 ASCII：cmd 的代码页取决于系统（中文系统常为 936，
    /// UTF-8 beta 机器为 65001），带中文的 .cmd 在任何一种编码下都可能被读成乱码。
    /// </summary>
    internal static string BuildScript() =>
        """
        @echo off
        setlocal
        set "SRC=%TUBA_UPDATE_SRC%"
        set "DST=%TUBA_UPDATE_DST%"
        set "LOG=%TUBA_UPDATE_LOG%"
        set "PID=%TUBA_UPDATE_PID%"
        echo [%DATE% %TIME%] waiting for pid %PID%>>"%LOG%"
        set /a WAITED=0
        :wait
        tasklist /FI "PID eq %PID%" /NH 2>nul | find "%PID%" >nul
        if errorlevel 1 goto copy
        set /a WAITED+=1
        if %WAITED% GEQ %TUBA_UPDATE_WAIT_SECONDS% goto copy
        rem ping is used instead of timeout: timeout fails when stdin is not a console.
        ping -n 2 127.0.0.1 >nul
        goto wait
        :copy
        echo [%DATE% %TIME%] process exited, copying files>>"%LOG%"
        set /a ATTEMPT=0
        :retry
        set /a ATTEMPT+=1
        rem /IS forces every file to be copied: same size and timestamp must not skip an old XBF/PRI.
        robocopy "%SRC%" "%DST%" /E /IS /R:2 /W:1 /NFL /NDL /NJH /NJS /NP >>"%LOG%" 2>&1
        if not errorlevel 8 goto copied
        if %ATTEMPT% LSS 3 (
          echo [%DATE% %TIME%] copy attempt %ATTEMPT% failed, retrying>>"%LOG%"
          ping -n 4 127.0.0.1 >nul
          goto retry
        )
        echo [%DATE% %TIME%] copy FAILED>>"%LOG%"
        goto restart
        :copied
        echo [%DATE% %TIME%] copy finished>>"%LOG%"
        rd /s /q "%SRC%" 2>nul
        :restart
        if "%TUBA_UPDATE_RESTART%"=="1" start "" "%DST%\TubaWinUi3.exe"
        exit /b 0

        """.Replace("\r\n", "\n").Replace("\n", "\r\n");

    /// <summary>
    /// 解压 zip 到指定目录，拒绝越界路径与绝对路径（zip slip）以及异常的条目/体积。
    /// </summary>
    internal static void ExtractArchive(Stream archiveStream, string destination, CancellationToken ct = default)
    {
        using var archive = new ZipArchive(archiveStream, ZipArchiveMode.Read, leaveOpen: true);
        long totalBytes = 0;
        var entries = 0;

        foreach (var entry in archive.Entries)
        {
            ct.ThrowIfCancellationRequested();
            if (++entries > MaxEntries) throw new InvalidDataException("更新包文件数量异常，已停止解压");

            var relative = NormalizeEntry(entry.FullName);
            var target = Path.Combine(destination, relative);

            if (entry.Name.Length == 0)
            {
                Directory.CreateDirectory(target);
                continue;
            }

            totalBytes += entry.Length;
            if (totalBytes > MaxTotalBytes) throw new InvalidDataException("更新包解压后体积异常，已停止解压");

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using var input = entry.Open();
            using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920);
            input.CopyTo(output);
        }
    }

    /// <summary>把 zip 条目名归一化成安全的相对路径；含 ..、盘符或绝对路径一律拒绝。</summary>
    internal static string NormalizeEntry(string entryName)
    {
        var normalized = entryName.Replace('/', Path.DirectorySeparatorChar)
                                  .Replace('\\', Path.DirectorySeparatorChar)
                                  .TrimEnd(Path.DirectorySeparatorChar);
        if (normalized.Length == 0 || normalized.Contains(':'))
            throw new InvalidDataException($"更新包含有非法路径：{entryName}");

        if (Path.IsPathRooted(normalized))
            throw new InvalidDataException($"更新包含有绝对路径：{entryName}");

        var parts = normalized.Split(Path.DirectorySeparatorChar);
        if (parts.Any(part => part.Length == 0 || part == "." || part == ".."))
            throw new InvalidDataException($"更新包含有越界路径：{entryName}");

        return Path.Combine(parts);
    }

    /// <summary>在解压结果里找到真正放着 TubaWinUi3.exe 的那一层（便携包是 zip 根下的 src/）。</summary>
    internal static string FindApplicationRoot(string payloadRoot)
    {
        if (File.Exists(Path.Combine(payloadRoot, AppFileName))) return payloadRoot;

        var matches = Directory.EnumerateDirectories(payloadRoot)
            .Where(dir => File.Exists(Path.Combine(dir, AppFileName)))
            .ToList();
        if (matches.Count == 0)
            throw new InvalidDataException("更新包中未找到 " + AppFileName);

        return matches[0];
    }

    private static string CreateStagingDirectory()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "TubaWinUi3.SecureUpdates");
        if (Directory.Exists(root)) SafeSharePath.RejectReparsePoints(root);

        var directory = new DirectoryInfo(root);
        directory.Create(UpdateStaging.CreateSecurity());
        if (!UpdateStaging.IsProtected(directory.GetAccessControl()))
            throw new UnauthorizedAccessException("更新暂存目录权限不安全，已阻止自动更新");

        var staging = Path.Combine(root, Guid.NewGuid().ToString("N"));
        new DirectoryInfo(staging).Create(UpdateStaging.CreateSecurity());
        return staging;
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
        }
        catch { }
    }
}
