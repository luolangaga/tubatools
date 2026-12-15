using System;
using System.Runtime.InteropServices;

namespace TubaWinUi3.Services.ResourceMonitor;

/// <summary>
/// 读取进程的「效率模式」状态（Power Throttling / EcoQoS）。
/// 任务管理器进程表「状态」列的绿色叶子就是这个状态，读取只需
/// PROCESS_QUERY_LIMITED_INFORMATION 句柄，不需要管理员权限。
/// </summary>
internal static class ProcessStatusReader
{
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const int ProcessPowerThrottling = 4;
    private const uint PowerThrottlingExecutionSpeed = 0x1;

    [StructLayout(LayoutKind.Sequential)]
    private struct PowerThrottlingState
    {
        public uint Version;
        public uint ControlMask;
        public uint StateMask;
    }

    /// <summary>进程处于效率模式（EcoQoS 限制执行速度）时返回 true；打不开句柄按 false 处理。</summary>
    public static bool IsEfficiencyMode(int pid)
    {
        if (pid <= 0) return false;
        IntPtr handle = OpenProcess(ProcessQueryLimitedInformation, false, pid);
        if (handle == IntPtr.Zero) return false;
        try
        {
            var state = new PowerThrottlingState { Version = 1 };
            int size = Marshal.SizeOf<PowerThrottlingState>();
            if (!GetProcessInformation(handle, ProcessPowerThrottling, ref state, size)) return false;
            return (state.StateMask & PowerThrottlingExecutionSpeed) != 0;
        }
        catch
        {
            return false;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint access, bool inheritHandle, int pid);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetProcessInformation(IntPtr process, int infoClass, ref PowerThrottlingState info, int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);
}
