using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace TubaWinUi3.Services;

internal sealed record TrustedReleaseAsset(string Name, string Url, string Sha256, long Size);

/// <summary>
/// 无法从官方发布源取得校验信息（DNS、超时、TLS、代理、响应无法解析）。
/// 与「发布方没给摘要」「摘要不匹配」必须区分：这是没验成，不是验不过，
/// 文案不能暗示文件已损坏，否则用户会把网络问题误判成杀软或安装包问题。
/// </summary>
internal sealed class DownloadVerificationUnavailableException(string message, Exception? inner = null)
    : Exception(message, inner);

internal static class TrustedDownloads
{
    internal const string VerificationUnavailableMessage =
        "无法联网获取官方校验信息（网络不可用或发布源访问受限），暂时无法校验这个文件；文件本身未必损坏。请检查网络连接或代理后重试。";

    internal static string ParseSha256(string? digest)
    {
        if (digest?.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) == true) digest = digest[7..];
        if (digest is not { Length: 64 } || !digest.All(Uri.IsHexDigit))
            throw new InvalidDataException("发布方没有提供可信 SHA-256，已阻止使用此下载文件。请稍后重试或从官方发布页手动更新。");
        return digest.ToUpperInvariant();
    }

    /// <summary>
    /// 取官方发布清单里的可信摘要。网络/发布源不可达时抛
    /// <see cref="DownloadVerificationUnavailableException"/>（“没验成”），
    /// 清单能读到但缺少或没有合法摘要时才抛 <see cref="InvalidDataException"/>（“验不过”）。
    /// </summary>
    internal static async Task<IReadOnlyList<TrustedReleaseAsset>> LatestAssetsAsync(string repository, CancellationToken ct,
        HttpClient? client = null, string? requiredAsset = null, bool includeWebsite = true, bool preferGitHub = false)
    {
        try
        {
            return await FetchLatestAssetsAsync(repository, ct, client, requiredAsset, includeWebsite, preferGitHub);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // 调用方主动取消：保持原语义，不能伪装成网络故障。
            throw;
        }
        catch (Exception ex) when (ex is DownloadVerificationUnavailableException or InvalidDataException or ArgumentException)
        {
            // 安全拒绝的结论不能被包装成“网络问题”，否则会诱导用户无限重试。
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException
            or JsonException or System.Net.Sockets.SocketException
            or System.Security.Authentication.AuthenticationException or TimeoutException)
        {
            throw new DownloadVerificationUnavailableException(VerificationUnavailableMessage, ex);
        }
    }

    internal const string WebsiteReleaseApi = "https://tubawinui3.cn/api/releases";
    internal const string GitCodeRepository = "luolangaga/tubatool";
    internal const string GitHubRepository = "luolangaga/tubatools";

    private static async Task<IReadOnlyList<TrustedReleaseAsset>> FetchLatestAssetsAsync(string repository, CancellationToken ct,
        HttpClient? client, string? requiredAsset, bool includeWebsite, bool preferGitHub)
    {
        if (repository is not (GitCodeRepository or "jellyfin/jellyfin-ffmpeg"))
            throw new ArgumentException("未知发布源", nameof(repository));
        using var ownedClient = client is null ? CreateClient() : null;
        client ??= ownedClient!;
        if (repository != GitCodeRepository)
        {
            var github = await ReadReleaseJsonAsync(client, $"https://api.github.com/repos/{repository}/releases/latest", ct);
            var assets = ParseReleaseAssets(repository, github, isGitCode: false);
            if (!ContainsRequestedAsset(assets, requiredAsset))
                throw new InvalidDataException("官方发布源未提供所需文件的可信 SHA-256，已阻止安装。请稍后重试。");
            return assets;
        }

        // A source that answered with a current authoritative manifest but omitted the
        // digest is NOT an outage. Only when every source is unavailable may the UI offer
        // its explicit one-time unverified-install consent.
        bool hadManifest = false;
        Exception? lastUnavailable = null;
        var providers = new List<(string[] Urls, bool GitCode, bool Website)>();
        var githubProvider = (new[] { $"https://api.github.com/repos/{GitHubRepository}/releases/latest" }, false, false);
        if (includeWebsite) providers.Add((new[] { WebsiteReleaseApi }, true, true));
        if (preferGitHub) providers.Add(githubProvider);
        foreach (var host in new[] { "api.atomgit.com", "api.gitcode.com" })
        {
            var root = $"https://{host}/api/v5/repos/{GitCodeRepository}/releases";
            providers.Add((new[] { root + "/latest?type=latest", root + "?per_page=30&direction=desc" }, true, false));
        }
        if (!preferGitHub) providers.Add(githubProvider);

        foreach (var provider in providers)
        foreach (var url in provider.Urls)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var json = await ReadReleaseJsonAsync(client, url, ct, provider.Website);
                hadManifest = true;
                var assets = ParseReleaseAssets(repository, json, provider.GitCode, provider.Website);
                if (ContainsRequestedAsset(assets, requiredAsset)) return assets;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (HttpRequestException ex) when (ex.StatusCode is System.Net.HttpStatusCode.NotFound or System.Net.HttpStatusCode.BadRequest)
            { hadManifest = true; lastUnavailable = ex; }
            catch (HttpRequestException ex) when (ex.StatusCode is System.Net.HttpStatusCode.TooManyRequests or System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.Unauthorized)
            { lastUnavailable = ex; break; }
            catch (InvalidDataException) { hadManifest = true; }
            catch (JsonException) { hadManifest = true; }
            catch (Exception ex) when (ex is DownloadVerificationUnavailableException or HttpRequestException or IOException
                or OperationCanceledException or System.Net.Sockets.SocketException or System.Security.Authentication.AuthenticationException or TimeoutException)
            { lastUnavailable = ex; }
        }
        if (hadManifest)
            throw new InvalidDataException("官方发布源未提供所需文件的可信 SHA-256，已阻止安装。请稍后重试。");
        throw new DownloadVerificationUnavailableException(VerificationUnavailableMessage, lastUnavailable);
    }
    private static HttpClient CreateClient()
    {
        var handler = new HttpClientHandler { AllowAutoRedirect = false, Proxy = ProxyService.GetWebProxy() };
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("TubaWinUi3-SecureDownloads");
        return client;
    }

    private static bool ContainsRequestedAsset(IReadOnlyList<TrustedReleaseAsset> assets, string? name) =>
        assets.Count > 0 && (name is null || assets.Any(a => a.Name == name));

    private static async Task<string> ReadReleaseJsonAsync(HttpClient client, string url, CancellationToken ct, bool website = false)
    {
        using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        if (website)
        {
            // The website exposes stale/snapshot responses for its download page. These are
            // deliberately not accepted for installation trust (same-tag hotfixes can change bytes).
            var source = response.Headers.TryGetValues("X-Source", out var sources) ? sources.FirstOrDefault() : null;
            var cache = response.Headers.TryGetValues("X-Cache", out var caches) ? caches.FirstOrDefault() : null;
            if (source is not ("web-api" or "token") || cache is not ("HIT" or "MISS") ||
                response.Headers.Age is { } age && age > TimeSpan.FromMinutes(5))
                throw new DownloadVerificationUnavailableException("官网返回过期或无有效来源标记的发布清单。");
        }
        if (response.Content.Headers.ContentLength > 2 * 1024 * 1024) throw new InvalidDataException("发布清单过大");
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var bounded = new MemoryStream();
        await RequestLimits.CopyBoundedAsync(stream, bounded, 2 * 1024 * 1024, ct);
        return System.Text.Encoding.UTF8.GetString(bounded.ToArray());
    }

    internal static IReadOnlyList<TrustedReleaseAsset> ParseReleaseAssets(string repository, string json, bool isGitCode, bool isWebsite = false)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind == JsonValueKind.Array)
        {
            // GitCode's latest endpoint can return a preview; its list defaults to oldest-first.
            var stable = root.EnumerateArray().Where(IsStableRelease)
                .Select(r => (Release: r, Version: Version.TryParse(Text(r, "tag_name")?.TrimStart('v', 'V'), out var v) ? v : null))
                .Where(r => r.Version is not null).OrderByDescending(r => r.Version).FirstOrDefault();
            if (stable.Version is null) return [];
            root = stable.Release;
        }
        if (!IsStableRelease(root)) return [];
        if (repository == "luolangaga/tubatool" && (!Version.TryParse(Text(root, "tag_name")?.TrimStart('v', 'V'), out var version)
            || version <= UpdateService.CurrentVersion)) return [];
        var result = new List<TrustedReleaseAsset>();
        if (!root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array) return result;
        foreach (var asset in assets.EnumerateArray())
        {
            if (asset.ValueKind != JsonValueKind.Object || string.Equals(Text(asset, "type"), "source", StringComparison.OrdinalIgnoreCase)) continue;
            var name = Text(asset, "name") ?? "";
            if (name.Length == 0 || name != Path.GetFileName(name) || name.Contains(':') || name.Contains('\\')) continue;
            var digest = isWebsite ? Text(asset, "sha256") ?? Text(asset, "digest") : Text(asset, "digest");
            if (string.IsNullOrEmpty(digest)) continue;
            long bytes = 0;
            if (asset.TryGetProperty("size", out var size) && size.ValueKind != JsonValueKind.Null
                && (size.ValueKind != JsonValueKind.Number || !size.TryGetInt64(out bytes) || bytes < 0)) continue;
            // GitCode documents size as optional. A valid publisher digest is sufficient when it
            // is omitted; do not force these releases back onto GitHub merely for a size field.
            if (!isGitCode && bytes <= 0) continue;
            // Web API sizes originate in rounded KB. The full SHA-256, not rounded size, authorizes the bytes.
            if (isWebsite) bytes = 0;
            var url = Text(asset, "browser_download_url") ?? "";
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.UserInfo.Length != 0) continue;
            if (isGitCode)
            {
                if (!(uri.Host == "gitcode.com" || uri.Host.EndsWith(".gitcode.com", StringComparison.Ordinal)
                    || uri.Host == "atomgit.com" || uri.Host.EndsWith(".atomgit.com", StringComparison.Ordinal))) continue;
            }
            else if (uri.Host != "github.com" || !uri.AbsolutePath.StartsWith("/" + (repository == GitCodeRepository ? GitHubRepository : repository) + "/releases/download/", StringComparison.Ordinal)) continue;
            if (isWebsite)
            {
                var tag = Text(root, "tag_name");
                var path = Uri.UnescapeDataString(uri.AbsolutePath);
                var canonical = $"/{GitCodeRepository}/releases/download/{tag}/{name}";
                var apiPath = $"/api/v5/repos/{GitCodeRepository}/releases/{tag}/attach_files/{name}/download";
                if (!string.Equals(path, canonical, StringComparison.Ordinal) && !string.Equals(path, apiPath, StringComparison.Ordinal)) continue;
                // Refuse contradictory publisher fields rather than selecting whichever is convenient.
                var otherDigest = Text(asset, "digest");
                if (!string.IsNullOrEmpty(otherDigest))
                {
                    try { if (ParseSha256(otherDigest) != ParseSha256(digest)) continue; }
                    catch (InvalidDataException) { continue; }
                }
            }
            try { result.Add(new(name, url, ParseSha256(digest), bytes)); }
            catch (InvalidDataException) { /* A malformed digest cannot authorize an asset. */ }
        }
        return result;
    }

    private static string? Text(JsonElement element, string name) => element.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static bool IsStableRelease(JsonElement release) => release.ValueKind == JsonValueKind.Object
        && (!release.TryGetProperty("prerelease", out var pre) || pre.ValueKind is JsonValueKind.False or JsonValueKind.Null)
        && (!release.TryGetProperty("draft", out var draft) || draft.ValueKind is JsonValueKind.False or JsonValueKind.Null)
        && !string.Equals(Text(release, "release_status"), "pre", StringComparison.OrdinalIgnoreCase);

    internal static async Task VerifyAsync(Stream file, string expectedSha256, CancellationToken ct)
    {
        var expected = Convert.FromHexString(ParseSha256(expectedSha256));
        file.Position = 0;
        var actual = await SHA256.HashDataAsync(file, ct);
        if (!CryptographicOperations.FixedTimeEquals(expected, actual))
            throw new InvalidDataException("下载文件的 SHA-256 不匹配，已阻止使用。请删除后重新下载。");
        file.Position = 0;
    }
}

internal static class UpdatePackageTrust
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static IReadOnlyList<TrustedReleaseAsset>? _assets;
    private static DateTime _expires;

    internal static async Task<FileStream> OpenVerifiedAsync(string path, CancellationToken ct,
        Func<DownloadIntegrityMismatch, CancellationToken, Task<bool>>? confirmMismatch = null,
        Func<DownloadVerificationUnavailable, CancellationToken, Task<bool>>? confirmUnavailable = null)
    {
        var expectedDirectory = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "TubaWinUi3_Update"));
        if (!string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)), expectedDirectory, StringComparison.OrdinalIgnoreCase)
            || Path.GetExtension(path).ToLowerInvariant() is not (".exe" or ".zip"))
            throw new InvalidDataException("文件不在更新暂存目录中");
        var info = new FileInfo(path);
        if (!info.Exists || info.Length == 0) throw new InvalidDataException("更新文件不存在或为空");
        await Gate.WaitAsync(ct);
        TrustedReleaseAsset? asset = null;
        DownloadVerificationUnavailableException? unavailable = null;
        try
        {
            if (_assets is null || DateTime.UtcNow >= _expires || !_assets.Any(a => a.Name == info.Name))
            {
                try
                {
                    _assets = await TrustedDownloads.LatestAssetsAsync(TrustedDownloads.GitCodeRepository, ct, requiredAsset: info.Name);
                    _expires = DateTime.UtcNow.AddMinutes(5);
                }
                catch (DownloadVerificationUnavailableException ex) { unavailable = ex; }
            }
            if (unavailable is null) asset = _assets?.FirstOrDefault(a => a.Name == info.Name);
        }
        finally { Gate.Release(); }
        if (unavailable is null && asset is null) throw new InvalidDataException("文件未匹配到带可信摘要的官方当前更新包，已阻止安装");
        if (unavailable is not null && confirmUnavailable is null) throw unavailable;
        SafeSharePath.RejectReparsePoints(path);
        // Retain a read lock through user consent and staging/launch. Neither the unverified
        // consent nor the mismatch consent may authorize a different file or later download.
        var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.Asynchronous);
        try
        {
            if (unavailable is not null)
            {
                await AuthorizeUnverifiedAsync(info.Name, file, confirmUnavailable!, ct);
                return file;
            }
            await DownloadIntegrityPolicy.VerifyAsync(file, asset!.Sha256, info.Name, ct, confirmMismatch,
                asset.Size > 0 ? asset.Size : null, RefreshExpectedAsync);
            return file;
        }
        catch { await file.DisposeAsync(); throw; }
    }

    internal static async Task AuthorizeUnverifiedAsync(string name, Stream file,
        Func<DownloadVerificationUnavailable, CancellationToken, Task<bool>> confirm, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!IsUnverifiedUpdateCandidate(name, file))
            throw new InvalidDataException("更新包名称、版本或文件头无效，无法继续安装。");
        if (!await confirm(new DownloadVerificationUnavailable(name, file.Length), ct))
            throw new DownloadIntegrityCancelledException(ct);
        ct.ThrowIfCancellationRequested();
        file.Position = 0;
    }
    internal static bool IsUnverifiedUpdateCandidate(string name, Stream file)
    {
        var match = System.Text.RegularExpressions.Regex.Match(name,
            @"^TubaWinUi3_(Setup|Portable|Lite)_([0-9]+\.[0-9]+\.[0-9]+)_(x64|arm64|x86)\.(exe|zip)$",
            System.Text.RegularExpressions.RegexOptions.CultureInvariant);
        if (!match.Success || !Version.TryParse(match.Groups[2].Value, out var version) || version <= UpdateService.CurrentVersion)
            return false;
        bool installer = match.Groups[1].Value == "Setup";
        if (installer != (match.Groups[4].Value == "exe")) return false;
        if (file.Length < 4) return false;
        file.Position = 0;
        int first = file.ReadByte(), second = file.ReadByte();
        file.Position = 0;
        return installer ? first == 'M' && second == 'Z' : first == 'P' && second == 'K';
    }

    private static async Task<TrustedReleaseAsset?> RefreshExpectedAsync(DownloadIntegrityMismatch mismatch, CancellationToken ct)
    {
        // A website cache or local 5-minute manifest may predate a same-tag hotfix.
        // Recheck the authoritative release API first; never turn an outage into a hash match.
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
        budget.CancelAfter(TimeSpan.FromSeconds(8));
        try
        {
            var refreshed = await TrustedDownloads.LatestAssetsAsync(TrustedDownloads.GitCodeRepository, budget.Token,
                requiredAsset: mismatch.FileName, includeWebsite: false, preferGitHub: true);
            return refreshed.FirstOrDefault(x => x.Name == mismatch.FileName);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is OperationCanceledException or DownloadVerificationUnavailableException or InvalidDataException)
        { return null; }
    }
}
