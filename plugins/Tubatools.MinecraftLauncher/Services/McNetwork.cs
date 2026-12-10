using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace Tubatools.MinecraftLauncher.Services;

internal sealed record McVersionSummary(string Id, string Type, string Url, DateTime ReleaseTime, string? Sha1);

internal sealed class McVersionManifest
{
    public List<McVersionSummary> Versions { get; } = [];
    public string? LatestRelease { get; set; }
    public string? LatestSnapshot { get; set; }
    public DateTime FetchedAt { get; set; }
}

/// <summary>Mojang 版本清单。与 PCL 一样优先使用镜像，失败自动回退官方源。</summary>
internal static class McVersionManifestClient
{
    public static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(15);

    public static McVersionManifest Parse(string json)
    {
        var root = McJson.ParseObject(json);
        var manifest = new McVersionManifest
        {
            LatestRelease = root.Obj("latest")?.Str("release"),
            LatestSnapshot = root.Obj("latest")?.Str("snapshot"),
            FetchedAt = DateTime.Now
        };

        if (root["versions"] is JsonArray versions)
            foreach (var node in versions)
            {
                var id = node.Str("id");
                var url = node.Str("url");
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(url)) continue;
                manifest.Versions.Add(new McVersionSummary(
                    id,
                    node.Str("type") ?? "release",
                    url,
                    node.Date("releaseTime", DateTime.MinValue),
                    node.Str("sha1")));
            }

        return manifest;
    }

    public static async Task<McVersionManifest> FetchAsync(HttpClient http, string mode, string cacheDirectory,
        bool ignoreCache, CancellationToken ct)
    {
        var cachePath = Path.Combine(cacheDirectory, "version_manifest_v2.json");
        if (!ignoreCache && File.Exists(cachePath) &&
            DateTime.UtcNow - File.GetLastWriteTimeUtc(cachePath) < CacheTtl)
        {
            try
            {
                var cached = Parse(await File.ReadAllTextAsync(cachePath, ct));
                if (cached.Versions.Count > 0) return cached;
            }
            catch
            {
                // 缓存损坏时重新下载。
            }
        }

        var errors = new List<string>();
        foreach (var url in McMirror.ManifestUrls(mode))
        {
            try
            {
                var text = await McHttp.GetStringAsync(http, url, TimeSpan.FromSeconds(30), ct);
                var manifest = Parse(text);
                if (manifest.Versions.Count == 0)
                    throw new InvalidDataException("版本清单为空。");
                Directory.CreateDirectory(cacheDirectory);
                var temp = cachePath + ".tmp";
                await File.WriteAllTextAsync(temp, text, ct);
                File.Move(temp, cachePath, true);
                return manifest;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                errors.Add($"{url}：{ex.Message}");
            }
        }

        throw new HttpRequestException("无法获取 Minecraft 版本清单。\n" + string.Join("\n", errors));
    }
}

/// <summary>统一的 HttpClient 与单次请求超时。</summary>
internal static class McHttp
{
    private static readonly Lazy<HttpClient> Shared = new(() =>
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            AllowAutoRedirect = true,
            MaxConnectionsPerServer = 64,
            UseCookies = false
        };
        var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Tubatools.MinecraftLauncher", "1.0"));
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("(+https://github.com/luolangaga/tubawinui3)"));
        return client;
    });

    public static HttpClient Client => Shared.Value;

    public static async Task<HttpResponseMessage> GetAsync(HttpClient http, string url, HttpCompletionOption option,
        TimeSpan timeout, CancellationToken ct)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(timeout);
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        return await http.SendAsync(request, option, timeoutCts.Token);
    }

    public static async Task<string> GetStringAsync(HttpClient http, string url, TimeSpan timeout, CancellationToken ct)
    {
        using var response = await GetAsync(http, url, HttpCompletionOption.ResponseContentRead, timeout, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(ct);
    }

    /// <summary>POST JSON（Modrinth 的 version_files 系列接口需要批量哈希查询）。</summary>
    public static async Task<string> PostJsonAsync(HttpClient http, string url, string body, TimeSpan timeout,
        CancellationToken ct)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(timeout);
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using var response = await http.PostAsync(url, content, timeoutCts.Token);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(ct);
    }

    public static string Sha1File(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA1.HashData(stream)).ToLowerInvariant();
    }
}

internal sealed record McDownloadItem(
    string Url,
    string TargetPath,
    string? Sha1 = null,
    long Size = -1,
    string Label = "",
    string? FallbackUrl = null);

internal sealed record McDownloadFailure(string Label, string Error);

internal sealed record McDownloadProgress(int Done, int Total, string Label, long BytesDone = 0, long BytesTotal = 0);

internal static class McDownloader
{
    /// <summary>并发下载：已存在且大小一致的文件直接跳过；失败条目跳过并在结束时统一汇总。</summary>
    public static async Task<(int Completed, List<McDownloadFailure> Failures)> DownloadAsync(
        HttpClient http,
        IReadOnlyList<McDownloadItem> items,
        int concurrency,
        IProgress<McDownloadProgress>? progress,
        Action<string>? log,
        CancellationToken ct)
    {
        if (items.Count == 0) return (0, []);

        var failures = new List<McDownloadFailure>();
        var failureLock = new object();
        var completed = 0;
        var index = 0;
        var totalBytes = items.Sum(item => Math.Max(0L, item.Size));
        var bytesDone = 0L;
        var lastReport = Environment.TickCount64;

        // 断点续传：已下载完整的文件与 .part 残留计入起始字节，速度 / 剩余时间才准确。
        foreach (var item in items)
        {
            if (item.Size <= 0) continue;
            var part = item.TargetPath + ".part";
            if (File.Exists(item.TargetPath))
            {
                if (new FileInfo(item.TargetPath).Length == item.Size)
                    Interlocked.Add(ref bytesDone, item.Size);
            }
            else if (File.Exists(part))
            {
                Interlocked.Add(ref bytesDone, Math.Min(new FileInfo(part).Length, item.Size));
            }
        }

        void Report(string label)
        {
            progress?.Report(new McDownloadProgress(
                Volatile.Read(ref completed),
                items.Count,
                label,
                Interlocked.Read(ref bytesDone),
                totalBytes));
        }

        // 分块读流时按字节累加；最多每 200ms 汇报一次，避免高频 UI 刷新。
        void OnChunk(long chunk)
        {
            Interlocked.Add(ref bytesDone, chunk);
            var now = Environment.TickCount64;
            if (now - Volatile.Read(ref lastReport) < 200) return;
            Volatile.Write(ref lastReport, now);
            Report("正在下载");
        }

        await Parallel.ForEachAsync(items,
            new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, concurrency), CancellationToken = ct },
            async (item, token) =>
            {
                var slot = Interlocked.Increment(ref index);
                var label = string.IsNullOrWhiteSpace(item.Label) ? Path.GetFileName(item.TargetPath) : item.Label;
                try
                {
                    if (await IsUpToDateAsync(item, token))
                    {
                        Interlocked.Increment(ref completed);
                        Interlocked.Add(ref bytesDone, Math.Max(0L, item.Size));
                        Report(label);
                        return;
                    }

                    await DownloadOneAsync(http, item, token, OnChunk);
                    Interlocked.Increment(ref completed);
                    Report(label);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    lock (failureLock)
                        failures.Add(new McDownloadFailure(label, ex.Message));
                    log?.Invoke($"[下载失败] {label}：{ex.Message}");
                    Interlocked.Increment(ref completed);
                    Report(label);
                }
            });

        return (completed, failures);
    }

    private static async Task<bool> IsUpToDateAsync(McDownloadItem item, CancellationToken ct)
    {
        if (!File.Exists(item.TargetPath)) return false;
        var info = new FileInfo(item.TargetPath);
        if (item.Size > 0) return info.Length == item.Size;
        if (!string.IsNullOrWhiteSpace(item.Sha1))
            return string.Equals(McHttp.Sha1File(item.TargetPath), item.Sha1, StringComparison.OrdinalIgnoreCase);
        return info.Length > 0;
    }

    /// <summary>
    /// 单文件下载：保留 .part，失败 / 取消都不删；下次对同一 URL 发 Range 请求从断点续传。
    /// 服务器忽略 Range（返回 200）时自动从头重下；SHA-1 不符则丢弃临时文件重来。
    /// </summary>
    private static async Task DownloadOneAsync(HttpClient http, McDownloadItem item, CancellationToken ct,
        Action<long>? onChunk = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(item.TargetPath)!);
        var part = item.TargetPath + ".part";
        Exception? last = null;

        var urls = new List<string> { item.Url };
        if (!string.IsNullOrWhiteSpace(item.FallbackUrl) &&
            !string.Equals(item.FallbackUrl, item.Url, StringComparison.OrdinalIgnoreCase))
            urls.Add(item.FallbackUrl);

        // 镜像被判定不可用时直接把官方源提到最前。
        if (urls.Count > 1 && McMirrorHealth.MirrorDown && McMirrorHealth.IsMirror(urls[0]))
            urls.Reverse();

        foreach (var url in urls)
        {
            var isMirror = McMirrorHealth.IsMirror(url);
            var attempts = isMirror && urls.Count > 1 ? 1 : 2;
            for (var attempt = 0; attempt < attempts; attempt++)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    await DownloadToPartAsync(http, url, item, part, onChunk, ct);

                    if (!string.IsNullOrWhiteSpace(item.Sha1))
                    {
                        var actual = McHttp.Sha1File(part);
                        if (!string.Equals(actual, item.Sha1, StringComparison.OrdinalIgnoreCase))
                        {
                            TryDelete(part);
                            throw new InvalidDataException($"SHA-1 校验失败（期望 {item.Sha1}，实际 {actual}）");
                        }
                    }

                    if (File.Exists(item.TargetPath))
                        File.SetAttributes(item.TargetPath, FileAttributes.Normal);
                    File.Move(part, item.TargetPath, true);
                    McMirrorHealth.ReportSuccess(url);
                    return;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    // 用户取消 / 关闭程序：保留 .part，下次续传。
                    throw;
                }
                catch (Exception ex)
                {
                    last = ex;
                    McMirrorHealth.ReportFailure(url);
                    if (attempt == attempts - 1) break;
                    await Task.Delay(400, ct);
                }
            }
        }

        throw new IOException(last?.Message ?? "下载失败", last);
    }

    private static async Task DownloadToPartAsync(HttpClient http, string url, McDownloadItem item, string part,
        Action<long>? onChunk, CancellationToken ct)
    {
        var offset = File.Exists(part) ? new FileInfo(part).Length : 0;
        if (item.Size > 0 && offset > item.Size)
        {
            TryDelete(part);
            offset = 0;
        }

        // 本地已经下满：跳过网络，直接交给 SHA-1 校验后落盘。
        if (item.Size > 0 && offset == item.Size) return;

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (offset > 0) request.Headers.Range = new RangeHeaderValue(offset, null);

        HttpResponseMessage response;
        using (var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
        {
            timeoutCts.CancelAfter(TimeSpan.FromMinutes(3));
            response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"HTTP {(int)response.StatusCode} {response.ReasonPhrase}");

            var append = false;
            if (offset > 0)
            {
                if (response.StatusCode == HttpStatusCode.PartialContent)
                {
                    append = true;
                }
                else if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
                {
                    TryDelete(part);
                    throw new IOException("服务器拒绝续传区间，已重置临时文件");
                }
                else
                {
                    // 服务器忽略了 Range 返回 200：只能从头下载。
                    offset = 0;
                }
            }

            using var input = await response.Content.ReadAsStreamAsync(ct);
            await using var output = new FileStream(part, append ? FileMode.Append : FileMode.Create,
                FileAccess.Write, FileShare.None, 81920, true);
            var buffer = new byte[81920];
            while (true)
            {
                var read = await input.ReadAsync(buffer, ct);
                if (read <= 0) break;
                await output.WriteAsync(buffer.AsMemory(0, read), ct);
                onChunk?.Invoke(read);
            }
        }
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch { }
    }
}
