using System.ComponentModel;

namespace TubaWinUi3.Services;

internal enum DotnetInstallerOutcome { Success, RestartRequired, Cancelled, Failed }

internal sealed record DotnetInstallerResult(DotnetInstallerOutcome Outcome, int ExitCode, string? InstalledVersion);

internal static class DotnetInstallerPolicy
{
    internal static bool IsTrustedPublisher(string? status, string? name, IEnumerable<string>? subjectLines,
        bool allowWindowsPublisher = false, bool allowDotnetPublisher = false) =>
        string.Equals(status, "Valid", StringComparison.Ordinal) &&
        (string.Equals(name, "Microsoft Corporation", StringComparison.Ordinal) ||
         (allowDotnetPublisher && string.Equals(name, ".NET", StringComparison.Ordinal)) ||
         (allowWindowsPublisher && string.Equals(name, "Microsoft Windows", StringComparison.Ordinal))) &&
        subjectLines?.Any(line => string.Equals(line.Trim(), "O=Microsoft Corporation", StringComparison.Ordinal)) == true;

    // The caller locks the verified installer until the elevated process exits.
    // Cancellation may prevent launch, but never abandons an already-started elevated install.
    internal static async Task<DotnetInstallerResult> ExecuteAsync(
        Func<CancellationToken, Task> verify, Func<Task<int>> launch, Func<Task<string?>> readInstalled,
        string requestedVersion, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await verify(ct).ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();

        int code;
        try { code = await launch().ConfigureAwait(false); }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { code = 1223; }

        string? installedVersion = await readInstalled().ConfigureAwait(false);
        var outcome = code switch
        {
            0 => IsVersionPresent(requestedVersion, installedVersion)
                ? DotnetInstallerOutcome.Success : DotnetInstallerOutcome.Failed,
            3010 or 1641 or unchecked((int)0x80070BC2) or unchecked((int)0x80070669)
                => DotnetInstallerOutcome.RestartRequired,
            1223 or 1602 or unchecked((int)0x800704C7) or unchecked((int)0x80070642)
                => DotnetInstallerOutcome.Cancelled,
            _ => DotnetInstallerOutcome.Failed
        };
        return new(outcome, code, installedVersion);
    }

    internal static bool IsVersionPresent(string requested, string? installed)
    {
        if (string.IsNullOrWhiteSpace(requested) || string.IsNullOrWhiteSpace(installed)) return false;
        // Registry versions of Framework 3.5 include an SP1 suffix.
        var expected = requested.Trim().TrimStart('v', 'V').Split(' ')[0];
        var actual = installed.Trim().TrimStart('v', 'V').Split(' ')[0];
        if (string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase)) return true;
        var expectedParts = expected.Split('-', 2);
        var actualParts = actual.Split('-', 2);
        if (!Version.TryParse(expectedParts[0], out var ev) || !Version.TryParse(actualParts[0], out var av))
            return false;
        if (actualParts.Length == 2)
            return false; // Conservatively require the exact requested prerelease rather than guessing its ordering.
        return av >= ev;
    }
}
