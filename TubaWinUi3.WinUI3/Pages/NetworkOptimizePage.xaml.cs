using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Services;
using Windows.UI;

namespace TubaWinUi3.Pages;

/// <summary>DNS 预设卡片视图模型（INPC——延迟/状态变化只推送单个属性，不重建列表，避免滚动跳顶）。</summary>
public sealed class DnsPresetVm : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private void Raise([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public DnsPresetVm Self => this;
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Primary { get; init; }
    public string Secondary { get; init; } = "";
    public string? DohTemplate { get; init; }
    public required SolidColorBrush ColorBrush { get; init; }
    public required SolidColorBrush IconBackground { get; init; }
    public string SecondaryLine => DohTemplate ?? Secondary;

    private string _latencyText = "--";
    public string LatencyText { get => _latencyText; set { _latencyText = value; Raise(); } }

    private SolidColorBrush _latencyBrush = new(ThemeColors.Neutral);
    public SolidColorBrush LatencyBrush { get => _latencyBrush; set { _latencyBrush = value; Raise(); } }

    private string _latencyHint = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1668", "尚未探测或请求超时");
    public string LatencyHint { get => _latencyHint; set { _latencyHint = value; Raise(); } }

    private bool _isApplied;
    private bool IsApplied { get => _isApplied; set { _isApplied = value; Raise(); Raise(nameof(AppliedVisibility)); Raise(nameof(CardBorderBrush)); } }

    public Visibility AppliedVisibility => IsApplied ? Visibility.Visible : Visibility.Collapsed;

    private SolidColorBrush _cardBorderBrush = new(ThemeColors.BorderColor);
    public SolidColorBrush CardBorderBrush { get => _cardBorderBrush; set { _cardBorderBrush = value; Raise(); } }

    /// <summary>外部（应用 DNS 后）标记本卡是否已应用。</summary>
    public void SetApplied(bool applied, SolidColorBrush? accent = null)
    {
        IsApplied = applied;
        if (applied && accent is not null)
            CardBorderBrush = accent;
        else if (!applied)
            CardBorderBrush = new SolidColorBrush(ThemeColors.BorderColor);
    }
}

/// <summary>网络优化项开关卡片视图模型（INPC：批量操作后仅推送 IsOn，不重建列表）。</summary>
public sealed class OptimizeItemVm : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private void Raise([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public OptimizeItemVm Self => this;
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required string Glyph { get; init; }
    public required SolidColorBrush ColorBrush { get; init; }
    public required SolidColorBrush IconBackground { get; init; }

    private bool _isOn;
    public bool IsOn { get => _isOn; set { _isOn = value; Raise(); } }

    private bool _canToggle = true;
    public bool CanToggle { get => _canToggle; set { _canToggle = value; Raise(); } }
}

/// <summary>
/// 网络优化页：照搬 nexbox 网络优化模块的全部功能——TCP 拥塞控制 / Chimney / Nagle / 网卡节能四开关
/// （乐观更新 + 失败回滚）、DNS 预设与自定义 DNS（PowerShell 设置）、每秒真实 UDP 延迟测速与劫持判定、
/// 公网 IP 多源查询、清缓存 / 重置网络 / 修复 DHCP。逻辑见 NetworkOptimizeService。
/// </summary>
public sealed partial class NetworkOptimizePage : Page
{
    // 语义调色板（跟随系统主题：经 ThemeColors 取官方语义色，不再使用固定品牌色）
    private static Color BrandPurple => ThemeColors.Series2;
    private static Color SuccessGreen => ThemeColors.AccentGreen;
    private static Color CautionAmber => ThemeColors.AccentOrange;
    private static Color CriticalRed => ThemeColors.AccentRed;
    private static Color NeutralGray => ThemeColors.Neutral;

    /// <summary>各优化项开启前确认弹窗的影响说明（关闭/恢复原设置无需确认）。</summary>
    private static readonly Dictionary<string, string> EnableImpactMessages = new()
    {
        ["tcp-congestion"] = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1669", "将系统 TCP 拥塞控制算法从当前拥塞控制算法切换为 CTCP（Compound TCP）。在大带宽、高延迟链路（如大文件下载、跨地域传输）上可提升吞吐量；普通家用网络收益很小。可随时关闭尝试恢复原设置。"),
        ["chimney-offload"] = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1670", "将关闭 TCP Chimney Offload（网卡 TCP 硬件卸载）。该功能自 Windows 8 起已被微软弃用、默认即为关闭状态，此操作主要起确认作用，对现代系统影响很小。"),
        ["nagle-algorithm"] = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1671", "将全局禁用 Nagle 算法并直接回 ACK：小包立即发送、立即确认，游戏/远程桌面等交互场景延迟更低。代价是网络包数量略增，低速连接吞吐可能受到轻微影响。该设置写入注册表、全局生效，未遇到延迟问题时可不必开启。"),
        ["adapter-power"] = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1672", "将禁用网卡节能（等效于取消勾选设备管理器「允许计算机关闭此设备以节约电源」），减少节能切换造成的延迟尖峰。代价：笔记本功耗略有增加。"),
        ["tcp-autotuning"] = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1673", "将禁用 TCP 接收窗口自动调谐（接收窗口固定）。游戏延迟抖动更小，但在千兆高速或跨地域高延迟链路上可能明显限制吞吐。微软官方建议仅在确认问题确由自动调谐引起时关闭。"),
        ["network-throttling"] = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1674", "将禁用多媒体网络节流：多媒体活动期间后台流量不再被限制到约 10 包/秒，游戏/语音时网络响应更好。仅修改当前用户的注册表设置，副作用很小，可随时恢复。"),
    };

    // Former optimistic NetOpt_ item flags are intentionally not used as evidence.
    private const string SavedDnsPrimaryKey = "NetOpt_dns_primary";
    private const string SavedDnsSecondaryKey = "NetOpt_dns_secondary";
    private const string SavedDnsDohKey = "NetOpt_dns_doh";
    private string? _currentDoh;

    private CancellationTokenSource? _cts;
    private DispatcherTimer? _dnsTimer;
    /// <summary>用户手动操作保存的开关状态（优先于扫描结果，对照 nexbox savedStates）。</summary>
    private readonly HashSet<string> _managed = new();
    /// <summary>后端扫描到的实时状态（对照 nexbox scannedStates）。</summary>
    private readonly Dictionary<string, bool?> _scanned = new();
    private readonly Dictionary<string, DnsProbeResult?> _dnsProbes = new(); // null = 超时
    private readonly HashSet<string> _dnsInFlight = new();
    private (string Primary, string Secondary) _currentDns = ("", "");
    private readonly List<DnsPresetVm> _dnsVms = new();
    private readonly List<OptimizeItemVm> _itemVms = new();
    private bool _busy;

    public NetworkOptimizePage()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        TubaWinUi3.Controls.AdminGateBar.Attach(BodyStack,
            TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1675", "修改网络适配器、DNS 与 TCP 参数需要管理员权限；当前只能查看状态。"));
        // 代码构建的语义色画刷不会随主题自动刷新：切换主题时就地更新实例（已绑定的控件自动跟随）
        ActualThemeChanged += (_, _) =>
        {
            RefreshThemeBrushes();
            if (CopyIpButton.IsEnabled)
                PublicIpText.Foreground = Brush(ThemeColors.PrimaryText);
        };
    }

    /// <summary>按当前主题就地刷新代码构建的语义色画刷（不重建列表，避免打断开关状态）。</summary>
    private void RefreshThemeBrushes()
    {
        foreach (var vm in _itemVms)
        {
            var item = NetworkOptimizeService.OptimizerItems.FirstOrDefault(i => i.Id == vm.Id);
            if (item is null) continue;
            var color = BrandColor(item.ColorHex);
            vm.ColorBrush.Color = color;
            vm.IconBackground.Color = Color.FromArgb(0x22, color.R, color.G, color.B);
        }

        foreach (var vm in _dnsVms)
        {
            var preset = NetworkOptimizeService.DnsPresets.FirstOrDefault(p => p.Id == vm.Id);
            if (preset is null) continue;
            var color = BrandColor(preset.ColorHex);
            vm.ColorBrush.Color = color;
            vm.IconBackground.Color = Color.FromArgb(0x22, color.R, color.G, color.B);
            vm.CardBorderBrush.Color = IsPresetApplied(preset) ? color : ThemeColors.BorderColor;
        }
    }

    // ───────────────────────────── 初始化 / 清理 ─────────────────────────────

    private void NetworkOptimizePage_Loaded(object sender, RoutedEventArgs e)
    {
        _cts = new CancellationTokenSource();
        _ = LoadAsync();
    }

    private void NetworkOptimizePage_Unloaded(object sender, RoutedEventArgs e)
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        _dnsTimer?.Stop();
        _dnsTimer = null;
    }

    private static SolidColorBrush Brush(Color color) => new(color);

    private static SolidColorBrush Tint(Color color, byte alpha) => new(Color.FromArgb(alpha, color.R, color.G, color.B));

    /// <summary>服务里的品牌 hex 折算为系统语义色（不再使用固定品牌色，随主题解析）。</summary>
    private static Color BrandColor(string hex) => hex.ToUpperInvariant() switch
    {
        "#38A169" or "#00A0A0" => SuccessGreen,
        "#FF6A00" or "#F6821F" or "#DD6B20" => CautionAmber,
        "#DE2910" => CriticalRed,
        "#805AD5" or "#FF6B9D" or "#E0408A" => BrandPurple,
        "#3182CE" => ThemeColors.Series1,
        _ => ThemeColors.AccentBlue,
    };

    private async Task LoadAsync()
    {
        if (_busy) return;
        _busy = true;
        LoadingPanel.Visibility = Visibility.Visible;
        ContentPanel.Visibility = Visibility.Collapsed;
        ErrorBar.IsOpen = false;

        try
        {
            // ① 并行：扫描状态 + 读取已保存设置（对照前端 Promise.allSettled）
            var state = await Task.Run(NetworkOptimizeService.CheckStates);
            var savedPrimary = AppSettings.Get(SavedDnsPrimaryKey) ?? "";
            var savedSecondary = AppSettings.Get(SavedDnsSecondaryKey) ?? "";

            UpdateScan(state);
            _currentDns = savedPrimary.Length > 0 ? (savedPrimary, savedSecondary) : (state.DnsPrimary, state.DnsSecondary);
            _currentDoh = savedPrimary.Length > 0 ? AppSettings.Get(SavedDnsDohKey) : null;

            CurrentDnsText.Text = _currentDns.Primary.Length > 0
                ? $"{_currentDns.Primary}{(_currentDns.Secondary.Length > 0 ? " / " + _currentDns.Secondary : "")}{(_currentDoh is not null ? " · DoH" : "")}"
                : TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1676", "使用自动获取");

            RebuildItemVms();
            RebuildDnsVms();

            LoadingPanel.Visibility = Visibility.Collapsed;
            ContentPanel.Visibility = Visibility.Visible;

            // ② DNS 延迟轮询（每 3 秒对所有预设 UDP 实测；1 秒太频繁闪烁观感差）
            _dnsTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            _dnsTimer.Tick += DnsTimer_Tick;
            _dnsTimer.Start();
            _ = ProbeAllDnsAsync(tick: false);

            // ③ 公网 IP（页面加载自动查询）
            _ = RefreshPublicIpAsync(manual: false);
        }
        catch (Exception ex)
        {
            LoadingPanel.Visibility = Visibility.Collapsed;
            ErrorBar.Title = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1677", "加载状态失败");
            ErrorBar.Message = ex.Message;
            ErrorBar.IsOpen = true;
        }
        finally
        {
            _busy = false;
        }
    }

    private static bool? GetScannedValue(NetworkTweakState state, string key) => key switch
    {
        "tcp_congestion_optimized" => state.TcpCongestionOptimized,
        "chimney_offload" => state.ChimneyOffload,
        "nagle_optimized" => state.NagleOptimized,
        "adapter_power_saving_off" => state.AdapterPowerSavingOff,
        "autotuning_disabled" => state.AutoTuningDisabled,
        "throttling_disabled" => state.ThrottlingDisabled,
        _ => null
    };

    // ───────────────────────────── 视图模型构建 ─────────────────────────────

    private void RebuildItemVms()
    {
        _itemVms.Clear();
        foreach (var item in NetworkOptimizeService.OptimizerItems)
        {
            var color = BrandColor(item.ColorHex);
            _itemVms.Add(new OptimizeItemVm
            {
                Id = item.Id,
                Title = item.Title,
                Description = item.Description + "\n" + DescribeState(item),
                Glyph = item.Glyph,
                ColorBrush = Brush(color),
                IconBackground = Tint(color, 0x22),
                IsOn = GetItemState(item),
                CanToggle = _managed.Contains(item.Id)||_scanned.GetValueOrDefault(item.StateKey).HasValue
            });
        }
        OptimizeList.ItemsSource = _itemVms.ToList();
    }

    /// <summary>开关状态：已保存的手动状态优先，否则用扫描结果（对照前端 getItemState）。</summary>
    // A checked managed item is reversible; its actual scan is shown separately.
    // Failed/mixed scans never masquerade as verified optimized states.
    private bool GetItemState(NetworkOptimizerItem item) =>
        _managed.Contains(item.Id)||_scanned.GetValueOrDefault(item.StateKey)==true;

    private string DescribeState(NetworkOptimizerItem item)
    {
        string scanned=_scanned.GetValueOrDefault(item.StateKey) switch
        {
            true=>TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1678", "实际状态：已确认目标值"),
            false=>TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1679", "实际状态：未应用目标值"),
            _=>TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1680", "实际状态：未知或部分生效")
        };
        return scanned+(_managed.Contains(item.Id)?TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1681", "；本工具已备份原设置，关闭可尝试恢复。"):TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1682", "；无本工具原设置备份。"));
    }

    private void UpdateScan(NetworkTweakState state)
    {
        _scanned.Clear();
        foreach(var item in NetworkOptimizeService.OptimizerItems)_scanned[item.StateKey]=GetScannedValue(state,item.StateKey);
        _managed.Clear();_managed.UnionWith(state.BackedUpFeatures);
    }

    private async Task RefreshVerifiedTweakStateAsync()
    {
        try{UpdateScan(await Task.Run(NetworkOptimizeService.CheckStates));}
        catch
        {
            // Do not reuse stale optimistic state if the system cannot be read.
            _scanned.Clear();
        }
        RebuildItemVms();
    }

    private void RebuildDnsVms()
    {
        _dnsVms.Clear();
        foreach (var preset in NetworkOptimizeService.DnsPresets)
        {
            var color = BrandColor(preset.ColorHex);
            var vm = new DnsPresetVm
            {
                Id = preset.Id,
                Name = preset.Name,
                Primary = preset.Primary,
                Secondary = preset.Secondary,
                DohTemplate = preset.DohTemplate,
                ColorBrush = Brush(color),
                IconBackground = Tint(color, 0x22),
            };
            vm.SetApplied(IsPresetApplied(preset), Brush(color));
            _dnsVms.Add(vm);
        }
        DnsList.ItemsSource = _dnsVms.ToList();
    }

    private bool IsPresetApplied(DnsPreset preset) => preset.DohTemplate is not null
        ? _currentDns.Primary.Length > 0 && _currentDoh == preset.DohTemplate
        : _currentDoh is null &&
        _currentDns.Primary.Length > 0
        && _currentDns.Primary == preset.Primary
        && _currentDns.Secondary == preset.Secondary;

    /// <summary>应用/恢复 DNS 后刷新各卡「已应用」状态（只推属性，不重建列表）。</summary>
    private void RefreshDnsAppliedState()
    {
        foreach (var vm in _dnsVms)
        {
            var preset = NetworkOptimizeService.DnsPresets.First(p => p.Id == vm.Id);
            vm.SetApplied(IsPresetApplied(preset), Brush(BrandColor(preset.ColorHex)));
        }
    }

    /// <summary>延迟展示（照搬前端 latencyColor / hijacked 判定）：优<80 绿 / <200 橙 / 否则红；超时灰、劫持橙。</summary>
    private static (string Text, SolidColorBrush Brush, string Hint) BuildLatencyPresentation(DnsPreset preset, DnsProbeResult? probe)
    {
        if (probe is null)
            return ("--", Brush(NeutralGray), TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1683", "尚未探测或请求超时"));

        if (preset.DohTemplate is not null)
            return ($"{Math.Round(probe.LatencyMs)} ms",
                Brush(probe.LatencyMs < NetworkOptimizeService.DnsLatencyGoodMs ? SuccessGreen
                    : probe.LatencyMs < NetworkOptimizeService.DnsLatencyFairMs ? CautionAmber : CriticalRed),
                TubaWinUi3.Services.LocalizationService.F("NetworkOptimizePage_K1684", "HTTPS 加密查询：{0}（包含 HTTPS 请求耗时）", preset.DohTemplate));

        var hijacked = probe.Responder.Length > 0 && probe.Responder != preset.Primary || probe.LatencyMs < 1.0;
        if (hijacked)
        {
            var detail = probe.Responder.Length > 0 && probe.Responder != preset.Primary
                ? TubaWinUi3.Services.LocalizationService.F("NetworkOptimizePage_K1685", "响应来自 {0}{1}", probe.Responder, (probe.ViaInterface is not null ? $"，经网卡「{probe.ViaInterface}」路由" : ""))
                : TubaWinUi3.Services.LocalizationService.F("NetworkOptimizePage_K1686", "延迟低于 1ms{0}，查询未真正到达目标服务器", (probe.ViaInterface is not null ? $"（经网卡「{probe.ViaInterface}」路由）" : ""));
            return (TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1687", "被劫持"), Brush(CautionAmber), detail);
        }
        var hint = probe.ViaInterface is not null ? TubaWinUi3.Services.LocalizationService.F("NetworkOptimizePage_K1688", "经网卡「{0}」路由（应答 {1}）", probe.ViaInterface, probe.Responder) : TubaWinUi3.Services.LocalizationService.F("NetworkOptimizePage_K1689", "应答来自 {0}", probe.Responder);
        return probe.LatencyMs < NetworkOptimizeService.DnsLatencyGoodMs
            ? ($"{Math.Round(probe.LatencyMs)} ms", Brush(SuccessGreen), hint)
            : probe.LatencyMs < NetworkOptimizeService.DnsLatencyFairMs
                ? ($"{Math.Round(probe.LatencyMs)} ms", Brush(CautionAmber), hint)
                : ($"{Math.Round(probe.LatencyMs)} ms", Brush(CriticalRed), hint);
    }

    // ───────────────────────────── DNS 延迟轮询 ─────────────────────────────

    private void DnsTimer_Tick(object? sender, object e) => _ = ProbeAllDnsAsync(tick: true);

    /// <summary>对所有预设发起 UDP 延迟探测；上轮未返回的跳过（防超时堆积并发，对照前端 dnsLatencyInFlight）。
    /// 结果只推送到单个卡片的延迟属性（INPC），不重建列表——避免每秒重排导致滚动位置跳顶。</summary>
    private async Task ProbeAllDnsAsync(bool tick)
    {
        var probes = new List<Task>();
        foreach (var preset in NetworkOptimizeService.DnsPresets)
        {
            if (_dnsInFlight.Contains(preset.Id))
                continue;
            _dnsInFlight.Add(preset.Id);
            var cancellationToken = _cts?.Token ?? CancellationToken.None;
            probes.Add(Task.Run(async () =>
            {
                DnsProbeResult? result;
                try
                {
                    result = preset.DohTemplate is not null
                        ? await NetworkOptimizeService.TestDohLatencyAsync(preset.DohTemplate, cancellationToken)
                        : NetworkOptimizeService.TestDnsLatency(preset.Primary);
                }
                catch
                {
                    result = null;
                }
                if (DispatcherQueue is not null)
                {
                    try
                    {
                        DispatcherQueue.TryEnqueue(() =>
                        {
                            _dnsInFlight.Remove(preset.Id);
                            if (cancellationToken.IsCancellationRequested) return;
                            _dnsProbes[preset.Id] = result;
                            var vm = _dnsVms.FirstOrDefault(v => v.Id == preset.Id);
                            if (vm is null)
                                return;
                            var (text, brush, hint) = BuildLatencyPresentation(preset, result);
                            vm.LatencyText = text;
                            vm.LatencyBrush = brush;
                            vm.LatencyHint = hint;
                        });
                    }
                    catch { }
                }
            }));
        }
        if (tick && probes.Count == 0)
            return;
        await Task.WhenAll(probes.ToArray());
    }

    // ───────────────────────────── 公网 IP ─────────────────────────────

    private async Task RefreshPublicIpAsync(bool manual)
    {
        IpLoadingRing.IsActive = true;
        IpLoadingRing.Visibility = Visibility.Visible;
        CopyIpButton.IsEnabled = false;
        try
        {
            var ip = await Task.Run(NetworkOptimizeService.GetPublicIpAsync);
            if (manual || PublicIpText.Text == "--")
            {
                PublicIpText.Text = ip;
                PublicIpText.Foreground = Brush(ThemeColors.PrimaryText);
                CopyIpButton.IsEnabled = true;
            }
            _ = manual ? ShowSuccessAsync(TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1690", "公网 IP 已更新"), ip) : Task.CompletedTask;
        }
        catch (Exception ex)
        {
            if (manual || PublicIpText.Text == "--")
            {
                PublicIpText.Text = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1691", "获取失败，请检查网络连接");
                PublicIpText.Foreground = Brush(CriticalRed);
            }
            if (manual)
                _ = ShowErrorAsync(TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1692", "公网 IP 获取失败"), ex.Message);
        }
        finally
        {
            IpLoadingRing.IsActive = false;
            IpLoadingRing.Visibility = Visibility.Collapsed;
        }
    }

    private void RefreshIpButton_Click(object sender, RoutedEventArgs e) => _ = RefreshPublicIpAsync(manual: true);

    private async void CopyIpButton_Click(object sender, RoutedEventArgs e)
    {
        var ip = PublicIpText.Text;
        if (System.Net.IPAddress.TryParse(ip, out _))
        {
            var result = ClipboardService.TrySetText(ip, flush: true);
            if (result.Success)
            {
                await ShowSuccessAsync(TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1693", "公网 IP 已复制到剪贴板"), ip);
            }
            else
            {
                SuccessBar.IsOpen = false;
                ErrorBar.Title = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1694", "复制失败");
                ErrorBar.Message = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1695", "剪贴板被其他程序占用，请稍后重试");
                ErrorBar.IsOpen = true;
            }
        }
    }

    // ───────────────────────────── 网络优化项（乐观更新，对照前端 toggleItem） ─────────────────────────────

    private async void OptimizeToggle_Toggled(object sender,RoutedEventArgs e)
    {
        if(sender is not ToggleSwitch toggle||toggle.DataContext is not OptimizeItemVm vm)return;
        if(_busy){toggle.IsOn=vm.IsOn;return;}
        bool enable=toggle.IsOn,previous=vm.IsOn;
        if(enable==previous)return; // binding/initialization must never write system settings
        var item=NetworkOptimizeService.OptimizerItems.FirstOrDefault(i=>i.Id==vm.Id);
        if(item==null)return;
        _busy=true;
        try
        {
            if(enable&&!await ShowEnableConfirmAsync(item)){toggle.IsOn=previous;return;}
            var result=await Task.Run(()=>ExecuteItemAction(item,enable));
            if(result.Success)
            {
                SuccessBar.Title=TubaWinUi3.Services.LocalizationService.F("NetworkOptimizePage_K1696", "配置结果：{0}", item.Title);
                SuccessBar.Message=result.Message;
                SuccessBar.IsOpen=true;ErrorBar.IsOpen=false;
            }
            else _=ShowErrorAsync(TubaWinUi3.Services.LocalizationService.F("NetworkOptimizePage_K1697", "配置未全部完成：{0}", item.Title),result.Message);
            await RefreshVerifiedTweakStateAsync();
        }
        catch(Exception ex)
        {
            _=ShowErrorAsync(TubaWinUi3.Services.LocalizationService.F("NetworkOptimizePage_K1698", "配置未全部完成：{0}", item.Title),ex.Message);
            await RefreshVerifiedTweakStateAsync();
        }
        finally{_busy=false;}
    }

    private static PerfTweakResult ExecuteItemAction(NetworkOptimizerItem item,bool enable)=>item.Id switch
    {
        "tcp-congestion"=>enable?NetworkOptimizeService.SetTcpCongestion():NetworkOptimizeService.RestoreTcpCongestion(),
        "chimney-offload"=>enable?NetworkOptimizeService.SetChimneyOff():NetworkOptimizeService.RestoreChimney(),
        "nagle-algorithm"=>enable?NetworkOptimizeService.SetNagleOptimization():NetworkOptimizeService.RestoreNagleOptimization(),
        "adapter-power"=>enable?NetworkOptimizeService.SetAdapterPowerSavingOff():NetworkOptimizeService.RestoreAdapterPowerSaving(),
        "tcp-autotuning"=>enable?NetworkOptimizeService.SetAutoTuningDisabled():NetworkOptimizeService.RestoreAutoTuning(),
        "network-throttling"=>enable?NetworkOptimizeService.SetThrottlingDisabled():NetworkOptimizeService.RestoreThrottling(),
        _=>throw new InvalidOperationException(TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1699", "未知网络优化项"))
    };

    private static string GetEnableImpact(NetworkOptimizerItem item)
        => EnableImpactMessages.TryGetValue(item.Id, out var text) ? text : item.Description;

    private async Task<bool> ShowEnableConfirmAsync(NetworkOptimizerItem item)
        => await ShowConfirmCoreAsync(TubaWinUi3.Services.LocalizationService.F("NetworkOptimizePage_K1700", "开启「{0}」？", item.Title), GetEnableImpact(item));

    private async Task<bool> ShowBatchEnableConfirmAsync()
    {
        var lines = new List<string> { TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1701", "将一次性对系统应用以下 6 项修改，均为可逆操作（可随时点「恢复原设置」还原）：") };
        lines.AddRange(NetworkOptimizeService.OptimizerItems.Select(i => $"· {i.Title}：{i.Description}"));
        return await ShowConfirmCoreAsync(TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1702", "开启全部网络优化？"), string.Join("\n", lines));
    }

    /// <summary>主题化确认弹窗；无法弹出时按「未确认」处理（不执行操作）。</summary>
    private async Task<bool> ShowConfirmCoreAsync(string title, string message)
    {
        try
        {
            var dialog = new TubaWinUi3.Controls.FluentContentDialog
            {
                XamlRoot = XamlRoot,
                Title = title,
                Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, MaxWidth = 440 },
                PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1703", "确认开启"),
                CloseButtonText = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1704", "取消"),
                DefaultButton = ContentDialogButton.Primary,
                RequestedTheme = ThemeService.CurrentElementTheme
            };
            dialog.Resources["ContentDialogMaxWidth"] = 520;
            dialog.Resources["ContentDialogMaxHeight"] = 560;
            return await dialog.ShowAsync() == ContentDialogResult.Primary;
        }
        catch
        {
            return false;
        }
    }

    // ───────────────────────────── 批量优化 / 恢复 ─────────────────────────────

    private async void BatchEnableButton_Click(object sender, RoutedEventArgs e) => await RunBatchAsync(enable: true);

    private async void BatchDisableButton_Click(object sender, RoutedEventArgs e) => await RunBatchAsync(enable: false);

    private async Task RunBatchAsync(bool enable)
    {
        if(_busy)return;
        _busy=true;
        BatchEnableButton.IsEnabled=BatchDisableButton.IsEnabled=false;
        try
        {
            if(enable&&!await ShowBatchEnableConfirmAsync())return;
            var result=enable?await Task.Run(NetworkOptimizeService.BatchEnable):await Task.Run(NetworkOptimizeService.BatchDisable);
            if(result.Success)
            {
                SuccessBar.Title=enable?TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1705", "批量配置结果"):TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1706", "原设置恢复结果");
                SuccessBar.Message=result.Message;SuccessBar.IsOpen=true;ErrorBar.IsOpen=false;
            }
            else _=ShowErrorAsync(TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1707", "批量配置未全部完成"),result.Message);
            await RefreshVerifiedTweakStateAsync();
        }
        catch(Exception ex)
        {
            _=ShowErrorAsync(TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1708", "批量配置未全部完成"),ex.Message);
            await RefreshVerifiedTweakStateAsync();
        }
        finally{_busy=false;BatchEnableButton.IsEnabled=BatchDisableButton.IsEnabled=true;}
    }

    private async void ApplyDnsPreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: DnsPresetVm vm })
            return;
        await ApplyDnsAsync(vm.Primary, vm.Secondary, NetworkOptimizeService.DnsPresets.First(p => p.Id == vm.Id));
    }

    private async void ApplyCustomDnsButton_Click(object sender, RoutedEventArgs e)
    {
        var primary = CustomPrimaryBox.Text.Trim();
        if (primary.Length == 0)
        {
            ErrorBar.Title = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1709", "请至少填写首选 DNS 地址");
            ErrorBar.Message = "";
            ErrorBar.IsOpen = true;
            return;
        }
        await ApplyDnsAsync(primary, CustomSecondaryBox.Text.Trim());
    }

    private async Task ApplyDnsAsync(string primary, string secondary, DnsPreset? preset = null)
    {
        if (_busy) return;
        _busy = true;
        try
        {
            if (preset is not null)
                (primary, secondary) = await NetworkOptimizeService.ResolveDnsPresetAsync(preset);
            var result = await Task.Run(() => NetworkOptimizeService.SetDnsServers(primary, secondary, preset?.DohTemplate));
            _currentDns = (primary, secondary);
            _currentDoh = preset?.DohTemplate;
            AppSettings.Set(SavedDnsPrimaryKey, primary);
            AppSettings.Set(SavedDnsSecondaryKey, secondary);
            if (_currentDoh is not null) AppSettings.Set(SavedDnsDohKey, _currentDoh);
            else AppSettings.Remove(SavedDnsDohKey);
            CurrentDnsText.Text = $"{primary}{(secondary.Length > 0 ? " / " + secondary : "")}{(_currentDoh is not null ? " · DoH" : "")}";
            RefreshDnsAppliedState();
            SuccessBar.Title = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1710", "DNS 已应用");
            SuccessBar.Message = result.Message;
            SuccessBar.IsOpen = true;
            ErrorBar.IsOpen = false;
        }
        catch (Exception ex)
        {
            _ = ShowErrorAsync(TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1711", "DNS 应用失败"), ex.Message);
        }
        finally
        {
            _busy = false;
        }
    }

    private async void RestoreDnsButton_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        RestoreDnsButton.IsEnabled = false;
        try
        {
            var result = await Task.Run(NetworkOptimizeService.RestoreDnsServers);
            _currentDns = ("", "");
            _currentDoh = null;
            AppSettings.Remove(SavedDnsPrimaryKey);
            AppSettings.Remove(SavedDnsSecondaryKey);
            AppSettings.Remove(SavedDnsDohKey);
            CurrentDnsText.Text = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1712", "使用自动获取");
            RefreshDnsAppliedState();
            SuccessBar.Title = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1713", "DNS 已恢复为自动获取");
            SuccessBar.Message = result.Message;
            SuccessBar.IsOpen = true;
            ErrorBar.IsOpen = false;
        }
        catch (Exception ex)
        {
            _ = ShowErrorAsync(TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1714", "DNS 恢复失败"), ex.Message);
        }
        finally
        {
            _busy = false;
            RestoreDnsButton.IsEnabled = true;
        }
    }

    // ───────────────────────────── 清缓存 / 重置 / 修复 DHCP ─────────────────────────────

    private async void ClearDnsCacheButton_Click(object sender, RoutedEventArgs e)
    {
        ClearDnsCacheButton.IsEnabled = false;
        try
        {
            var result = await Task.Run(NetworkOptimizeService.ClearDnsCache);
            SuccessBar.Title = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1715", "DNS 缓存已清理");
            SuccessBar.Message = result.Message;
            SuccessBar.IsOpen = true;
            ErrorBar.IsOpen = false;
        }
        catch (Exception ex)
        {
            _ = ShowErrorAsync(TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1716", "清理 DNS 缓存失败"), ex.Message);
        }
        finally
        {
            ClearDnsCacheButton.IsEnabled = true;
        }
    }

    private async void ResetNetworkButton_Click(object sender, RoutedEventArgs e)
    {
        ResetNetworkButton.IsEnabled = false;
        try
        {
            var result = await Task.Run(NetworkOptimizeService.ResetNetwork);
            SuccessBar.Title = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1717", "网络已重置，建议重启电脑后生效");
            SuccessBar.Message = result.Message;
            SuccessBar.IsOpen = true;
            ErrorBar.IsOpen = false;
        }
        catch (Exception ex)
        {
            _ = ShowErrorAsync(TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1718", "网络重置失败"), ex.Message);
        }
        finally
        {
            ResetNetworkButton.IsEnabled = true;
        }
    }

    private async void FixDhcpButton_Click(object sender, RoutedEventArgs e)
    {
        FixDhcpButton.IsEnabled = false;
        try
        {
            var result = await Task.Run(NetworkOptimizeService.FixDhcp);
            SuccessBar.Title = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1719", "已恢复 DHCP 自动获取，DNS 缓存已刷新");
            SuccessBar.Message = result.Message;
            SuccessBar.IsOpen = true;
            ErrorBar.IsOpen = false;
        }
        catch (Exception ex)
        {
            _ = ShowErrorAsync(TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1720", "DHCP 修复失败"), ex.Message);
        }
        finally
        {
            FixDhcpButton.IsEnabled = true;
        }
    }

    // ───────────────────────────── 重新扫描 ─────────────────────────────

    private async void RescanButton_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        RescanButton.IsEnabled = false;
        try
        {
            var state = await Task.Run(NetworkOptimizeService.CheckStates);
            UpdateScan(state);
            // DNS：用户已手动设置时不覆盖
            if (_currentDns.Primary.Length == 0 && state.DnsPrimary.Length > 0)
            {
                _currentDns = (state.DnsPrimary, state.DnsSecondary);
                CurrentDnsText.Text = $"{state.DnsPrimary}{(state.DnsSecondary.Length > 0 ? " / " + state.DnsSecondary : "")}";
            }
            RebuildItemVms();
            RefreshDnsAppliedState();
            SuccessBar.Title = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1721", "扫描完成");
            SuccessBar.Message = TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1722", "已按当前系统状态刷新");
            SuccessBar.IsOpen = true;
            ErrorBar.IsOpen = false;
        }
        catch (Exception ex)
        {
            _ = ShowErrorAsync(TubaWinUi3.Services.LocalizationService.L("NetworkOptimizePage_K1723", "扫描失败"), ex.Message);
        }
        finally
        {
            _busy = false;
            RescanButton.IsEnabled = true;
        }
    }

    // ───────────────────────────── 提示 ─────────────────────────────

    private async Task ShowErrorAsync(string title, string message)
    {
        await Task.CompletedTask;
        ErrorBar.Title = title;
        ErrorBar.Message = message;
        ErrorBar.IsOpen = true;
        SuccessBar.IsOpen = false;
    }

    private async Task ShowSuccessAsync(string title, string message)
    {
        await Task.CompletedTask;
        SuccessBar.Title = title;
        SuccessBar.Message = message;
        SuccessBar.IsOpen = true;
        ErrorBar.IsOpen = false;
    }
}
