using System.Collections.Concurrent;
using System.Text;

namespace TubaWinUi3.Services;

/// <summary>Shared relevance matching for catalog and command search.</summary>
internal static class ToolSearchMatcher
{
    private static readonly ConcurrentDictionary<string, string> Initials = new();
    private static readonly Lazy<Encoding> ChineseEncoding = new(() =>
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(936, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
    });
    // GB2312 first-level Chinese characters are ordered by pronunciation. Unmapped
    // characters remain unchanged, rather than inventing an initial for rare characters.
    private static readonly int[] InitialBoundaries =
        [-20319, -20284, -19776, -19219, -18711, -18527, -18240, -17923,
         -17418, -16475, -16213, -15641, -15166, -14923, -14915, -14631,
         -14150, -14091, -13319, -12839, -12557, -11848, -11056];
    private const string InitialLetters = "ABCDEFGHJKLMNOPQRSTWXYZ";
    private static readonly (string[] Queries, string[] Terms)[] Intents =
    [
        (["查硬盘寿命", "硬盘异常", "磁盘健康", "硬盘健康"], ["SMART", "硬盘健康", "磁盘健康", "CrystalDiskInfo"]),
        (["测试内存稳定性", "内存报错", "内存稳定性"], ["内存测试", "内存稳定", "MemTest", "TestMem"]),
        (["游戏掉帧", "游戏卡顿", "查看帧率"], ["游戏监控", "帧率", "FPS"]),
        (["电脑卡顿", "电脑很慢"], ["进程管理", "启动项", "硬盘健康", "磁盘健康"]),
        (["新机验收", "新电脑验机"], ["验机", "新机", "设备检测"]),
    ];

    internal static double Score(string query, string name, IEnumerable<string?>? details = null)
        => new Query(query).Score(name, details: details);

    internal readonly struct Query
    {
        private readonly string _text;
        private readonly bool _checkInitials;
        private readonly string[]? _intentTerms;
        public bool IsEmpty => _text.Length == 0;

        public Query(string text)
        {
            var normalized = text.Trim();
            _text = normalized;
            _checkInitials = normalized.Length >= 2 && normalized.All(char.IsAsciiLetterOrDigit);
            _intentTerms = null;
            foreach (var (queries, terms) in Intents)
            {
                if (!queries.Contains(normalized, StringComparer.OrdinalIgnoreCase))
                    continue;
                _intentTerms = terms;
                break;
            }
        }

        public double Score(string name, string? first = null, string? second = null,
            string? third = null, IEnumerable<string?>? details = null)
        {
            if (IsEmpty) return 0;

            double score = name.Equals(_text, StringComparison.OrdinalIgnoreCase) ? 100 :
                name.StartsWith(_text, StringComparison.OrdinalIgnoreCase) ? 80 :
                name.Contains(_text, StringComparison.OrdinalIgnoreCase) ? 60 : 0;
            if (_checkInitials && name.Any(static c => c > 127) &&
                GetInitials(name).Contains(_text, StringComparison.OrdinalIgnoreCase))
                score += 30;

            var intentMatch = MatchesIntent(name, _intentTerms);
            // 旧评分先过滤空字段，再把首个非空字段视为名称。
            var skipDetailScore = string.IsNullOrWhiteSpace(name);
            var text = _text;
            var terms = _intentTerms;
            AddDetail(first);
            AddDetail(second);
            AddDetail(third);
            if (details is not null)
            {
                foreach (var detail in details)
                    AddDetail(detail);
            }

            return intentMatch ? score + 25 : score;

            void AddDetail(string? detail)
            {
                if (string.IsNullOrWhiteSpace(detail)) return;
                if (!skipDetailScore && detail.Contains(text, StringComparison.OrdinalIgnoreCase)) score += 20;
                skipDetailScore = false;
                if (!intentMatch) intentMatch = MatchesIntent(detail, terms);
            }
        }

        private static bool MatchesIntent(string value, string[]? terms)
        {
            if (terms is null) return false;
            foreach (var term in terms)
            {
                if (value.Contains(term, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }

    private static string GetInitials(string name) => Initials.GetOrAdd(name, text =>
    {
        try
        {
            var result = new StringBuilder();
            foreach (var rune in text.EnumerateRunes())
            {
                var original = rune.ToString();
                if (rune.IsAscii) { result.Append(original); continue; }
                try
                {
                    var bytes = ChineseEncoding.Value.GetBytes(original);
                    var code = bytes.Length == 2 ? bytes[0] * 256 + bytes[1] - 65536 : 0;
                    if (code >= InitialBoundaries[0] && code <= -10247)
                    {
                        var i = Array.FindLastIndex(InitialBoundaries, boundary => boundary <= code);
                        result.Append(InitialLetters[i]);
                    }
                    else result.Append(original);
                }
                catch (EncoderFallbackException) { result.Append(original); }
            }
            return result.ToString();
        }
        catch { return text; }
    });
}
