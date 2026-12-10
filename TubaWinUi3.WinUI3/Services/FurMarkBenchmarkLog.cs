using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using TubaWinUi3.Models;

namespace TubaWinUi3.Services;

internal static class FurMarkBenchmarkLog
{
    private const string SummaryMarker = "[ Demo Quick Stats ]";

    internal const string LogFilePrefix = "_furmark_log";
    internal const string LogFileExtension = ".txt";

    // FurMark 2.11 的 gxc_x64.dll 用固定 MAX_PATH 栈缓冲区拼接日志路径，路径过长会写坏
    // /GS 栈 cookie，进程直接以 0xC0000409（FAST_FAIL_STACK_COOKIE_CHECK_FAILURE）崩溃。
    // 实测 217 字符正常、265 字符必崩；这里按 issue #287 的建议预留余量，统一按 240 控制。
    internal const int MaxLegacyPathLength = 240;

    // 日志后缀只保留 "_b" + 8 位十六进制：完整文件名 26 字符，比旧的
    // "_tuba_bench_<32hex>"（45 字符）短 19 字符，给 WpSystem 重定向路径留出余量。
    private const int LogSuffixLength = 10;

    internal static int LongestLogFileNameLength =>
        LogFilePrefix.Length + LogSuffixLength + LogFileExtension.Length;

    internal static string NewLogSuffix() =>
        "_b" + Convert.ToHexString(RandomNumberGenerator.GetBytes(4));

    internal static string LogFileName(string suffix) => LogFilePrefix + suffix + LogFileExtension;

    internal static bool FitsLegacyPath(string directory, int fileNameLength) =>
        directory.Length + 1 + fileNameLength <= MaxLegacyPathLength;

    internal static bool FitsBenchmarkLogPath(string directory, string suffix) =>
        FitsLegacyPath(directory, LogFilePrefix.Length + suffix.Length + LogFileExtension.Length);

    // 跑分进程不退出时，用日志里是否已有完整成绩来决定何时收尾；读取失败按“尚无成绩”处理。
    internal static bool HasCompleteResult(string path)
    {
        try
        {
            using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return TryParse(reader.ReadToEnd(), out _);
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    // Accept any summary block that carries a score and frame rates. The run duration, the FPS
    // ordering and the exit code are deliberately not checked: FurMark reports different exit
    // codes and slightly different stats across driver/CPU combinations for a perfectly valid run.
    // Prefer the newest complete block so a truncated trailing summary never wins over a full one.
    internal static bool TryParse(string log, out GpuBenchmarkResult result)
    {
        var starts = new List<int>();
        for (int i = log.IndexOf(SummaryMarker, StringComparison.OrdinalIgnoreCase); i >= 0;
             i = log.IndexOf(SummaryMarker, i + SummaryMarker.Length, StringComparison.OrdinalIgnoreCase))
            starts.Add(i);
        for (int i = starts.Count - 1; i >= 0; i--)
        {
            string block = log[starts[i]..(i + 1 < starts.Count ? starts[i + 1] : log.Length)];
            if (TryParseBlock(block, out result)) return true;
        }
        result = new GpuBenchmarkResult();
        return false;
    }

    private static bool TryParseBlock(string block, out GpuBenchmarkResult result)
    {
        result = new GpuBenchmarkResult();
        var score = Regex.Match(block, @"\bSCORE\s*:\s*(\d+)", RegexOptions.IgnoreCase);
        if (!score.Success || !int.TryParse(score.Groups[1].Value, out int points) || points <= 0) return false;
        var fps = Regex.Match(block, @"FPS\s*\(min/avg/max\)\s*:\s*([\d.,]+)\s*/\s*([\d.,]+)\s*/\s*([\d.,]+)", RegexOptions.IgnoreCase);
        if (!fps.Success) return false;
        var values = new double[3];
        for (int i = 0; i < values.Length; i++)
            if (!double.TryParse(fps.Groups[i + 1].Value.Replace(',', '.'), NumberStyles.Float,
                CultureInfo.InvariantCulture, out values[i]) || !double.IsFinite(values[i]) || values[i] < 0) return false;
        if (values[1] <= 0) return false;
        result.FurMarkScore = points;
        result.MinFps = values[0];
        result.AvgFps = values[1];
        result.MaxFps = values[2];
        return true;
    }
}
