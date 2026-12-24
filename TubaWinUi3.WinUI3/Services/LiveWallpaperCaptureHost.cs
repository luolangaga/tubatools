using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace TubaWinUi3.Services;

/// <summary>Explicit, parent-bound helper mode. PrintWindow never executes in the UI process.</summary>
internal static class LiveWallpaperCaptureHost
{
    private const string Switch = "--live-wallpaper-capture";
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    internal static bool IsInvocation(string[] args) => args.Length != 0 &&
        string.Equals(args[0], Switch, StringComparison.OrdinalIgnoreCase);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry
    {
        internal uint Size, Usage, ProcessId;
        internal nuint DefaultHeap;
        internal uint ModuleId, ThreadCount, ParentId;
        internal int Priority;
        internal uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] internal string Executable;
    }
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern nint CreateToolhelp32Snapshot(uint flags, uint pid);
    [DllImport("kernel32.dll", EntryPoint = "Process32FirstW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Process32First(nint snapshot, ref ProcessEntry entry);
    [DllImport("kernel32.dll", EntryPoint = "Process32NextW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Process32Next(nint snapshot, ref ProcessEntry entry);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern nint OpenProcess(uint access, int inherit, uint pid);
    [DllImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryFullProcessImageName(nint process, uint flags, StringBuilder path, ref uint size);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern uint WaitForSingleObject(nint handle, uint milliseconds);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetProcessTimes(nint process, out long creation, out long exit, out long kernel, out long user);
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint SetThreadDpiAwarenessContext(nint value);

    private static uint DirectParent()
    {
        nint snapshot = CreateToolhelp32Snapshot(2, 0);
        if (snapshot == -1 || snapshot == 0) return 0;
        try
        {
            var entry = new ProcessEntry { Size = (uint)Marshal.SizeOf<ProcessEntry>(), Executable = string.Empty };
            if (!Process32First(snapshot, ref entry)) return 0;
            do
            {
                if (entry.ProcessId == (uint)Environment.ProcessId) return entry.ParentId;
            } while (Process32Next(snapshot, ref entry));
            return 0;
        }
        finally { LiveWallpaperGpuNative.CloseHandle(snapshot); }
    }

    private static nint ValidatedParent(int candidate)
    {
        if (candidate <= 0 || candidate == Environment.ProcessId || DirectParent() != (uint)candidate) return 0;
        // SYNCHRONIZE | PROCESS_QUERY_LIMITED_INFORMATION
        nint parent = OpenProcess(0x101000, 0, (uint)candidate);
        if (parent == 0) return 0;
        var path = new StringBuilder(32768);
        uint size = (uint)path.Capacity;
        if (GetProcessTimes(parent, out long parentCreation, out _, out _, out _) &&
            GetProcessTimes(LiveWallpaperGpuNative.GetCurrentProcess(), out long childCreation, out _, out _, out _) &&
            parentCreation > 0 && parentCreation <= childCreation &&
            QueryFullProcessImageName(parent, 0, path, ref size) &&
            string.Equals(path.ToString(), Environment.ProcessPath, StringComparison.OrdinalIgnoreCase) &&
            WaitForSingleObject(parent, 0) == 0x102) return parent;
        LiveWallpaperGpuNative.CloseHandle(parent);
        return 0;
    }

    private static bool ValidToken(string token)
    {
        if (token.Length != 32) return false;
        foreach (char c in token) if (!(c is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F')) return false;
        return true;
    }

    // The private pipe is intentionally bounded. Null means EOF or malformed input.
    private static string? ReadLine(TextReader reader, int max)
    {
        var sb = new StringBuilder(Math.Min(max, 256));
        while (true)
        {
            int c = reader.Read();
            if (c < 0) return null;
            if (c == '\n') return sb.ToString();
            if (c == '\r') continue;
            if (c < 32 || sb.Length >= max) return null;
            sb.Append((char)c);
        }
    }
    private static bool ParseLong(string s, out long x) => long.TryParse(s, NumberStyles.AllowLeadingSign, Invariant, out x);
    private static bool ParseInt(string s, out int x) => int.TryParse(s, NumberStyles.AllowLeadingSign, Invariant, out x);

    // An HWND alone is not a permanent identity. A dedicated event thread is
    // needed because synchronous PrintWindow can block the helper's command loop.
    private sealed class SourceDestroyWatch:IDisposable
    {
        private readonly nint source;private readonly uint pid;
        private readonly Thread thread;private readonly ManualResetEventSlim ready=new(false);
        private readonly WinEvent callback;private uint threadId;private nint hook;private int revoked;
        internal bool Revoked=>Volatile.Read(ref revoked)!=0;
        private delegate void WinEvent(nint hook,uint type,nint hwnd,int obj,int child,uint thread,uint time);
        [StructLayout(LayoutKind.Sequential)] private struct Message {internal nint Hwnd;internal uint Msg;internal nuint WParam;internal nint LParam;internal uint Time;internal int X,Y;internal uint Private;}
        [DllImport("user32.dll")] private static extern nint SetWinEventHook(uint min,uint max,nint module,WinEvent proc,uint process,uint thread,uint flags);
        [DllImport("user32.dll")] private static extern bool UnhookWinEvent(nint h);
        [DllImport("user32.dll")] private static extern bool PeekMessageW(out Message m,nint hwnd,uint min,uint max,uint remove);
        [DllImport("user32.dll")] private static extern int GetMessageW(out Message m,nint hwnd,uint min,uint max);
        [DllImport("user32.dll")] private static extern bool PostThreadMessageW(uint thread,uint message,nuint wp,nint lp);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
        internal SourceDestroyWatch(LiveWallpaperSource s)
        {
            source=s.Handle;pid=(uint)s.ProcessId;callback=Event;thread=new Thread(Loop){IsBackground=true,Name="Wallpaper source identity watch"};
            thread.Start();if(!ready.Wait(1000)||hook==0){Dispose();throw new InvalidOperationException("Source destroy watch unavailable");}
        }
        private void Event(nint _,uint type,nint hwnd,int obj,int child,uint evThread,uint time)
        {if(type==0x8001&&hwnd==source&&obj==0&&child==0)Interlocked.Exchange(ref revoked,1);}
        private void Loop()
        {
            threadId=GetCurrentThreadId();PeekMessageW(out _,0,0,0,0);
            hook=SetWinEventHook(0x8001,0x8001,0,callback,pid,0,0);ready.Set();
            if(hook==0)return;
            try{while(GetMessageW(out _,0,0,0)>0){}}
            finally{UnhookWinEvent(hook);hook=0;}
        }
        public void Dispose(){if(threadId!=0)PostThreadMessageW(threadId,0x12,0,0);thread.Join(250);}
    }
    internal static int Run(string[] args)
    {
        if (args.Length != 2 || !IsInvocation(args) || !ValidToken(args[1])) return 2;
        // An interactive/manual launch cannot start capture from its own console.
        if (!Console.IsInputRedirected || !Console.IsOutputRedirected) return 2;
        nint parent = 0, dpi = 0;
        try
        {
            using var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false), false, 512);
            using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false), 512) { AutoFlush = true };
            string[]? fields = ReadLine(input, 1024)?.Split('|');
            if (fields is not { Length: 11 } || fields[0] != "START" || fields[1] != args[1] ||
                !ParseInt(fields[2], out int parentPid) || !ParseLong(fields[3], out long hwnd) ||
                !ParseInt(fields[4], out int pid) || !ParseLong(fields[5], out long started) ||
                !ParseInt(fields[6], out int left) || !ParseInt(fields[7], out int top) ||
                !ParseInt(fields[8], out int width) || !ParseInt(fields[9], out int height) ||
                !LiveWallpaperGpuNative.ValidSize(width, height) || hwnd == 0 || pid <= 0 || started <= 0 ||
                string.IsNullOrWhiteSpace(fields[10]) || fields[10].Length > 128) return 2;
            parent = ValidatedParent(parentPid);
            if (parent == 0) return 2;
            dpi = SetThreadDpiAwarenessContext(-4); // PER_MONITOR_AWARE_V2 for physical dimensions
            var source = new LiveWallpaperSource(hwnd, pid, started, left, top, width, height, fields[10]);
            if (!LiveWallpaperSource.TryValidate(source)) return 3;
            using var identity=new SourceDestroyWatch(source);
            if(identity.Revoked||!LiveWallpaperSource.TryValidate(source))return 3;
            using var producer = new LiveWallpaperGpuProducer(width, height);
            long shared = producer.CreateLocalFrameHandle();
            // No names or paths describing the selected source are sent back.
            output.WriteLine(FormattableString.Invariant($"HELLO|{args[1]}|{shared}|{producer.AdapterLuid}|{width}|{height}"));
            long lastSequence = 0, lastCaptureStart = long.MinValue / 2;
            while (WaitForSingleObject(parent, 0) == 0x102)
            {
                string? line = ReadLine(input, 64);
                if (line == "STOP" || line == null) return 0;
                string[] command = line.Split('|');
                if (command.Length != 2 || command[0] != "CAP" ||
                    !ParseLong(command[1], out long sequence) || sequence <= lastSequence) return 2;
                lastSequence = sequence;
                if (WaitForSingleObject(parent, 0) != 0x102) return 0;
                if (identity.Revoked||!LiveWallpaperSource.TryValidate(source))
                {
                    output.WriteLine(FormattableString.Invariant($"ERROR|{sequence}"));
                    return 3;
                }
                long now = Environment.TickCount64;
                // Defense-in-depth: one request at a time, at most 15 starts per second.
                if (now - lastCaptureStart < 66)
                {
                    output.WriteLine(FormattableString.Invariant($"BUSY|{sequence}"));
                    continue;
                }
                lastCaptureStart = now;
                bool ready;
                try { ready = producer.Capture(source); }
                catch
                {
                    output.WriteLine(FormattableString.Invariant($"ERROR|{sequence}"));
                    return 4;
                }
                if (WaitForSingleObject(parent, 0) != 0x102) return 0;
                if(identity.Revoked||!LiveWallpaperSource.TryValidate(source)){output.WriteLine(FormattableString.Invariant($"ERROR|{sequence}"));return 3;}
                output.WriteLine(ready
                    ? FormattableString.Invariant($"FRAME|{sequence}|{now}")
                    : FormattableString.Invariant($"BUSY|{sequence}"));
            }
            return 0;
        }
        catch { return 4; }
        finally
        {
            if (dpi != 0) SetThreadDpiAwarenessContext(dpi);
            if (parent != 0) LiveWallpaperGpuNative.CloseHandle(parent);
        }
    }
}
