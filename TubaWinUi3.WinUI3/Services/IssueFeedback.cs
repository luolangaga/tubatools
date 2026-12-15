using System.Globalization;
using System.Text.RegularExpressions;

namespace TubaWinUi3.Services;

internal static class IssueFeedback
{
    internal const string NewIssue = "https://github.com/luolangaga/tubatools/issues/new";

    internal static string Url(string prefix, string summary, string encodedBody)
    {
        var text = Regex.Replace(summary, @"\s+", " ").Trim();
        var offsets = StringInfo.ParseCombiningCharacters(text);
        if (offsets.Length > 64)
            text = text[..offsets[64]] + "…";
        return $"{NewIssue}?title={Uri.EscapeDataString($"[{prefix}] {text}")}&body={encodedBody}";
    }
}
