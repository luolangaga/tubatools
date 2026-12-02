using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace TubaWinUi3.Services.GameStutter;

/// <summary>
/// 游戏卡顿分析报告导出（纯逻辑）：HTML（Fluent 风格自包含页面）、PNG 长图（System.Drawing 直接绘制，
/// 不依赖 WebView2）、Markdown（交给 AI 助手分析的文本）、JSON（原始采样，供 AI 深挖）。
/// </summary>
public static class GameStutterReportWriter
{
    private static string N(double v, string unit = "") =>
        (double.IsNaN(v) ? "--" : v.ToString(Math.Abs(v) >= 100 ? "0" : "0.0", CultureInfo.InvariantCulture)) + unit;

    private static string Dur(double seconds)
    {
        var ts = TimeSpan.FromSeconds(Math.Max(0, seconds));
        return ts.TotalHours >= 1 ? $"{(int)ts.TotalHours} 小时 {ts.Minutes} 分 {ts.Seconds} 秒" : $"{ts.Minutes} 分 {ts.Seconds} 秒";
    }

    private static string Esc(string s) => s
        .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
        .Replace("\"", "&quot;").Replace("'", "&#39;");

    // ════════════════════════════════ HTML ════════════════════════════════

    public static string BuildHtml(GameStutterReport r)
    {
        var sb = new StringBuilder();
        sb.Append("""
<!DOCTYPE html>
<html lang="zh-CN">
<head>
<meta charset="UTF-8">
<meta name="viewport" content="width=device-width, initial-scale=1.0">
<title>游戏卡顿分析报告</title>
<style>
:root{--bg:#f5f5f5;--card:#fff;--text:rgba(0,0,0,.895);--text2:rgba(0,0,0,.606);--text3:rgba(0,0,0,.445);
--accent:#005fb8;--border:rgba(0,0,0,.078);--warn:#9d5d00;--warn-bg:rgba(157,93,0,.08);
--danger:#c42b1c;--danger-bg:rgba(196,43,28,.08);--ok:#0f7b0f;--ok-bg:rgba(15,123,15,.08);
--info-bg:rgba(0,95,184,.07)}
@media (prefers-color-scheme:dark){:root{--bg:#1a1a1a;--card:#2d2d2d;--text:rgba(255,255,255,.895);
--text2:rgba(255,255,255,.606);--text3:rgba(255,255,255,.445);--accent:#60cdff;--border:rgba(255,255,255,.078);
--warn:#fce100;--warn-bg:rgba(252,225,0,.08);--danger:#ff99a4;--danger-bg:rgba(255,153,164,.08);
--ok:#6ccb5f;--ok-bg:rgba(108,203,95,.08);--info-bg:rgba(96,205,255,.08)}}
*{margin:0;padding:0;box-sizing:border-box}
body{font-family:'Segoe UI Variable','Segoe UI','Microsoft YaHei UI',system-ui,sans-serif;background:var(--bg);color:var(--text);line-height:1.6}
.main{max-width:960px;margin:0 auto;padding:32px 24px 64px}
h1{font-size:24px;font-weight:600}
.eyebrow{font-size:12px;color:var(--text3);margin-bottom:12px}
.head{display:flex;align-items:center;gap:16px;margin-bottom:6px}
.gameicon{width:64px;height:64px;flex:0 0 64px;border-radius:14px}
h1.game{font-size:22px;font-weight:600;line-height:1.3}
h2{font-size:17px;font-weight:600;margin:28px 0 12px}
.sub{color:var(--text2);font-size:13px;margin-top:4px}
.card{background:var(--card);border:1px solid var(--border);border-radius:10px;padding:20px 24px;margin-top:16px}
.verdict{border-left:4px solid var(--accent)}
.verdict.warn{border-left-color:var(--warn)}.verdict.critical{border-left-color:var(--danger)}
.verdict h3{font-size:18px;margin-bottom:6px}.verdict p{color:var(--text2);font-size:14px}
.tiles{display:grid;grid-template-columns:repeat(auto-fit,minmax(150px,1fr));gap:12px;margin-top:16px}
.tile{background:var(--card);border:1px solid var(--border);border-radius:10px;padding:14px 16px}
.tile .k{font-size:12px;color:var(--text3)}.tile .v{font-size:24px;font-weight:600;margin-top:2px}
.tile .s{font-size:11px;color:var(--text2)}
table{width:100%;border-collapse:collapse;font-size:13px}
th,td{text-align:left;padding:7px 10px;border-bottom:1px solid var(--border)}
th{color:var(--text3);font-weight:600;font-size:12px}
.finding{background:var(--card);border:1px solid var(--border);border-radius:10px;padding:18px 22px;margin-top:12px}
.finding h3{font-size:15px;display:flex;align-items:center;gap:8px}
.chip{font-size:11px;padding:1px 8px;border-radius:10px;font-weight:400}
.chip.warn{background:var(--warn-bg);color:var(--warn)}.chip.critical{background:var(--danger-bg);color:var(--danger)}
.chip.info{background:var(--info-bg);color:var(--accent)}
.finding .sum{color:var(--text2);font-size:13px;margin:6px 0 10px}
.finding h4{font-size:12px;color:var(--text3);margin:10px 0 4px}
.finding li{font-size:13px;margin:3px 0 3px 18px}
.chart{margin-top:8px}.chart svg{width:100%;height:auto;display:block}
.legend{font-size:12px;color:var(--text2);display:flex;gap:16px;flex-wrap:wrap;margin-bottom:4px}
.dot{display:inline-block;width:9px;height:9px;border-radius:5px;margin-right:5px}
.footer{margin-top:32px;color:var(--text3);font-size:12px}
</style>
</head>
<body><div class="main">
""");
        sb.Append("<div class=\"eyebrow\">图吧工具箱 WinUI3 · 游戏卡顿分析报告</div><div class=\"head\">");
        if (r.IconPng is { Length: > 0 })
            sb.Append($"<img class=\"gameicon\" alt=\"\" src=\"data:image/png;base64,{Convert.ToBase64String(r.IconPng)}\">");
        sb.Append($"<div><h1 class=\"game\">{Esc(r.Meta.WindowTitle)}</h1><div class=\"sub\">{Esc(r.Meta.ProcessName)}（PID {r.Meta.Pid}） · " +
                  $"{r.Meta.StartTime:yyyy-MM-dd HH:mm:ss} 开始 · 测试 {Dur(r.Meta.DurationSeconds)}" +
                  $"{(r.Meta.Completed ? "" : "（提前结束）")}{(r.Meta.GameExited ? " · 游戏中途退出" : "")} · 有效采样 {r.Samples.Count} 条</div></div></div>");
        sb.Append($"<div class=\"sub\">CPU：{Esc(r.Meta.CpuName)}（{r.Meta.LogicalCores} 逻辑核心） · GPU：{Esc(r.Meta.GpuName)} · 内存：{N(r.Meta.TotalRamGB, " GB")}</div>");

        var cls = r.Primary?.Severity switch
        {
            FindingSeverity.Critical => " critical",
            FindingSeverity.Warning => " warn",
            _ => ""
        };
        sb.Append($"<div class=\"card verdict{cls}\"><h3>{Esc(r.VerdictTitle)}</h3><p>{Esc(r.VerdictSummary)}</p>" +
                  $"<p style=\"margin-top:8px\">流畅度评分：<b>{r.Smoothness}/100</b> · 帧率水平：{Esc(r.FpsLevel)} · 掉帧秒数：{r.StutterSeconds}（{r.StutterRatio * 100:0.0}%）</p></div>");

        sb.Append("<div class=\"tiles\">");
        Tile(sb, "FPS 中位数", N(r.Fps.P50), $"平均 {N(r.Fps.Avg)} / 峰值 {N(r.Fps.Max)}");
        Tile(sb, "1% Low（均值）", N(r.Low1Avg), "每秒读数平均，近似值");
        Tile(sb, "0.1% Low（均值）", N(r.Low01Avg), "每秒读数平均，近似值");
        Tile(sb, "CPU 总占用", N(r.Cpu.Avg, "%"), $"P95 {N(r.Cpu.P95, "%")}");
        Tile(sb, "最忙核心", N(r.CpuMaxCore.P50, "%"), $"P95 {N(r.CpuMaxCore.P95, "%")}");
        Tile(sb, "GPU 占用", N(r.Gpu.P50, "%"), $"P95 {N(r.Gpu.P95, "%")}");
        Tile(sb, "内存占用", N(r.Mem.P95, "%"), $"可用最低 {N(r.MemAvailableMinGB, " GB")}");
        Tile(sb, "后台合计 CPU", N(r.Background.Avg, "%"), $"峰值 {N(r.Background.Max, "%")}");
        sb.Append("</div>");

        sb.Append("<h2>指标曲线</h2><div class=\"card\">");
        sb.Append(ChartSvg("FPS", r.Samples, [("FPS", "#005fb8", s => s.Fps)], null));
        sb.Append("</div><div class=\"card\">");
        sb.Append(ChartSvg("CPU / GPU 占用（%）", r.Samples,
            [("CPU 总占用", "#005fb8", s => s.CpuLoad), ("最忙核心", "#d83b01", s => s.CpuMaxCoreLoad), ("GPU", "#107c10", s => s.GpuLoad)], 100));
        sb.Append("</div><div class=\"card\">");
        sb.Append(ChartSvg("内存 / 提交负载（%）", r.Samples,
            [("物理内存", "#881798", s => s.MemLoad), ("提交负载", "#8a8a8a", s => s.CommitLoad)], 100));
        sb.Append("</div>");

        sb.Append("<h2>统计摘要</h2><div class=\"card\"><table><tr><th>指标</th><th>平均</th><th>中位</th><th>P95</th><th>峰值</th><th>有效样本</th></tr>");
        Row(sb, "FPS", r.Fps); Row(sb, "帧时间 (ms)", r.FrameTime); Row(sb, "CPU 总占用 (%)", r.Cpu);
        Row(sb, "最忙核心 (%)", r.CpuMaxCore); Row(sb, "游戏进程 CPU (%)", r.GameCpu); Row(sb, "GPU 占用 (%)", r.Gpu);
        Row(sb, "显存占用 (%)", r.Vram); Row(sb, "物理内存 (%)", r.Mem); Row(sb, "提交负载 (%)", r.Commit);
        Row(sb, "磁盘读取 (MB/s)", r.DiskRead); Row(sb, "磁盘写入 (MB/s)", r.DiskWrite);
        Row(sb, "CPU 温度 (°C)", r.CpuTemp); Row(sb, "GPU 温度 (°C)", r.GpuTemp); Row(sb, "后台合计 CPU (%)", r.Background);
        sb.Append("</table></div>");

        sb.Append("<h2>详细发现与建议</h2>");
        if (r.Findings.Count == 0)
            sb.Append("<div class=\"finding\"><h3>未发现明显问题</h3><p class=\"sum\">各项指标均在健康范围内。</p></div>");
        foreach (var f in r.Findings)
        {
            var chip = f.Severity switch
            {
                FindingSeverity.Critical => "<span class=\"chip critical\">严重</span>",
                FindingSeverity.Warning => "<span class=\"chip warn\">注意</span>",
                _ => "<span class=\"chip info\">提示</span>"
            };
            sb.Append($"<div class=\"finding\"><h3>{chip}{Esc(f.Title)}</h3><p class=\"sum\">{Esc(f.Summary)}</p>");
            if (f.Evidence.Count > 0)
            {
                sb.Append("<h4>证据</h4><ul>");
                foreach (var e in f.Evidence) sb.Append($"<li>{Esc(e)}</li>");
                sb.Append("</ul>");
            }
            if (f.Suggestions.Count > 0)
            {
                sb.Append("<h4>建议</h4><ol>");
                foreach (var s in f.Suggestions) sb.Append($"<li>{Esc(s)}</li>");
                sb.Append("</ol>");
            }
            sb.Append("</div>");
        }

        if (r.BackgroundTop.Count > 0)
        {
            sb.Append("<h2>后台进程点名</h2><div class=\"card\"><table><tr><th>进程</th><th>平均 CPU</th><th>峰值 CPU</th><th>出现秒数</th></tr>");
            foreach (var bg in r.BackgroundTop)
                sb.Append($"<tr><td>{Esc(bg.Name)}</td><td>{N(bg.AvgCpu, "%")}</td><td>{N(bg.MaxCpu, "%")}</td><td>{bg.Samples}</td></tr>");
            sb.Append("</table></div>");
        }

        sb.Append($"<div class=\"footer\">报告由 图吧工具箱 WinUI3 · 游戏卡顿分析 生成于 {DateTime.Now:yyyy-MM-dd HH:mm:ss}。" +
                  "1% Low / 0.1% Low 为每秒读数的平均值（近似口径）；掉帧秒按「FPS 低于全程中位数 60% 或帧时间超过 max(50ms, 3×中位帧时间)」估算。" +
                  "传感器不可用的指标不参与统计。</div>");
        sb.Append("</div></body></html>");
        return sb.ToString();
    }

    private static void Tile(StringBuilder sb, string key, string value, string sub) =>
        sb.Append($"<div class=\"tile\"><div class=\"k\">{Esc(key)}</div><div class=\"v\">{Esc(value)}</div><div class=\"s\">{Esc(sub)}</div></div>");

    private static void Row(StringBuilder sb, string label, MetricStats s) =>
        sb.Append(s.Count == 0
            ? $"<tr><td>{Esc(label)}</td><td>--</td><td>--</td><td>--</td><td>--</td><td>0</td></tr>"
            : $"<tr><td>{Esc(label)}</td><td>{N(s.Avg)}</td><td>{N(s.P50)}</td><td>{N(s.P95)}</td><td>{N(s.Max)}</td><td>{s.Count}</td></tr>");

    /// <summary>内联 SVG 折线图：缺失值断开线段，不画 0 假谷。</summary>
    internal static string ChartSvg(string title, IReadOnlyList<GameStutterSample> samples,
        (string Label, string Color, Func<GameStutterSample, float> Select)[] series, double? fixedMax)
    {
        const int w = 900, h = 230, padL = 46, padR = 12, padT = 14, padB = 26;
        var plotW = w - padL - padR;
        var plotH = h - padT - padB;
        double max = fixedMax ?? 0;
        if (fixedMax is null)
        {
            foreach (var (_, _, select) in series)
                foreach (var s in samples)
                {
                    var v = select(s);
                    if (v >= 0 && v > max) max = v;
                }
            max = Math.Max(10, Math.Ceiling(max / 10) * 10);
        }
        var duration = samples.Count > 0 ? Math.Max(1, samples[^1].Seconds) : 1;

        var sb = new StringBuilder();
        sb.Append($"<div class=\"chart\"><div class=\"legend\"><b>{Esc(title)}</b>");
        foreach (var (label, color, _) in series)
            sb.Append($"<span><span class=\"dot\" style=\"background:{color}\"></span>{Esc(label)}</span>");
        sb.Append("</div>");
        sb.Append($"<svg viewBox=\"0 0 {w} {h}\" xmlns=\"http://www.w3.org/2000/svg\">");
        for (var i = 0; i <= 4; i++)
        {
            var y = padT + plotH * i / 4.0;
            var val = max * (4 - i) / 4.0;
            sb.Append($"<line x1=\"{padL}\" y1=\"{y:0.0}\" x2=\"{w - padR}\" y2=\"{y:0.0}\" stroke=\"rgba(128,128,128,.25)\" stroke-width=\"1\"/>");
            sb.Append($"<text x=\"{padL - 6}\" y=\"{y + 4:0.0}\" text-anchor=\"end\" font-size=\"11\" fill=\"rgba(128,128,128,.9)\">{val:0}</text>");
        }
        sb.Append($"<text x=\"{padL}\" y=\"{h - 8}\" font-size=\"11\" fill=\"rgba(128,128,128,.9)\">0:00</text>");
        sb.Append($"<text x=\"{w - padR}\" y=\"{h - 8}\" text-anchor=\"end\" font-size=\"11\" fill=\"rgba(128,128,128,.9)\">{TimeSpan.FromSeconds(duration):m\\:ss}</text>");

        var indexes = GameMonitorRecorder.DownsampleIndexes(samples.Count, 600);
        foreach (var (_, color, select) in series)
        {
            var segment = new List<string>();
            void Flush()
            {
                if (segment.Count >= 2)
                    sb.Append($"<polyline points=\"{string.Join(" ", segment)}\" fill=\"none\" stroke=\"{color}\" stroke-width=\"1.8\" stroke-linejoin=\"round\"/>");
                segment.Clear();
            }
            foreach (var i in indexes)
            {
                var s = samples[i];
                var v = select(s);
                if (v < 0 || float.IsNaN(v)) { Flush(); continue; }
                var x = padL + plotW * Math.Clamp(s.Seconds / duration, 0, 1);
                var y = padT + plotH * (1 - Math.Clamp(v / max, 0, 1));
                segment.Add($"{x:0.0},{y:0.0}");
            }
            Flush();
        }
        sb.Append("</svg></div>");
        return sb.ToString();
    }

    // ════════════════════════════════ Markdown ════════════════════════════════

    public static string BuildMarkdown(GameStutterReport r)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# 游戏卡顿分析报告");
        sb.AppendLine();
        sb.AppendLine($"> 图吧工具箱 WinUI3 · 游戏卡顿分析· 生成于 {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine();
        sb.AppendLine("## 测试信息");
        sb.AppendLine($"- 目标窗口：{r.Meta.WindowTitle}");
        sb.AppendLine($"- 进程：{r.Meta.ProcessName}（PID {r.Meta.Pid}）");
        sb.AppendLine($"- 开始时间：{r.Meta.StartTime:yyyy-MM-dd HH:mm:ss}，测试时长 {Dur(r.Meta.DurationSeconds)}（计划 {r.Meta.PlannedMinutes} 分钟，{(r.Meta.Completed ? "跑满" : "提前结束")}）");
        sb.AppendLine($"- 有效采样：{r.Samples.Count} 条，间隔约 {r.Meta.IntervalMs:0} ms");
        sb.AppendLine($"- CPU：{r.Meta.CpuName}（{r.Meta.LogicalCores} 逻辑核心）");
        sb.AppendLine($"- GPU：{r.Meta.GpuName}");
        sb.AppendLine($"- 内存：{N(r.Meta.TotalRamGB, " GB")}");
        if (r.Meta.GameExited) sb.AppendLine("- 注意：游戏进程在测试中途退出");
        sb.AppendLine();
        sb.AppendLine("## 结论");
        sb.AppendLine($"**{r.VerdictTitle}**");
        sb.AppendLine();
        sb.AppendLine(r.VerdictSummary);
        sb.AppendLine();
        sb.AppendLine($"流畅度评分：{r.Smoothness}/100；帧率水平：{r.FpsLevel}；掉帧秒数：{r.StutterSeconds}（{r.StutterRatio * 100:0.0}%）。");
        sb.AppendLine();
        sb.AppendLine("## 关键数据");
        sb.AppendLine("| 指标 | 平均 | 中位 | P95 | 峰值 |");
        sb.AppendLine("| --- | --- | --- | --- | --- |");
        MdRow(sb, "FPS", r.Fps);
        sb.AppendLine($"| 1% Low（每秒读数均值） | {N(r.Low1Avg)} | -- | -- | -- |");
        sb.AppendLine($"| 0.1% Low（每秒读数均值） | {N(r.Low01Avg)} | -- | -- | -- |");
        MdRow(sb, "帧时间 (ms)", r.FrameTime);
        MdRow(sb, "CPU 总占用 (%)", r.Cpu);
        MdRow(sb, "最忙核心 (%)", r.CpuMaxCore);
        MdRow(sb, "游戏进程 CPU (%)", r.GameCpu);
        MdRow(sb, "GPU 占用 (%)", r.Gpu);
        MdRow(sb, "显存占用 (%)", r.Vram);
        MdRow(sb, "物理内存 (%)", r.Mem);
        MdRow(sb, "提交负载 (%)", r.Commit);
        sb.AppendLine($"| 可用内存最低 (GB) | {N(r.MemAvailableMinGB)} | -- | -- | -- |");
        MdRow(sb, "磁盘读取 (MB/s)", r.DiskRead);
        MdRow(sb, "磁盘写入 (MB/s)", r.DiskWrite);
        MdRow(sb, "CPU 温度 (°C)", r.CpuTemp);
        MdRow(sb, "GPU 温度 (°C)", r.GpuTemp);
        MdRow(sb, "后台合计 CPU (%)", r.Background);
        sb.AppendLine();
        if (r.BackgroundTop.Count > 0)
        {
            sb.AppendLine("## 后台进程点名");
            foreach (var bg in r.BackgroundTop)
                sb.AppendLine($"- {bg.Name}：平均 {N(bg.AvgCpu, "%")}，峰值 {N(bg.MaxCpu, "%")}，出现 {bg.Samples} 秒");
            sb.AppendLine();
        }
        sb.AppendLine("## 详细发现与建议");
        var i = 1;
        foreach (var f in r.Findings)
        {
            var sev = f.Severity switch { FindingSeverity.Critical => "严重", FindingSeverity.Warning => "注意", _ => "提示" };
            sb.AppendLine($"### {i++}. [{sev}] {f.Title}");
            sb.AppendLine(f.Summary);
            if (f.Evidence.Count > 0)
            {
                sb.AppendLine("证据：");
                foreach (var e in f.Evidence) sb.AppendLine($"- {e}");
            }
            if (f.Suggestions.Count > 0)
            {
                sb.AppendLine("建议：");
                var j = 1;
                foreach (var s in f.Suggestions) sb.AppendLine($"{j++}. {s}");
            }
            sb.AppendLine();
        }
        sb.AppendLine("## 口径说明");
        sb.AppendLine("- 1% Low / 0.1% Low 为每秒读数的平均值（近似口径，非逐帧统计）。");
        sb.AppendLine("- 掉帧秒：FPS 低于全程中位数 60%，或帧时间超过 max(50ms, 3×中位帧时间)。");
        sb.AppendLine("- 传感器不可用（-1）的样本不参与统计；首尾无帧率段已剔除。");
        return sb.ToString();
    }

    private static void MdRow(StringBuilder sb, string label, MetricStats s) =>
        sb.AppendLine(s.Count == 0
            ? $"| {label} | -- | -- | -- | -- |"
            : $"| {label} | {N(s.Avg)} | {N(s.P50)} | {N(s.P95)} | {N(s.Max)} |");

    // ════════════════════════════════ JSON ════════════════════════════════

    public static string BuildJson(GameStutterMeta meta, IReadOnlyList<GameStutterSample> samples)
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms, new JsonWriterOptions
               { Indented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            w.WriteStartObject();
            w.WriteString("app", "图吧工具箱 WinUI3 · 游戏卡顿分析");
            w.WriteNumber("version", 1);
            w.WriteStartObject("meta");
            w.WriteString("window", meta.WindowTitle);
            w.WriteString("process", meta.ProcessName);
            w.WriteNumber("pid", meta.Pid);
            w.WriteString("cpu", meta.CpuName);
            w.WriteString("gpu", meta.GpuName);
            w.WriteNumber("logicalCores", meta.LogicalCores);
            w.WriteNumber("totalRamGB", Math.Round(meta.TotalRamGB, 1));
            w.WriteString("startTime", meta.StartTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            w.WriteString("endTime", meta.EndTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            w.WriteNumber("durationSeconds", Math.Round(meta.DurationSeconds, 1));
            w.WriteNumber("plannedMinutes", meta.PlannedMinutes);
            w.WriteBoolean("completed", meta.Completed);
            w.WriteBoolean("gameExited", meta.GameExited);
            w.WriteNumber("sampleCount", samples.Count);
            w.WriteEndObject();
            w.WriteStartArray("samples");
            foreach (var s in samples)
            {
                w.WriteStartObject();
                w.WriteNumber("t", Math.Round(s.Seconds, 1));
                void Num(string k, float v)
                {
                    if (float.IsNaN(v) || float.IsInfinity(v) || v < 0) w.WriteNull(k);
                    else w.WriteNumber(k, Math.Round(v, 2));
                }
                Num("fps", s.Fps); Num("low1", s.FpsLow1); Num("low01", s.FpsLow01);
                Num("frameMs", s.FrameTimeMs); Num("latencyMs", s.RenderLatencyMs);
                Num("cpu", s.CpuLoad); Num("cpuMaxCore", s.CpuMaxCoreLoad);
                w.WriteNumber("cpuBusyCores", s.CpuBusyCores);
                Num("gameCpu", s.GameCpuPercent); w.WriteNumber("gameThreads", s.GameThreads);
                Num("gpu", s.GpuLoad); Num("vram", s.GpuVramLoad);
                Num("vramUsedGB", s.GpuVramUsedGB); Num("vramTotalGB", s.GpuVramTotalGB);
                Num("mem", s.MemLoad); Num("memUsedGB", s.MemUsedGB); Num("memTotalGB", s.MemTotalGB);
                Num("memAvailGB", s.MemAvailableGB); Num("commit", s.CommitLoad);
                Num("diskRead", s.DiskReadMBs); Num("diskWrite", s.DiskWriteMBs);
                Num("cpuTemp", s.CpuTemp); Num("gpuTemp", s.GpuTemp);
                Num("cpuClock", s.CpuClock); Num("gpuClock", s.GpuClock);
                Num("bgCpu", s.BackgroundCpuPercent);
                if (s.BgNames.Length > 0)
                {
                    w.WriteStartArray("bgTop");
                    for (var i = 0; i < s.BgNames.Length && i < s.BgCpu.Length; i++)
                    {
                        w.WriteStartObject();
                        w.WriteString("name", s.BgNames[i]);
                        w.WriteNumber("cpu", Math.Round(s.BgCpu[i], 2));
                        w.WriteEndObject();
                    }
                    w.WriteEndArray();
                }
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    // ════════════════════════════════ PNG 长图 ════════════════════════════════

    private const int PageWidth = 1080, Margin = 48;
    private const int ContentWidth = PageWidth - Margin * 2;

    private static readonly Color BgColor = Color.White;
    private static readonly Color CardColor = Color.FromArgb(247, 247, 249);
    private static readonly Color TextColor = Color.FromArgb(26, 26, 26);
    private static readonly Color Text2Color = Color.FromArgb(102, 102, 102);
    private static readonly Color Text3Color = Color.FromArgb(140, 140, 140);
    private static readonly Color AccentColor = Color.FromArgb(0, 95, 184);
    private static readonly Color WarnColor = Color.FromArgb(157, 93, 0);
    private static readonly Color DangerColor = Color.FromArgb(196, 43, 28);
    private static readonly Color OkColor = Color.FromArgb(15, 123, 15);
    private static readonly Color LineColor = Color.FromArgb(228, 228, 232);

    /// <summary>把报告绘制成 PNG 长图（不依赖 WebView2，离线可用）。</summary>
    public static byte[] RenderPng(GameStutterReport r)
    {
        using var measureBmp = new Bitmap(1, 1);
        using var measureG = Graphics.FromImage(measureBmp);
        measureG.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var fonts = new FontSet();
        var blocks = new List<(float Height, Action<Graphics, float> Draw)>();
        float y = 0;

        void Add(float height, Action<Graphics, float> draw)
        {
            var at = y;
            blocks.Add((height, (g, _) => draw(g, at)));
            y += height;
        }
        float TextHeight(string text, Font font, int width) =>
            string.IsNullOrEmpty(text) ? 0 : measureG.MeasureString(text, font, width).Height;

        // ── 头部： eyebrow + 大图标 + 大号游戏名 ──
        using var icon = LoadIcon(r);
        const int iconSize = 64, iconGap = 16;
        var nameIndent = icon is not null ? iconSize + iconGap : 0;
        var nameWidth = ContentWidth - nameIndent;
        var procLine = $"{r.Meta.ProcessName}（PID {r.Meta.Pid}）";
        var hwLine = $"CPU：{r.Meta.CpuName}（{r.Meta.LogicalCores} 逻辑核心） · GPU：{r.Meta.GpuName} · 内存：{N(r.Meta.TotalRamGB, " GB")}";
        var timeLine = $"{r.Meta.StartTime:yyyy-MM-dd HH:mm:ss} 开始 · 测试 {Dur(r.Meta.DurationSeconds)}{(r.Meta.Completed ? "" : "（提前结束）")}{(r.Meta.GameExited ? " · 游戏中途退出" : "")} · 有效采样 {r.Samples.Count} 条";
        var nameH = TextHeight(r.Meta.WindowTitle, fonts.GameTitle, nameWidth);
        var procH = TextHeight(procLine, fonts.Sub, nameWidth);
        var headBlockH = Math.Max(iconSize, nameH + 4 + procH);
        Add(8 + 16 + 10 + headBlockH + 10 + TextHeight(hwLine, fonts.Sub, ContentWidth) + 4
            + TextHeight(timeLine, fonts.Sub, ContentWidth) + 16,
            (g, at) =>
            {
                var cy = at + 8;
                using var eyebrow = new SolidBrush(Text3Color);
                g.DrawString("图吧工具箱 WinUI3 · 游戏卡顿分析报告", fonts.Sub, eyebrow, Margin, cy);
                cy += 16 + 10;
                if (icon is not null)
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(icon, new RectangleF(Margin, cy, iconSize, iconSize));
                }
                using var name = new SolidBrush(TextColor);
                g.DrawString(r.Meta.WindowTitle, fonts.GameTitle, name, new RectangleF(Margin + nameIndent, cy, nameWidth, headBlockH + 20));
                var ny = cy + nameH + 4;
                using var sub = new SolidBrush(Text2Color);
                g.DrawString(procLine, fonts.Sub, sub, new RectangleF(Margin + nameIndent, ny, nameWidth, 40));
                cy += headBlockH + 10;
                g.DrawString(hwLine, fonts.Sub, sub, new RectangleF(Margin, cy, ContentWidth, 40));
                cy += TextHeight(hwLine, fonts.Sub, ContentWidth) + 4;
                g.DrawString(timeLine, fonts.Sub, sub, new RectangleF(Margin, cy, ContentWidth, 40));
            });

        // ── 结论卡 ──
        var verdictColor = r.Primary?.Severity switch
        {
            FindingSeverity.Critical => DangerColor,
            FindingSeverity.Warning => WarnColor,
            _ => OkColor
        };
        var summaryText = r.VerdictSummary + $" 流畅度评分 {r.Smoothness}/100 · {r.FpsLevel} · 掉帧秒 {r.StutterSeconds}（{r.StutterRatio * 100:0.0}%）";
        var verdictH = 20 + TextHeight(r.VerdictTitle, fonts.H2, ContentWidth - 44) + 6
                     + TextHeight(summaryText, fonts.Body, ContentWidth - 44) + 20;
        Add(verdictH + 16, (g, at) =>
        {
            using var path = RoundRect(Margin, at + 8, ContentWidth, verdictH, 10);
            using var bg = new SolidBrush(CardColor);
            g.FillPath(bg, path);
            using var bar = new SolidBrush(verdictColor);
            g.FillRectangle(bar, Margin, at + 14, 4, verdictH - 12);
            var cy = at + 8 + 18;
            using var title = new SolidBrush(verdictColor);
            g.DrawString(r.VerdictTitle, fonts.H2, title, new RectangleF(Margin + 22, cy, ContentWidth - 44, verdictH));
            cy += TextHeight(r.VerdictTitle, fonts.H2, ContentWidth - 44) + 6;
            using var body = new SolidBrush(Text2Color);
            g.DrawString(summaryText, fonts.Body, body, new RectangleF(Margin + 22, cy, ContentWidth - 44, verdictH));
        });

        // ── 指标瓦片（2 行 × 4 列）──
        var tiles = new (string K, string V, string S)[]
        {
            ("FPS 中位数", N(r.Fps.P50), $"平均 {N(r.Fps.Avg)} / 峰值 {N(r.Fps.Max)}"),
            ("1% Low 均值", N(r.Low1Avg), "每秒读数近似"),
            ("0.1% Low 均值", N(r.Low01Avg), "每秒读数近似"),
            ("CPU 总占用", N(r.Cpu.Avg, "%"), $"P95 {N(r.Cpu.P95, "%")}"),
            ("最忙核心", N(r.CpuMaxCore.P50, "%"), $"P95 {N(r.CpuMaxCore.P95, "%")}"),
            ("GPU 占用", N(r.Gpu.P50, "%"), $"P95 {N(r.Gpu.P95, "%")}"),
            ("内存占用 P95", N(r.Mem.P95, "%"), $"可用最低 {N(r.MemAvailableMinGB, " GB")}"),
            ("后台合计 CPU", N(r.Background.Avg, "%"), $"峰值 {N(r.Background.Max, "%")}"),
        };
        const int tileGap = 12, tileH = 88;
        var tileW = (ContentWidth - tileGap * 3) / 4f;
        Add(tileH * 2 + tileGap + 16, (g, at) =>
        {
            for (var i = 0; i < tiles.Length; i++)
            {
                var tx = Margin + (i % 4) * (tileW + tileGap);
                var ty = at + 8 + (i / 4) * (tileH + tileGap);
                using var path = RoundRect(tx, ty, tileW, tileH, 8);
                using var bg = new SolidBrush(CardColor);
                g.FillPath(bg, path);
                using var k = new SolidBrush(Text3Color);
                using var v = new SolidBrush(TextColor);
                using var s = new SolidBrush(Text2Color);
                g.DrawString(tiles[i].K, fonts.Small, k, tx + 14, ty + 10);
                g.DrawString(tiles[i].V, fonts.TileValue, v, tx + 14, ty + 28);
                g.DrawString(tiles[i].S, fonts.Small, s, new RectangleF(tx + 14, ty + 62, tileW - 28, 22));
            }
        });

        // ── 图表 ──
        AddChart(blocks, ref y, "FPS", r.Samples, [("FPS", AccentColor, s => s.Fps)], null, fonts);
        AddChart(blocks, ref y, "CPU / GPU 占用（%）", r.Samples,
            [("CPU 总占用", AccentColor, s => s.CpuLoad), ("最忙核心", Color.FromArgb(216, 59, 1), s => s.CpuMaxCoreLoad), ("GPU", Color.FromArgb(16, 124, 16), s => s.GpuLoad)],
            100, fonts);
        AddChart(blocks, ref y, "内存 / 提交负载（%）", r.Samples,
            [("物理内存", Color.FromArgb(136, 23, 152), s => s.MemLoad), ("提交负载", Color.FromArgb(138, 138, 138), s => s.CommitLoad)],
            100, fonts);

        // ── 详细发现 ──
        Add(44, (g, at) =>
        {
            using var brush = new SolidBrush(TextColor);
            g.DrawString("详细发现与建议", fonts.H2, brush, Margin, at + 14);
        });
        foreach (var f in r.Findings)
        {
            var sevColor = f.Severity switch
            {
                FindingSeverity.Critical => DangerColor,
                FindingSeverity.Warning => WarnColor,
                _ => AccentColor
            };
            var sevText = f.Severity switch { FindingSeverity.Critical => "严重", FindingSeverity.Warning => "注意", _ => "提示" };
            var innerW = ContentWidth - 40;
            var evidenceH = f.Evidence.Sum(e => TextHeight("· " + e, fonts.Small, innerW) + 3);
            var suggestH = 0f;
            for (var i = 0; i < f.Suggestions.Count; i++)
                suggestH += TextHeight($"{i + 1}. {f.Suggestions[i]}", fonts.Small, innerW) + 3;
            var h = 16 + TextHeight(f.Title, fonts.H3, innerW - 60) + 4
                  + TextHeight(f.Summary, fonts.Body, innerW) + 8
                  + (f.Evidence.Count > 0 ? 20 + evidenceH + 6 : 0)
                  + (f.Suggestions.Count > 0 ? 20 + suggestH : 0) + 16;
            Add(h + 12, (g, at) =>
            {
                using var path = RoundRect(Margin, at + 6, ContentWidth, h, 10);
                using var bg = new SolidBrush(CardColor);
                g.FillPath(bg, path);
                var cy = at + 6 + 16;
                using var chipBg = new SolidBrush(Color.FromArgb(20, sevColor));
                using var chipFg = new SolidBrush(sevColor);
                var chipW = g.MeasureString(sevText, fonts.Small).Width + 16;
                using var chipPath = RoundRect(Margin + 20, cy + 2, chipW, 20, 10);
                g.FillPath(chipBg, chipPath);
                g.DrawString(sevText, fonts.Small, chipFg, Margin + 28, cy + 4);
                using var title = new SolidBrush(TextColor);
                g.DrawString(f.Title, fonts.H3, title, new RectangleF(Margin + 20 + chipW + 10, cy, innerW - chipW - 10, h));
                cy += TextHeight(f.Title, fonts.H3, innerW - 60) + 4;
                using var body = new SolidBrush(Text2Color);
                g.DrawString(f.Summary, fonts.Body, body, new RectangleF(Margin + 20, cy, innerW, h));
                cy += TextHeight(f.Summary, fonts.Body, innerW) + 8;
                using var small = new SolidBrush(Text2Color);
                using var label = new SolidBrush(Text3Color);
                if (f.Evidence.Count > 0)
                {
                    g.DrawString("证据", fonts.SmallBold, label, Margin + 20, cy);
                    cy += 20;
                    foreach (var e in f.Evidence)
                    {
                        var text = "· " + e;
                        g.DrawString(text, fonts.Small, small, new RectangleF(Margin + 24, cy, innerW - 4, h));
                        cy += TextHeight(text, fonts.Small, innerW) + 3;
                    }
                    cy += 6;
                }
                if (f.Suggestions.Count > 0)
                {
                    g.DrawString("建议", fonts.SmallBold, label, Margin + 20, cy);
                    cy += 20;
                    for (var i = 0; i < f.Suggestions.Count; i++)
                    {
                        var text = $"{i + 1}. {f.Suggestions[i]}";
                        g.DrawString(text, fonts.Small, small, new RectangleF(Margin + 24, cy, innerW - 4, h));
                        cy += TextHeight(text, fonts.Small, innerW) + 3;
                    }
                }
            });
        }

        // ── 后台点名 ──
        if (r.BackgroundTop.Count > 0)
        {
            var rowH = 26f;
            var h = 40 + rowH * (r.BackgroundTop.Count + 1) + 12;
            Add(h + 8, (g, at) =>
            {
                using var title = new SolidBrush(TextColor);
                g.DrawString("后台进程点名", fonts.H3, title, Margin, at + 10);
                var cy = at + 40;
                using var head = new SolidBrush(Text3Color);
                using var body = new SolidBrush(Text2Color);
                g.DrawString("进程", fonts.SmallBold, head, Margin + 8, cy);
                g.DrawString("平均 CPU", fonts.SmallBold, head, Margin + 480, cy);
                g.DrawString("峰值 CPU", fonts.SmallBold, head, Margin + 640, cy);
                g.DrawString("出现秒数", fonts.SmallBold, head, Margin + 800, cy);
                cy += rowH;
                foreach (var bg in r.BackgroundTop)
                {
                    g.DrawString(bg.Name, fonts.Small, body, new RectangleF(Margin + 8, cy, 460, rowH));
                    g.DrawString(N(bg.AvgCpu, "%"), fonts.Small, body, Margin + 480, cy);
                    g.DrawString(N(bg.MaxCpu, "%"), fonts.Small, body, Margin + 640, cy);
                    g.DrawString(bg.Samples.ToString(CultureInfo.InvariantCulture), fonts.Small, body, Margin + 800, cy);
                    cy += rowH;
                }
            });
        }

        // ── 页脚 ──
        var footer = $"报告由 图吧工具箱 WinUI3 · 游戏卡顿分析 生成于 {DateTime.Now:yyyy-MM-dd HH:mm:ss}。1% Low / 0.1% Low 为每秒读数均值（近似口径）；掉帧秒按 FPS 低于全程中位数 60% 或帧时间超过 max(50ms, 3×中位帧时间) 估算。";
        var footerH = TextHeight(footer, fonts.Small, ContentWidth) + 24;
        Add(footerH + 16, (g, at) =>
        {
            using var pen = new Pen(LineColor);
            g.DrawLine(pen, Margin, at + 8, PageWidth - Margin, at + 8);
            using var brush = new SolidBrush(Text3Color);
            g.DrawString(footer, fonts.Small, brush, new RectangleF(Margin, at + 18, ContentWidth, footerH));
        });

        var totalH = (int)Math.Ceiling(y) + 24;
        using var bmp = new Bitmap(PageWidth, totalH);
        bmp.SetResolution(96, 96);
        using var graphics = Graphics.FromImage(bmp);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        graphics.Clear(BgColor);
        foreach (var (_, draw) in blocks) draw(graphics, 0);

        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        return ms.ToArray();
    }

    private static void AddChart(List<(float Height, Action<Graphics, float> Draw)> blocks, ref float y,
        string title, IReadOnlyList<GameStutterSample> samples,
        (string Label, Color Color, Func<GameStutterSample, float> Select)[] series, double? fixedMax, FontSet fonts)
    {
        const float chartH = 230, headerH = 34;
        var at = y;
        Action<Graphics, float> draw = (g, _) =>
        {
            using var titleBrush = new SolidBrush(TextColor);
            g.DrawString(title, fonts.H3, titleBrush, Margin, at + 10);
            float legendX = Margin + 300;
            foreach (var (label, color, _) in series)
            {
                using var dot = new SolidBrush(color);
                g.FillEllipse(dot, legendX, at + 16, 9, 9);
                using var lb = new SolidBrush(Text2Color);
                g.DrawString(label, fonts.Small, lb, legendX + 14, at + 11);
                legendX += 14 + g.MeasureString(label, fonts.Small).Width + 24;
            }
            DrawChart(g, Margin, at + headerH, ContentWidth, chartH, samples, series, fixedMax, fonts);
        };
        blocks.Add((headerH + chartH + 20, draw));
        y += headerH + chartH + 20;
    }

    private static void DrawChart(Graphics g, float x, float y, float w, float h,
        IReadOnlyList<GameStutterSample> samples,
        (string Label, Color Color, Func<GameStutterSample, float> Select)[] series, double? fixedMax, FontSet fonts)
    {
        const float padL = 46, padR = 10, padT = 8, padB = 24;
        var plotW = w - padL - padR;
        var plotH = h - padT - padB;
        double max = fixedMax ?? 0;
        if (fixedMax is null)
        {
            foreach (var (_, _, select) in series)
                foreach (var s in samples)
                {
                    var v = select(s);
                    if (v >= 0 && v > max) max = v;
                }
            max = Math.Max(10, Math.Ceiling(max / 10) * 10);
        }
        var duration = samples.Count > 0 ? Math.Max(1, samples[^1].Seconds) : 1;

        using var grid = new Pen(LineColor);
        using var axisBrush = new SolidBrush(Text3Color);
        for (var i = 0; i <= 4; i++)
        {
            var gy = y + padT + plotH * i / 4f;
            g.DrawLine(grid, x + padL, gy, x + w - padR, gy);
            var val = max * (4 - i) / 4.0;
            var text = val.ToString("0", CultureInfo.InvariantCulture);
            var size = g.MeasureString(text, fonts.Small);
            g.DrawString(text, fonts.Small, axisBrush, x + padL - 8 - size.Width, gy - size.Height / 2);
        }
        g.DrawString("0:00", fonts.Small, axisBrush, x + padL, y + h - padB + 6);
        var endText = TimeSpan.FromSeconds(duration).ToString(@"m\:ss", CultureInfo.InvariantCulture);
        var endSize = g.MeasureString(endText, fonts.Small);
        g.DrawString(endText, fonts.Small, axisBrush, x + w - padR - endSize.Width, y + h - padB + 6);

        var indexes = GameMonitorRecorder.DownsampleIndexes(samples.Count, 600);
        foreach (var (_, color, select) in series)
        {
            using var pen = new Pen(color, 1.8f) { LineJoin = LineJoin.Round };
            var segment = new List<PointF>();
            void Flush()
            {
                if (segment.Count >= 2) g.DrawLines(pen, segment.ToArray());
                segment.Clear();
            }
            foreach (var i in indexes)
            {
                var s = samples[i];
                var v = select(s);
                if (v < 0 || float.IsNaN(v)) { Flush(); continue; }
                var px = x + padL + plotW * (float)Math.Clamp(s.Seconds / duration, 0, 1);
                var py = y + padT + plotH * (1 - (float)Math.Clamp(v / max, 0, 1));
                segment.Add(new PointF(px, py));
            }
            Flush();
        }
    }

    /// <summary>解码报告头部游戏图标； MemoryStream 需与 Image 同寿命，故不 dispose。</summary>
    private static Image? LoadIcon(GameStutterReport r)
    {
        if (r.IconPng is null || r.IconPng.Length == 0) return null;
        try { return Image.FromStream(new MemoryStream(r.IconPng)); }
        catch { return null; }
    }

    private static GraphicsPath RoundRect(float x, float y, float w, float h, float radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2;
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private sealed class FontSet : IDisposable
    {
        private readonly FontFamily _family;
        public readonly Font Title, GameTitle, H2, H3, Body, Sub, Small, SmallBold, TileValue;

        public FontSet()
        {
            _family = ResolveFamily();
            Title = new Font(_family, 24, FontStyle.Bold, GraphicsUnit.Point);
            GameTitle = new Font(_family, 18, FontStyle.Bold, GraphicsUnit.Point);
            H2 = new Font(_family, 15, FontStyle.Bold, GraphicsUnit.Point);
            H3 = new Font(_family, 12.5f, FontStyle.Bold, GraphicsUnit.Point);
            Body = new Font(_family, 10.5f, FontStyle.Regular, GraphicsUnit.Point);
            Sub = new Font(_family, 10, FontStyle.Regular, GraphicsUnit.Point);
            Small = new Font(_family, 9.5f, FontStyle.Regular, GraphicsUnit.Point);
            SmallBold = new Font(_family, 9.5f, FontStyle.Bold, GraphicsUnit.Point);
            TileValue = new Font(_family, 17, FontStyle.Bold, GraphicsUnit.Point);
        }

        private static FontFamily ResolveFamily()
        {
            foreach (var name in new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI" })
                try { return new FontFamily(name); } catch { }
            return FontFamily.GenericSansSerif;
        }

        public void Dispose()
        {
            Title.Dispose(); GameTitle.Dispose(); H2.Dispose(); H3.Dispose(); Body.Dispose();
            Sub.Dispose(); Small.Dispose(); SmallBold.Dispose(); TileValue.Dispose();
            _family.Dispose();
        }
    }
}
