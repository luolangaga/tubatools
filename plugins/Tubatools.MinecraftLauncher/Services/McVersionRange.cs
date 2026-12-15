using System.Globalization;
using System.Text.RegularExpressions;

namespace Tubatools.MinecraftLauncher.Services;

/// <summary>
/// 模组依赖版本区间：兼容 Maven（[1.20,1.21) / [47,)）与 Fabric / SemVer（&gt;=1.20.1、~1.20、1.20.x）。
/// 无法判断时返回 null，调用方必须按「未知」处理，不能误报。
/// </summary>
internal static class McVersionRange
{
    public static bool? Satisfies(string? range, string? version)
    {
        if (string.IsNullOrWhiteSpace(range)) return true;
        var text = range.Trim();
        if (text is "*" or "any" || text.Length == 0) return true;
        if (string.IsNullOrWhiteSpace(version)) return null;

        var normalized = Normalize(text);
        var anyResult = false;
        foreach (var alternative in normalized.Split("||", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var result = SatisfiesSingle(alternative, version);
            if (result == true) return true;
            if (result is null) anyResult = true;
        }

        return anyResult ? null : false;
    }

    /// <summary>比较两个版本号：a &lt; b 返回负数，相等 0，a &gt; b 正数。</summary>
    public static int Compare(string? left, string? right)
    {
        var a = Tokenize(left);
        var b = Tokenize(right);
        var count = Math.Min(a.Count, b.Count);
        for (var index = 0; index < count; index++)
        {
            var x = a[index];
            var y = b[index];
            if (x.Numeric && y.Numeric)
            {
                var compare = x.Number.CompareTo(y.Number);
                if (compare != 0) return compare;
                continue;
            }

            if (!x.Numeric && !y.Numeric)
            {
                var compare = string.Compare(x.Text, y.Text, StringComparison.OrdinalIgnoreCase);
                if (compare != 0) return compare;
                continue;
            }

            // 数字段 > 文本段（1.20.1 > 1.20.1-beta）。
            return x.Numeric ? 1 : -1;
        }

        if (a.Count == b.Count) return 0;
        // 多出来的段：数字代表更高版本，文本代表预发布（更低）。
        var extra = a.Count > b.Count ? a[b.Count] : b[a.Count];
        var sign = a.Count > b.Count ? 1 : -1;
        return extra.Numeric ? sign : -sign;
    }

    private static bool? SatisfiesSingle(string text, string version)
    {
        text = text.Trim();
        if (text.Length == 0) return true;

        var unknown = false;
        var matched = false;
        var consumed = false;
        var sawRange = false;

        // 区间：[1.20,1.21) / (1.16,1.17] / [,1.20]
        foreach (Match match in Regex.Matches(text, @"([\[\(])\s*([^,\[\]\(\)]*)\s*,\s*([^,\[\]\(\)]*)\s*([\]\)])"))
        {
            consumed = true;
            sawRange = true;
            var lower = match.Groups[2].Value.Trim();
            var upper = match.Groups[3].Value.Trim();
            var lowerInclusive = match.Groups[1].Value == "[";
            var upperInclusive = match.Groups[4].Value == "]";
            var lowerOk = lower.Length == 0 ||
                          (Compare(version, lower) is var lowerCompare &&
                           (lowerInclusive ? lowerCompare >= 0 : lowerCompare > 0));
            var upperOk = upper.Length == 0 ||
                          (Compare(version, upper) is var upperCompare &&
                           (upperInclusive ? upperCompare <= 0 : upperCompare < 0));
            if (lowerOk && upperOk) matched = true;
            text = text.Replace(match.Value, " ");
        }

        // 只写了区间时，区间没命中就是明确不满足；不能因为替换后没剩下比较符就当成「无约束」。
        if (sawRange && !matched) return false;

        // 比较符与裸版本。先把 ~ / ^ 展开成上下界。
        var tokens = Regex.Split(text.Replace(",", " "), @"\s+")
            .Where(token => token.Length > 0)
            .ToArray();
        var constraintOk = true;
        foreach (var raw in tokens)
        {
            var token = raw.Trim();
            if (token.Length == 0) continue;
            consumed = true;
            if (token.StartsWith("~", StringComparison.Ordinal))
            {
                var baseVersion = token[1..];
                if (baseVersion.Length == 0) continue;
                constraintOk &= Compare(version, baseVersion) >= 0 && Compare(version, BumpMinor(baseVersion)) < 0;
                continue;
            }

            if (token.StartsWith("^", StringComparison.Ordinal))
            {
                var baseVersion = token[1..];
                if (baseVersion.Length == 0) continue;
                constraintOk &= Compare(version, baseVersion) >= 0 && Compare(version, BumpMajor(baseVersion)) < 0;
                continue;
            }

            var comparator = Regex.Match(token, @"^(>=|<=|>|<|=)?\s*(.+)$");
            if (!comparator.Success)
            {
                unknown = true;
                continue;
            }

            var op = comparator.Groups[1].Value;
            var target = comparator.Groups[2].Value;
            if (!target.Any(char.IsDigit))
            {
                // “banana”“unknown”这类不是版本号，无法判断，交给调用方按未知处理。
                unknown = true;
                continue;
            }

            if (target.Contains('x', StringComparison.OrdinalIgnoreCase) ||
                target.Contains('X', StringComparison.OrdinalIgnoreCase))
            {
                constraintOk &= MatchesWildcard(target, version);
                continue;
            }

            var compare = Compare(version, target);
            constraintOk &= op switch
            {
                ">=" => compare >= 0,
                "<=" => compare <= 0,
                ">" => compare > 0,
                "<" => compare < 0,
                _ => compare == 0
            };
        }

        if (!consumed) return null;
        if (unknown && !matched) return null;
        return matched || constraintOk;
    }

    private static bool MatchesWildcard(string pattern, string version)
    {
        var patternParts = pattern.Split('.');
        var versionParts = version.Split('.');
        for (var index = 0; index < patternParts.Length; index++)
        {
            var part = patternParts[index];
            if (part is "x" or "X" or "*") return true;
            if (index >= versionParts.Length) return false;
            if (!int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out var expected)) return false;
            if (!int.TryParse(new string(versionParts[index].TakeWhile(char.IsDigit).ToArray()),
                    NumberStyles.Integer, CultureInfo.InvariantCulture, out var actual)) return false;
            if (expected != actual) return false;
        }

        return true;
    }

    private static string BumpMinor(string version)
    {
        var parts = version.Split('.');
        if (parts.Length == 1) return (ParseInt(parts[0]) + 1).ToString(CultureInfo.InvariantCulture);
        return ParseInt(parts[0]).ToString(CultureInfo.InvariantCulture) + "." +
               (ParseInt(parts[1]) + 1).ToString(CultureInfo.InvariantCulture);
    }

    private static string BumpMajor(string version)
    {
        var parts = version.Split('.');
        return (ParseInt(parts[0]) + 1).ToString(CultureInfo.InvariantCulture) + ".0";
    }

    private static int ParseInt(string value) =>
        int.TryParse(new string(value.TakeWhile(char.IsDigit).ToArray()), out var parsed) ? parsed : 0;

    private static string Normalize(string text) => text
        .Replace("≥", ">=", StringComparison.Ordinal)
        .Replace("≤", "<=", StringComparison.Ordinal)
        .Replace("）", ")", StringComparison.Ordinal)
        .Replace("（", "(", StringComparison.Ordinal)
        .Replace("【", "[", StringComparison.Ordinal)
        .Replace("】", "]", StringComparison.Ordinal)
        .Trim();

    private static List<(bool Numeric, long Number, string Text)> Tokenize(string? value)
    {
        var tokens = new List<(bool, long, string)>();
        if (string.IsNullOrWhiteSpace(value)) return tokens;
        var text = value.Trim();
        // 去掉构建元数据与常见前缀。
        var plus = text.IndexOf('+');
        if (plus > 0) text = text[..plus];
        var match = Regex.Matches(text, @"\d+|[A-Za-z]+");
        foreach (Match token in match)
        {
            if (long.TryParse(token.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
                tokens.Add((true, number, token.Value));
            else
                tokens.Add((false, 0, token.Value));
        }

        return tokens;
    }
}
