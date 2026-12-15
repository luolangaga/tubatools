using System.Diagnostics;
using System.Security.Principal;
using Microsoft.Win32;

namespace TubaWinUi3.Services;

/// <summary>
/// 系统任务管理器接管：通过 IFEO（Image File Execution Options）把 taskmgr.exe 的
/// 调试器指向本程序，使 Ctrl+Shift+Esc、Ctrl+Alt+Del、Win+X、任务栏右键等所有最终
/// 启动 taskmgr.exe 的入口都落到这里。
///
/// 与普通启动不同，Debugger 带了 <see cref="DetailsArg"/>：被劫持启动时不再先显示
/// 工具箱主窗口再跳转，而是直接打开「详细信息」独立窗口。
/// 整个过程可逆，首次启用会备份机器上已有的 Debugger 值，恢复时原样写回。
/// </summary>
public static class TaskManagerReplacementService
{
    /// <summary>劫持启动时传给本程序的开关：直接打开详细信息窗口。</summary>
    public const string DetailsArg = "--taskmgr-details";

    private const string IfeoKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\taskmgr.exe";
    private const string BackupCapturedKey = "TaskMgrReplacement.BackupCaptured";
    private const string OriginalExistsKey = "TaskMgrReplacement.OriginalExists";
    private const string OriginalValueKey = "TaskMgrReplacement.OriginalValue";

    public static bool IsElevated
    {
        get
        {
            try
            {
                using var identity = WindowsIdentity.GetCurrent();
                return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }
    }

    public static string ExecutablePath
    {
        get
        {
            try
            {
                var path = Environment.ProcessPath;
                if (!string.IsNullOrWhiteSpace(path)) return Path.GetFullPath(path);
            }
            catch { }
            try { return Process.GetCurrentProcess().MainModule?.FileName ?? ""; }
            catch { return ""; }
        }
    }

    public static TaskManagerReplacementStatus GetStatus()
    {
        try
        {
            var debugger = ReadDebugger();
            var current = ExecutablePath;
            var replacedByUs = !string.IsNullOrWhiteSpace(debugger) && IsManagedByUs(debugger, current);
            var replacedByOther = !string.IsNullOrWhiteSpace(debugger) && !replacedByUs;
            return new TaskManagerReplacementStatus(
                IsElevated, replacedByUs, replacedByOther, debugger, current, null);
        }
        catch (Exception ex)
        {
            return new TaskManagerReplacementStatus(
                IsElevated, false, false, null, ExecutablePath,
                $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    public static void Enable()
    {
        RequireElevation();
        var current = ExecutablePath;
        if (string.IsNullOrWhiteSpace(current))
            throw new InvalidOperationException("无法确定本程序路径，任务管理器接管没有启用。");

        using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var key = baseKey.CreateSubKey(IfeoKey, true)
            ?? throw new InvalidOperationException("无法打开任务管理器 IFEO 注册表项。");

        // 只在第一次启用时保存机器原值；后续切换只更新路径，不能把备份覆盖成自己的值。
        if (!AppSettings.GetBool(BackupCapturedKey))
        {
            var existing = key.GetValue("Debugger", null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
            AppSettings.Set(OriginalExistsKey, existing is not null);
            if (existing is not null) AppSettings.Set(OriginalValueKey, existing);
            else AppSettings.Remove(OriginalValueKey);
            AppSettings.Set(BackupCapturedKey, true);
        }

        // 带 --taskmgr-details：劫持后直接拉起「详细信息」独立窗口，不再先显示工具箱再跳转。
        key.SetValue("Debugger", $"\"{current}\" {DetailsArg}", RegistryValueKind.String);
    }

    public static void Disable()
    {
        RequireElevation();

        // 如果 Debugger 由别的程序设置、而本程序没备份过它，绝不擅自删除别人的接管。
        var existing = ReadDebugger();
        if (!string.IsNullOrWhiteSpace(existing)
            && !IsManagedByUs(existing, ExecutablePath)
            && !AppSettings.GetBool(BackupCapturedKey))
            throw new InvalidOperationException("taskmgr.exe 当前由其他程序接管，图吧工具箱不会删除它。请先确认来源后再操作。");

        using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var key = baseKey.OpenSubKey(IfeoKey, true);
        if (key is not null)
        {
            if (AppSettings.GetBool(BackupCapturedKey) && AppSettings.GetBool(OriginalExistsKey))
            {
                var original = AppSettings.Get(OriginalValueKey);
                if (!string.IsNullOrWhiteSpace(original))
                    key.SetValue("Debugger", original, RegistryValueKind.String);
                else
                    key.DeleteValue("Debugger", false);
            }
            else
            {
                key.DeleteValue("Debugger", false);
            }
        }

        AppSettings.Set(BackupCapturedKey, false);
        AppSettings.Set(OriginalExistsKey, false);
        AppSettings.Remove(OriginalValueKey);
    }

    /// <summary>把已启用的接管路径更新为当前 exe（程序目录变动后调用）。</summary>
    public static void RefreshPath()
    {
        if (!IsElevated) return;
        if (!AppSettings.GetBool(BackupCapturedKey)) return;

        var existing = ReadDebugger();
        if (string.IsNullOrWhiteSpace(existing)) return;

        var existingExe = ExtractExecutable(existing);
        if (PathsEqual(existingExe, ExecutablePath)) return;

        // 只接管仍然指向本程序的旧路径；别的程序的接管绝不碰。
        var currentName = Path.GetFileName(ExecutablePath);
        if (!string.Equals(Path.GetFileName(existingExe), currentName, StringComparison.OrdinalIgnoreCase))
            return;

        // 开发目录里的 Debug 构建不反向覆盖发行版的路径。
        if (ExecutablePath.Contains(@"\bin\", StringComparison.OrdinalIgnoreCase)) return;

        Enable();
    }

    /// <summary>命令行是否来自任务管理器接管（显式开关，或 IFEO 附加的 taskmgr.exe 原路径）。</summary>
    public static bool IsTaskManagerLaunch(IEnumerable<string> args)
    {
        foreach (var raw in args)
        {
            var arg = raw.Trim().Trim('"');
            if (arg.Length == 0) continue;
            if (string.Equals(arg, DetailsArg, StringComparison.OrdinalIgnoreCase)) return true;
            // IFEO 会把被劫持程序的原始命令行附在 Debugger 后面：
            // 旧注册表值（只写了 exe）或手动配置时，识别 taskmgr.exe 作为兜底。
            if (arg.EndsWith(@"\taskmgr.exe", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "taskmgr.exe", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static bool IsManagedByUs(string debugger, string current)
    {
        var exe = ExtractExecutable(debugger);
        if (PathsEqual(exe, current)) return true;
        // exe 名字相同但目录变了（换安装位置）：仍视为本程序，由 RefreshPath 修正。
        var currentName = string.IsNullOrWhiteSpace(current) ? "" : Path.GetFileName(current);
        return debugger.Contains(DetailsArg, StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(currentName)
            && string.Equals(Path.GetFileName(exe), currentName, StringComparison.OrdinalIgnoreCase);
    }

    private static string? ReadDebugger()
    {
        using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var key = baseKey.OpenSubKey(IfeoKey, false);
        return key?.GetValue("Debugger", null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
    }

    private static void RequireElevation()
    {
        if (!IsElevated)
            throw new UnauthorizedAccessException("替换系统任务管理器需要管理员权限，请以管理员身份运行图吧工具箱。");
    }

    private static string ExtractExecutable(string command)
    {
        var value = command.Trim();
        if (value.Length == 0) return "";
        if (value[0] == '"')
        {
            var end = value.IndexOf('"', 1);
            return end > 1 ? value.Substring(1, end - 1) : value.Trim('"');
        }

        // 未加引号的路径可能带参数；优先按完整字符串判断是否存在文件。
        if (File.Exists(value)) return value;
        var space = value.IndexOf(' ');
        return space > 0 ? value[..space] : value;
    }

    private static bool PathsEqual(string left, string right)
    {
        if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right)) return false;
        try
        {
            return string.Equals(
                Path.GetFullPath(left.Trim().Trim('"')),
                Path.GetFullPath(right.Trim().Trim('"')),
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return string.Equals(left.Trim().Trim('"'), right.Trim().Trim('"'), StringComparison.OrdinalIgnoreCase);
        }
    }
}

public sealed record TaskManagerReplacementStatus(
    bool IsElevated,
    bool Enabled,
    bool ReplacedByOther,
    string? Debugger,
    string ExecutablePath,
    string? Error);
