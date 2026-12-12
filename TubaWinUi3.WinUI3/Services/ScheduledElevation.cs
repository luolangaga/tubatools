using System.Diagnostics;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Text.Json;

namespace TubaWinUi3.Services;

/// <summary>
/// 免 UAC 提权启动：用「按需运行 + 最高权限」的计划任务托管提权实例。
///
/// 第一次在设置里启用需要一次管理员授权（注册任务本身要求管理员）；之后从任何入口启动——
/// 包括 IFEO 劫持 taskmgr.exe、开始菜单、双击——都只走这条链路：
///   普通权限进程写一份「启动意图」→ schtasks /Run → 立即退出
///   → 计划任务服务拉起最高权限实例（不弹 UAC）→ 读回意图 → 正常开窗
/// 任务没有登录触发器，不会开机自启，只按需运行；关闭时删除任务即可完全恢复原状。
/// </summary>
internal static class ScheduledElevation
{
    internal const string TaskName = "TubaWinUi3_Elevated";
    internal const string FromTaskArg = "--from-scheduled-task";
    internal const string RegisterArg = "--register-no-uac-task";
    internal const string UnregisterArg = "--remove-no-uac-task";

    private static string IntentPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TubaWinUi3", "elevated-intent.json");

    /// <summary>计划任务是否已注册（schtasks /Query，约几十毫秒）。</summary>
    internal static bool IsTaskRegistered()
    {
        try
        {
            var psi = new ProcessStartInfo("schtasks.exe", $"/Query /TN \"{TaskName}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var process = Process.Start(psi);
            if (process is null) return false;
            process.WaitForExit(4000);
            return process.HasExited && process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>注册计划任务（需要管理员）。任务只按需运行，无登录/开机触发器。MSIX 包内不适用，直接拒绝。</summary>
    internal static bool Register()
    {
        if (RuntimeHelper.IsPackagedContext) return false;
        try
        {
            var exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe)) return false;
            var sid = WindowsIdentity.GetCurrent().User?.Value;
            if (string.IsNullOrEmpty(sid)) return false;
            var workDir = Path.GetDirectoryName(exe) ?? "";

            var xml = $"""
                <?xml version="1.0" encoding="UTF-16"?>
                <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
                  <RegistrationInfo>
                    <Description>TubaWinUi3 免 UAC 提权启动（按需运行，最高权限，不开机自启）</Description>
                  </RegistrationInfo>
                  <Triggers />
                  <Principals>
                    <Principal id="Author">
                      <UserId>{sid}</UserId>
                      <LogonType>InteractiveToken</LogonType>
                      <RunLevel>HighestAvailable</RunLevel>
                    </Principal>
                  </Principals>
                  <Settings>
                    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
                    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                    <AllowHardTerminate>true</AllowHardTerminate>
                    <StartWhenAvailable>false</StartWhenAvailable>
                    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>
                    <IdleSettings>
                      <StopOnIdleEnd>false</StopOnIdleEnd>
                      <RestartOnIdle>false</RestartOnIdle>
                    </IdleSettings>
                    <AllowStartOnDemand>true</AllowStartOnDemand>
                    <Enabled>true</Enabled>
                    <Hidden>false</Hidden>
                    <RunOnlyIfIdle>false</RunOnlyIfIdle>
                    <WakeToRun>false</WakeToRun>
                    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
                    <Priority>7</Priority>
                  </Settings>
                  <Actions Context="Author">
                    <Exec>
                      <Command>{XmlEscape(exe)}</Command>
                      <Arguments>{FromTaskArg}</Arguments>
                      <WorkingDirectory>{XmlEscape(workDir)}</WorkingDirectory>
                    </Exec>
                  </Actions>
                </Task>
                """;

            var tempFile = Path.Combine(Path.GetTempPath(), $"tuba-elevated-{Guid.NewGuid():N}.xml");
            File.WriteAllText(tempFile, xml, Encoding.Unicode);
            try
            {
                return RunSchtasks($"/Create /TN \"{TaskName}\" /XML \"{tempFile}\" /F");
            }
            finally
            {
                try { File.Delete(tempFile); } catch { }
            }
        }
        catch
        {
            return false;
        }
    }

    /// <summary>删除计划任务（需要管理员）。</summary>
    internal static bool Unregister() => RunSchtasks($"/Delete /TN \"{TaskName}\" /F");

    /// <summary>
    /// 写启动意图并用计划任务拉起最高权限实例（不弹 UAC）。
    /// 返回 false 表示没走通，调用方应回退到 runas。
    /// </summary>
    internal static bool TryRunWithIntent(IReadOnlyList<string> args)
    {
        try
        {
            var dir = Path.GetDirectoryName(IntentPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(IntentPath, JsonSerializer.Serialize(args));
            if (RunSchtasks($"/Run /TN \"{TaskName}\"")) return true;
            try { File.Delete(IntentPath); } catch { }
            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 提权（计划任务）实例启动时读回原始启动参数。
    /// 超过 60 秒的意图视为过期（上次任务启动失败留下的残渣），不再使用。
    /// </summary>
    internal static string[] ConsumeIntent()
    {
        try
        {
            if (!File.Exists(IntentPath)) return [];
            if (DateTime.UtcNow - File.GetLastWriteTimeUtc(IntentPath) > TimeSpan.FromSeconds(60))
            {
                File.Delete(IntentPath);
                return [];
            }
            var json = File.ReadAllText(IntentPath);
            File.Delete(IntentPath);
            return JsonSerializer.Deserialize<string[]>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }

    /// <summary>把 --from-scheduled-task 替换成意图文件里的原始参数。</summary>
    internal static string[] ResolveLaunchArgs(string[] args)
    {
        if (!args.Any(a => Eq(a, FromTaskArg))) return args;
        var intent = ConsumeIntent();
        var rest = args.Where(a => !Eq(a, FromTaskArg)).ToArray();
        return [.. intent, .. rest];
    }

    /// <summary>
    /// 非打包、非管理员、非截图旁路、任务已注册、且是「要开窗口」的启动时，
    /// 用计划任务拉起提权实例并让当前进程退出。--copy-path / MCP / CLI 等
    /// 无窗口模式与未知参数一律不接管，避免改变它们的行为。
    /// </summary>
    internal static bool TryRunViaTask(IReadOnlyList<string> args)
    {
        if (RuntimeHelper.IsPackagedContext) return false;
        if (Environment.GetEnvironmentVariable("TUBA_SCREENSHOT_NOELEVATE") == "1") return false;
        if (args.Any(a => Eq(a, FromTaskArg) || Eq(a, RegisterArg) || Eq(a, UnregisterArg))) return false;
        if (LaunchElevation.IsRunningAsAdmin()) return false;
        if (!LaunchElevation.IsPlainWindowLaunch(args)
            && !TaskManagerReplacementService.IsTaskManagerLaunch(args)) return false;
        if (!IsTaskRegistered()) return false;
        return TryRunWithIntent(args.ToArray());
    }

    /// <summary>提权实例处理 --register-no-uac-task / --remove-no-uac-task，并把参数从本次启动里剔除。</summary>
    internal static string[] HandleSetupArgs(string[] args)
    {
        if (args.Any(a => Eq(a, RegisterArg)) && LaunchElevation.IsRunningAsAdmin())
            Register();
        if (args.Any(a => Eq(a, UnregisterArg)) && LaunchElevation.IsRunningAsAdmin())
            Unregister();
        return args.Where(a => !Eq(a, RegisterArg) && !Eq(a, UnregisterArg)).ToArray();
    }

    private static bool RunSchtasks(string arguments)
    {
        try
        {
            var psi = new ProcessStartInfo("schtasks.exe", arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var process = Process.Start(psi);
            if (process is null) return false;
            process.WaitForExit(8000);
            return process.HasExited && process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private static string XmlEscape(string value) => SecurityElement.Escape(value) ?? value;

    private static bool Eq(string token, string flag)
        => string.Equals(token?.Trim().Trim('"'), flag, StringComparison.OrdinalIgnoreCase);
}
