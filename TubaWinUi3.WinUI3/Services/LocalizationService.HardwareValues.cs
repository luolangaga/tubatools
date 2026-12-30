using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace TubaWinUi3.Services;

/// <summary>
/// 本地化补充层：
/// 1) L() 对带 "." 的 resw 键（如 "MainWindow_NavHome.Content"）按原始键名精确查询，
///    避免 WinUI3Localizer 将 "Name.Property" 截断为 Uid="Name" 后查全名落空回退中文；
/// 2) 硬件信息显示值的展示层翻译（TranslateHardwareValue），不改动服务内部使用的中文 Label/Value 数据键，
///    中文语言模式下原样返回原文，确保中文界面零变化。
/// </summary>
public static partial class LocalizationService
{
    private static readonly object _dottedCacheLock = new();
    private static string? _dottedCacheLang;
    private static Dictionary<string, string> _dottedCache = new(StringComparer.Ordinal);

    private static Dictionary<string, string> GetDottedKeyMap()
    {
        string lang = _currentLanguage;
        if (_dottedCacheLang == lang) return _dottedCache;
        lock (_dottedCacheLock)
        {
            if (_dottedCacheLang == lang) return _dottedCache;
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                string path = Path.Combine(AppContext.BaseDirectory, "Strings", lang, "Resources.resw");
                if (File.Exists(path))
                {
                    foreach (var data in XDocument.Load(path).Root?.Elements("data") ?? Enumerable.Empty<XElement>())
                    {
                        string? name = data.Attribute("name")?.Value;
                        string? val = data.Element("value")?.Value;
                        if (!string.IsNullOrEmpty(name) && name.Contains('.') && !string.IsNullOrEmpty(val))
                            map[name] = val;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Localization] 加载带点键缓存失败: {ex.Message}");
            }
            _dottedCache = map;
            _dottedCacheLang = lang;
            return map;
        }
    }

    private static string? TryGetDottedResource(string key)
    {
        if (string.IsNullOrEmpty(key) || key.IndexOf('.') < 0) return null;
        try
        {
            return GetDottedKeyMap().TryGetValue(key, out string? v) && !string.IsNullOrEmpty(v) ? v : null;
        }
        catch
        {
            return null;
        }
    }

    private static readonly Dictionary<string, string> HwSemanticKeys = new(StringComparer.Ordinal)
    {
        ["处理器"] = "Cpu", ["显卡"] = "Gpu", ["内存"] = "Memory", ["主板"] = "Motherboard",
        ["硬盘"] = "Disk", ["显示器"] = "Display", ["系统"] = "System", ["操作系统"] = "System",
        ["设备型号"] = "DeviceModel", ["BIOS"] = "Bios", ["电池"] = "Battery", ["声卡"] = "Audio",
        ["网卡"] = "Network", ["NPU"] = "Npu", ["型号"] = "Model", ["名称"] = "Name",
    };

    /// <summary>将硬件行中文内部 Label 映射为稳定的英文语义键；未识别标签原样返回。</summary>
    public static string GetHardwareSemanticKey(string label) =>
        label is not null && HwSemanticKeys.TryGetValue(label, out string? k) ? k : (label ?? string.Empty);

    private static bool IsEnglishUi => !string.IsNullOrEmpty(_currentLanguage) &&
        !_currentLanguage.StartsWith("zh", StringComparison.OrdinalIgnoreCase);

    private static readonly Regex RxCores = new(@"(\d+)\s*核心", RegexOptions.Compiled);
    private static readonly Regex RxThreads = new(@"(\d+)\s*线程", RegexOptions.Compiled);
    private static readonly Regex RxDedicated = new(@"专用\s*([0-9.]+)\s*(GB|MB|TB)", RegexOptions.Compiled);
    private static readonly Regex RxSharedUpTo = new(@"共享上限\s*([0-9.]+)\s*(GB|MB|TB)", RegexOptions.Compiled);
    private static readonly Regex RxReservedSuffix = new(@"[，,]\s*预留\s*([0-9.]+)\s*(GB|MB|TB)", RegexOptions.Compiled);
    private static readonly Regex RxSoldered = new(@"（板载内存，系统报告\s*(\d+)\s*个内存设备）", RegexOptions.Compiled);
    private static readonly Regex RxModules = new(@"（(\d+)\s*条内存）", RegexOptions.Compiled);
    private static readonly Regex RxEmptySlots = new(@"^空插槽\s*(\d+)\s*个$", RegexOptions.Compiled);
    private static readonly Regex RxChN = new(@"^(\d+)\s*通道$", RegexOptions.Compiled);
    private static readonly Regex RxBattCycles = new(@"循环次数：([^·]*)", RegexOptions.Compiled);
    private static readonly Regex RxUptimeCompact = new(@"^(\d+)天(\d+)小时(\d+)分钟(\d+)秒$", RegexOptions.Compiled);
    private static readonly Regex RxUptimeDhm = new(@"^(\d+)\s*天\s*(\d+)\s*小时\s*(\d+)\s*分钟$", RegexOptions.Compiled);
    private static readonly Regex RxUptimeHm = new(@"^(\d+)\s*小时\s*(\d+)\s*分钟$", RegexOptions.Compiled);
    private static readonly Regex RxMinutesOnly = new(@"^(\d+)\s*分钟$", RegexOptions.Compiled);
    private static readonly Regex RxHoursUnit = new(@"([0-9,]+)\s*小时", RegexOptions.Compiled);
    private static readonly Regex RxCountTimes = new(@"^([0-9,]+)\s*次$", RegexOptions.Compiled);
    private static readonly Regex RxYearWeek = new(@"^(\d+)\s*年第\s*(\d+)\s*周$", RegexOptions.Compiled);
    private static readonly Regex RxYearOnly = new(@"^(\d+)\s*年$", RegexOptions.Compiled);
    private static readonly Regex RxGoodPct = new(@"^良好（(\d+)%）$", RegexOptions.Compiled);
    private static readonly Regex RxPageFileUsed = new(@"^(.+)（已用\s*([0-9.]+)\s*/\s*([0-9.]+)\s*GB）$", RegexOptions.Compiled);
    // 厂商双语显示（仅在非中文界面收敛为纯英文品牌，中文界面完全保持原样）：
    // 中文(EnglishBrand) -> EnglishBrand；EnglishBrand(中文) -> EnglishBrand
    private static readonly Regex RxBrandZhEn = new(@"[一-龥][一-龥A-Za-z0-9·]{0,12}\(([A-Za-z][A-Za-z0-9 .&/+_-]{1,30})\)", RegexOptions.Compiled);
    private static readonly Regex RxBrandEnZh = new(@"\b([A-Za-z][A-Za-z0-9.]{1,14}(?: [A-Za-z0-9.]{1,14})?)\([一-龥·]{2,12}\)", RegexOptions.Compiled);

    private static readonly Dictionary<string, string> ExactHwValueKeys = new(StringComparer.Ordinal)
    {
        ["未知"] = "Hw_Val_Unknown",
        ["读取失败"] = "Hw_Val_ReadFailed",
        ["正在读取…"] = "Hw_Val_ReadingPending",
        ["固态（无转速）"] = "Hw_Val_SsdNoRpm",
        ["单通道"] = "Hw_Val_ChSingle",
        ["双通道"] = "Hw_Val_ChDual",
        ["三通道"] = "Hw_Val_ChTriple",
        ["四通道"] = "Hw_Val_ChQuad",
        ["良好"] = "Hw_Val_Good",
        ["警告"] = "Hw_Val_Caution",
        ["异常"] = "Hw_Val_Bad",
        ["已检测到"] = "Hw_Val_Detected",
        ["未检测到"] = "Hw_Val_NotDetected",
        ["已启用并已激活"] = "Hw_Val_EnabledActivated",
        ["已启用"] = "Hw_Val_Enabled",
        ["未启用"] = "Hw_Val_NotEnabled",
        ["已禁用"] = "Hw_Val_Disabled",
    };

    private static readonly Dictionary<string, (string Zh, string En)> HwValueFallbacks = new(StringComparer.Ordinal)
    {
        ["Hw_Val_CoresFmt"] = ("{0} 核心", "{0} cores"),
        ["Hw_Val_ThreadsFmt"] = ("{0} 线程", "{0} threads"),
        ["Hw_Val_Dedicated"] = ("专用", "Dedicated"),
        ["Hw_Val_SharedUpToFmt"] = ("共享上限 {0}", "Up to {0} shared"),
        ["Hw_Val_ReservedSuffixFmt"] = ("，预留 {0}", ", {0} reserved"),
        ["Hw_Val_VramUnavailable"] = ("显存未能读取", "VRAM unavailable"),
        ["Hw_Val_SolderedFmt"] = ("（板载内存，系统报告 {0} 个内存设备）", "(soldered memory, {0} memory devices reported)"),
        ["Hw_Val_ModuleCountOne"] = ("（{0} 条内存）", "({0} memory module)"),
        ["Hw_Val_ModuleCountMany"] = ("（{0} 条内存）", "({0} memory modules)"),
        ["Hw_Val_EmptySlotsFmt"] = ("空插槽 {0} 个", "Empty memory slots: {0}"),
        ["Hw_Val_HealthLabel"] = ("健康度", "Health"),
        ["Hw_Val_Unreadable"] = ("未能读取", "Unavailable"),
        ["Hw_Val_Unknown"] = ("未知", "Unknown"),
        ["Hw_Val_PrimaryPrefix"] = ("主屏", "Primary display"),
        ["Hw_Val_ChSingle"] = ("单通道", "Single-channel"),
        ["Hw_Val_ChDual"] = ("双通道", "Dual-channel"),
        ["Hw_Val_ChTriple"] = ("三通道", "Triple-channel"),
        ["Hw_Val_ChQuad"] = ("四通道", "Quad-channel"),
        ["Hw_Val_ChNFmt"] = ("{0} 通道", "{0}-channel"),
        ["Hw_Val_ReadFailed"] = ("读取失败", "Read failed"),
        ["Hw_Val_ReadingPending"] = ("正在读取…", "Reading…"),
        ["Hw_Val_SsdNoRpm"] = ("固态（无转速）", "SSD (no RPM)"),
        ["Hw_Val_HoursFmt"] = ("{0} 小时", "{0} hours"),
        ["Hw_Val_CountTimesFmt"] = ("{0} 次", "{0}"),
        ["Hw_Val_YearWeekFmt"] = ("{0} 年第 {1} 周", "Week {1}, {0}"),
        ["Hw_Val_YearFmt"] = ("{0} 年", "{0}"),
        ["Hw_Val_Uptime4Fmt"] = ("{0}天{1}小时{2}分钟{3}秒", "{0}d {1}h {2}m {3}s"),
        ["Hw_Val_Uptime3Fmt"] = ("{0} 天 {1} 小时 {2} 分钟", "{0}d {1}h {2}m"),
        ["Hw_Val_Uptime2Fmt"] = ("{0} 小时 {1} 分钟", "{0}h {1}m"),
        ["Hw_Val_UptimeMinFmt"] = ("{0} 分钟", "{0} min"),
        ["Hw_Val_Good"] = ("良好", "Good"),
        ["Hw_Val_GoodPctFmt"] = ("良好（{0}%）", "Good ({0}%)"),
        ["Hw_Val_Caution"] = ("警告", "Caution"),
        ["Hw_Val_Bad"] = ("异常", "Abnormal"),
        ["Hw_Val_Detected"] = ("已检测到", "Detected"),
        ["Hw_Val_NotDetected"] = ("未检测到", "Not detected"),
        ["Hw_Val_EnabledActivated"] = ("已启用并已激活", "Enabled and activated"),
        ["Hw_Val_Enabled"] = ("已启用", "Enabled"),
        ["Hw_Val_NotEnabled"] = ("未启用", "Not enabled"),
        ["Hw_Val_Disabled"] = ("已禁用", "Disabled"),
        ["Hw_Val_PageFileUsedFmt"] = ("{0}（已用 {1} / {2} GB）", "{0} (used {1} / {2} GB)"),
    };

    private static string HvL(string key) =>
        HwValueFallbacks.TryGetValue(key, out var f) ? L(key, f.Zh) : L(key, key);

    private static string HvF(string key, params object?[] args) =>
        HwValueFallbacks.TryGetValue(key, out var f) ? F(key, f.Zh, args) : F(key, key, args);

    /// <summary>
    /// 展示层硬件值翻译：仅在非中文界面将服务拼接的中文模板片段映射为英文；中文界面原样返回。
    /// 纯展示函数，不修改 item.Value 本身；对已经是英文的字符串安全幂等。
    /// </summary>
    public static string TranslateHardwareValue(string? value)
    {
        if (string.IsNullOrEmpty(value) || !IsEnglishUi) return value ?? string.Empty;
        try
        {
            string s = value.Trim();
            string whole;

            // 整串精确短语映射（不破坏多设备用换行/分隔符连接的整串）
            if (ExactHwValueKeys.TryGetValue(value, out whole) || ExactHwValueKeys.TryGetValue(s, out whole))
            {
                return HvL(whole);
            }

            // 运行时长完整格式（锚定整串，避免把任意含小时/分钟的值误改）
            if (RxUptimeCompact.IsMatch(s))
                return RxUptimeCompact.Replace(s, m => HvF("Hw_Val_Uptime4Fmt", m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value, m.Groups[4].Value));
            if (RxUptimeDhm.IsMatch(s))
                return RxUptimeDhm.Replace(s, m => HvF("Hw_Val_Uptime3Fmt", m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value));
            if (RxUptimeHm.IsMatch(s))
                return RxUptimeHm.Replace(s, m => HvF("Hw_Val_Uptime2Fmt", m.Groups[1].Value, m.Groups[2].Value));
            if (RxMinutesOnly.IsMatch(s))
                return RxMinutesOnly.Replace(s, m => HvF("Hw_Val_UptimeMinFmt", m.Groups[1].Value));
            if (RxEmptySlots.IsMatch(s))
                return RxEmptySlots.Replace(s, m => HvF("Hw_Val_EmptySlotsFmt", m.Groups[1].Value));
            if (RxChN.IsMatch(s))
                return RxChN.Replace(s, m => HvF("Hw_Val_ChNFmt", m.Groups[1].Value));
            if (RxCountTimes.IsMatch(s))
                return RxCountTimes.Replace(s, m => HvF("Hw_Val_CountTimesFmt", m.Groups[1].Value));
            if (RxYearWeek.IsMatch(s))
                return RxYearWeek.Replace(s, m => HvF("Hw_Val_YearWeekFmt", m.Groups[1].Value, m.Groups[2].Value));
            if (RxYearOnly.IsMatch(s))
                return RxYearOnly.Replace(s, m => HvF("Hw_Val_YearFmt", m.Groups[1].Value));
            if (RxGoodPct.IsMatch(s))
                return RxGoodPct.Replace(s, m => HvF("Hw_Val_GoodPctFmt", m.Groups[1].Value));
            if (RxPageFileUsed.IsMatch(s))
                return RxPageFileUsed.Replace(s, m => HvF("Hw_Val_PageFileUsedFmt", m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value));

            // 片段模板（仅匹配带明确中文标签或固定格式的片段）
            string r2 = value;
            r2 = RxCores.Replace(r2, m => HvF("Hw_Val_CoresFmt", m.Groups[1].Value));
            r2 = RxThreads.Replace(r2, m => HvF("Hw_Val_ThreadsFmt", m.Groups[1].Value));
            r2 = r2.Replace("L2 缓存", TranslateHardwareLabel("L2 缓存")).Replace("L3 缓存", TranslateHardwareLabel("L3 缓存"));
            r2 = RxDedicated.Replace(r2, m => HvL("Hw_Val_Dedicated") + " " + m.Groups[1].Value + " " + m.Groups[2].Value);
            r2 = RxSharedUpTo.Replace(r2, m => HvF("Hw_Val_SharedUpToFmt", m.Groups[1].Value + " " + m.Groups[2].Value));
            r2 = RxReservedSuffix.Replace(r2, m => HvF("Hw_Val_ReservedSuffixFmt", m.Groups[1].Value + " " + m.Groups[2].Value));
            r2 = r2.Replace("显存未能读取", HvL("Hw_Val_VramUnavailable"));
            r2 = r2.Replace("理论带宽", TranslateHardwareLabel("理论带宽"));
            r2 = RxSoldered.Replace(r2, m => HvF("Hw_Val_SolderedFmt", m.Groups[1].Value));
            r2 = RxModules.Replace(r2, m =>
            {
                string cnt = m.Groups[1].Value;
                return int.TryParse(cnt, out int n) && n == 1
                    ? HvF("Hw_Val_ModuleCountOne", cnt)
                    : HvF("Hw_Val_ModuleCountMany", cnt);
            });
            r2 = r2.Replace("（板载内存）", "(soldered memory)").Replace("（板载）", "(soldered)");

            // 电池摘要各分段标签（设计容量： / 满充容量： / 健康度： / 循环次数： / 序列号：）
            r2 = RxBattCycles.Replace(r2, m =>
            {
                string seg = m.Groups[1].Value.Trim();
                if (seg.EndsWith(" 次", StringComparison.Ordinal)) seg = seg[..^2];
                else if (seg.EndsWith("次", StringComparison.Ordinal)) seg = seg[..^1];
                return TranslateHardwareLabel("循环次数") + ": " + seg;
            });
            r2 = r2.Replace("设计容量：", TranslateHardwareLabel("设计容量") + ": ")
                   .Replace("满充容量：", TranslateHardwareLabel("满充容量") + ": ")
                   .Replace("健康度：", HvL("Hw_Val_HealthLabel") + ": ")
                   .Replace("序列号：", TranslateHardwareLabel("序列号") + ": ");
            r2 = r2.Replace("未能读取", HvL("Hw_Val_Unreadable"));
            r2 = r2.Replace("循环次数", TranslateHardwareLabel("循环次数"));

            if (r2.StartsWith("主屏 ", StringComparison.Ordinal))
                r2 = HvL("Hw_Val_PrimaryPrefix") + ": " + r2[3..];

            r2 = RxHoursUnit.Replace(r2, m => HvF("Hw_Val_HoursFmt", m.Groups[1].Value));

            // 厂商双语串收敛（仅英文界面）：美光(Micron)->Micron，京东方(BOE)->BOE，HP(惠普)->HP
            r2 = RxBrandZhEn.Replace(r2, "$1");
            r2 = RxBrandEnZh.Replace(r2, "$1");

            return r2;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Localization] TranslateHardwareValue 异常: {ex.Message}");
            return value;
        }
    }

    // ===== 缺键黑匣子：L() 回退中文时记录 key，避免“假翻译”静默通过 =====
    private static readonly object _missingKeysLock = new();
    private static readonly Dictionary<string, string> _missingKeyLangs = new(StringComparer.Ordinal);
    private const int MaxMissingKeysTracked = 512;

    internal static void ReportMissingLocalizationKey(string? key, string? fallback)
    {
        // 调用方显式传空 fallback（例如 L("key") 想直接取键名/空串）不算漏翻，不上报。
        if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(fallback)) return;
        lock (_missingKeysLock)
        {
            if (_missingKeyLangs.ContainsKey(key) || _missingKeyLangs.Count >= MaxMissingKeysTracked) return;
            _missingKeyLangs[key] = _currentLanguage;
        }
        Debug.WriteLine($"[i18n-missing] key='{key}' lang='{_currentLanguage}' 未在 resw 命中，已回退原文。");
    }

    /// <summary>获取本次运行中触发过回退兜底的资源键及发生语言（供诊断页或日志排查漏键使用）。</summary>
    public static IReadOnlyDictionary<string, string> GetMissingKeySnapshot()
    {
        lock (_missingKeysLock)
        {
            return new Dictionary<string, string>(_missingKeyLangs, StringComparer.Ordinal);
        }
    }

    // ---- Raw resw cache & prefix-aware lookup (LWithPrefix) ----
    private static readonly object _rawCacheLock = new();
    private static readonly Dictionary<string, Dictionary<string, string>> _rawCache = new(StringComparer.Ordinal);

    private static Dictionary<string, string> GetRawReswMap(string lang)
    {
        lock (_rawCacheLock)
        {
            if (_rawCache.TryGetValue(lang, out var cached)) return cached;
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                string path = Path.Combine(AppContext.BaseDirectory, "Strings", lang, "Resources.resw");
                if (File.Exists(path))
                {
                    foreach (var data in XDocument.Load(path).Root?.Elements("data") ?? Enumerable.Empty<XElement>())
                    {
                        string? name = data.Attribute("name")?.Value;
                        string? val = data.Element("value")?.Value;
                        if (!string.IsNullOrEmpty(name) && val is not null)
                            map[name] = val;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Localization] 加载原始 resw 缓存失败 ({lang}): {ex.Message}");
            }
            // Keep at most 4 language caches so repeated switches never grow unbounded
            if (_rawCache.Count >= 4) _rawCache.Clear();
            _rawCache[lang] = map;
            return map;
        }
    }

    private static string? TryGetRawResource(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        var map = GetRawReswMap(_currentLanguage);
        return map.TryGetValue(key, out string? v) && !string.IsNullOrEmpty(v) ? v : null;
    }

    /// <summary>
    /// 页面带前缀 L 包装的安全查找：
    /// 1) 优先精确查 prefix+key（兼容带点键）；
    /// 2) 非中文界面下，若前缀键不存在、但裸键 key 在双语 resw 中存在且其中文值与 zhFallback 完全一致，
    ///    回退使用裸键译文（修复历史遗留 HwDetail_ 前缀拼接导致的批量假缺键），并记入缺键诊断；
    /// 3) 中文界面下不触发裸键替换，直接回退 zhFallback，保证中文文案零变化。
    /// </summary>
    public static string LWithPrefix(string prefix, string key, string zhFallback)
    {
        try
        {
            string fullKey = (prefix ?? string.Empty) + (key ?? string.Empty);
            string? fullVal = TryGetRawResource(fullKey);
            if (!string.IsNullOrEmpty(fullVal)) return fullVal;

            if (IsEnglishUi && !string.IsNullOrEmpty(key) && !key.Contains('.'))
            {
                string? bareVal = TryGetRawResource(key);
                var zhMap = GetRawReswMap("zh-CN");
                string? bareZh = zhMap.TryGetValue(key, out string? z) ? z : null;
                if (!string.IsNullOrEmpty(bareVal) && string.Equals(bareZh, zhFallback, StringComparison.Ordinal))
                {
                    ReportMissingLocalizationKey(fullKey, bareVal);
                    return bareVal;
                }
            }

            ReportMissingLocalizationKey(fullKey, zhFallback);
            return zhFallback;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Localization] LWithPrefix '{key}' 失败: {ex.Message}");
            return zhFallback;
        }
    }

    public static string FWithPrefix(string prefix, string key, string fallback, params object?[] args)
    {
        string template = LWithPrefix(prefix, key, fallback);
        if (args is null || args.Length == 0) return template;
        try { return string.Format(System.Globalization.CultureInfo.CurrentCulture, template, args); }
        catch (FormatException) { return template; }
    }
}
