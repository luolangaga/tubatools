using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Tubatools.MinecraftLauncher.Services;

/// <summary>
/// 项目简介翻译：默认走免密钥的 MyMemory 公共接口，失败回退 Google 翻译公共端点。
/// 长文本按段落 / 句子切块（单块 ≤ 450 字符），代码块原样保留，结果落盘缓存避免重复请求。
/// 公共接口有限流与质量波动，失败时抛异常由界面提示。
/// </summary>
internal static class McTranslate
{
    private const int ChunkLimit = 450;

    private static readonly Regex CodeBlock = new("```[\\s\\S]*?```", RegexOptions.Compiled);
    private static readonly Regex UrlPattern = new("(?:https?://|www\\.)[^\\s)<>\\]]+", RegexOptions.Compiled);

    /// <summary>根据字符分布猜源语言（只用于选择 langpair，猜错也能翻）。</summary>
    public static string DetectSource(string text)
    {
        var kana = 0;
        var hangul = 0;
        var han = 0;
        var cyrillic = 0;
        foreach (var ch in text)
        {
            if (ch is >= '\u3040' and <= '\u30FF') kana++;
            else if (ch is >= '\uAC00' and <= '\uD7AF') hangul++;
            else if (ch is >= '\u4E00' and <= '\u9FFF') han++;
            else if (ch is >= '\u0400' and <= '\u04FF') cyrillic++;
        }

        if (kana > 20) return "ja";
        if (hangul > 20) return "ko";
        if (cyrillic > 30) return "ru";
        return han > text.Length * 0.2 ? "zh-CN" : "en";
    }

    /// <summary>已是中文时不需要翻译。</summary>
    public static bool NeedsTranslation(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        var han = text.Count(ch => ch is >= '\u4E00' and <= '\u9FFF');
        return han < text.Length * 0.2;
    }

    public static async Task<string> TranslateMarkdownAsync(HttpClient http, string markdown, string cacheDirectory,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(markdown)) return markdown;
        var source = DetectSource(markdown);
        if (source == "zh-CN") return markdown;

        var key = Hash(source + "|zh-CN|" + markdown);
        var cachePath = Path.Combine(cacheDirectory, key + ".txt");
        if (File.Exists(cachePath))
        {
            try { return await File.ReadAllTextAsync(cachePath, ct); }
            catch (IOException) { }
        }

        var output = new StringBuilder();
        var cursor = 0;
        foreach (Match match in CodeBlock.Matches(markdown))
        {
            if (match.Index > cursor)
                output.Append(await TranslatePlainAsync(http, markdown[cursor..match.Index], source, ct));
            output.Append(match.Value);
            cursor = match.Index + match.Length;
        }

        if (cursor < markdown.Length)
            output.Append(await TranslatePlainAsync(http, markdown[cursor..], source, ct));

        var result = output.ToString();
        try
        {
            Directory.CreateDirectory(cacheDirectory);
            await File.WriteAllTextAsync(cachePath, result, ct);
        }
        catch (IOException)
        {
            // 缓存失败不影响本次展示。
        }

        return result;
    }

    /// <summary>纯文本翻译（用于短描述）。</summary>
    public static Task<string> TranslateTextAsync(HttpClient http, string text, CancellationToken ct) =>
        TranslatePlainAsync(http, text, DetectSource(text), ct);

    private static async Task<string> TranslatePlainAsync(HttpClient http, string text, string source,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(text)) return text;
        var builder = new StringBuilder();
        foreach (var chunk in Chunk(text, ChunkLimit))
        {
            builder.Append(await TranslateChunkAsync(http, chunk, source, ct));
            await Task.Delay(280, ct);
        }

        return builder.ToString();
    }

    private static IEnumerable<string> Chunk(string text, int limit)
    {
        var paragraph = new StringBuilder();
        foreach (var rawLine in text.Replace("\r\n", "\n").Split('\n'))
        {
            var line = rawLine + "\n";
            if (paragraph.Length + line.Length > limit)
            {
                foreach (var piece in SplitLong(paragraph.ToString().TrimEnd('\n'), limit))
                    yield return piece;
                paragraph.Clear();
            }

            paragraph.Append(line);
        }

        if (paragraph.Length > 0)
        {
            foreach (var piece in SplitLong(paragraph.ToString().TrimEnd('\n'), limit))
                yield return piece;
        }
    }

    private static IEnumerable<string> SplitLong(string text, int limit)
    {
        if (text.Length <= limit)
        {
            if (text.Length > 0) yield return text;
            yield break;
        }

        var rest = text;
        while (rest.Length > limit)
        {
            var cut = rest.LastIndexOfAny(['.', '!', '?', '。', '！', '？', '\n'], Math.Min(limit, rest.Length - 1));
            if (cut < limit / 3) cut = rest.LastIndexOf(' ', Math.Min(limit, rest.Length - 1));
            if (cut < limit / 3) cut = limit;
            yield return rest[..cut].Trim();
            rest = rest[cut..].TrimStart();
        }

        if (rest.Length > 0) yield return rest;
    }

    private static async Task<string> TranslateChunkAsync(HttpClient http, string chunk, string source,
        CancellationToken ct)
    {
        // URL 先占位，避免翻译接口把链接改写坏。
        var links = new List<string>();
        var protectedText = UrlPattern.Replace(chunk, match =>
        {
            links.Add(match.Value);
            return $" [[U{links.Count - 1}]] ";
        });

        string? translated = null;
        Exception? last = null;
        try
        {
            translated = await MyMemoryAsync(http, protectedText, source, ct);
        }
        catch (Exception ex)
        {
            last = ex;
        }

        if (translated is null)
        {
            try
            {
                translated = await GoogleAsync(http, protectedText, source, ct);
            }
            catch (Exception ex)
            {
                last = ex;
            }
        }

        if (translated is null)
            throw new IOException(last?.Message ?? "翻译服务暂不可用。", last);

        translated = Regex.Replace(translated, @"\[\[\s*U(\d+)\s*\]\]", match =>
        {
            var index = int.Parse(match.Groups[1].Value);
            return index >= 0 && index < links.Count ? links[index] : match.Value;
        });

        return translated;
    }

    private static async Task<string?> MyMemoryAsync(HttpClient http, string text, string source, CancellationToken ct)
    {
        var url = "https://api.mymemory.translated.net/get?q=" + Uri.EscapeDataString(text) +
                  "&langpair=" + Uri.EscapeDataString(source + "|zh-CN");
        using var response = await McHttp.GetAsync(http, url, HttpCompletionOption.ResponseContentRead,
            TimeSpan.FromSeconds(20), ct);
        if (!response.IsSuccessStatusCode)
            throw new IOException($"MyMemory HTTP {(int)response.StatusCode}");

        var json = JsonNode.Parse(await response.Content.ReadAsStringAsync(ct));
        var translated = json?["responseData"]?["translatedText"]?.GetValue<string>();
        if (string.IsNullOrWhiteSpace(translated))
            throw new IOException(json?["responseDetails"]?.GetValue<string>() ?? "MyMemory 返回空结果");
        if (translated.Contains("MYMEMORY WARNING", StringComparison.OrdinalIgnoreCase))
            throw new IOException("MyMemory 今日免费额度已用完");
        return WebUtility.HtmlDecode(translated);
    }

    private static async Task<string?> GoogleAsync(HttpClient http, string text, string source, CancellationToken ct)
    {
        var url = "https://translate.googleapis.com/translate_a/single?client=gtx&dt=t&sl=" +
                  Uri.EscapeDataString(source) + "&tl=zh-CN&q=" + Uri.EscapeDataString(text);
        using var response = await McHttp.GetAsync(http, url, HttpCompletionOption.ResponseContentRead,
            TimeSpan.FromSeconds(20), ct);
        if (!response.IsSuccessStatusCode)
            throw new IOException($"Google 翻译 HTTP {(int)response.StatusCode}");

        var json = JsonNode.Parse(await response.Content.ReadAsStringAsync(ct));
        if (json is not JsonArray outer || outer.Count == 0 || outer[0] is not JsonArray sentences)
            throw new IOException("Google 翻译返回格式异常");

        var builder = new StringBuilder();
        foreach (var sentence in sentences)
        {
            if (sentence is JsonArray { Count: > 0 } parts && parts[0]?.GetValue<string>() is { } piece)
                builder.Append(piece);
        }

        var translated = builder.ToString();
        if (string.IsNullOrWhiteSpace(translated)) throw new IOException("Google 翻译返回空结果");
        return translated;
    }

    private static string Hash(string value) =>
        Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}
