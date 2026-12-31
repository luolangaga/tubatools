using System.ComponentModel;
using TubaWinUi3.Models;
using TubaWinUi3.Services;
using Xunit;

namespace TubaWinUi3.Tests;

public sealed class DotnetInstallerPolicyTests
{
    [Theory]
    [InlineData("Valid", "Microsoft Corporation", "O=Microsoft Corporation", false, true)]
    [InlineData("NotSigned", "Microsoft Corporation", "O=Microsoft Corporation", false, false)]
    [InlineData("HashMismatch", "Microsoft Corporation", "O=Microsoft Corporation", false, false)]
    [InlineData("NotTrusted", "Microsoft Corporation", "O=Microsoft Corporation", false, false)]
    [InlineData("Valid", "Fake Microsoft Corporation", "O=Microsoft Corporation", false, false)]
    [InlineData("Valid", "Microsoft Corporation", "O=Fake Microsoft Corporation", false, false)]
    [InlineData("Valid", "Microsoft Corporation", "O=Microsoft Corporation Fake", false, false)]
    [InlineData("Valid", "Microsoft Windows", "O=Microsoft Corporation", false, false)]
    [InlineData("Valid", "Microsoft Windows", "O=Microsoft Corporation", true, true)]
    [InlineData("Valid", "Microsoft Windows", "O=Other Organization", true, false)]
    public void PublisherRequiresTrustedSignatureAndExactIdentity(string status, string name, string organization,
        bool windows, bool expected) =>
        Assert.Equal(expected, DotnetInstallerPolicy.IsTrustedPublisher(status, name, [organization], windows));

    [Theory]
    [InlineData("Valid", ".NET", "O=Microsoft Corporation", true)]
    [InlineData("HashMismatch", ".NET", "O=Microsoft Corporation", false)]
    [InlineData("Valid", ".NET", "O=Other Organization", false)]
    [InlineData("Valid", ".NET SDK", "O=Microsoft Corporation", false)]
    public void DotnetSignerIsScopedToModernDotnetInstallers(string status, string name, string organization, bool expected)
    {
        string[] subject = [$"CN={name}", organization, "L=Redmond", "S=Washington", "C=US"];
        Assert.Equal(expected, DotnetInstallerPolicy.IsTrustedPublisher(status, name, subject, allowDotnetPublisher: true));
        Assert.False(DotnetInstallerPolicy.IsTrustedPublisher(status, name, subject));
        Assert.False(DotnetInstallerPolicy.IsTrustedPublisher(status, name, subject, allowWindowsPublisher: true));
    }

    [Theory]
    [InlineData(0, "8.0.24", "Success")]
    [InlineData(0, "8.0.25", "Success")]
    [InlineData(0, "8.0.23", "Failed")]
    [InlineData(0, null, "Failed")]
    [InlineData(3010, null, "RestartRequired")]
    [InlineData(1641, "8.0.24", "RestartRequired")]
    [InlineData(1602, "8.0.24", "Cancelled")]
    [InlineData(1223, null, "Cancelled")]
    [InlineData(unchecked((int)0x80070642), null, "Cancelled")]
    [InlineData(1603, "8.0.24", "Failed")]
    [InlineData(-1, null, "Failed")]
    public async Task ExitAndDetectedStateBothMatter(int code, string? detected, string expected)
    {
        List<string> calls = [];
        var result = await DotnetInstallerPolicy.ExecuteAsync(
            _ => { calls.Add("verify"); return Task.CompletedTask; },
            () => { calls.Add("launch"); return Task.FromResult(code); },
            () => { calls.Add("detect"); return Task.FromResult(detected); }, "8.0.24", CancellationToken.None);
        Assert.Equal(new[] {"verify", "launch", "detect"}, calls);
        Assert.Equal(expected, result.Outcome.ToString());
        Assert.Equal(detected, result.InstalledVersion);
    }

    [Fact]
    public async Task RejectedSignatureCannotLaunchOrProbe()
    {
        var launches = 0;
        var probes = 0;
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DotnetInstallerPolicy.ExecuteAsync(_ => throw new InvalidOperationException("invalid signer"),
                () => { launches++; return Task.FromResult(0); },
                () => { probes++; return Task.FromResult<string?>("8.0.24"); },
                "8.0.24", CancellationToken.None));
        Assert.Equal(0, launches);
        Assert.Equal(0, probes);
    }

    [Fact]
    public async Task UacDeclineIsCancellationAndStillProbes()
    {
        var probes = 0;
        var result = await DotnetInstallerPolicy.ExecuteAsync(_ => Task.CompletedTask,
            () => throw new Win32Exception(1223),
            () => { probes++; return Task.FromResult<string?>(null); },
            "8.0.24", CancellationToken.None);
        Assert.Equal(DotnetInstallerOutcome.Cancelled, result.Outcome);
        Assert.Equal(1, probes);
    }

    [Fact]
    public async Task CancellationDuringVerificationPreventsLaunch()
    {
        using var cancel = new CancellationTokenSource();
        var launches = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            DotnetInstallerPolicy.ExecuteAsync(_ => { cancel.Cancel(); return Task.CompletedTask; },
                () => { launches++; return Task.FromResult(0); },
                () => Task.FromResult<string?>("8.0.24"), "8.0.24", cancel.Token));
        Assert.Equal(0, launches);
    }

    [Fact]
    public async Task CancellationAfterLaunchCannotAbandonInstaller()
    {
        using var cancel = new CancellationTokenSource();
        var result = await DotnetInstallerPolicy.ExecuteAsync(_ => Task.CompletedTask,
            () => { cancel.Cancel(); return Task.FromResult(0); }, () => Task.FromResult<string?>("8.0.24"),
            "8.0.24", cancel.Token);
        Assert.Equal(DotnetInstallerOutcome.Success, result.Outcome);
    }

    [Theory]
    [InlineData("4.8", "4.8.1", true)]
    [InlineData("4.8", "4.7.2", false)]
    [InlineData("3.5", "3.5 SP1", true)]
    [InlineData("11.0.0-preview.1", "11.0.0-preview.1", true)]
    [InlineData("11.0.0", "11.0.0-preview.1", false)]
    [InlineData("11.0.0-preview.1", "11.0.0", true)]
    public void DetectRequiresRequestedVersion(string requested, string present, bool expected) =>
        Assert.Equal(expected, DotnetInstallerPolicy.IsVersionPresent(requested, present));

    [Theory]
    [InlineData(false, null, DownloadItemState.Completed, DotnetInstallStatus.NotInstalled)]
    [InlineData(true, null, DownloadItemState.Completed, DotnetInstallStatus.Failed)]
    [InlineData(true, "Success", DownloadItemState.Completed, DotnetInstallStatus.Installed)]
    [InlineData(true, "RestartRequired", DownloadItemState.Completed, DotnetInstallStatus.RestartRequired)]
    [InlineData(true, "Cancelled", DownloadItemState.Cancelled, DotnetInstallStatus.Cancelled)]
    [InlineData(true, "Failed", DownloadItemState.Failed, DotnetInstallStatus.Failed)]
    public void QueueCompletionDoesNotImplyInstall(bool install, string? outcome,
        DownloadItemState state, DotnetInstallStatus expected)
    {
        var request = new DotnetInstallRequest(new DotnetInstallableItem { Version = "8.0.24" }, install);
        if (outcome is not null) request.Result = new(Enum.Parse<DotnetInstallerOutcome>(outcome), 0, null);
        Assert.Equal(expected, DotnetCompletionService.ResolveQueueStatus(state, request, null));
    }
}
