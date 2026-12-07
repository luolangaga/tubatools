using System.Text;

namespace TubaWinUi3.Services;

internal sealed record MarkdownBlock(bool IsCode, string Text, string Language);
internal static class MarkdownBlocks
{
    internal static IReadOnlyList<MarkdownBlock> Parse(string markdown)
    {
        var result = new List<MarkdownBlock>();
        var buffer = new StringBuilder();
        char marker = '\0';
        int fenceLength = 0;
        string language = "";
        void Flush(bool code)
        {
            if (buffer.Length > 0)
            {
                var length = buffer.Length;
                while (length > 0 && buffer[length - 1] is '\r' or '\n') length--;
                result.Add(new(code, buffer.ToString(0, length), language));
            }
            buffer.Clear();
        }

        var remaining = markdown.AsSpan();
        while (true)
        {
            var newline = remaining.IndexOf('\n');
            var line = newline < 0 ? remaining : remaining[..newline];
            if (newline >= 0 && !line.IsEmpty && line[^1] == '\r') line = line[..^1];
            var trimmed = line.TrimStart();
            var c = trimmed.Length > 0 ? trimmed[0] : '\0';
            var length = 0;
            if (c is '`' or '~')
            {
                while (length < trimmed.Length && trimmed[length] == c) length++;
            }

            if (marker == '\0' && length >= 3)
            {
                Flush(false);
                marker = c;
                fenceLength = length;
                language = trimmed[length..].Trim().ToString();
            }
            else if (marker != '\0' && marker == c && length >= fenceLength && trimmed[length..].Trim().Length == 0)
            {
                Flush(true); marker = '\0'; language = "";
            }
            else buffer.Append(line).AppendLine();

            if (newline < 0) break;
            remaining = remaining[(newline + 1)..];
        }
        Flush(marker != '\0');
        return result;
    }
}
