using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;

namespace TubaWinUi3.Services.Plugins;

/// <summary>Recover only after affirmative crash evidence, not merely a missing cleanup callback.</summary>
internal static class PluginSessionMarker
{
    internal sealed record State(bool CleanExit, DateTimeOffset Utc, bool ConfirmedCrash = false,
        int ProcessId = 0, long ProcessStartFileTime = 0);

    private static readonly object Gate = new();
    private static State? _current;
    private static State? _previous;
    internal static string DefaultPath => Path.Combine(PluginManager.Root, "session.json");
    internal static string PathOverride { get; set; } = "";
    private static string FilePath => PathOverride.Length > 0 ? PathOverride : DefaultPath;

    internal static bool BeginSession()
    {
        lock (Gate)
        {
            _previous = Read();
            long start = 0;
            try { using var process = Process.GetCurrentProcess(); start = process.StartTime.ToUniversalTime().ToFileTimeUtc(); }
            catch { }
            _current = new State(false, DateTimeOffset.UtcNow, false, Environment.ProcessId, start);
            Write(_current);
            return IsConfirmedCrash(_previous);
        }
    }

    // Legacy markers, forced termination, OS shutdown and power loss do not establish a crash.
    internal static bool LastExitWasUnclean() => IsConfirmedCrash(Read());
    private static bool IsConfirmedCrash(State? state) => state is { CleanExit: false, ConfirmedCrash: true };

    internal static void MarkCrash()
    {
        lock (Gate)
        {
            if (_current is null || _current.CleanExit || _current.ConfirmedCrash) return;
            _current = _current with { ConfirmedCrash = true };
            Write(_current);
        }
    }

    internal static void MarkClean()
    {
        lock (Gate)
        {
            _current = (_current ?? new State(true, DateTimeOffset.UtcNow)) with { CleanExit = true, ConfirmedCrash = false };
            Write(_current);
        }
    }

    // The application may fail fast in native code before either managed exception callback.
    // A narrowly matched Event 1000 can establish that crash without misclassifying a kill.
    // Run after the window exists, with a timeout so event-log latency never stalls startup.
    internal static async Task<bool> CheckPreviousNativeCrashAsync()
    {
        State? state;
        lock (Gate) state = _previous;
        if (state is not { CleanExit: false, ConfirmedCrash: false, ProcessId: > 0, ProcessStartFileTime: > 0 }) return false;
        try
        {
            return await Task.Run(() => HasNativeCrash(state)).WaitAsync(TimeSpan.FromMilliseconds(500)).ConfigureAwait(false);
        }
        catch { return false; }
    }

    private static bool HasNativeCrash(State state)
    {
        try
        {
            var since = DateTime.FromFileTimeUtc(state.ProcessStartFileTime).ToString("yyyy-MM-ddTHH:mm:ss.fffffffZ", CultureInfo.InvariantCulture);
            var query = new EventLogQuery("Application", PathType.LogName,
                $"*[System[Provider[@Name='Application Error'] and EventID=1000 and TimeCreated[@SystemTime >= '{since}']]] and *[EventData[Data[@Name='AppName']='TubaWinUi3.exe']]")
            { ReverseDirection = true, TolerateQueryErrors = true };
            using var reader = new EventLogReader(query);
            for (int i = 0; i < 32; i++)
            {
                using var record = reader.ReadEvent(TimeSpan.FromMilliseconds(20));
                if (record is null) break;
                if (MatchesNativeCrash(state, record.ToXml())) return true;
            }
        }
        catch { }
        return false;
    }

    internal static bool MatchesNativeCrash(State state, string xml)
    {
        if (state.CleanExit || state.ProcessId <= 0 || state.ProcessStartFileTime <= 0) return false;
        try
        {
            var root = XElement.Parse(xml);
            var ns = root.Name.Namespace;
            var system = root.Element(ns + "System");
            if (system?.Element(ns + "EventID")?.Value != "1000" ||
                system.Element(ns + "Provider")?.Attribute("Name")?.Value != "Application Error") return false;
            var data = root.Element(ns + "EventData");
            string? Field(string name) => data?.Elements(ns + "Data").FirstOrDefault(x => x.Attribute("Name")?.Value == name)?.Value;
            if (!string.Equals(Field("AppName"), "TubaWinUi3.exe", StringComparison.OrdinalIgnoreCase)) return false;
            return ParseNumber(Field("ProcessId"), out var pid) && pid == (ulong)state.ProcessId &&
                ParseNumber(Field("ProcessCreationTime"), out var start) && start == (ulong)state.ProcessStartFileTime;
        }
        catch { return false; }
    }

    private static bool ParseNumber(string? text, out ulong value) =>
        text?.StartsWith("0x", StringComparison.OrdinalIgnoreCase) == true
            ? ulong.TryParse(text.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value)
            : ulong.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);

    private static State? Read()
    {
        try { return File.Exists(FilePath) ? JsonSerializer.Deserialize<State>(File.ReadAllText(FilePath)) : null; }
        catch { return null; }
    }

    private static void Write(State state)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath + ".tmp", JsonSerializer.Serialize(state));
            File.Move(FilePath + ".tmp", FilePath, true);
        }
        catch { } // recovery feature must never prevent startup or exit
    }
}
