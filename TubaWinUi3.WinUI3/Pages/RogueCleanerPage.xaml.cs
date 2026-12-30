using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Controls.Primitives;
using System.Runtime.InteropServices.WindowsRuntime;
using System.ComponentModel;
using System.Collections.ObjectModel;
using TubaWinUi3.Services;
using TubaWinUi3.Services.ActiveIntercept;
using TubaWinUi3.Services.RogueCleaner;
using Windows.ApplicationModel.DataTransfer;
using Windows.UI;

namespace TubaWinUi3.Pages;

/// <summary>拦截列表分区标题行（现代菜单 / 非现代菜单 分界线，不可选中）。</summary>
public sealed class AiSectionHeaderVm
{
    public string Key { get; init; } = "";
    public string Text { get; init; } = "";
}

/// <summary>拦截列表行模板选择器：分区标题用标题模板，条目用条目模板。</summary>
public sealed class AiRowTemplateSelector : DataTemplateSelector
{
    public DataTemplate? ItemTemplate { get; set; }
    public DataTemplate? HeaderTemplate { get; set; }

    protected override DataTemplate SelectTemplateCore(object item)
        => item is AiSectionHeaderVm ? HeaderTemplate! : ItemTemplate!;

    protected override DataTemplate SelectTemplateCore(object item, DependencyObject container)
        => SelectTemplateCore(item);
}

/// <summary>右键菜单主列表的“场景分区标题”行（Key=场景名，Count=场景内项数，不可选中）。</summary>
public sealed class CmSectionHeaderVm
{
    public string Key { get; init; } = "";
    public int Count { get; init; }
}

/// <summary>右键菜单主列表行模板选择器：场景分区标题行与条目行分别使用不同模板。</summary>
public sealed class CmRowTemplateSelector : DataTemplateSelector
{
    public DataTemplate? ItemTemplate { get; set; }
    public DataTemplate? HeaderTemplate { get; set; }

    protected override DataTemplate SelectTemplateCore(object item)
        => item is CmSectionHeaderVm ? HeaderTemplate! : ItemTemplate!;

    protected override DataTemplate SelectTemplateCore(object item, DependencyObject container)
        => SelectTemplateCore(item);
}

/// <summary>右键菜单主列表的“场景分组”中间结构：Key = 场景名，自身是条目集合。
/// 供按场景排序后拍平为“分区标题 + 条目”列表使用。</summary>
internal sealed class CmSceneGroup : List<ContextMenuEntry>
{
    public string Key { get; }

    public CmSceneGroup(string key, IEnumerable<ContextMenuEntry> items)
        : base(items)
    {
        Key = key;
    }
}

/// <summary>左侧“场景分类”导航项（Scene="" 表示全部场景）。</summary>
internal sealed class CmSceneNavVm
{
    public string Key { get; init; } = "";
    public string Scene { get; init; } = "";
    public int Count { get; init; }
}

/// <summary>「流氓软件的克星」内置工具页面（移植自 RogueCleaner，MIT）。</summary>
public sealed partial class RogueCleanerPage : Page
{
    private readonly DataStore _store = DataStore.CreateDefault();
    private readonly ScannerEngine _scanner = new();
    private readonly CleanerEngine _cleaner;
    private List<Finding> _allFindings = [];
    private string _filter = "popup";
    private CancellationTokenSource? _cts;
    private bool _scanning;
    private bool _suppressRender;
    private bool _hasScanned;
    private bool _startupAllMode;
    private bool _findingsAllMode;
    private Finding? _flyoutFinding;

    // 软件图标缓存（原版结果行展示软件图标）
    private readonly Dictionary<int, BitmapImage> _findingIcons = [];
    private readonly Dictionary<string, BitmapImage> _menuIcons = [];

    // 统计
    private int _statFound;
    private int _statSuggested;
    private int _statManageable;
    private int _statReportOnly;

    // 右键菜单管理
    private bool _cmAllMode;
    private string _cmSearchKeyword = "";
    private string _cmSceneFilter = ""; // 左侧“场景分类”选中的场景，空 = 全部
    private bool _syncingCmSceneNav;
    private List<ContextMenuEntry> _cmEntries = [];
    private List<SpecialMenuEntry> _specialEntries = [];
    private List<AdvancedMenuEntry> _advancedEntries = [];
    private List<CleanupBatch> _batches = [];
    // 刷新代数：新一轮刷新开始时递增；旧一轮的延迟水合重绘/图标转换携带旧代数，直接丢弃，
    // 避免新旧数据交错导致列表反复重建（"列表无限刷新"）。
    private int _cmRefreshGeneration;
    private int _specialRefreshGeneration;
    private int _advancedRefreshGeneration;

    public RogueCleanerPage()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        _cleaner = new CleanerEngine(_store);
        _store.Ensure();
        Logger.Initialize(_store);
        Loaded += OnLoaded;
        Loaded += (_, _) => AppSettings.SettingChanged += OnInterceptSettingChanged;
        Unloaded += (_, _) => AppSettings.SettingChanged -= OnInterceptSettingChanged;

        // 代码构建的画刷不会随主题自动刷新，切换主题后按当前数据重渲染
        ActualThemeChanged += (_, _) =>
        {
            BuildStatCards();
            UpdateStatCards();
            if (ResultsList.ItemsSource is not null) RenderFindings();
            if (AiItemList.ItemsSource is not null) ApplyAiView();
        };

        // MSIX 沙箱下不支持主动拦截后端，隐藏导航项
        if (RuntimeHelper.IsMsixPackaged)
        {
            NavActiveIntercept.Visibility = Visibility.Collapsed;
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (Nav.SelectedItem is null) Nav.SelectedItem = NavContextMenu;
        BuildStatCards();
        RefreshContextMenus();
        RefreshRecovery();
        // 进入页面自动扫描一次；之后点「刷新」重新扫描
        ScanNow();
    }

    private void OnInterceptSettingChanged(string key)
    {
        if (key == "ActiveInterceptEnabled")
            DispatcherQueue.TryEnqueue(() =>
            {
                if (ActiveInterceptPanel.Visibility == Visibility.Visible) RefreshActiveIntercept();
            });
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is string target && target == "contextmenu")
        {
            Nav.SelectedItem = NavContextMenu;
        }
        else if (e.Parameter is string target2 && target2 == "activeintercept")
        {
            Nav.SelectedItem = NavActiveIntercept;
        }
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        DetachFromTab();
    }

    internal void DetachFromTab()
    {
        _cts?.Cancel();
        StopAiPolling();
        RemoveAiSubscriptions();
    }

    #region 导航

    private void Nav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        var tag = (args.SelectedItem as NavigationViewItem)?.Tag as string ?? "contextmenu";
        bool scanPanel = tag is "popup";
        ScanPanel.Visibility = scanPanel ? Visibility.Visible : Visibility.Collapsed;
        ContextMenuPanel.Visibility = tag == "contextmenu" ? Visibility.Visible : Visibility.Collapsed;
        ActiveInterceptPanel.Visibility = tag == "activeintercept" ? Visibility.Visible : Visibility.Collapsed;
        RecoveryPanel.Visibility = tag == "recovery" ? Visibility.Visible : Visibility.Collapsed;
        if (scanPanel)
        {
            _filter = tag;
            _findingsAllMode = false;
            RenderFindings();
        }
        else if (tag == "activeintercept")
        {
            RefreshActiveIntercept();
        }
    }

    private List<Finding> FilteredFindings()
    {
        if (_findingsAllMode) return _allFindings;
        if (_filter == "popup")
        {
            return _allFindings.Where(RogueCleanerViewFilters.MatchesPopupTab).ToList();
        }
        return _allFindings;
    }

    #endregion

#region 主动拦截（后端审核）

    // ================= 条目视图模型（前台渲染，勾选计数实时刷新） =================

    /// <summary>拦截条目 UI 模型：包装后端 InterceptItemDto，提供显示属性与勾选状态。</summary>
    public sealed class AiItemVm : INotifyPropertyChanged
    {
        // 语义状态色（跟随系统主题，经 ThemeColors 取官方 SystemFillColor* 语义色；
        // 每次读取时重新构造，保证主题切换重渲染后颜色同步更新）
        private static SolidColorBrush BrPending => new(ThemeColors.AccentBlue);
        private static SolidColorBrush BrBlocked => new(ThemeColors.AccentRed);
        private static SolidColorBrush BrAllowed => new(ThemeColors.AccentGreen);
        private static SolidColorBrush BrIgnored => new(ThemeColors.Neutral);
        private static SolidColorBrush BrDeleted => new(ThemeColors.Neutral);
        private static SolidColorBrush BrNone => new(ThemeColors.Neutral);

        public AiItemVm(InterceptItemDto dto)
        {
            Dto = dto;
        }

        public InterceptItemDto Dto { get; private set; }

        public string Id => Dto.Id;
        public string Name => Dto.Name;
        public string SubKey => Dto.SubKey;
        public string ExePath => Dto.ExePath;
        public string Command => Dto.Command;
        public string Note => Dto.Note;
        public string Clsid => Dto.Clsid;

        public bool IsPending => Dto.IsPendingApproval && !Dto.IsDeleted;
        public bool IsDeleted => Dto.IsDeleted;
        public bool IsIgnored => Dto.IsIgnored;
        public bool HasBackup => Dto.HasBackup;

        /// <summary>程序图标（异步加载后设置，行内就地更新，不触发整表重建）。</summary>
        private ImageSource? _iconDisplay;

        public ImageSource? IconDisplay
        {
            get => _iconDisplay;
            set
            {
                if (ReferenceEquals(_iconDisplay, value)) return;
                _iconDisplay = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IconDisplay)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IconFallbackVisibility)));
            }
        }

        /// <summary>图标未加载出来时显示的占位图标（现代菜单等多数字标无法提取时兜底）。</summary>
        public Visibility IconFallbackVisibility => _iconDisplay is null
            ? Visibility.Visible
            : Visibility.Collapsed;

        /// <summary>图标是否已发起加载（避免每次刷新重复请求）。</summary>
        public bool IconRequested { get; set; }

        /// <summary>用新 DTO 就地同步（触发全部显示属性刷新，勾选状态保留）。</summary>
        public void UpdateFrom(InterceptItemDto dto)
        {
            Dto = dto;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        }

        /// <summary>是否现代菜单（Windows 11 新右键菜单 / AppX 打包应用扩展，来自后端扫描分类）。
        /// 现代菜单行不参与勾选/批量操作（复选框隐藏），并默认放行。</summary>
        public bool IsModernMenu => Dto.IsModernMenu;

        /// <summary>现代菜单与已停止追踪的行不参与勾选/批量操作（复选框隐藏）。</summary>
        public Visibility CheckVisibility => IsModernMenu || IsIgnored
            ? Visibility.Collapsed
            : Visibility.Visible;

        public string StateText => IsIgnored ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2266", "已停止追踪") : IsDeleted ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2267", "已删除") : IsPending ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2268", "待审核") : Dto.DesiredState switch
        {
            "blocked" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2269", "已拦截"),
            "allowed" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2270", "已放行"),
            _ => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2271", "未审核"),
        };

        public SolidColorBrush StateBrush => IsIgnored ? BrIgnored : IsDeleted ? BrDeleted : IsPending
            ? BrPending
            : Dto.DesiredState switch
            {
                "blocked" => BrBlocked,
                "allowed" => BrAllowed,
                _ => BrNone,
            };

        public string PendingChipText => Dto.PendingChangeKind == "reappeared" ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2272", "重现待审") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2273", "新增待审");

        public Visibility PendingChipVisibility => IsPending ? Visibility.Visible : Visibility.Collapsed;

        public Visibility IssueVisibility => string.IsNullOrWhiteSpace(Dto.ConsistencyIssue)
            ? Visibility.Collapsed
            : Visibility.Visible;

        public string SubKeyShort
        {
            get
            {
                if (string.IsNullOrEmpty(Dto.SubKey)) return "";
                return Dto.SubKey.Length <= 60 ? Dto.SubKey : "…" + Dto.SubKey[^60..];
            }
        }

        public string ExeFileName
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Dto.ExePath)) return "";
                try { return Path.GetFileName(Dto.ExePath); } catch { return Dto.ExePath; }
            }
        }

        public string TimeText => LocalTime(Dto.UpdatedAtUtc, "MM-dd HH:mm");

        public string FirstSeenText => LocalTime(Dto.FirstSeenUtc, "yyyy-MM-dd HH:mm");

        private static string LocalTime(string utc, string format)
        {
            if (DateTime.TryParse(utc, null, DateTimeStyles.RoundtripKind, out var dt))
            {
                return dt.ToLocalTime().ToString(format);
            }
            return utc;
        }

        private bool _selected;

        public bool Selected
        {
            get => _selected;
            set
            {
                if (_selected == value) return;
                _selected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }

    // ================= 页面状态 =================

    private List<AiItemVm> _aiItemVms = [];
    private List<AiItemVm> _aiUserVms = [];
    private List<AiItemVm> _aiModernVms = [];
    private List<InterceptEventDto> _aiEventVms = [];

    /// <summary>操作记录绑定集合：就地增量增删（绝不整表重建，杜绝列表闪烁）。</summary>
    private readonly ObservableCollection<InterceptEventDto> _aiEventCollection = [];
    private string _aiView = "items";
    private string _aiFilter = "all";
    private string _aiSearch = "";
    private AiItemVm? _aiSelectedItem;
    private InterceptEventDto? _aiSelectedEvent;
    private AiItemVm? _aiContextItem;
    private InterceptEventDto? _aiContextEvent;
    private bool _aiPageActive;
    private bool _aiBusy;
    private bool _aiSuppressSelection;
    private bool _aiSubscribed;
    private bool _aiStartupInitializing;
    private CancellationTokenSource? _aiRefreshCts;

    // ================= 生命周期与订阅 =================

    private void EnsureAiSubscriptions()
    {
        if (_aiSubscribed) return;
        _aiSubscribed = true;
        InterceptWorkspace.ItemsChanged += AiOnWorkspaceItemsChanged;
        InterceptWorkspace.EventsChanged += AiOnWorkspaceEventsChanged;
        InterceptWorkspace.PendingApprovalDetected += AiOnPendingDetected;
        InterceptWorkspace.ServiceAttention += AiOnServiceAttention;
        InterceptWorkspace.ConnectionChanged += AiOnConnectionChanged;
    }

    /// <summary>离开页面时退订静态工作区事件，防止页面实例被静态事件持有而泄漏。</summary>
    private void RemoveAiSubscriptions()
    {
        if (!_aiSubscribed) return;
        _aiSubscribed = false;
        InterceptWorkspace.ItemsChanged -= AiOnWorkspaceItemsChanged;
        InterceptWorkspace.EventsChanged -= AiOnWorkspaceEventsChanged;
        InterceptWorkspace.PendingApprovalDetected -= AiOnPendingDetected;
        InterceptWorkspace.ServiceAttention -= AiOnServiceAttention;
        InterceptWorkspace.ConnectionChanged -= AiOnConnectionChanged;
    }

    /// <summary>导航到「主动拦截」时调用（也由 Nav_SelectionChanged 触发）。</summary>
    private void RefreshActiveIntercept()
    {
        if (ActiveInterceptPanel is null) return;
        _aiPageActive = true;
        EnsureAiSubscriptions();

        // 非管理员模式下显示遮罩，阻止使用
        if (!AdminUtil.IsAdministrator())
        {
            AiAdminMask.Visibility = Visibility.Visible;
            return;
        }
        AiAdminMask.Visibility = Visibility.Collapsed;

        var enabled = AppSettings.GetBool("ActiveInterceptEnabled", false);
        var running = ActiveInterceptService.IsRunning;

        if (enabled)
        {
            AiEnableBackendBtn.Visibility = Visibility.Collapsed;
            AiDisableBackendBtn.Visibility = Visibility.Visible;
            if (running)
            {
                AiStatusDot.Fill = new SolidColorBrush(ThemeColors.AccentGreen);
                AiRunningText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2274", "主动拦截：运行中（随工具箱进程）");
                CloseAiStatus();
                // 运行时已在本进程内，工作区没有连接过时补一次初始化
                InterceptWorkspace.Initialize(DispatcherQueue);
            }
            else
            {
                AiStatusDot.Fill = new SolidColorBrush(ThemeColors.AccentOrange);
                AiRunningText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2275", "主动拦截：未运行");
                ShowAiStatus(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2276", "拦截引擎未运行（需要管理员权限，或启动失败）。可点击「启用主动拦截」重试。"), InfoBarSeverity.Warning);
            }
        }
        else
        {
            AiStatusDot.Fill = new SolidColorBrush(ThemeColors.Neutral);
            AiRunningText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2277", "主动拦截：已关闭");
            AiDisableBackendBtn.Visibility = Visibility.Collapsed;
            AiEnableBackendBtn.Visibility = Visibility.Visible;
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2278", "主动拦截已关闭：新增第三方右键菜单不会被自动拦截。可在上方或设置页开启。"), InfoBarSeverity.Warning);
        }

        _ = AiRefreshStartupStateAsync();
        _ = AiRefreshAllAsync(quiet: false);
    }

    /// <summary>读取「工具箱开机自启」状态并刷新开关 UI。</summary>
    private async Task AiRefreshStartupStateAsync()
    {
        if (AiStartupToggle is null) return;
        try
        {
            var status = await AutoStartService.QueryAsync();
            var on = AppSettings.GetBool(AutoStartService.EnabledSettingKey, false);
            _aiStartupInitializing = true;
            AiStartupToggle.IsOn = on;
            _aiStartupInitializing = false;
            AiStartupHint.Text = status.State switch
            {
                AutoStartState.On => TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2279", "已随工具箱自启（计划任务：{0}）", AutoStartService.TaskName),
                AutoStartState.NeedsRepair => TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2280", "自启任务待修复：{0}", status.Detail ?? "配置已变化"),
                _ => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2281", "未配置开机自启（工具箱不运行时主动拦截也会停止）"),
            };
        }
        catch (Exception ex)
        {
            AiStartupHint.Text = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2282", "读取开机自启状态失败：{0}", ex.Message);
        }
    }

    private async void AiStartupToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_aiStartupInitializing) return;
        var desired = AiStartupToggle.IsOn;
        AiStartupToggle.IsEnabled = false;
        try
        {
            var result = await AutoStartService.SetEnabledAsync(desired);
            if (result.Success)
            {
                RefreshActiveIntercept();
                AiStartupHint.Text = desired
                    ? TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2283", "已随工具箱自启（计划任务：{0}）", AutoStartService.TaskName)
                    : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2284", "未配置开机自启（工具箱不运行时主动拦截也会停止）");
                ShowAiStatus(desired ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2285", "已设置工具箱开机自启。") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2286", "已取消工具箱开机自启。"), InfoBarSeverity.Success);
            }
            else
            {
                _aiStartupInitializing = true;
                AiStartupToggle.IsOn = AppSettings.GetBool(AutoStartService.EnabledSettingKey, false);
                _aiStartupInitializing = false;
                var reason = result.Message;
                AiStartupHint.Text = (desired ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2287", "开机自启设置失败：") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2288", "取消开机自启失败：")) + reason;
                ShowAiStatus((desired ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2289", "开机自启设置失败：") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2290", "取消开机自启失败：")) + reason, InfoBarSeverity.Error);
            }
        }
        catch (Exception ex)
        {
            _aiStartupInitializing = true;
            AiStartupToggle.IsOn = AppSettings.GetBool(AutoStartService.EnabledSettingKey, false);
            _aiStartupInitializing = false;
            AiStartupHint.Text = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2291", "操作失败：{0}", ex.Message);
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2292", "操作开机自启失败。"), InfoBarSeverity.Error);
        }
        finally
        {
            AiStartupToggle.IsEnabled = true;
        }
    }

    /// <summary>页面离开时调用：停止活动状态（托管于 OnNavigatedFrom）。</summary>
    private void StopAiPolling()
    {
        _aiPageActive = false;
        _aiRefreshCts?.Cancel();
    }

    private void AiOnWorkspaceItemsChanged(object? sender, EventArgs e)
    {
        if (_aiPageActive) AiScheduleRefresh();
    }

    private void AiOnWorkspaceEventsChanged(object? sender, EventArgs e)
    {
        if (_aiPageActive) AiScheduleRefresh();
    }

    private void AiOnPendingDetected(object? sender, InterceptItemDto item)
    {
        if (!_aiPageActive) return;
        ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2293", "检测到新的待审核项：{0}，已拦截（先拦截后审核）", item.Name), InfoBarSeverity.Informational);
        AiScheduleRefresh();
    }

    private void AiOnServiceAttention(object? sender, string message)
    {
        if (_aiPageActive) ShowAiStatus(message, InfoBarSeverity.Warning);
    }

    private void AiOnConnectionChanged(object? sender, bool connected)
    {
        if (!_aiPageActive) return;
        if (connected)
        {
            CloseAiStatus();
            AiStatusDot.Fill = new SolidColorBrush(ThemeColors.AccentGreen);
            AiRunningText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2294", "主动拦截：运行中（随工具箱进程）");
        }
        else
        {
            AiStatusDot.Fill = new SolidColorBrush(ThemeColors.AccentOrange);
            AiRunningText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2295", "主动拦截：连接中断");
        }
        _ = AiRefreshAllAsync(quiet: true);
    }

    private void AiScheduleRefresh()
    {
        _aiRefreshCts?.Cancel();
        var cts = new CancellationTokenSource();
        _aiRefreshCts = cts;
        _ = Task.Delay(250).ContinueWith(_ =>
        {
            if (cts.IsCancellationRequested) return;
            DispatcherQueue.TryEnqueue(() =>
            {
                if (_aiPageActive && !_aiBusy) _ = AiRefreshAllAsync(quiet: true);
            });
        });
    }

    // ================= 刷新 =================

    private async Task AiRefreshAllAsync(bool quiet)
    {
        if (_aiBusy)
        {
            AiScheduleRefresh();
            return;
        }
        _aiBusy = true;
        try
        {
            var ok = await InterceptWorkspace.RefreshAsync();
            if (ok)
            {
                CloseAiStatus();
            }
            else if (!quiet)
            {
                ShowAiStatus(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2296", "无法连接拦截引擎（命名管道未就绪）。请确认主动拦截已开启，且工具箱以管理员权限运行。"), InfoBarSeverity.Warning);
            }
            ApplyAiView();
        }
        finally
        {
            _aiBusy = false;
        }
    }

    private void AiRefresh_Click(object sender, RoutedEventArgs e) => _ = AiRefreshAllAsync(quiet: false);

    // ================= 列表构建 / 筛选 / 搜索 =================

    private void ApplyAiView()
    {
        // 1) 条目：就地同步（复用 VM 实例 → 行内 INPC 更新，绝不整表重建，杜绝闪烁）
        var existingItems = _aiItemVms.ToDictionary(v => v.Id, StringComparer.OrdinalIgnoreCase);
        var removedIds = new HashSet<string>(existingItems.Keys, StringComparer.OrdinalIgnoreCase);
        var nextItems = new List<AiItemVm>(InterceptWorkspace.Items.Count);
        foreach (var dto in InterceptWorkspace.Items)
        {
            removedIds.Remove(dto.Id);
            if (existingItems.TryGetValue(dto.Id, out var vm))
            {
                vm.UpdateFrom(dto);
                nextItems.Add(vm);
            }
            else
            {
                var created = new AiItemVm(dto);
                created.PropertyChanged += AiOnItemVmPropertyChanged;
                nextItems.Add(created);
            }
        }
        foreach (var id in removedIds)
        {
            if (existingItems.TryGetValue(id, out var gone))
            {
                gone.PropertyChanged -= AiOnItemVmPropertyChanged;
            }
        }
        _aiItemVms = nextItems;
        _aiUserVms = _aiItemVms.Where(v => !v.IsModernMenu).ToList();
        _aiModernVms = _aiItemVms.Where(v => v.IsModernMenu).ToList();

        // 2) 操作记录：同样复用 DTO 实例（保留勾选），行内 CopyFrom 更新
        var existingEvents = _aiEventVms.ToDictionary(ev => ev.RowId, StringComparer.OrdinalIgnoreCase);
        var removedEventIds = new HashSet<string>(existingEvents.Keys, StringComparer.OrdinalIgnoreCase);
        var nextEvents = new List<InterceptEventDto>(InterceptWorkspace.Events.Count);
        foreach (var ev in InterceptWorkspace.Events)
        {
            removedEventIds.Remove(ev.RowId);
            if (existingEvents.TryGetValue(ev.RowId, out var old))
            {
                old.CopyFrom(ev);
                nextEvents.Add(old);
            }
            else
            {
                nextEvents.Add(ev);
            }
        }
        _aiEventVms = nextEvents;

        // 3) 可见列表：操作记录走就地增量同步（仅增删真正变化的行，绝不再整体重建）；
        //    拦截列表 = 现代菜单在上 + 分界线 + 非现代菜单在下，合并进同一个列表；
        //    仅当内容（Id / 分区 Key 序列）真正变化才重新绑定，否则行内更新即可
        var visibleEvents = FilteredEvents();
        if (AiEventList.ItemsSource is null)
        {
            AiEventList.ItemsSource = _aiEventCollection;
        }
        AiSyncEventRows(visibleEvents);

        var visibleItems = AiBuildItemDisplay(FilteredItemVms(), FilteredModernVms());
        if (!SameItemKeys(AiItemList.ItemsSource as System.Collections.IList, visibleItems))
        {
            AiItemList.ItemsSource = visibleItems;
        }

        // 4) 选中修复（实例复用后引用天然保持；仅当选中项被筛选掉时清除）
        _aiSuppressSelection = true;
        try
        {
            if (_aiView == "items")
            {
                if (_aiSelectedItem is not null && !visibleItems.Any(v => ReferenceEquals(v, _aiSelectedItem)))
                {
                    AiItemList.SelectedItem = null;
                    _aiSelectedItem = null;
                }
                else if (_aiSelectedItem is null && visibleItems.Count > 0 && AiItemList.SelectedItem is null)
                {
                    // 跳过分区标题行，选中第一条真实条目
                    var firstSelectable = visibleItems.OfType<AiItemVm>().FirstOrDefault();
                    if (firstSelectable is not null) AiItemList.SelectedItem = firstSelectable;
                }
            }
            else
            {
                if (_aiSelectedEvent is not null && !visibleEvents.Any(ev => ReferenceEquals(ev, _aiSelectedEvent)))
                {
                    AiEventList.SelectedItem = null;
                    _aiSelectedEvent = null;
                }
                else if (_aiSelectedEvent is null && visibleEvents.Count > 0 && AiEventList.SelectedItem is null)
                {
                    AiEventList.SelectedItem = visibleEvents[0];
                }
            }
        }
        finally
        {
            _aiSuppressSelection = false;
        }

        // 5) 视图可见性
        AiItemsSection.Visibility = _aiView == "items" ? Visibility.Visible : Visibility.Collapsed;
        AiItemList.Visibility = _aiView == "items" ? Visibility.Visible : Visibility.Collapsed;
        AiEventList.Visibility = _aiView == "events" ? Visibility.Visible : Visibility.Collapsed;
        AiFilterBar.Visibility = _aiView == "items" ? Visibility.Visible : Visibility.Collapsed;
        AiStateHeader.Text = _aiView == "items" ? "状态" : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2297", "动作");

        int shown = _aiView == "items" ? visibleItems.Count : visibleEvents.Count;
        AiEmptyText.Visibility = shown == 0 ? Visibility.Visible : Visibility.Collapsed;
        AiEmptyText.Text = _aiView == "items"
            ? (InterceptWorkspace.Items.Count == 0 ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2298", "暂无拦截记录：新增右键项会自动进入这里等待审核") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2299", "没有符合筛选条件的拦截项"))
            : (InterceptWorkspace.Events.Count == 0 ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2300", "暂无操作记录") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2301", "没有符合筛选条件的记录"));

        // 6) 详情同步 + 图标（仅新条目发起加载）
        if (_aiView == "items")
        {
            if (_aiSelectedItem is not null)
            {
                AiRenderDetail(_aiSelectedItem);
            }
            else
            {
                AiRenderDetail(null);
            }
            foreach (var vm in _aiItemVms)
            {
                if (!vm.IconRequested)
                {
                    vm.IconRequested = true;
                    _ = AiEnsureIconAsync(vm);
                }
            }
        }
        else
        {
            if (_aiSelectedEvent is not null)
            {
                AiRenderEventDetail(_aiSelectedEvent);
            }
            else
            {
                AiRenderEventDetail(null);
            }
        }

        UpdateAiSummary();
    }

    /// <summary>两个条目列表（含分区标题行）的 Key 序列是否完全一致（一致则无需重绑定）。</summary>
    private static bool SameItemKeys(System.Collections.IList? current, List<object> next)
    {
        if (current is null || current.Count != next.Count) return false;
        for (int i = 0; i < current.Count; i++)
        {
            var a = KeyOf(current[i]);
            var b = KeyOf(next[i]);
            if (!string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return false;
        }
        return true;
    }

    private static string KeyOf(object row)
        => row switch
        {
            AiItemVm vm => vm.Id,
            AiSectionHeaderVm h => h.Key,
            _ => "",
        };

    /// <summary>操作记录就地增量同步：只增删/移动真正变化的行，绝不整表重建（杜绝 ListView 重新实例化导致的闪烁）。</summary>
    private void AiSyncEventRows(List<InterceptEventDto> next)
    {
        var current = _aiEventCollection;

        // 1) 删除已不在集合中的行（倒序删除，避免索引位移）
        var nextKeys = new HashSet<string>(next.Count, StringComparer.OrdinalIgnoreCase);
        foreach (var e in next) nextKeys.Add(e.RowId);
        for (int i = current.Count - 1; i >= 0; i--)
        {
            if (!nextKeys.Contains(current[i].RowId)) current.RemoveAt(i);
        }

        // 2) 逐位对齐：缺失行插入、乱序行移动（增量操作，List 本身绝不被替换）
        for (int i = 0; i < next.Count; i++)
        {
            if (i < current.Count
                && string.Equals(current[i].RowId, next[i].RowId, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            int src = -1;
            for (int k = i; k < current.Count; k++)
            {
                if (string.Equals(current[k].RowId, next[i].RowId, StringComparison.OrdinalIgnoreCase))
                {
                    src = k;
                    break;
                }
            }
            if (src >= 0)
            {
                var dto = current[src];
                current.RemoveAt(src);
                current.Insert(i, dto);
            }
            else
            {
                current.Insert(i, next[i]);
            }
        }
        while (current.Count > next.Count) current.RemoveAt(current.Count - 1);
    }

    // ================= 程序图标（ToolIconService 缓存 PNG，异步加载后行内赋值） =================

    private readonly Dictionary<string, BitmapImage> _aiIcons = [];

    private async Task AiEnsureIconAsync(AiItemVm vm)
    {
        if (vm.IconDisplay is not null) return;
        var exe = vm.ExePath;
        if (string.IsNullOrWhiteSpace(exe)) return;

        if (!_aiIcons.TryGetValue(exe, out var bmp))
        {
            // 现代菜单/AppX 包的 ExePath 是包目录：走 manifest Logo；其余走 exe 图标提取
            bmp = Directory.Exists(exe)
                ? await AiLoadPackageIconAsync(exe)
                : await AiLoadIconAsync(exe);
            if (bmp is null)
            {
                _aiIcons[exe] = null!;
                return;
            }
            _aiIcons[exe] = bmp;
        }
        if (bmp is not null && vm.IconDisplay is null)
        {
            vm.IconDisplay = bmp;
        }
    }

    private static async Task<BitmapImage?> AiLoadIconAsync(string exePath)
    {
        try
        {
            var cached = ToolIconService.GetCachedIconPath(exePath);
            if (string.IsNullOrEmpty(cached))
            {
                cached = await ToolIconService.ExtractIconToCacheAsync(exePath);
            }
            if (string.IsNullOrEmpty(cached) || !File.Exists(cached)) return null;

            var bitmap = new BitmapImage();
            using var stream = File.OpenRead(cached);
            await bitmap.SetSourceAsync(stream.AsRandomAccessStream());
            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>从 AppX 包目录读取应用 Logo（AppxManifest.xml Properties/Logo，含 scale 变体兜底）。</summary>
    private static async Task<BitmapImage?> AiLoadPackageIconAsync(string packageDir)
    {
        try
        {
            var logo = ResolveAppxLogoPath(packageDir);
            if (string.IsNullOrEmpty(logo) || !File.Exists(logo)) return null;

            var bitmap = new BitmapImage();
            using var stream = File.OpenRead(logo);
            await bitmap.SetSourceAsync(stream.AsRandomAccessStream());
            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    private static string ResolveAppxLogoPath(string packageDir)
    {
        try
        {
            var manifest = Path.Combine(packageDir, "AppxManifest.xml");
            if (!File.Exists(manifest)) return "";

            var xml = new System.Xml.XmlDocument { XmlResolver = null };
            xml.Load(manifest);
            var logoNode = xml.SelectSingleNode(
                "/*[local-name()='Package']/*[local-name()='Properties']/*[local-name()='Logo']");
            var relative = logoNode?.InnerText?.Trim() ?? "";
            if (!string.IsNullOrEmpty(relative))
            {
                var direct = Path.Combine(packageDir, relative);
                if (File.Exists(direct)) return direct;

                // 资源限定符变体：StoreLogo.scale-100/200/400.png 等
                var dir = Path.GetDirectoryName(relative) ?? "";
                var name = Path.GetFileNameWithoutExtension(relative);
                var ext = Path.GetExtension(relative);
                foreach (var scale in new[] { ".scale-100", ".scale-200", ".scale-400", ".scale-125", ".scale-150" })
                {
                    var variant = Path.Combine(packageDir, dir, name + scale + ext);
                    if (File.Exists(variant)) return variant;
                }
            }

            // 兜底：Assets 目录里任意的 Logo/Store 型图片
            var assets = Path.Combine(packageDir, "Assets");
            if (Directory.Exists(assets))
            {
                var images = Directory.EnumerateFiles(assets, "*", SearchOption.TopDirectoryOnly)
                    .Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                             || f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                             || f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                var byName = images.FirstOrDefault(f =>
                {
                    var n = Path.GetFileName(f);
                    return n.Contains("logo", StringComparison.OrdinalIgnoreCase)
                        || n.Contains("store", StringComparison.OrdinalIgnoreCase);
                });
                if (byName is not null) return byName;
                return images.FirstOrDefault() ?? "";
            }
        }
        catch
        {
        }
        return "";
    }

    private List<AiItemVm> FilteredItemVms()
    {
        IEnumerable<AiItemVm> q = _aiUserVms;
        q = _aiFilter switch
        {
            "pending" => q.Where(v => v.IsPending),
            "blocked" => q.Where(v => !v.IsPending && !v.IsDeleted && !v.IsIgnored && v.Dto.DesiredState == "blocked"),
            "allowed" => q.Where(v => !v.IsDeleted && !v.IsIgnored && v.Dto.DesiredState == "allowed"),
            "ignored" => q.Where(v => v.IsIgnored),
            "deleted" => q.Where(v => v.IsDeleted),
            _ => q,
        };

        if (!string.IsNullOrWhiteSpace(_aiSearch))
        {
            var kw = _aiSearch.Trim();
            q = q.Where(v => ContainsIgnoreCase(v.Name, kw)
                             || ContainsIgnoreCase(v.SubKey, kw)
                             || ContainsIgnoreCase(v.ExePath, kw)
                             || ContainsIgnoreCase(v.ExeFileName, kw)
                             || ContainsIgnoreCase(v.Command, kw));
        }
        return q.ToList();
    }

    /// <summary>现代菜单的筛选搜索（与 FilteredItemVms 同规则）。</summary>
    private List<AiItemVm> FilteredModernVms()
    {
        IEnumerable<AiItemVm> q = _aiModernVms;
        q = _aiFilter switch
        {
            "pending" => q.Where(v => v.IsPending),
            "blocked" => q.Where(v => !v.IsPending && !v.IsDeleted && !v.IsIgnored && v.Dto.DesiredState == "blocked"),
            "allowed" => q.Where(v => !v.IsDeleted && !v.IsIgnored && v.Dto.DesiredState == "allowed"),
            "ignored" => q.Where(v => v.IsIgnored),
            "deleted" => q.Where(v => v.IsDeleted),
            _ => q,
        };
        if (!string.IsNullOrWhiteSpace(_aiSearch))
        {
            var kw = _aiSearch.Trim();
            q = q.Where(v => ContainsIgnoreCase(v.Name, kw)
                             || ContainsIgnoreCase(v.SubKey, kw)
                             || ContainsIgnoreCase(v.ExePath, kw)
                             || ContainsIgnoreCase(v.ExeFileName, kw)
                             || ContainsIgnoreCase(v.Command, kw));
        }
        return q.ToList();
    }

    /// <summary>合并拦截列表：现代菜单在上 + 分界线 + 非现代菜单在下（同一个列表）。</summary>
    private static List<object> AiBuildItemDisplay(List<AiItemVm> classic, List<AiItemVm> modern)
    {
        var rows = new List<object>();
        if (modern.Count > 0)
        {
            rows.Add(new AiSectionHeaderVm { Key = "header:modern", Text = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2302", "现代菜单（{0}）· 默认放行", modern.Count) });
            rows.AddRange(modern);
        }
        if (classic.Count > 0)
        {
            rows.Add(new AiSectionHeaderVm { Key = "header:classic", Text = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2303", "非现代菜单（{0}）", classic.Count) });
            rows.AddRange(classic);
        }
        return rows;
    }

    private List<InterceptEventDto> FilteredEvents()
    {
        IEnumerable<InterceptEventDto> q = _aiEventVms;
        if (!string.IsNullOrWhiteSpace(_aiSearch))
        {
            var kw = _aiSearch.Trim();
            q = q.Where(e => ContainsIgnoreCase(e.Name, kw)
                             || ContainsIgnoreCase(e.SubKey, kw)
                             || ContainsIgnoreCase(e.ExePath, kw)
                             || ContainsIgnoreCase(e.Command, kw));
        }
        return q.ToList();
    }

    private static bool ContainsIgnoreCase(string? source, string keyword)
        => source is not null && source.Contains(keyword, StringComparison.OrdinalIgnoreCase);

    // ================= 计数 / 勾选联动 =================

    private void UpdateAiSummary()
    {
        var items = _aiUserVms;
        int pending = items.Count(v => v.IsPending);
        int blocked = items.Count(v => !v.IsPending && !v.IsDeleted && !v.IsIgnored && v.Dto.DesiredState == "blocked");
        int allowed = items.Count(v => !v.IsDeleted && !v.IsIgnored && v.Dto.DesiredState == "allowed");
        int ignored = items.Count(v => v.IsIgnored);
        int deleted = items.Count(v => v.IsDeleted);

        AiCountText.Text = _aiView == "items"
            ? TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2304", "条目 {0} · 现代菜单 {1} · 待审核 {2} · 已拦截 {3} · 已放行 {4} · 已停止追踪 {5} · 已删除 {6}", items.Count, _aiModernVms.Count, pending, blocked, allowed, ignored, deleted)
            : TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2305", "操作记录 {0}", InterceptWorkspace.Events.Count);

        int total;
        int selected;
        if (_aiView == "items")
        {
            var list = FilteredItemVms();
            total = list.Count;
            selected = list.Count(v => v.Selected);
        }
        else
        {
            var visibleRows = FilteredEvents().Select(e => e.RowId).ToHashSet(StringComparer.OrdinalIgnoreCase);
            total = _aiEventVms.Count(e => visibleRows.Contains(e.RowId));
            selected = _aiEventVms.Count(e => e.Selected && visibleRows.Contains(e.RowId));
        }

        AiSelectionPill.Visibility = selected > 0 ? Visibility.Visible : Visibility.Collapsed;
        AiSelectionText.Text = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2306", "已选 {0} 项", selected);

        // 批量按钮按视图启用
        var canBatch = selected > 0;
        AiBatchAllowBtn.IsEnabled = canBatch && _aiView == "items";
        AiBatchReblockBtn.IsEnabled = canBatch && _aiView == "items";
        AiBatchTrackBtn.IsEnabled = canBatch && _aiView == "items";
        AiBatchDeleteBtn.IsEnabled = canBatch && _aiView == "events";
        AiClearAllBtn.IsEnabled = _aiView == "events" && InterceptWorkspace.Events.Count > 0;
        AiShowIgnoredBtn.Content = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2307", "已停止追踪（{0}）", InterceptWorkspace.Ignored.Count);

        // 表头全选（三态）
        AiMasterCheck.IsChecked = total == 0 ? false : selected == 0 ? false : selected == total ? true : (bool?)null;
    }

    private void AiOnItemVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AiItemVm.Selected))
        {
            UpdateAiSummary();
        }
    }

    private void AiMasterCheck_Click(object sender, RoutedEventArgs e)
    {
        var check = !(AiMasterCheck.IsChecked == true);
        if (_aiView == "items")
        {
            foreach (var vm in FilteredItemVms()) vm.Selected = check;
        }
        else
        {
            foreach (var ev in _aiEventVms.Where(ev => FilteredEvents().Any(ve => string.Equals(ve.RowId, ev.RowId, StringComparison.OrdinalIgnoreCase))))
            {
                ev.Selected = check;
            }
        }
        UpdateAiSummary();
    }

    private void AiSelectAll_Click(object sender, RoutedEventArgs e)
    {
        if (_aiView == "items")
        {
            foreach (var vm in FilteredItemVms()) vm.Selected = true;
        }
        else
        {
            foreach (var ev in _aiEventVms.Where(ev => FilteredEvents().Any(ve => string.Equals(ve.RowId, ev.RowId, StringComparison.OrdinalIgnoreCase))))
            {
                ev.Selected = true;
            }
        }
        UpdateAiSummary();
    }

    private void AiDeselectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var vm in _aiItemVms) vm.Selected = false;
        foreach (var ev in _aiEventVms) ev.Selected = false;
        UpdateAiSummary();
    }

    private void AiViewBar_SelectionChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        var tag = (sender.SelectedItem as SelectorBarItem)?.Tag as string ?? "items";
        _aiView = tag;
        ApplyAiView();
    }

    private void AiFilterBar_SelectionChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        var tag = (sender.SelectedItem as SelectorBarItem)?.Tag as string ?? "all";
        _aiFilter = tag;
        ApplyAiView();
    }

    private void AiSearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args) => ApplyAiSearch();

    /// <summary>回车/查询提交：与输入过滤同一行为（原逻辑没有独立的回车动作）。</summary>
    private void AiSearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args) => ApplyAiSearch();

    private void ApplyAiSearch()
    {
        _aiSearch = AiSearchBox.Text;
        ApplyAiView();
    }

    // ================= 列表选中 / 右键 =================

    private void AiItemList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_aiSuppressSelection) return;
        // 分区标题行不可选中；只有真实条目才进入详情
        if (AiItemList.SelectedItem is not AiItemVm item) return;
        _aiSelectedItem = item;
        if (_aiView == "items")
        {
            AiRenderDetail(_aiSelectedItem);
        }
    }

    private void AiEventList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_aiSuppressSelection) return;
        _aiSelectedEvent = AiEventList.SelectedItem as InterceptEventDto;
        if (_aiView == "events")
        {
            AiRenderEventDetail(_aiSelectedEvent);
        }
    }

    private void AiItemList_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is AiItemVm vm)
        {
            _aiContextItem = vm;
            AiItemList.SelectedItem = vm;
            AiPrepareItemFlyout(vm);
        }
    }

    /// <summary>按条目状态启用/禁用右键菜单项（主列表与系统列表共用）。</summary>
    private void AiPrepareItemFlyout(AiItemVm vm)
    {
        var canReview = !vm.IsDeleted && !vm.IsIgnored;
        // 待审核（先拦截后审核）与已拦截项均可直接放行；已放行项显示「保持拦截」
        var allowable = canReview && (vm.IsPending || (!vm.IsPending && vm.Dto.DesiredState == "blocked"));
        AiFlyAllow.IsEnabled = allowable;
        AiFlyTrust.IsEnabled = allowable && !string.IsNullOrWhiteSpace(vm.ExePath);
        AiFlyReblock.IsEnabled = canReview && !vm.IsPending && vm.Dto.DesiredState == "allowed";
        AiFlyDeleteItem.IsEnabled = !vm.IsDeleted && !vm.IsIgnored;
        AiFlyUndo.IsEnabled = vm.IsDeleted && vm.HasBackup;
        AiFlyPurge.IsEnabled = vm.IsDeleted;
        AiFlyIgnore.IsEnabled = !vm.IsIgnored && !vm.IsDeleted;
        AiFlyResume.IsEnabled = vm.IsIgnored;
        AiFlyPolicy.IsEnabled = !string.IsNullOrWhiteSpace(vm.ExePath);
    }

    private void AiEventList_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is InterceptEventDto evt)
        {
            _aiContextEvent = evt;
            AiEventList.SelectedItem = evt;
        }
    }

    // ================= 详情渲染 =================

    private void AiRenderDetail(AiItemVm? vm)
    {
        AiPolicySection.Visibility = Visibility.Collapsed;
        AiDetailActions.Visibility = Visibility.Collapsed;
        if (vm is null)
        {
            AiDetailsText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2308", "选中一条拦截项查看详情");
            return;
        }

        var d = vm.Dto;
        var sb = new StringBuilder();
        sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2309", "名称：{0}", d.Name));
        sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2310", "状态：{0}", vm.StateText));
        sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2311", "菜单类型：{0}", (d.IsModernMenu ? "现代菜单（AppX 打包应用）" : "非现代菜单（经典注册表项）")));
        if (vm.IsPending) sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2312", "来源：{0}（先拦截后审核）", (d.PendingChangeKind == "reappeared" ? "已删除项重现" : "新增项")));
        if (!string.IsNullOrWhiteSpace(d.ExePath)) sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2313", "程序：{0}", d.ExePath));
        if (!string.IsNullOrWhiteSpace(d.Command)) sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2314", "命令：{0}", d.Command));
        if (!string.IsNullOrWhiteSpace(d.Clsid)) sb.AppendLine($"CLSID：{d.Clsid}");
        sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2315", "注册表：{0}\\{1}", HiveName(d.Hive), d.SubKey));
        if (!string.IsNullOrWhiteSpace(d.ConsistencyIssue)) sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2316", "提示：{0}", d.ConsistencyIssue));
        if (!string.IsNullOrWhiteSpace(d.Note)) sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2317", "说明：{0}", d.Note));
        sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2318", "首次出现：{0}", vm.FirstSeenText));
        sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2319", "最近更新：{0}", vm.TimeText));
        if (vm.IsDeleted) sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2320", "已删除（{0}）", (d.HasBackup ? "含备份，可撤销" : "无备份")));
        var text = sb.ToString().TrimEnd();
        if (AiDetailsText.Text != text) AiDetailsText.Text = text;

        var canReview = !vm.IsDeleted && !vm.IsIgnored;
        var allowable = canReview && (vm.IsPending || (!vm.IsPending && d.DesiredState == "blocked"));
        AiAllowBtn.Visibility = allowable ? Visibility.Visible : Visibility.Collapsed;
        AiAllowTrustBtn.Visibility = allowable && !string.IsNullOrWhiteSpace(d.ExePath) ? Visibility.Visible : Visibility.Collapsed;
        AiReblockBtn.Visibility = canReview && !vm.IsPending && d.DesiredState == "allowed" ? Visibility.Visible : Visibility.Collapsed;
        AiDeleteItemBtn.Visibility = canReview ? Visibility.Visible : Visibility.Collapsed;
        AiUndoBtn.Visibility = vm.IsDeleted && d.HasBackup ? Visibility.Visible : Visibility.Collapsed;
        AiPurgeBtn.Visibility = vm.IsDeleted ? Visibility.Visible : Visibility.Collapsed;
        AiIgnoreBtn.Visibility = canReview ? Visibility.Visible : Visibility.Collapsed;
        AiResumeBtn.Visibility = vm.IsIgnored ? Visibility.Visible : Visibility.Collapsed;
        AiOpenLocationBtn.Visibility = string.IsNullOrWhiteSpace(d.ExePath) ? Visibility.Collapsed : Visibility.Visible;
        AiOpenRegistryBtn.Visibility = Visibility.Visible;
        AiCopyBtn.Visibility = Visibility.Visible;
        AiDetailActions.Visibility = Visibility.Visible;

        if (!string.IsNullOrWhiteSpace(d.ExePath))
        {
            AiPolicySection.Visibility = Visibility.Visible;
            AiFillPolicyComboBox(d.ExePath);
        }
    }

    private void AiRenderEventDetail(InterceptEventDto? evt)
    {
        AiPolicySection.Visibility = Visibility.Collapsed;
        AiDetailActions.Visibility = Visibility.Collapsed;
        AiAllowBtn.Visibility = Visibility.Collapsed;
        AiAllowTrustBtn.Visibility = Visibility.Collapsed;
        AiReblockBtn.Visibility = Visibility.Collapsed;
        AiDeleteItemBtn.Visibility = Visibility.Collapsed;
        AiUndoBtn.Visibility = Visibility.Collapsed;
        AiPurgeBtn.Visibility = Visibility.Collapsed;
        AiIgnoreBtn.Visibility = Visibility.Collapsed;
        AiResumeBtn.Visibility = Visibility.Collapsed;
        AiOpenLocationBtn.Visibility = Visibility.Collapsed;
        AiOpenRegistryBtn.Visibility = Visibility.Collapsed;
        if (evt is null)
        {
            AiDetailsText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2321", "选中一条操作记录查看详情");
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2322", "动作：{0}", AiEventActionText(evt.Action)));
        sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2323", "名称：{0}", evt.Name));
        if (!string.IsNullOrWhiteSpace(evt.ExePath)) sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2324", "程序：{0}", evt.ExePath));
        if (!string.IsNullOrWhiteSpace(evt.Command)) sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2325", "命令：{0}", evt.Command));
        sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2326", "注册表：{0}\\{1}", HiveName((int)evt.Hive), evt.SubKey));
        if (!string.IsNullOrWhiteSpace(evt.Note)) sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2327", "说明：{0}", evt.Note));
        sb.AppendLine(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2328", "时间：{0}", AiEventTimeText(evt.TimestampUtc)));
        var text = sb.ToString().TrimEnd();
        if (AiDetailsText.Text != text) AiDetailsText.Text = text;

        AiCopyBtn.Visibility = Visibility.Visible;
        AiDetailActions.Visibility = Visibility.Visible;
    }

    private static string AiEventActionText(string action) => action switch
    {
        "Blocked" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2329", "已拦截"),
        "Reblocked" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2330", "自动纠偏/重新拦截"),
        "Allowed" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2331", "已放行"),
        "Unblocked" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2332", "已解除"),
        "BlockedFailed" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2333", "拦截失败"),
        "Removed" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2334", "已移除"),
        "Restored" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2335", "已撤销恢复"),
        "Reappeared" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2336", "已拦截（重现）"),
        "Ignored" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2337", "已停止追踪"),
        "Tracking" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2338", "已恢复追踪"),
        "Pending" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2339", "待审核（新增）"),
        "Purged" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2340", "已永久清除"),
        "Modified" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2341", "外部修改"),
        _ => action,
    };

    private static string AiEventTimeText(string utc)
    {
        if (DateTime.TryParse(utc, null, DateTimeStyles.RoundtripKind, out var dt))
        {
            return dt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
        }
        return utc;
    }

    private static string HiveName(int hive) => hive == 1 ? "HKLM" : "HKCU";

    // ================= 单项操作 =================

    private bool AiTryGetSelectedItem(out AiItemVm? vm)
    {
        vm = _aiContextItem ?? _aiSelectedItem;
        if (vm is null && AiItemList.SelectedItem is AiItemVm listSelected)
        {
            vm = listSelected;
        }
        return vm is not null;
    }

    private async Task<bool> AiEnsureBackendReadyAsync()
    {
        if (!AppSettings.GetBool("ActiveInterceptEnabled", false) || !ActiveInterceptService.IsRunning)
        {
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2342", "主动拦截未在运行，请先点击「启用主动拦截」。"), InfoBarSeverity.Warning);
            return false;
        }
        return true;
    }

    private async Task AiAllowCoreAsync(AiItemVm vm, bool trust)
    {
        if (!await AiEnsureBackendReadyAsync()) return;
        try
        {
            if (trust)
            {
                var name = string.IsNullOrWhiteSpace(vm.Name) ? vm.ExeFileName : vm.Name;
                if (!await AiConfirmAsync(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2343", "放行并信任此程序"),
                        TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2344", "将放行「{0}」，并把该程序（{1}）加入信任名单：以后该程序新增的右键项都会自动放行。\n确定？", name, vm.ExePath),
                        TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2345", "放行并信任")))
                {
                    return;
                }
            }
            await InterceptWorkspace.ApplyDecisionAsync(vm.Id, InterceptDecision.Allow, trust);
            ShowAiStatus(trust ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2346", "已放行并信任此程序") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2347", "已放行"), InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2348", "操作失败:{0}", ex.Message), InfoBarSeverity.Error);
        }
    }

    private async Task AiDenyCoreAsync(AiItemVm vm)
    {
        if (!await AiEnsureBackendReadyAsync()) return;
        try
        {
            await InterceptWorkspace.ApplyDecisionAsync(vm.Id, InterceptDecision.Deny, false);
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2349", "已保持拦截（该软件若再改回启用，将自动重新拦截且不打扰您）"), InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2350", "操作失败:{0}", ex.Message), InfoBarSeverity.Error);
        }
    }

    private async Task AiDeleteItemCoreAsync(AiItemVm vm)
    {
        if (!await AiEnsureBackendReadyAsync()) return;
        var name = string.IsNullOrWhiteSpace(vm.Name) ? vm.ExeFileName : vm.Name;
        if (!await AiConfirmAsync(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2351", "删除条目"),
                TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2352", "将删除「{0}」的注册表项（删除前自动导出 .reg 备份，可随时撤销）。\n确定删除？", name),
                TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2353", "删除")))
        {
            return;
        }
        try
        {
            await InterceptWorkspace.DeleteItemAsync(vm.Id);
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2354", "条目已删除（已备份，可在「撤销删除」中恢复）"), InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2355", "删除失败:{0}", ex.Message), InfoBarSeverity.Error);
        }
    }

    private async Task AiUndoCoreAsync(AiItemVm vm)
    {
        if (!await AiEnsureBackendReadyAsync()) return;
        try
        {
            await InterceptWorkspace.UndoDeleteAsync(vm.Id);
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2356", "已从备份恢复注册表项，并重新进入待审核"), InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2357", "撤销失败:{0}", ex.Message), InfoBarSeverity.Error);
        }
    }

    private async Task AiPurgeCoreAsync(AiItemVm vm)
    {
        if (!await AiEnsureBackendReadyAsync()) return;
        if (!await AiConfirmAsync(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2358", "永久清除"),
                TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2359", "将永久删除「{0}」的备份文件与状态记录，删除后【不可恢复】。\n确定永久清除？", vm.Name),
                TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2360", "永久清除")))
        {
            return;
        }
        try
        {
            await InterceptWorkspace.PurgeDeletedItemAsync(vm.Id);
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2361", "已永久清除"), InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2362", "操作失败:{0}", ex.Message), InfoBarSeverity.Error);
        }
    }

    private async Task AiIgnoreCoreAsync(AiItemVm vm)
    {
        if (!await AiEnsureBackendReadyAsync()) return;
        if (!await AiConfirmAsync(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2363", "停止追踪"),
                TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2364", "将停止追踪「{0}」：保留注册表现状，不再拦截、不再提醒。\n可在「已停止追踪」管理中恢复。\n确定？", vm.Name),
                TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2365", "停止追踪")))
        {
            return;
        }
        try
        {
            await InterceptWorkspace.StopTrackingAsync(vm.Id);
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2366", "已停止追踪（可在「已停止追踪」中恢复）"), InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2367", "操作失败:{0}", ex.Message), InfoBarSeverity.Error);
        }
    }

    private async Task AiResumeCoreAsync(AiItemVm vm)
    {
        if (!await AiEnsureBackendReadyAsync()) return;
        try
        {
            await InterceptWorkspace.ResumeTrackingAsync(vm.Id);
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2368", "已恢复追踪：{0}（后续出现将重新进入拦截流程）", vm.Name), InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2369", "操作失败:{0}", ex.Message), InfoBarSeverity.Error);
        }
    }

    // ---- 详情区按钮 ----

    private async void AiAllow_Click(object sender, RoutedEventArgs e)
    {
        if (AiTryGetSelectedItem(out var vm) && vm is not null) await AiAllowCoreAsync(vm, trust: false);
    }

    private async void AiAllowTrust_Click(object sender, RoutedEventArgs e)
    {
        if (AiTryGetSelectedItem(out var vm) && vm is not null) await AiAllowCoreAsync(vm, trust: true);
    }

    private async void AiReblock_Click(object sender, RoutedEventArgs e)
    {
        if (AiTryGetSelectedItem(out var vm) && vm is not null) await AiDenyCoreAsync(vm);
    }

    private async void AiDeleteItem_Click(object sender, RoutedEventArgs e)
    {
        if (AiTryGetSelectedItem(out var vm) && vm is not null) await AiDeleteItemCoreAsync(vm);
    }

    private async void AiUndo_Click(object sender, RoutedEventArgs e)
    {
        if (AiTryGetSelectedItem(out var vm) && vm is not null) await AiUndoCoreAsync(vm);
    }

    private async void AiPurge_Click(object sender, RoutedEventArgs e)
    {
        if (AiTryGetSelectedItem(out var vm) && vm is not null) await AiPurgeCoreAsync(vm);
    }

    private async void AiIgnore_Click(object sender, RoutedEventArgs e)
    {
        if (AiTryGetSelectedItem(out var vm) && vm is not null) await AiIgnoreCoreAsync(vm);
    }

    private async void AiResume_Click(object sender, RoutedEventArgs e)
    {
        if (AiTryGetSelectedItem(out var vm) && vm is not null) await AiResumeCoreAsync(vm);
    }

    // ---- 右键菜单 ----

    private async void AiFlyAllow_Click(object sender, RoutedEventArgs e)
    {
        if (_aiContextItem is not null) await AiAllowCoreAsync(_aiContextItem, trust: false);
    }

    private async void AiFlyTrust_Click(object sender, RoutedEventArgs e)
    {
        if (_aiContextItem is not null) await AiAllowCoreAsync(_aiContextItem, trust: true);
    }

    private async void AiFlyReblock_Click(object sender, RoutedEventArgs e)
    {
        if (_aiContextItem is not null) await AiDenyCoreAsync(_aiContextItem);
    }

    private async void AiFlyDeleteItem_Click(object sender, RoutedEventArgs e)
    {
        if (_aiContextItem is not null) await AiDeleteItemCoreAsync(_aiContextItem);
    }

    private async void AiFlyUndo_Click(object sender, RoutedEventArgs e)
    {
        if (_aiContextItem is not null) await AiUndoCoreAsync(_aiContextItem);
    }

    private async void AiFlyPurge_Click(object sender, RoutedEventArgs e)
    {
        if (_aiContextItem is not null) await AiPurgeCoreAsync(_aiContextItem);
    }

    private async void AiFlyIgnore_Click(object sender, RoutedEventArgs e)
    {
        if (_aiContextItem is not null) await AiIgnoreCoreAsync(_aiContextItem);
    }

    private async void AiFlyResume_Click(object sender, RoutedEventArgs e)
    {
        if (_aiContextItem is not null) await AiResumeCoreAsync(_aiContextItem);
    }

    private async void AiFlyDelete_Click(object sender, RoutedEventArgs e)
    {
        if (_aiContextEvent is null) return;
        if (!await AiConfirmAsync(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2370", "删除记录"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2371", "将删除这条操作记录（不影响拦截状态）。\n确定？"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2372", "删除"))) return;
        try
        {
            await InterceptWorkspace.RemoveEventRowsAsync(new[] { _aiContextEvent.RowId });
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2373", "记录已删除"), InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2374", "删除失败:{0}", ex.Message), InfoBarSeverity.Error);
        }
    }

    // ================= 批量操作 =================

    private List<AiItemVm> AiSelectedItemVms()
    {
        var selected = new HashSet<string>(
            FilteredItemVms().Where(v => v.Selected).Select(v => v.Id),
            StringComparer.OrdinalIgnoreCase);
        return _aiItemVms.Where(v => selected.Contains(v.Id)).ToList();
    }

    private List<InterceptEventDto> AiSelectedEvents()
    {
        var visible = FilteredEvents().Select(e => e.RowId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return _aiEventVms.Where(e => e.Selected && visible.Contains(e.RowId)).ToList();
    }

    private async void AiBatchAllow_Click(object sender, RoutedEventArgs e)
    {
        var vms = AiSelectedItemVms();
        if (vms.Count == 0) return;
        if (!await AiEnsureBackendReadyAsync()) return;
        int ok = 0;
        foreach (var vm in vms)
        {
            try
            {
                await InterceptWorkspace.ApplyDecisionAsync(vm.Id, InterceptDecision.Allow, false);
                ok++;
            }
            catch { }
        }
        ShowAiStatus(ok > 0 ? TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2375", "已放行 {0} 项", ok) : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2376", "没有条目被放行"), ok > 0 ? InfoBarSeverity.Success : InfoBarSeverity.Error);
    }

    private async void AiBatchReblock_Click(object sender, RoutedEventArgs e)
    {
        var vms = AiSelectedItemVms();
        if (vms.Count == 0) return;
        if (!await AiEnsureBackendReadyAsync()) return;
        int ok = 0;
        foreach (var vm in vms)
        {
            try
            {
                await InterceptWorkspace.ApplyDecisionAsync(vm.Id, InterceptDecision.Deny, false);
                ok++;
            }
            catch { }
        }
        ShowAiStatus(ok > 0 ? TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2377", "已保持拦截 {0} 项", ok) : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2378", "没有条目被拦截"), ok > 0 ? InfoBarSeverity.Success : InfoBarSeverity.Error);
    }

    private async void AiBatchTrack_Click(object sender, RoutedEventArgs e)
    {
        var vms = AiSelectedItemVms();
        if (vms.Count == 0) return;
        if (!await AiEnsureBackendReadyAsync()) return;
        if (!await AiConfirmAsync(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2379", "停止追踪"),
                TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2380", "将停止追踪选中的 {0} 项：保留注册表现状，不再拦截、不再提醒。\n确定？", vms.Count),
                TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2381", "停止追踪")))
        {
            return;
        }
        int ok = 0;
        foreach (var vm in vms)
        {
            try
            {
                await InterceptWorkspace.StopTrackingAsync(vm.Id);
                ok++;
            }
            catch { }
        }
        ShowAiStatus(ok > 0 ? TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2382", "已停止追踪 {0} 项", ok) : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2383", "没有条目被停止追踪"), ok > 0 ? InfoBarSeverity.Success : InfoBarSeverity.Error);
    }

    private async void AiBatchDelete_Click(object sender, RoutedEventArgs e)
    {
        var events = AiSelectedEvents();
        if (events.Count == 0) return;
        if (!await AiEnsureBackendReadyAsync()) return;
        if (!await AiConfirmAsync(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2384", "删除记录"), TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2385", "将删除选中的 {0} 条操作记录（不影响拦截状态）。\n确定？", events.Count), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2386", "删除"))) return;
        try
        {
            await InterceptWorkspace.RemoveEventRowsAsync(events.Select(ev => ev.RowId));
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2387", "已删除 {0} 条操作记录", events.Count), InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2388", "删除失败:{0}", ex.Message), InfoBarSeverity.Error);
        }
    }

    private async void AiClearAll_Click(object sender, RoutedEventArgs e)
    {
        if (!await AiEnsureBackendReadyAsync()) return;
        if (!await AiConfirmAsync(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2389", "清空记录"),
                TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2390", "将清空全部操作记录（不影响拦截列表与信任策略）。\n确定？"),
                TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2391", "清空"))) return;
        try
        {
            await InterceptWorkspace.ClearEventsAsync();
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2392", "操作记录已清空"), InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2393", "清空失败:{0}", ex.Message), InfoBarSeverity.Error);
        }
    }

    // ================= 打开位置 / 注册表 / 复制 =================

    private void AiOpenLocation_Click(object sender, RoutedEventArgs e)
    {
        if (!AiTryGetSelectedItem(out var vm) || vm is null) return;
        var raw = vm.ExePath;
        if (string.IsNullOrWhiteSpace(raw)) return;
        try
        {
            var path = Environment.ExpandEnvironmentVariables(raw).Trim();
            if (Directory.Exists(path))
            {
                // 现代菜单/AppX 包目录：直接打开该目录
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
                return;
            }
            if (File.Exists(path))
            {
                // 文件：资源管理器中选中它
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
                return;
            }

            // 路径已失效：逐级向上找最近一个存在的目录
            var dir = Path.GetDirectoryName(path);
            while (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
            {
                var parent = Path.GetDirectoryName(dir);
                if (string.IsNullOrWhiteSpace(parent)
                    || string.Equals(parent, dir, StringComparison.OrdinalIgnoreCase)) break;
                dir = parent;
            }
            if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"") { UseShellExecute = true });
            }
            else
            {
                ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2394", "无法打开位置：路径无效（{0}）", raw), InfoBarSeverity.Warning);
            }
        }
        catch (Exception ex)
        {
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2395", "打开位置失败:{0}", ex.Message), InfoBarSeverity.Error);
        }
    }

    private void AiOpenRegistry_Click(object sender, RoutedEventArgs e)
    {
        if (!AiTryGetSelectedItem(out var vm) || vm is null) return;
        try
        {
            var hiveText = HiveName(vm.Dto.Hive);
            var full = $"{hiveText}\\{vm.SubKey}";
            // 让 regedit 打开到目标键（ContextMenuMgr 的 LastKey 技巧）
            try
            {
                using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Applets\Regedit");
                key.SetValue("LastKey", $"计算机\\HKEY_{hiveText}\\{vm.SubKey}", Microsoft.Win32.RegistryValueKind.String);
            }
            catch { }
            Process.Start(new ProcessStartInfo("regedit.exe") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2396", "打开注册表失败:{0}", ex.Message), InfoBarSeverity.Error);
        }
    }

    private void AiCopyDetail_Click(object sender, RoutedEventArgs e)
    {
        var text = AiDetailsText.Text;
        if (string.IsNullOrWhiteSpace(text)) return;
        // 失败重试与诊断由 ClipboardService 统一负责（剪贴板被占用时不得崩溃）
        if (ClipboardService.TrySetText(text).Success)
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2397", "详情已复制到剪贴板"), InfoBarSeverity.Success);
        else
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2398", "复制失败：剪贴板被其他程序占用，请稍后重试"), InfoBarSeverity.Error);
    }

    // ================= 信任策略 =================

    private string _aiPolicyExe = "";
    private string _aiPolicyCurrent = "";

    private void AiFillPolicyComboBox(string exePath)
    {
        var current = InterceptWorkspace.Policies.TryGetValue(exePath, out var policy) ? policy : "ask";
        // 同一条目、同一策略时不重建列表 —— 否则每次后台刷新都会重置 ComboBox，
        // 用户一打开下拉就被打断关闭
        if (string.Equals(_aiPolicyExe, exePath, StringComparison.OrdinalIgnoreCase)
            && string.Equals(_aiPolicyCurrent, current, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        _aiPolicyExe = exePath;
        _aiPolicyCurrent = current;

        AiPolicyComboBox.Items.Clear();
        AiPolicyComboBox.Items.Add(new ComboBoxItem { Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2399", "每次询问（默认）"), Tag = "ask" });
        AiPolicyComboBox.Items.Add(new ComboBoxItem { Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2400", "总是放行"), Tag = "allow" });
        AiPolicyComboBox.Items.Add(new ComboBoxItem { Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2401", "总是拦截"), Tag = "block" });
        for (int i = 0; i < AiPolicyComboBox.Items.Count; i++)
        {
            if (string.Equals((AiPolicyComboBox.Items[i] as ComboBoxItem)?.Tag as string, current, StringComparison.OrdinalIgnoreCase))
            {
                AiPolicyComboBox.SelectedIndex = i;
                break;
            }
        }
    }

    private async void AiSavePolicy_Click(object sender, RoutedEventArgs e)
    {
        if (!AiTryGetSelectedItem(out var vm) || string.IsNullOrWhiteSpace(vm.ExePath)) return;
        if (!await AiEnsureBackendReadyAsync()) return;
        var policy = (AiPolicyComboBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "ask";
        var policyText = policy switch { "allow" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2402", "总是放行"), "block" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2403", "总是拦截"), _ => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2404", "每次询问") };
        try
        {
            await InterceptWorkspace.SetTrustPolicyAsync(vm.ExePath, policy);
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2405", "信任策略已设为「{0}」，对该程序所有待审核条目立即生效", policyText), InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2406", "保存失败:{0}", ex.Message), InfoBarSeverity.Error);
        }
    }

    private async void AiFlyPolicy_Click(object sender, RoutedEventArgs e)
    {
        if (_aiContextItem is null || string.IsNullOrWhiteSpace(_aiContextItem.ExePath)) return;
        if (!await AiEnsureBackendReadyAsync()) return;
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2407", "设置信任策略"),
            Content = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2408", "选择「{0}」（{1}）的信任策略：", _aiContextItem.Name, _aiContextItem.ExePath),
            PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2409", "保存"),
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2410", "取消"),
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = XamlRoot,
        };
        var combo = new ComboBox { Width = 260, Header = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2411", "信任策略") };
        combo.Items.Add(new ComboBoxItem { Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2412", "每次询问（默认）"), Tag = "ask" });
        combo.Items.Add(new ComboBoxItem { Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2413", "总是放行"), Tag = "allow" });
        combo.Items.Add(new ComboBoxItem { Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2414", "总是拦截"), Tag = "block" });
        var current = InterceptWorkspace.Policies.TryGetValue(_aiContextItem.ExePath, out var policy) ? policy : "ask";
        for (int i = 0; i < combo.Items.Count; i++)
        {
            if (string.Equals((combo.Items[i] as ComboBoxItem)?.Tag as string, current, StringComparison.OrdinalIgnoreCase))
            {
                combo.SelectedIndex = i;
                break;
            }
        }
        dialog.Content = new StackPanel { Spacing = 8, Children = { new TextBlock { Text = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2415", "选择「{0}」的信任策略：", _aiContextItem.Name), TextWrapping = TextWrapping.Wrap }, combo } };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            var value = (combo.SelectedItem as ComboBoxItem)?.Tag as string ?? "ask";
            var policyText = value switch { "allow" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2416", "总是放行"), "block" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2417", "总是拦截"), _ => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2418", "每次询问") };
            try
            {
                await InterceptWorkspace.SetTrustPolicyAsync(_aiContextItem.ExePath, value);
                ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2419", "信任策略已设为「{0}」", policyText), InfoBarSeverity.Success);
            }
            catch (Exception ex)
            {
                ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2420", "保存失败:{0}", ex.Message), InfoBarSeverity.Error);
            }
        }
    }

    // ================= 已停止追踪管理 =================

    private async void AiShowIgnored_Click(object sender, RoutedEventArgs e)
    {
        var items = ActiveInterceptData.ReadIgnored();
        var stack = new StackPanel { Spacing = 8, MinWidth = 460, MaxHeight = 420 };

        if (items.Count == 0)
        {
            stack.Children.Add(new TextBlock { Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2421", "暂无已停止追踪的条目"), Foreground = new SolidColorBrush(ThemeColors.DimText) });
        }
        else
        {
            foreach (var item in items.OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase))
            {
                var border = new Border
                {
                    Padding = new Thickness(8),
                    CornerRadius = new CornerRadius(8),
                    Background = new SolidColorBrush(ThemeColors.SubtleBg),
                    Child = new Grid { ColumnSpacing = 8 },
                };
                var grid = (Grid)border.Child;
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var info = new StackPanel { Spacing = 2 };
                info.Children.Add(new TextBlock { Text = item.Name, FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
                info.Children.Add(new TextBlock { Text = item.SubKey, FontSize = 12, Foreground = new SolidColorBrush(ThemeColors.DimText), TextTrimming = TextTrimming.CharacterEllipsis });
                grid.Children.Add(info);
                var captured = item;
                var btn = new Button { Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2422", "恢复追踪"), VerticalAlignment = VerticalAlignment.Center, Padding = new Thickness(8, 4, 8, 4) };
                btn.Click += async (_, _) =>
                {
                    try
                    {
                        await InterceptWorkspace.ResumeTrackingAsync(captured.Id);
                        ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2423", "已恢复追踪：{0}", captured.Name), InfoBarSeverity.Success);
                    }
                    catch (Exception ex)
                    {
                        ShowAiStatus(TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2424", "恢复失败:{0}", ex.Message), InfoBarSeverity.Error);
                    }
                };
                grid.Children.Add(btn);
                stack.Children.Add(border);
            }
        }

        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2425", "已停止追踪"),
            Content = new ScrollViewer { Content = stack, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled },
            PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2426", "全部恢复追踪"),
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2427", "关闭"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
        };
        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary && items.Count > 0)
        {
            int ok = 0;
            foreach (var item in items)
            {
                try
                {
                    await InterceptWorkspace.ResumeTrackingAsync(item.Id);
                    ok++;
                }
                catch { }
            }
            ShowAiStatus(ok > 0 ? TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2428", "已恢复 {0} 项的追踪", ok) : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2429", "没有条目被恢复"), ok > 0 ? InfoBarSeverity.Success : InfoBarSeverity.Error);
        }
    }

    // ================= 运行时开关 / 设置 =================

    private void AiOpenSettings_Click(object sender, RoutedEventArgs e)
    {
        App.MainWindow?.NavigateToSettings("ActiveInterceptNotifyMode");
    }

    private async void AiEnableBackend_Click(object sender, RoutedEventArgs e)
    {
        await SetInterceptEnabledAsync(true);
        RefreshActiveIntercept();
    }

    private async void AiDisableBackend_Click(object sender, RoutedEventArgs e)
    {
        await SetInterceptEnabledAsync(false);
        RefreshActiveIntercept();
    }

    private async Task SetInterceptEnabledAsync(bool enabled)
    {
        try
        {
            var ok = ActiveInterceptService.SetEnabled(enabled);
            if (!ok && enabled) ShowAiStatus(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2430", "拦截引擎启动失败，详见日志。"), InfoBarSeverity.Error);
            await AiRefreshStartupStateAsync();
        }
        catch (Exception ex) { ShowAiStatus(ex.Message, InfoBarSeverity.Error); }
    }

    // ================= 反馈条 =================

    private void ShowAiStatus(string message, InfoBarSeverity severity)
    {
        AiStatusBar.Severity = severity;
        AiStatusBar.Title = message;
        AiStatusBar.IsOpen = true;
    }

    private void CloseAiStatus()
    {
        AiStatusBar.IsOpen = false;
    }

    private async Task<bool> AiConfirmAsync(string title, string message, string confirmText)
    {
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = title,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = confirmText,
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2431", "取消"),
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = XamlRoot,
        };
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    #endregion
    #region 扫描与清理

    private void Scan_Click(object sender, RoutedEventArgs e) => ScanNow();

    private void ScanNow()
    {
        if (_scanning)
        {
            _cts?.Cancel();
            return;
        }
        _cts = new CancellationTokenSource();
        _startupAllMode = false;
        _findingsAllMode = false;
        StartupAllList.Visibility = Visibility.Collapsed;
        BackToFindingsBtn.Visibility = Visibility.Collapsed;
        _allFindings = [];
        _findingIcons.Clear();
        _statFound = _statSuggested = _statManageable = _statReportOnly = 0;
        UpdateStatCards();
        ResultsList.ItemsSource = null;
        EmptyPanel.Visibility = Visibility.Visible;
        EmptyText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2432", "正在扫描…");
        ScanRing.IsActive = true;
        ProgressPanel.Visibility = Visibility.Visible;
        StageText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2433", "准备扫描…");
        ScanBtn.Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2434", "取消扫描");
        _scanning = true;
        SetActionButtons(false);

        var sink = new PageProgressSink(DispatcherQueue,
            stage => StageText.Text = stage,
            f => OnFindingDiscovered(f));

        Task.Run(() =>
        {
            List<Finding> findings = [];
            try { findings = _scanner.ScanAll(sink); }
            catch (Exception ex)
            {
                Logger.Error("扫描失败", ex);
                sink.Stage(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2435", "扫描出错：") + ex.Message);
            }
            return findings;
        }).ContinueWith(t =>
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                _scanning = false;
                _hasScanned = true;
                ScanBtn.Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2436", "刷新");
                ScanRing.IsActive = false;
                if (t.IsFaulted || t.Result is null && t.Exception != null)
                {
                    var ex = t.Exception?.GetBaseException();
                    ProgressPanel.Visibility = Visibility.Visible;
                    StageText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2437", "扫描失败：") + (ex?.Message ?? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2438", "未知错误")) + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2439", "。可点击「刷新」重试。");
                    EmptyPanel.Visibility = Visibility.Visible;
                    EmptyText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2440", "扫描失败，未能读取本机信息。");
                }
                else
                {
                    var findings = t.Result ?? [];
                    UserWhitelistStore.Apply(_store, findings);
                    _allFindings = findings;
                    ProgressPanel.Visibility = Visibility.Collapsed;
                    var warnings = _scanner.Warnings.Count;
                    StageText.Text = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2441", "扫描完成，发现 {0} 项", findings.Count) + (warnings > 0 ? TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2442", "，另有 {0} 个受保护位置无法读取", warnings) : "") + "。";
                    ReportBtn.IsEnabled = findings.Count > 0;
                    RenderFindings();
                    HydrateFindingIcons();
                }
                SetActionButtons(true);
            });
        }, TaskScheduler.Default);
    }

    private void OnFindingDiscovered(Finding finding)
    {
        _statFound++;
        if (finding.CanClean) _statManageable++;
        else _statReportOnly++;
        if (finding.Risk == "高" || finding.Risk == "中") _statSuggested++;
        UpdateStatCards();
    }

    private void SetActionButtons(bool enabled)
    {
        CleanBtn.IsEnabled = enabled;
        SelectAllBtn.IsEnabled = enabled;
        SelectLowBtn.IsEnabled = enabled;
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var f in FilteredFindings()) f.Selected = f.BulkSelectable;
    }

    private void SelectLow_Click(object sender, RoutedEventArgs e)
    {
        foreach (var f in FilteredFindings()) f.Selected = f.BulkSelectable && f.Risk == "低";
    }

    // 行内「处理」按钮：直接处理这一条（先备份，可在恢复中心还原）
    private async void RowAction_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not Finding finding || !finding.CanClean) return;
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2443", "处理：") + finding.CompactTitle,
            Content = new TextBlock
            {
                Text = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2444", "将执行：{0}\n\n位置：{1}\n\n处理前会自动备份，可在「恢复中心」还原。", finding.ActionText, finding.TechnicalLocation),
                IsTextSelectionEnabled = true,
                TextWrapping = TextWrapping.Wrap
            },
            PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2445", "开始处理"),
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2446", "取消"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

        finding.Selected = true;
        CleanBtn.IsEnabled = false;
        StageText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2447", "正在处理：") + finding.CompactTitle + "…";
        ProgressPanel.Visibility = Visibility.Visible;
        CleanupBatch? batch = null;
        try
        {
            batch = await Task.Run(() => _cleaner.Clean(new[] { finding }));
        }
        catch (Exception ex)
        {
            Logger.Error("单条清理失败", ex);
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2448", "处理失败"), ex.Message);
        }
        finally
        {
            ProgressPanel.Visibility = Visibility.Collapsed;
            CleanBtn.IsEnabled = FilteredFindings().Any(f => f.Selected && f.CanClean);
        }

        if (batch != null)
        {
            var result = batch.Results.FirstOrDefault();
            if (result != null)
            {
                finding.Status = ChineseDisplayText.CleanupStatus(result.Status);
                await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2449", "处理完成"), result.Status == "Done"
                    ? TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2450", "「{0}」已处理（{1}）。可在「恢复中心」还原。", finding.CompactTitle, result.Message)
                    : result.Status == "Launched"
                        ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2451", "已打开该产品自己的卸载窗口，请按窗口提示操作。")
                        : TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2452", "处理结果：{0}", result.Message));
            }
            RenderFindings();
            RefreshRecovery();
        }
    }

    private async void ShowAllStartup_Click(object sender, RoutedEventArgs e)
    {
        _startupAllMode = true;
        ShowAllStartupBtn.Visibility = Visibility.Collapsed;
        BackToFindingsBtn.Visibility = Visibility.Visible;
        FilterTitle.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2453", "全部启动项（只读，仅核对）");
        CountText.Text = "";
        EmptyPanel.Visibility = Visibility.Visible;
        EmptyText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2454", "正在读取全部启动项…");
        var items = await Task.Run(() => StartupItemEnumerator.List());
        StartupAllList.ItemsSource = items;
        EmptyPanel.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (items.Count == 0) EmptyText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2455", "没有找到任何启动项。");
    }

    private void BackToFindings_Click(object sender, RoutedEventArgs e)
    {
        _startupAllMode = false;
        RenderFindings();
    }

    // 列表底部「展示全部」：显示被当前 tab 筛选器隐藏的其他分类（与总览一致），再点一次回到筛选结果
    private void FindingsToggle_Click(object sender, RoutedEventArgs e)
    {
        _findingsAllMode = !_findingsAllMode;
        RenderFindings();
    }

    private async void Clean_Click(object sender, RoutedEventArgs e)
    {
        var selected = FilteredFindings().Where(f => f.Selected && f.CanClean).ToList();
        if (selected.Count == 0)
        {
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2456", "没有可清理的勾选项"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2457", "请先勾选要处理的项目（风险「高/中/低」且不是「仅提示」的项目可以清理）。"));
            return;
        }

        var preview = new StringBuilder();
        foreach (var f in selected.Take(15)) preview.AppendLine("· " + f.CompactTitle + " → " + f.ActionText);
        if (selected.Count > 15) preview.AppendLine(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2458", "… 还有 ") + (selected.Count - 15) + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2459", " 项"));
        var adminNote = selected.Any(f => f.RequiresAdmin) && !AdminUtil.IsAdministrator()
            ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2460", "\n\n部分项目属于系统范围，需要管理员权限；当前可能失败。")
            : "";

        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2461", "确认清理 ") + selected.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2462", " 项？"),
            Content = new ScrollViewer
            {
                MaxHeight = 360,
                Content = new TextBlock
                {
                    Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2463", "所有操作会先备份到恢复中心，处理后可随时还原。\n\n") + preview + adminNote,
                    IsTextSelectionEnabled = true,
                    TextWrapping = TextWrapping.Wrap
                }
            },
            PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2464", "开始清理"),
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2465", "取消"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

        CleanBtn.IsEnabled = false;
        ScanBtn.IsEnabled = false;
        StageText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2466", "正在清理 ") + selected.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2467", " 项…");
        ProgressPanel.Visibility = Visibility.Visible;

        var batches = new List<CleanupBatch>();
        try
        {
            batches = await Task.Run(() => new List<CleanupBatch> { _cleaner.Clean(selected) });
        }
        catch (Exception ex)
        {
            Logger.Error("清理失败", ex);
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2468", "清理失败"), ex.Message);
        }
        finally
        {
            ProgressPanel.Visibility = Visibility.Collapsed;
            CleanBtn.IsEnabled = true;
            ScanBtn.IsEnabled = true;
        }

        if (batches.Count > 0)
        {
            var results = batches[0].Results;
            foreach (var result in results)
            {
                var finding = _allFindings.FirstOrDefault(f => f.Id == result.Id);
                if (finding != null) finding.Status = ChineseDisplayText.CleanupStatus(result.Status);
            }
            RenderFindings();
            var done = results.Count(r => r.Status == "Done");
            var launched = results.Count(r => r.Status == "Launched");
            var failed = results.Count(r => r.Status == "Failed" || r.Status == "Skipped");
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2469", "清理完成"),
                TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2470", "成功 {0} 项，打开卸载窗口 {1} 项，失败/跳过 {2} 项。\n\n如需还原，请到「恢复中心」选择本次批次。", done, launched, failed));
            RefreshRecovery();
        }
    }

    private async void Report_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var path = Path.Combine(_store.Reports, "scan-evidence-" + _store.Timestamp() + ".json");
            CleanerEngine.WriteJson(path, new ScanEvidenceReport
            {
                ScannedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                ProductVersion = AppMeta.Version,
                FindingCount = _allFindings.Count,
                WarningCount = _scanner.Warnings.Count,
                Findings = _allFindings,
                Warnings = _scanner.Warnings
            });
            var dialog = new TubaWinUi3.Controls.FluentContentDialog
            {
                Title = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2471", "证据报告已导出"),
                Content = new TextBlock
                {
                    Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2472", "报告文件：\n") + path + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2473", "\n\n包含全部扫描发现与证据，可用于人工复核或交给管理员处理。"),
                    IsTextSelectionEnabled = true,
                    TextWrapping = TextWrapping.Wrap
                },
                PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2474", "打开所在文件夹"),
                CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2475", "关闭"),
                XamlRoot = XamlRoot,
                RequestedTheme = ThemeService.CurrentElementTheme
            };
            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                try { Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = "/select,\"" + path + "\"", UseShellExecute = true }); } catch { }
            }
        }
        catch (Exception ex)
        {
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2476", "导出失败"), ex.Message);
        }
    }

    #endregion

    #region 结果列表与详情

    private void RenderFindings()
    {
        _suppressRender = true;
        List<Finding> list;
        try
        {
            list = FilteredFindings();
            ResultsList.Visibility = Visibility.Visible;
            StartupAllList.Visibility = Visibility.Collapsed;
            ShowAllStartupBtn.Visibility = Visibility.Collapsed;
            BackToFindingsBtn.Visibility = Visibility.Collapsed;

            ResultsList.ItemsSource = null;
            ResultsList.ItemsSource = list;
            FilterTitle.Text = _findingsAllMode ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2477", "全部发现") : _filter switch
            {
                "popup" => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2478", "弹窗与守护进程诊断"),
                _ => TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2479", "全部发现")
            };
            RefreshCountText();
            UpdateStatCards();
            ReportBtn.IsEnabled = _allFindings.Count > 0;

            if (list.Count == 0)
            {
                EmptyPanel.Visibility = Visibility.Visible;
                if (!_hasScanned)
                {
                    EmptyText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2480", "正在扫描…");
                }
                else if (_findingsAllMode)
                {
                    EmptyText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2481", "扫描完成，未发现可疑项。");
                }
                else if (_filter == "popup")
                {
                    EmptyText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2482", "扫描完成，未发现可疑的弹窗与守护进程。");
                }
                else
                {
                    EmptyText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2483", "扫描完成，未发现可疑项。");
                }
            }
            else
            {
                EmptyPanel.Visibility = Visibility.Collapsed;
            }
            UpdateFindingsFooter();
        }
        finally
        {
            _suppressRender = false;
        }
        if (!_startupAllMode && ResultsList.SelectedItem is null && list.Count > 0)
        {
            ResultsList.SelectedIndex = 0;
            RenderDetail(ResultsList.SelectedItem as Finding);
        }
        else
        {
            RenderDetail(ResultsList.SelectedItem as Finding);
        }
    }

    // 列表底部「展示全部」的提示与切换按钮；总览 tab 已显示全部，不显示
    private void UpdateFindingsFooter()
    {
        if (_filter is not "popup")
        {
            FindingsFooter.Visibility = Visibility.Collapsed;
            return;
        }
        int filtered = _allFindings.Count(RogueCleanerViewFilters.MatchesPopupTab);
        int hidden = _allFindings.Count - filtered;
        if (_findingsAllMode)
        {
            FindingsHiddenHint.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2484", "已显示全部 ") + _allFindings.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2485", " 项");
            FindingsToggleBtn.Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2486", "仅显示筛选结果");
            FindingsFooter.Visibility = Visibility.Visible;
        }
        else
        {
            FindingsHiddenHint.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2487", "另有 ") + hidden + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2488", " 项被当前筛选器隐藏");
            FindingsToggleBtn.Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2489", "展示全部 ") + _allFindings.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2490", " 项");
            FindingsFooter.Visibility = hidden > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void RefreshCountText()
    {
        var list = FilteredFindings();
        int selected = list.Count(f => f.Selected && f.CanClean);
        CountText.Text = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2491", "共 {0} 项 · 已勾选 {1} 项", list.Count, selected);
        CleanBtn.IsEnabled = !_scanning && selected > 0;
    }

    private void ResultsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressRender) return;
        RenderDetail(ResultsList.SelectedItem as Finding);
    }

    private void RenderDetail(Finding? f)
    {
        DetailPanel.Children.Clear();
        if (f is null)
        {
            DetailPanel.Children.Add(new TextBlock
            {
                Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2492", "在左侧选择一项查看详情。"),
                FontSize = 14,
                Foreground = new SolidColorBrush(ThemeColors.DimText),
                TextWrapping = TextWrapping.Wrap
            });
            return;
        }
        AddDetailRow(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2493", "项目"), f.UserVisibleName, true);
        AddDetailRow(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2494", "风险"), f.RiskDisplay + (string.IsNullOrWhiteSpace(f.Status) ? "" : " · " + f.Status));
        AddDetailRow(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2495", "软件"), string.IsNullOrWhiteSpace(f.SoftwareName) ? f.Vendor ?? "来源未确认" : f.SoftwareName + (string.IsNullOrWhiteSpace(f.Vendor) ? "" : "（" + f.Vendor + "）"));
        if (!string.IsNullOrWhiteSpace(f.IdentityExplanation)) AddDetailRow(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2496", "身份依据"), f.IdentityExplanation);
        AddDetailRow(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2497", "位置"), f.TechnicalLocation);
        AddDetailRow(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2498", "影响"), f.UserImpact);
        AddDetailRow(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2499", "处理方式"), f.ActionText);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 8, 0, 0) };
        var copy = new Button { Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2500", "复制详情") };
        copy.Click += (_, _) => CopyFindingDetail(f);
        buttons.Children.Add(copy);
        var wl = new Button { Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2501", "加入白名单") };
        wl.Click += async (_, _) => { UserWhitelistStore.Add(_store, f); await ReloadWhitelistState(); };
        buttons.Children.Add(wl);
        var fb = new Button { Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2502", "反馈") };
        fb.Click += async (_, _) => await ShowFeedbackDialog(f);
        buttons.Children.Add(fb);
        DetailPanel.Children.Add(buttons);
    }

    private void AddDetailRow(string label, string? value, bool bold = false)
    {
        var grid = new Grid { ColumnSpacing = 8 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(74) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Top,
            Foreground = new SolidColorBrush(ThemeColors.DimText)
        });
        grid.Children.Add(new TextBlock
        {
            Text = value ?? "",
            FontSize = bold ? 14 : 12,
            FontWeight = bold ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal,
            IsTextSelectionEnabled = true,
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(ThemeColors.PrimaryText)
        });
        Grid.SetColumn((FrameworkElement)grid.Children[1], 1);
        DetailPanel.Children.Add(grid);
    }

    private void CopyFindingDetail(Finding f)
    {
        var text = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2503", "项目：{0}\n风险：{1}\n软件：{2}\n位置：{3}\n影响：{4}\n处理方式：{5}\n证据：{6}", f.UserVisibleName, f.RiskDisplay, f.SoftwareName, f.TechnicalLocation, f.UserImpact, f.ActionText, f.Evidence);
        ClipboardService.TrySetText(text, flush: true);
    }

    #endregion

    #region 软件图标（原版结果行展示软件图标）

    private void HydrateFindingIcons()
    {
        if (_allFindings.Count == 0) return;
        SoftwarePresentationQueue.Hydrate(DispatcherQueue, _allFindings, () => _ = ConvertFindingIconsAsync());
    }

    private async Task ConvertFindingIconsAsync()
    {
        bool changed = false;
        foreach (var f in _allFindings)
        {
            if (_findingIcons.TryGetValue(f.Id, out var cached))
            {
                f.IconDisplay = cached;
                changed = true;
                continue;
            }
            if (f.SoftwareIcon == null) continue;
            var bmp = await ToBitmapImageAsync(f.SoftwareIcon);
            if (bmp != null)
            {
                _findingIcons[f.Id] = bmp;
                f.IconDisplay = bmp;
                changed = true;
            }
        }
        if (changed) RenderFindings();
    }

    private async Task ConvertMenuIconsAsync()
    {
        bool changed = false;
        foreach (var e in _cmEntries) changed |= await SetMenuIconAsync(e.Id, e.SoftwareIcon, () => e.IconDisplay, v => e.IconDisplay = v);
        foreach (var e in _specialEntries) changed |= await SetMenuIconAsync(e.Id, e.SoftwareIcon, () => e.IconDisplay, v => e.IconDisplay = v);
        foreach (var e in _advancedEntries) changed |= await SetMenuIconAsync(e.Id, e.SoftwareIcon, () => e.IconDisplay, v => e.IconDisplay = v);
        if (changed)
        {
            ApplyCmFilter();
            ApplySpecialFilter();
            ApplyAdvancedFilter();
        }
    }

    private async Task<bool> SetMenuIconAsync(string id, System.Drawing.Image? icon, Func<ImageSource> current, Action<ImageSource> setter)
    {
        if (string.IsNullOrEmpty(id)) return false;
        // 刷新后条目是全新对象：缓存命中也要把图标赋给新条目并触发重新绑定。
        // 只有当图标确实变化（尚未赋值）时才返回 true，避免每次重绘都重建列表（"列表无限刷新"）。
        if (_menuIcons.TryGetValue(id, out var cached))
        {
            if (!ReferenceEquals(current(), cached))
            {
                setter(cached);
                return true;
            }
            return false;
        }
        if (icon == null) return false;
        var bmp = await ToBitmapImageAsync(icon);
        if (bmp == null) return false;
        _menuIcons[id] = bmp;
        if (!ReferenceEquals(current(), bmp))
        {
            setter(bmp);
            return true;
        }
        return false;
    }

    private static async Task<BitmapImage?> ToBitmapImageAsync(System.Drawing.Image? bitmap)
    {
        if (bitmap == null) return null;
        try
        {
            using var ms = new MemoryStream();
            bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            ms.Position = 0;
            var bmp = new BitmapImage();
            using var ras = ms.AsRandomAccessStream();
            await bmp.SetSourceAsync(ras);
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    private void ResultsList_ContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
    }

    private void CmList_ContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        // 主管理列表的「显示」列开关：已显示=开(绿)，已隐藏=关(灰)
        if (args.Item is ContextMenuEntry entry && args.ItemContainer.ContentTemplateRoot is FrameworkElement root)
        {
            if (root.FindName("ToggleBtn") is Button btn) ApplyCmRowToggleVisual(btn, entry);
        }
    }

    /// <summary>行内「显示」列开关的文案与配色：已显示=开(绿)，已隐藏=关(灰)。</summary>
    private static void ApplyCmRowToggleVisual(Button btn, ContextMenuEntry entry)
    {
        var color = entry.Enabled ? ThemeColors.AccentGreen : ThemeColors.Neutral;
        btn.Content = entry.Enabled ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2504", "开") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2505", "关");
        btn.Background = new SolidColorBrush(Color.FromArgb(30, color.R, color.G, color.B));
        btn.Foreground = new SolidColorBrush(color);
        btn.IsEnabled = !entry.ReadOnly;
    }

    #endregion

    private void ResultsList_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is Finding finding)
        {
            ResultsList.SelectedItem = finding;
            _flyoutFinding = finding;
            bool whitelisted = finding.ActionKind == "ReportOnly" && finding.Status == "已白名单";
            WLAddItem.Visibility = whitelisted ? Visibility.Collapsed : Visibility.Visible;
            WLRemoveItem.Visibility = whitelisted ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private async void WhitelistAdd_Click(object sender, RoutedEventArgs e)
    {
        if (_flyoutFinding is null) return;
        bool added = UserWhitelistStore.Add(_store, _flyoutFinding);
        await ReloadWhitelistState();
        if (!added) await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2506", "白名单"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2507", "该项已在本地白名单中。"));
    }

    private async void WhitelistRemove_Click(object sender, RoutedEventArgs e)
    {
        if (_flyoutFinding is null) return;
        UserWhitelistStore.Remove(_store, _flyoutFinding);
        await ReloadWhitelistState();
    }

    private async Task ReloadWhitelistState()
    {
        UserWhitelistStore.Apply(_store, _allFindings);
        RenderFindings();
        if (ResultsList.SelectedItem is Finding f) RenderDetail(f);
        await Task.CompletedTask;
    }


    #region 统计卡片

    private readonly List<TextBlock> _statValueTexts = [];

    private void BuildStatCards()
    {
        StatCards.ColumnDefinitions.Clear();
        StatCards.Children.Clear();
        _statValueTexts.Clear();
        var cards = new (string label, string glyph, Color color)[]
        {
            (TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2508", "发现项目"), "\uE9D9", ThemeColors.AccentBlue),
            (TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2509", "建议处理"), "\uE783", ThemeColors.AccentOrange),
            (TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2510", "可管理"), "\uE74D", ThemeColors.AccentGreen),
            (TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2511", "仅提示·未知"), "\uE9CE", ThemeColors.Neutral)
        };
        for (int i = 0; i < cards.Length; i++)
        {
            StatCards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var value = new TextBlock { FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(ThemeColors.PrimaryText), Text = "0" };
            var label = new TextBlock { FontSize = 12, Foreground = new SolidColorBrush(ThemeColors.DimText), Text = cards[i].label };
            var icon = new FontIcon { Glyph = cards[i].glyph, FontSize = 20, Foreground = new SolidColorBrush(cards[i].color) };
            var border = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8, 12, 8),
                Background = new SolidColorBrush(ThemeColors.CardBg),
                BorderBrush = new SolidColorBrush(ThemeColors.BorderColor),
                BorderThickness = new Thickness(1),
                Child = new StackPanel { Spacing = 2, Children = { new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { icon, label } }, value } }
            };
            Grid.SetColumn(border, i);
            StatCards.Children.Add(border);
            _statValueTexts.Add(value);
        }
    }

    private void UpdateStatCards()
    {
        if (_statValueTexts.Count != 4) return;
        _statValueTexts[0].Text = _statFound.ToString();
        _statValueTexts[1].Text = _statSuggested.ToString();
        _statValueTexts[2].Text = _statManageable.ToString();
        _statValueTexts[3].Text = _statReportOnly.ToString();
    }

    #endregion

    #region 反馈与关于

    private async void Feedback_Click(object sender, RoutedEventArgs e) => await ShowFeedbackDialog(ResultsList.SelectedItem as Finding ?? _allFindings.FirstOrDefault());

    private async void FeedbackItem_Click(object sender, RoutedEventArgs e) => await ShowFeedbackDialog(_flyoutFinding);

    private async Task ShowFeedbackDialog(Finding? finding)
    {
        if (finding is null)
        {
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2512", "反馈"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2513", "请先扫描并选择要反馈的项目。"));
            return;
        }
        var types = new ComboBox
        {
            Header = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2514", "反馈类型"),
            ItemsSource = new[] { TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2515", "误报"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2516", "漏报"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2517", "身份错误"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2518", "关联错误") },
            SelectedIndex = 0,
            Width = 280
        };
        var expected = new TextBox { Header = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2519", "期望结果（选填）"), PlaceholderText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2520", "例如：这是正版软件，不应提示"), AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 60 };
        var preview = new TextBlock { IsTextSelectionEnabled = true, TextWrapping = TextWrapping.Wrap, FontSize = 12, Foreground = new SolidColorBrush(ThemeColors.DimText), MaxHeight = 200 };
        void UpdatePreview()
        {
            try
            {
                var report = FeedbackService.CreateReport(finding, types.SelectedItem as string ?? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2521", "误报"), expected.Text, false);
                preview.Text = FeedbackService.BuildMarkdown(report);
            }
            catch { }
        }
        types.SelectionChanged += (_, _) => UpdatePreview();
        expected.TextChanged += (_, _) => UpdatePreview();

        var panel = new StackPanel { Spacing = 8, Width = 440, Children = { types, expected, new TextBlock { Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2522", "预览（会自动脱敏用户名、路径、邮箱、URL、令牌）："), FontSize = 12, Foreground = new SolidColorBrush(ThemeColors.DimText) }, preview } };
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2523", "反馈：") + finding.CompactTitle,
            Content = panel,
            PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2524", "保存到本地"),
            SecondaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2525", "打开 GitHub Issue"),
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2526", "取消"),
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        UpdatePreview();
        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.None) return;
        try
        {
            var report = FeedbackService.CreateReport(finding, types.SelectedItem as string ?? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2527", "误报"), expected.Text, false);
            if (result == ContentDialogResult.Primary)
            {
                var saved = FeedbackService.Save(_store, report);
                await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2528", "已保存到本地"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2529", "反馈已脱敏并保存：\n") + saved.MarkdownPath + "\n" + saved.JsonPath + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2530", "\n\n如需上报，可在反馈报告中打开 GitHub Issue。"));
            }
            else
            {
                var url = FeedbackService.BuildIssueUrl(report);
                ClipboardService.TrySetText(FeedbackService.BuildMarkdown(report), flush: true);
                try { Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true }); } catch { }
            }
        }
        catch (Exception ex)
        {
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2531", "反馈失败"), ex.Message);
        }
    }

    private async void About_Click(object sender, RoutedEventArgs e)
    {
        var text = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2532", "流氓软件的克星 v{0}\n\n", AppMeta.Version) +
            TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2533", "扫描和清理 Windows 流氓右键菜单、自启动、计划任务、服务、浏览器插件和文件关联残留；") +
            TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2534", "全部处理先备份，恢复中心可还原。\n\n") +
            TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2535", "本工具移植自开源项目 RogueCleaner（作者 aakk007，52pojie），MIT License。\n") +
            "项目主页：https://github.com/aakk007/RogueCleaner\n" +
            "原版社区：https://www.52pojie.cn/home.php?mod=space&uid=286924\n\n" +
            TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2536", "厂商识别依据本地规则库与数字签名；白名单为本地文件，不会上传任何数据。");
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2537", "关于"),
            Content = new TextBlock { Text = text, IsTextSelectionEnabled = true, TextWrapping = TextWrapping.Wrap },
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2538", "关闭"),
            PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2539", "打开项目主页"),
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            try { Process.Start(new ProcessStartInfo { FileName = AppMeta.Repository, UseShellExecute = true }); } catch { }
        }
    }

    private async Task ShowInfo(string title, string message)
    {
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = title,
            Content = new TextBlock { Text = message, IsTextSelectionEnabled = true, TextWrapping = TextWrapping.Wrap },
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2540", "确定"),
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        await dialog.ShowAsync();
    }

    #endregion

    #region 右键菜单管理

    private ContextMenuInventory? _cmInventory;
    private int _cmPresentationCandidates;
    private List<ContextMenuEntry> _visibleCmEntries = [];
    private List<SpecialMenuEntry> _visibleSpecialEntries = [];
    private List<AdvancedMenuEntry> _visibleAdvancedEntries = [];

    // 主列表按“场景”分组：组顺序遵循固定清单（贴近用户感知的右击场景），
    // 未列出的场景（如“文件类型 .xxx”）统一排到末尾并按键名稳定排序。
    private static readonly string[] CmSceneOrder =
    [
        "所有文件", "所有文件系统对象", "可执行文件", "快捷方式", "未知文件",
        "文件夹", "文件夹对象", "文件夹拖放", "文件夹背景", "桌面背景",
        "磁盘", "磁盘拖放", "命令仓库",
        "文件右键", "文件夹右键", "文件夹空白处右键", "磁盘右键", "文件资源管理器右键"
    ];

    private static int CmSceneRank(string scene)
    {
        int index = Array.IndexOf(CmSceneOrder, scene);
        return index < 0 ? 1000 : index;
    }

    /// <summary>把过滤后的条目按 Scene 分组（组内保留原有排序，组间按场景清单排序）。</summary>
    private static List<CmSceneGroup> BuildCmSceneGroups(IReadOnlyList<ContextMenuEntry> entries)
    {
        return entries
            .GroupBy(e => e.Scene)
            .Select(g => new CmSceneGroup(g.Key, g))
            .OrderBy(g => CmSceneRank(g.Key))
            .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    // ---------- 视图切换（原版为三个独立窗口，这里为页面内三个视图） ----------

    private void CmSpecial_Click(object sender, RoutedEventArgs e)
    {
        CmMainView.Visibility = Visibility.Collapsed;
        CmSpecialView.Visibility = Visibility.Visible;
        InitSpecialView();
    }

    private void CmAdvanced_Click(object sender, RoutedEventArgs e)
    {
        CmMainView.Visibility = Visibility.Collapsed;
        CmAdvancedView.Visibility = Visibility.Visible;
        InitAdvancedView();
    }

    private void CmBack_Click(object sender, RoutedEventArgs e)
    {
        CmSpecialView.Visibility = Visibility.Collapsed;
        CmAdvancedView.Visibility = Visibility.Collapsed;
        CmMainView.Visibility = Visibility.Visible;
        RefreshContextMenus();
    }

    // ---------- 跨视图搜索（主列表 / 更多位置 / 系统高级） ----------

    private void CmSearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args) => ApplyCmSearch();

    /// <summary>回车/查询提交：与输入过滤同一行为（原逻辑没有独立的回车动作）。</summary>
    private void CmSearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args) => ApplyCmSearch();

    private void ApplyCmSearch()
    {
        _cmSearchKeyword = CmSearchBox.Text.Trim();
        // 专用/高级清单是懒加载的；搜索时后台补齐，保证跨视图计数与跳转准确
        if (_cmSearchKeyword.Length > 0 && _specialEntries.Count == 0) RefreshSpecial();
        if (_cmSearchKeyword.Length > 0 && _advancedEntries.Count == 0) RefreshAdvanced();
        if (CmSpecialView.Visibility == Visibility.Visible) ApplySpecialFilter();
        else if (CmAdvancedView.Visibility == Visibility.Visible) ApplyAdvancedFilter();
        else ApplyCmFilter();
        UpdateCmSearchHint();
    }

    private void CmJumpSpecial_Click(object sender, RoutedEventArgs e)
    {
        CmMainView.Visibility = Visibility.Collapsed;
        CmAdvancedView.Visibility = Visibility.Collapsed;
        CmSpecialView.Visibility = Visibility.Visible;
        InitSpecialView();
    }

    private void CmJumpAdvanced_Click(object sender, RoutedEventArgs e)
    {
        CmMainView.Visibility = Visibility.Collapsed;
        CmSpecialView.Visibility = Visibility.Collapsed;
        CmAdvancedView.Visibility = Visibility.Visible;
        InitAdvancedView();
    }

    // 搜索提示行：统计三个视图的匹配数，提供跨视图跳转定位
    private void UpdateCmSearchHint()
    {
        bool searching = !string.IsNullOrWhiteSpace(_cmSearchKeyword);
        CmSearchHintPanel.Visibility = searching ? Visibility.Visible : Visibility.Collapsed;
        if (!searching) return;
        int mainCount = _cmInventory == null ? 0 : _cmInventory.Entries.Count(e => RogueCleanerViewFilters.MatchesKeyword(e, _cmSearchKeyword));
        int specialCount = _specialEntries.Count(e => RogueCleanerViewFilters.MatchesKeyword(e, _cmSearchKeyword));
        int advancedCount = _advancedEntries.Count(e => RogueCleanerViewFilters.MatchesKeyword(e, _cmSearchKeyword));
        CmSearchHintText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2541", "搜索“") + _cmSearchKeyword + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2542", "” · 主列表 ") + mainCount + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2543", " 项 · 更多位置 ") + specialCount + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2544", " 项 · 系统高级 ") + advancedCount + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2545", " 项");
        bool inSpecial = CmSpecialView.Visibility == Visibility.Visible;
        bool inAdvanced = CmAdvancedView.Visibility == Visibility.Visible;
        CmJumpSpecialBtn.Visibility = !inSpecial && specialCount > 0 ? Visibility.Visible : Visibility.Collapsed;
        CmJumpAdvancedBtn.Visibility = !inAdvanced && advancedCount > 0 ? Visibility.Visible : Visibility.Collapsed;
        CmJumpSpecialBtn.Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2546", "去更多位置查看（") + specialCount + "）";
        CmJumpAdvancedBtn.Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2547", "去系统高级查看（") + advancedCount + "）";
    }

    // ---------- 主管理视图（对应原版 ContextMenuManagerForm） ----------

    private void CmRefresh_Click(object sender, RoutedEventArgs e) => RefreshContextMenus();

    /// <summary>重启资源管理器：右键菜单改动要重启外壳才会刷新，这里提供一键入口。</summary>
    private async void CmRestartExplorer_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2548", "重启资源管理器？"),
            Content = new TextBlock { Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2549", "将关闭所有已打开的文件资源管理器窗口，任务栏与桌面会短暂消失后自动恢复。\n\n正在运行的程序不受影响。"), TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2550", "立即重启"),
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2551", "取消"),
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        CmRestartExplorerBtn.IsEnabled = false;
        CmStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2552", "正在重启资源管理器……");
        try
        {
            await Task.Run(ExplorerShellService.Restart);
            CmStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2553", "资源管理器已重启，右键菜单改动已生效。");
        }
        catch (Exception ex)
        {
            Logger.Error("重启资源管理器失败", ex);
            CmStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2554", "重启资源管理器失败：") + ex.Message;
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2555", "重启失败"), ex.Message);
        }
        finally
        {
            CmRestartExplorerBtn.IsEnabled = true;
        }
    }

    private void RefreshContextMenus()
    {
        if (!CmRefreshBtn.IsEnabled) return;
        CmRefreshBtn.IsEnabled = false;
        int generation = ++_cmRefreshGeneration;
        CmStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2556", "正在枚举当前用户、所有用户以及 32/64 位右键入口……");
        CmEmptyText.Visibility = Visibility.Visible;
        CmEmptyText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2557", "正在加载右键菜单清单…");
        Task.Run(() => new ContextMenuDiscoveryService(_store).Enumerate(true))
            .ContinueWith(t =>
            {
                DispatcherQueue.TryEnqueue(() =>
                {
                    CmRefreshBtn.IsEnabled = true;
                    if (generation != _cmRefreshGeneration) return; // 已有更新的刷新，丢弃陈旧结果
                    if (t.IsFaulted)
                    {
                        Logger.Error("枚举右键菜单失败", t.Exception);
                        CmStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2558", "枚举失败：") + (t.Exception?.GetBaseException().Message ?? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2559", "未知错误"));
                        return;
                    }
                    _cmInventory = t.Result;
                    _cmEntries = _cmInventory.Entries;
                    _cmAllMode = false;
                    foreach (ContextMenuEntry entry in _cmInventory.Entries)
                    {
                        entry.SoftwareIcon = null;
                        entry.SoftwareName = "正在识别…";
                        entry.PresentationResolved = false;
                        entry.IsThirdParty = false;
                    }
                    List<ContextMenuEntry> candidates = _cmInventory.Entries.Where(i => !i.AdvancedOnly).ToList();
                    _cmPresentationCandidates = candidates.Count;
                    ApplyCmFilter();
                    // 重绘只做图标转换；确有变化时 ConvertMenuIconsAsync 内部会按视图重绘，
                    // 不再在每次重绘时额外重建一次列表。
                    SoftwarePresentationQueue.Hydrate(DispatcherQueue, candidates, () =>
                    {
                        if (generation == _cmRefreshGeneration) _ = ConvertMenuIconsAsync();
                    });
                });
            }, TaskScheduler.Default);
    }

    private void ApplyCmFilter()
    {
        if (_cmInventory == null) return;
        bool searching = !string.IsNullOrWhiteSpace(_cmSearchKeyword);

        // 1) 基础候选集：搜索 / 常规主列表（已识别第三方 + 用户自建；「展示全部」时含系统内置等）
        List<ContextMenuEntry> pool;
        if (searching)
        {
            pool = _cmInventory.Entries.Where(e => RogueCleanerViewFilters.MatchesKeyword(e, _cmSearchKeyword)).ToList();
        }
        else
        {
            pool = _cmInventory.Entries.Where(e => _cmAllMode || RogueCleanerViewFilters.MatchesMainMenuList(e)).ToList();
        }

        // 场景分类筛选（左侧导航；空 = 全部场景）。
        // 若当前选中的场景在候选集中已不存在（如搜索/「展示全部」切换把它滤掉），自动回到全部场景。
        if (_cmSceneFilter.Length > 0 && !pool.Any(e => e.Scene == _cmSceneFilter))
            _cmSceneFilter = "";
        _visibleCmEntries = string.IsNullOrEmpty(_cmSceneFilter)
            ? pool
            : pool.Where(e => e.Scene == _cmSceneFilter).ToList();

        // 3) 统计文案
        UpdateCmSummary(searching);

        // 4) 按场景分区展示：先按固定场景顺序分组，再拍平为“分区标题 + 条目”列表，
        //    由 CmRowSelector 按项类型选择模板（避免同场景条目在视觉上混在一起）。
        CmList.ItemsSource = null;
        var flatCmItems = new List<object>();
        foreach (var sceneGroup in BuildCmSceneGroups(_visibleCmEntries))
        {
            flatCmItems.Add(new CmSectionHeaderVm { Key = sceneGroup.Key, Count = sceneGroup.Count });
            flatCmItems.AddRange(sceneGroup);
        }
        CmList.ItemsSource = flatCmItems;
        CmEmptyText.Visibility = _visibleCmEntries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (_visibleCmEntries.Count == 0)
            CmEmptyText.Text = searching
                ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2560", "没有找到匹配“") + _cmSearchKeyword + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2561", "”的右键菜单项目。")
                : string.IsNullOrEmpty(_cmSceneFilter)
                    ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2562", "没有找到已识别的第三方右键菜单。")
                    : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2563", "该场景下没有已识别的第三方右键菜单。");
        UpdateCmActions();
        // 列表源重建后选择已清空，表头全选框也要跟着复位。
        SyncCmMasterCheck();
        ShowCmDetails();
        UpdateCmFooter();
        UpdateCmSearchHint();
        UpdateCmSceneNav();
    }

    /// <summary>统计文案：列表内容未变、只有条目开关状态变化时也能单独刷新（不重建列表）。</summary>
    private void UpdateCmSummary(bool searching)
    {
        if (_cmInventory == null) return;
        if (searching)
        {
            CmSummaryText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2564", "搜索“") + _cmSearchKeyword + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2565", "”：主列表匹配 ") + _visibleCmEntries.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2566", " 项（含系统内置与未识别项）");
            CmStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2567", "当前为搜索模式，按名称、软件、命令、位置或组件编号过滤；清空搜索框返回常规列表。");
            return;
        }
        int resolved = _cmInventory.Entries.Count(e => !e.AdvancedOnly && e.PresentationResolved);
        int enabled = _visibleCmEntries.Count(e => e.Enabled);
        if (!string.IsNullOrEmpty(_cmSceneFilter))
        {
            int hiddenInScene = _cmInventory.Entries.Count(e =>
                e.Scene == _cmSceneFilter && !_cmAllMode && !RogueCleanerViewFilters.MatchesMainMenuList(e));
            CmSummaryText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2568", "场景「") + _cmSceneFilter + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2569", "」：第三方 ") + _visibleCmEntries.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2570", " 项  ·  已显示 ") + enabled
                + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2571", "  ·  已隐藏 ") + (_visibleCmEntries.Count - enabled) + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2572", "  ·  同场景另有 ") + hiddenInScene + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2573", " 项系统/未识别");
            CmStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2574", "正在按场景分类浏览，点击左侧“全部场景”可查看完整列表。");
        }
        else
        {
            int hiddenSystem = _cmInventory.Entries.Count(e => !e.AdvancedOnly && e.PresentationResolved && !e.IsThirdParty);
            int hiddenInternal = _cmInventory.Entries.Count - _cmPresentationCandidates;
            CmSummaryText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2575", "第三方菜单 ") + _visibleCmEntries.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2576", " 项  ·  已显示 ") + enabled + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2577", "  ·  已隐藏 ")
                + (_visibleCmEntries.Count - enabled) + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2578", "  ·  系统内置不显示");
            CmStatusText.Text = resolved < _cmPresentationCandidates
                ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2579", "正在识别软件来源 ") + resolved + " / " + _cmPresentationCandidates + "……"
                : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2580", "已隐藏 ") + hiddenSystem + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2581", " 项系统菜单、") + hiddenInternal + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2582", " 项内部技术记录；") + _cmInventory.Warnings.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2583", " 个受保护位置未读取。");
        }
    }

    /// <summary>左侧“场景分类”导航：从当前搜索/「展示全部」候选集统计各场景数量。</summary>
    private void UpdateCmSceneNav()
    {
        if (_cmInventory == null) return;
        bool searching = !string.IsNullOrWhiteSpace(_cmSearchKeyword);
        List<ContextMenuEntry> pool = searching
            ? _cmInventory.Entries.Where(e => RogueCleanerViewFilters.MatchesKeyword(e, _cmSearchKeyword)).ToList()
            : _cmInventory.Entries.Where(e => _cmAllMode || RogueCleanerViewFilters.MatchesMainMenuList(e)).ToList();

        var items = new List<CmSceneNavVm> { new() { Key = "全部场景", Scene = "", Count = pool.Count } };
        items.AddRange(pool
            .GroupBy(e => e.Scene)
            .Select(g => new CmSceneNavVm { Key = g.Key, Scene = g.Key, Count = g.Count() })
            .OrderBy(v => CmSceneRank(v.Scene))
            .ThenBy(v => v.Key, StringComparer.OrdinalIgnoreCase));

        _syncingCmSceneNav = true;
        try
        {
            CmSceneNavList.ItemsSource = items;
            CmSceneNavList.SelectedItem = items.FirstOrDefault(v => v.Scene == _cmSceneFilter) ?? items[0];
        }
        finally
        {
            _syncingCmSceneNav = false;
        }
    }

    private void CmSceneNav_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncingCmSceneNav) return;
        _cmSceneFilter = (CmSceneNavList.SelectedItem as CmSceneNavVm)?.Scene ?? "";
        ApplyCmFilter();
    }

    // 列表底部「展示全部」的提示与切换按钮
    private void UpdateCmFooter()
    {
        // 搜索模式下列表已含全部匹配项，不再提示「展示全部」
        if (!string.IsNullOrWhiteSpace(_cmSearchKeyword))
        {
            CmFooter.Visibility = Visibility.Collapsed;
            return;
        }
        if (_cmInventory == null) return;
        int filtered = _cmInventory.Entries.Count(RogueCleanerViewFilters.MatchesMainMenuList);
        int hidden = _cmInventory.Entries.Count - filtered;
        if (_cmAllMode)
        {
            CmHiddenHint.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2584", "已显示全部 ") + _cmInventory.Entries.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2585", " 项（含系统内置与未识别项）");
            CmToggleBtn.Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2586", "仅显示第三方菜单");
            CmFooter.Visibility = Visibility.Visible;
        }
        else
        {
            CmHiddenHint.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2587", "另有 ") + hidden + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2588", " 项被隐藏（系统内置 / 未识别 / 技术记录）");
            CmToggleBtn.Content = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2589", "展示全部 ") + _cmInventory.Entries.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2590", " 项");
            CmFooter.Visibility = hidden > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void CmToggle_Click(object sender, RoutedEventArgs e)
    {
        _cmAllMode = !_cmAllMode;
        ApplyCmFilter();
    }

    /// <summary>批量操作期间抑制逐项选择变化引发的重复刷新（全选时一次性选中几十项）。</summary>
    private bool _syncingCmSelection;

    /// <summary>批量写入进行中：阻止行内开关或另一个批量请求并发改写同一批项目。</summary>
    private bool _cmToggleBusy;

    private void CmList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncingCmSelection) return;
        SyncCmMasterCheck();
        ShowCmDetails();
    }

    /// <summary>当前主列表选中的菜单项（忽略分区标题等非条目对象）。</summary>
    private List<ContextMenuEntry> SelectedCmEntries()
    {
        var list = new List<ContextMenuEntry>();
        if (CmList.SelectedItems == null) return list;
        foreach (object item in CmList.SelectedItems)
        {
            if (item is ContextMenuEntry entry) list.Add(entry);
        }
        return list;
    }

    /// <summary>表头全选框：全选=勾上，部分选中=不确定态，未选=空。</summary>
    private void SyncCmMasterCheck()
    {
        int total = _visibleCmEntries.Count;
        int selected = SelectedCmEntries().Count;
        CmMasterCheck.IsChecked = total == 0 || selected == 0 ? false : selected == total ? true : (bool?)null;
    }

    private void CmMasterCheck_Click(object sender, RoutedEventArgs e)
    {
        bool allSelected = _visibleCmEntries.Count > 0 && SelectedCmEntries().Count == _visibleCmEntries.Count;
        _syncingCmSelection = true;
        try
        {
            CmList.SelectedItems.Clear();
            if (!allSelected)
            {
                foreach (ContextMenuEntry entry in _visibleCmEntries) CmList.SelectedItems.Add(entry);
            }
        }
        finally
        {
            _syncingCmSelection = false;
        }
        SyncCmMasterCheck();
        ShowCmDetails();
    }

    private void ShowCmDetails()
    {
        List<ContextMenuEntry> selected = SelectedCmEntries();
        if (selected.Count > 1)
        {
            int enabledCount = selected.Count(e => e.Enabled);
            int readonlyCount = selected.Count(e => e.ReadOnly);
            CmDetailsText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2591", "已选择 ") + selected.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2592", " 项\r\n\r\n已显示 ") + enabledCount
                + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2593", " 项，已隐藏 ") + (selected.Count - enabledCount) + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2594", " 项")
                + (readonlyCount > 0 ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2595", "\r\n其中 ") + readonlyCount + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2596", " 项只读，批量操作会自动跳过。") : "")
                + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2597", "\r\n\r\n点「显示选中」或「隐藏选中」可一次处理全部选中项；修改名称、删除等操作请只选中一项。");
            UpdateCmActions();
            return;
        }

        ContextMenuEntry? entry = selected.Count == 1 ? selected[0] : null;
        CmDetailsText.Text = entry == null
            ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2598", "请选择一个项目。")
            : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2599", "这是什么\r\n") + entry.Name + (string.IsNullOrWhiteSpace(entry.NameReadStatus) ? string.Empty : "\r\n" + entry.NameReadStatus)
            + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2600", "\r\n\r\n属于哪个软件\r\n") + (string.IsNullOrEmpty(entry.SoftwareName) ? "来源未确认" : entry.SoftwareName) + "\r\n" + (string.IsNullOrEmpty(entry.IdentityExplanation) ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2601", "正在识别软件来源…") : entry.IdentityExplanation)
            + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2602", "\r\n\r\n在哪里出现\r\n") + entry.Scene + "（" + entry.Scope + "）"
            + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2603", "\r\n\r\n显示或隐藏的影响\r\n") + (entry.Enabled ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2604", "当前会显示；隐藏后只移除右键入口，不卸载对应软件。") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2605", "当前已隐藏；显示后会恢复右键入口。"))
            + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2606", "\r\n\r\n技术详情\r\n原始名称：") + (string.IsNullOrWhiteSpace(entry.RawName) ? "无" : entry.RawName)
            + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2607", "\r\n类型：") + ChineseDisplayText.ContextMenuType(entry.Type)
            + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2608", "\r\n执行命令：") + (string.IsNullOrWhiteSpace(entry.Command) ? "无" : entry.Command)
            + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2609", "\r\n组件编号：") + (string.IsNullOrWhiteSpace(entry.Clsid) ? "无" : entry.Clsid)
            + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2610", "\r\n注册表位置：") + entry.TechnicalLocation + (entry.ReadOnly ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2611", "\r\n只读原因：") + entry.ReadOnlyReason : string.Empty);
        UpdateCmActions();
    }

    private void UpdateCmActions()
    {
        List<ContextMenuEntry> selected = SelectedCmEntries();
        ContextMenuEntry? entry = selected.Count == 1 ? selected[0] : null;
        CmEnableBtn.IsEnabled = selected.Any(e => !e.ReadOnly && !e.Enabled);
        CmDisableBtn.IsEnabled = selected.Any(e => !e.ReadOnly && e.Enabled);
        CmEditBtn.IsEnabled = entry != null && !entry.ReadOnly
            && !string.Equals(entry.Type, "Shell 扩展", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(entry.Type, "现代右键扩展", StringComparison.OrdinalIgnoreCase);
        CmDeleteBtn.IsEnabled = entry != null && !entry.ReadOnly
            && !string.Equals(entry.Type, "现代右键扩展", StringComparison.OrdinalIgnoreCase);
        CmCopyBtn.IsEnabled = entry != null;
        CmLocationBtn.IsEnabled = entry != null;
    }

    // 行内「显示」列开关点击：直接操作点击行，不依赖选中项
    private async void CmRowToggle_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is ContextMenuEntry entry && !entry.ReadOnly)
            await CmToggle(entry, !entry.Enabled);
    }

    private async void CmEnable_Click(object sender, RoutedEventArgs e) => await CmToggle(SelectedCmEntries(), true);

    private async void CmDisable_Click(object sender, RoutedEventArgs e) => await CmToggle(SelectedCmEntries(), false);

    private Task CmToggle(ContextMenuEntry? entry, bool enabled)
        => entry == null ? Task.CompletedTask : CmToggle([entry], enabled);

    /// <summary>
    /// 批量显示/隐藏右键菜单：一次确认后逐项写入（每项仍单独生成恢复记录），
    /// 只读与缺少管理员权限的项目自动跳过，最后汇总结果。
    /// </summary>
    private async Task CmToggle(List<ContextMenuEntry> selection, bool enabled)
    {
        if (selection.Count == 0 || _cmToggleBusy) return;
        bool single = selection.Count == 1;
        bool isAdmin = AdminUtil.IsAdministrator();
        var targets = new List<ContextMenuEntry>();
        int readonlySkipped = 0, adminSkipped = 0;
        foreach (ContextMenuEntry entry in selection)
        {
            if (entry.ReadOnly) { readonlySkipped++; continue; }
            if (entry.RequiresAdmin && !isAdmin) { adminSkipped++; continue; }
            if (entry.Enabled == enabled) continue;
            targets.Add(entry);
        }
        if (targets.Count == 0)
        {
            if (adminSkipped > 0)
            {
                await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2612", "需要管理员权限"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2613", "选中的项目属于所有用户范围，需要管理员权限。"));
                return;
            }
            CmStatusText.Text = readonlySkipped > 0
                ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2614", "选中的项目为只读，不能显示或隐藏。")
                : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2615", "选中的项目已经是") + (enabled ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2616", "显示") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2617", "隐藏")) + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2618", "状态。");
            return;
        }

        string action = enabled ? "启用" : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2619", "禁用");
        var skipNotes = new List<string>();
        if (readonlySkipped > 0) skipNotes.Add(readonlySkipped + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2620", " 项只读"));
        if (adminSkipped > 0) skipNotes.Add(adminSkipped + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2621", " 项需要管理员权限"));
        string skipText = skipNotes.Count > 0 ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2622", "\n\n将跳过：") + string.Join("、", skipNotes) + "。" : string.Empty;

        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = single ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2623", "确认右键菜单操作") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2624", "批量") + action + "右键菜单",
            Content = new TextBlock
            {
                Text = single
                    ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2625", "将“") + targets[0].Name + "”" + action + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2626", "？\n\n工具会先保存原值，操作后可在恢复中心还原。")
                    : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2627", "将批量") + action + " " + targets.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2628", " 项右键菜单？") + skipText
                        + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2629", "\n\n工具会为每一项单独保存原值，操作后可在恢复中心逐项还原。"),
                TextWrapping = TextWrapping.Wrap
            },
            PrimaryButtonText = single ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2630", "确定") : "全部" + action,
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2631", "取消"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

        _cmToggleBusy = true;
        try
        {
            var service = new ContextMenuMutationService(_store);
            int done = 0;
            var failures = new List<string>();
            for (int i = 0; i < targets.Count; i++)
            {
                ContextMenuEntry entry = targets[i];
                if (targets.Count > 1)
                    CmStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2632", "正在") + action + " " + (i + 1) + " / " + targets.Count + "：" + entry.Name + "…";
                try
                {
                    await Task.Run(() => service.SetEnabled(entry, enabled));
                    entry.Enabled = enabled;
                    entry.Status = enabled ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2633", "已启用") : "已禁用";
                    RefreshCmRowToggle(entry);
                    done++;
                }
                catch (Exception ex)
                {
                    Logger.Error("修改右键菜单失败", ex);
                    failures.Add(entry.Name + "：" + ex.Message);
                }
            }

            // 就地更新：不重新枚举、不重建列表，滚动位置与图标/软件识别结果都保持原样
            // （原先整表刷新会把列表拉回顶部，用户每次都得重新往下翻）。
            UpdateCmSummary(!string.IsNullOrWhiteSpace(_cmSearchKeyword));
            SyncCmMasterCheck();
            ShowCmDetails();
            CmStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2634", "已") + action + " " + done + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2635", " 项")
                + (failures.Count > 0 ? "，" + failures.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2636", " 项失败：") + string.Join("；", failures) : "")
                + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2637", "，恢复记录已生成。右键菜单未立即变化时，请点上方「重启资源管理器」。");
            if (failures.Count > 0 && single) await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2638", "修改失败"), failures[0]);
        }
        finally
        {
            _cmToggleBusy = false;
        }
    }

    /// <summary>就地刷新指定条目的行内「显示」开关，不重建列表（滚动位置保持不变）。</summary>
    private void RefreshCmRowToggle(ContextMenuEntry entry)
    {
        if (CmList.ContainerFromItem(entry) is ListViewItem container
            && container.ContentTemplateRoot is FrameworkElement root
            && root.FindName("ToggleBtn") is Button btn)
        {
            ApplyCmRowToggleVisual(btn, entry);
        }
    }

    private async void CmEdit_Click(object sender, RoutedEventArgs e) => await ShowCmEditorDialog(CmList.SelectedItem as ContextMenuEntry);

    private async void CmAdd_Click(object sender, RoutedEventArgs e) => await ShowCmEditorDialog(null);

    private async Task ShowCmEditorDialog(ContextMenuEntry? existing)
    {
        var locationCombo = new ComboBox { Header = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2639", "作用位置"), Width = 320, HorizontalAlignment = HorizontalAlignment.Left };
        var keyNameBox = new TextBox { Header = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2640", "内部项名称"), Width = 320, HorizontalAlignment = HorizontalAlignment.Left };
        var displayNameBox = new TextBox { Header = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2641", "显示名称"), Width = 320, HorizontalAlignment = HorizontalAlignment.Left };
        var iconBox = new TextBox { Header = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2642", "图标"), Width = 320, HorizontalAlignment = HorizontalAlignment.Left, PlaceholderText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2643", "例如 notepad.exe,0（可留空）") };
        var commandBox = new TextBox { Header = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2644", "执行命令"), Width = 320, HorizontalAlignment = HorizontalAlignment.Left };
        var subCommandsBox = new TextBox { Header = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2645", "子菜单引用"), Width = 320, HorizontalAlignment = HorizontalAlignment.Left, PlaceholderText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2646", "CommandStore 项名称，多个用分号分隔（可留空）") };
        var helpText = new TextBlock
        {
            Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2647", "普通菜单填写执行命令；级联子菜单填写 CommandStore 项名称，多个名称用分号分隔。\n图标和子菜单均可留空。添加操作默认写入当前用户，不影响其他账户。"),
            FontSize = 12,
            Foreground = new SolidColorBrush(ThemeColors.DimText),
            TextWrapping = TextWrapping.Wrap
        };

        if (existing != null)
        {
            displayNameBox.Text = existing.Name;
            iconBox.Text = existing.Icon;
            commandBox.Text = existing.Command;
            subCommandsBox.Text = existing.SubCommands;
            int slash = existing.SubKey.LastIndexOf('\\');
            keyNameBox.Text = slash < 0 ? existing.SubKey : existing.SubKey.Substring(slash + 1);
            locationCombo.Items.Add(new LocationOption { Scene = existing.Scene, RootSubKey = slash < 0 ? existing.SubKey : existing.SubKey.Substring(0, slash) });
            locationCombo.SelectedIndex = 0;
            locationCombo.IsEnabled = false;
            keyNameBox.IsEnabled = false;
        }
        else
        {
            foreach (var scene in AllScenes()) locationCombo.Items.Add(new LocationOption { Scene = scene, RootSubKey = RootPathForScene(scene) });
            locationCombo.SelectedIndex = 0;
        }

        var panel = new StackPanel { Spacing = 8, Width = 340, Children = { locationCombo, keyNameBox, displayNameBox, iconBox, commandBox, subCommandsBox, helpText } };
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = existing == null ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2648", "添加右键菜单") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2649", "编辑右键菜单"),
            Content = new ScrollViewer { MaxHeight = 560, Content = panel },
            PrimaryButtonText = existing == null ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2650", "添加") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2651", "保存"),
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2652", "取消"),
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        if (locationCombo.SelectedItem is not LocationOption option) { await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2653", "请选择作用位置"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2654", "请选择作用位置。")); return; }
        if (string.IsNullOrWhiteSpace(displayNameBox.Text)) { await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2655", "请输入显示名称"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2656", "请输入显示名称。")); return; }
        if (string.IsNullOrWhiteSpace(commandBox.Text) && string.IsNullOrWhiteSpace(subCommandsBox.Text)) { await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2657", "请填写命令或子菜单"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2658", "执行命令和子菜单引用至少填写一项。")); return; }
        try
        {
            var mutation = new ContextMenuMutationService(_store);
            if (existing == null)
                mutation.Add(option.Scene, option.RootSubKey, keyNameBox.Text, displayNameBox.Text, iconBox.Text, commandBox.Text, subCommandsBox.Text);
            else
                mutation.Edit(existing, displayNameBox.Text, iconBox.Text, commandBox.Text, subCommandsBox.Text);
            RefreshContextMenus();
            CmStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2659", "已") + (existing == null ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2660", "添加：") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2661", "编辑：")) + displayNameBox.Text + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2662", "，恢复记录已生成。");
        }
        catch (Exception ex)
        {
            Logger.Error("保存右键菜单失败", ex);
            await ShowInfo(existing == null ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2663", "添加失败") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2664", "编辑失败"), ex.Message);
        }
    }

    private sealed class LocationOption
    {
        public string Scene { get; set; } = "";
        public string RootSubKey { get; set; } = "";
        public override string ToString() => Scene;
    }

    private static string[] AllScenes()
    {
        return new[] { "所有文件", "所有文件系统对象", "文件夹", "文件夹背景", "桌面背景", "磁盘", "文件夹对象", "快捷方式", "可执行文件", "未知文件", "命令仓库" };
    }

    private static string RootPathForScene(string scene)
    {
        return scene switch
        {
            "所有文件" => @"Software\Classes\*\shell",
            "所有文件系统对象" => @"Software\Classes\AllFilesystemObjects\shell",
            "文件夹" => @"Software\Classes\Directory\shell",
            "文件夹背景" => @"Software\Classes\Directory\Background\shell",
            "桌面背景" => @"Software\Classes\DesktopBackground\shell",
            "磁盘" => @"Software\Classes\Drive\shell",
            "文件夹对象" => @"Software\Classes\Folder\shell",
            "快捷方式" => @"Software\Classes\lnkfile\shell",
            "可执行文件" => @"Software\Classes\exefile\shell",
            "未知文件" => @"Software\Classes\Unknown\shell",
            "命令仓库" => @"Software\Microsoft\Windows\CurrentVersion\Explorer\CommandStore\shell",
            _ => @"Software\Classes\*\shell"
        };
    }

    private async void CmDelete_Click(object sender, RoutedEventArgs e)
    {
        var entry = CmList.SelectedItem as ContextMenuEntry;
        if (entry == null) return;
        if (entry.RequiresAdmin && !AdminUtil.IsAdministrator()) { await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2665", "需要管理员权限"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2666", "该项目属于所有用户范围，需要管理员权限。")); return; }
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2667", "删除右键菜单"),
            Content = new TextBlock { Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2668", "确定删除“") + entry.Name + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2669", "”？\n\n完整注册表结构会先进入恢复中心。"), TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2670", "删除"),
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2671", "取消"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        try
        {
            new ContextMenuMutationService(_store).Delete(entry);
            RefreshContextMenus();
            CmStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2672", "已删除：") + entry.Name + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2673", "，可在恢复中心还原。");
        }
        catch (Exception ex)
        {
            Logger.Error("删除右键菜单失败", ex);
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2674", "删除失败"), ex.Message);
        }
    }

    private void CmCopy_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(CmDetailsText.Text)) return;
        // 失败重试与诊断由 ClipboardService 统一负责（剪贴板被占用时不得崩溃）
        CmStatusText.Text = ClipboardService.TrySetText(CmDetailsText.Text, flush: true).Success
            ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2675", "详情已复制到剪贴板。")
            : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2676", "复制失败：剪贴板被其他程序占用，请稍后重试。");
    }

    private void CmLocation_Click(object sender, RoutedEventArgs e)
    {
        var entry = CmList.SelectedItem as ContextMenuEntry;
        if (entry == null) return;
        try
        {
            var copied = ClipboardService.TrySetText(entry.TechnicalLocation, flush: true).Success;
            Process.Start(new ProcessStartInfo { FileName = "regedit.exe", UseShellExecute = true });
            CmStatusText.Text = copied ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2677", "注册表位置已复制，并已打开注册表编辑器。") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2678", "位置复制失败，已打开注册表编辑器。");
        }
        catch { }
    }

    // ---------- 专用模块视图（对应原版 SpecialContextMenuForm） ----------

    private void InitSpecialView()
    {
        if (SpecialModuleCombo.Items.Count == 0)
        {
            foreach (var m in new[] { "全部模块", "新建菜单", "发送到菜单", "打开方式", "打开方式应用程序", "组件屏蔽" })
                SpecialModuleCombo.Items.Add(m);
            SpecialModuleCombo.SelectedIndex = 0;
        }
        RefreshSpecial();
    }

    private void SpecialModuleCombo_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplySpecialFilter();

    private void SpecialRefresh_Click(object sender, RoutedEventArgs e) => RefreshSpecial();

    private void RefreshSpecial()
    {
        if (!SpecialRefreshBtn.IsEnabled) return;
        SpecialRefreshBtn.IsEnabled = false;
        int generation = ++_specialRefreshGeneration;
        SpecialStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2679", "正在枚举专用模块……");
        Task.Run(() => new SpecialMenuInventoryService(_store).Enumerate())
            .ContinueWith(t =>
            {
                DispatcherQueue.TryEnqueue(() =>
                {
                    SpecialRefreshBtn.IsEnabled = true;
                    if (generation != _specialRefreshGeneration) return; // 已有更新的刷新，丢弃陈旧结果
                    if (t.IsFaulted)
                    {
                        Logger.Error("专用模块枚举失败", t.Exception);
                        SpecialStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2680", "枚举失败：") + (t.Exception?.GetBaseException().Message ?? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2681", "未知错误"));
                        return;
                    }
                    _specialEntries = t.Result?.Entries ?? [];
                    foreach (var entry in _specialEntries) { entry.SoftwareIcon = null; entry.SoftwareName = "正在识别…"; }
                    ApplySpecialFilter();
                    SoftwarePresentationQueue.Hydrate(DispatcherQueue, _specialEntries, () =>
                    {
                        if (generation == _specialRefreshGeneration) _ = ConvertMenuIconsAsync();
                    });
                    SpecialStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2682", "共发现 ") + _specialEntries.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2683", " 项；") + (t.Result?.Warnings?.Count ?? 0) + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2684", " 个位置未读取。");
                });
            }, TaskScheduler.Default);
    }

    private void ApplySpecialFilter()
    {
        bool searching = !string.IsNullOrWhiteSpace(_cmSearchKeyword);
        if (searching)
        {
            // 搜索模式：忽略模块下拉框，在全部专用模块里匹配
            _visibleSpecialEntries = _specialEntries.Where(e => RogueCleanerViewFilters.MatchesKeyword(e, _cmSearchKeyword)).ToList();
        }
        else
        {
            string selected = SpecialMenuDisplay.Key(Convert.ToString(SpecialModuleCombo.SelectedItem));
            _visibleSpecialEntries = _specialEntries.Where(e => selected == "全部模块" || e.Module == selected).ToList();
        }
        SpecialList.ItemsSource = null;
        SpecialList.ItemsSource = _visibleSpecialEntries;
        UpdateSpecialActions();
        UpdateCmSearchHint();
    }

    private void SpecialList_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateSpecialActions();

    /// <summary>「更多位置」批量写入进行中：阻止并发改写。</summary>
    private bool _specialToggleBusy;

    /// <summary>当前「更多位置」列表选中的项目。</summary>
    private List<SpecialMenuEntry> SelectedSpecialEntries()
    {
        var list = new List<SpecialMenuEntry>();
        if (SpecialList.SelectedItems == null) return list;
        foreach (object item in SpecialList.SelectedItems)
        {
            if (item is SpecialMenuEntry entry) list.Add(entry);
        }
        return list;
    }

    private void UpdateSpecialActions()
    {
        List<SpecialMenuEntry> selected = SelectedSpecialEntries();
        SpecialMenuEntry? entry = selected.Count == 1 ? selected[0] : null;
        SpecialEnableBtn.IsEnabled = selected.Any(e => !e.ReadOnly && !e.Enabled);
        SpecialDisableBtn.IsEnabled = selected.Any(e => !e.ReadOnly && e.Enabled);
        SpecialDeleteBtn.IsEnabled = entry != null && !entry.ReadOnly && entry.Module != "OpenWith 应用程序";
    }

    private async void SpecialEnable_Click(object sender, RoutedEventArgs e) => await SpecialToggle(SelectedSpecialEntries(), true);

    private async void SpecialDisable_Click(object sender, RoutedEventArgs e) => await SpecialToggle(SelectedSpecialEntries(), false);

    /// <summary>批量显示/隐藏「更多位置」模块项：一次确认后逐项写入并单独生成恢复记录，最后就地刷新列表。</summary>
    private async Task SpecialToggle(List<SpecialMenuEntry> selection, bool enabled)
    {
        if (selection.Count == 0 || _specialToggleBusy) return;
        bool single = selection.Count == 1;
        bool isAdmin = AdminUtil.IsAdministrator();
        var targets = new List<SpecialMenuEntry>();
        int readonlySkipped = 0, adminSkipped = 0;
        foreach (SpecialMenuEntry entry in selection)
        {
            if (entry.ReadOnly) { readonlySkipped++; continue; }
            if (entry.RequiresAdmin && !isAdmin) { adminSkipped++; continue; }
            if (entry.Enabled == enabled) continue;
            targets.Add(entry);
        }
        if (targets.Count == 0)
        {
            if (adminSkipped > 0) { await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2685", "需要管理员权限"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2686", "选中的项目属于所有用户范围，需要管理员权限。")); return; }
            SpecialStatusText.Text = readonlySkipped > 0
                ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2687", "选中的项目为只读，不能显示或隐藏。")
                : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2688", "选中的项目已经是") + (enabled ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2689", "显示") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2690", "隐藏")) + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2691", "状态。");
            return;
        }

        string action = enabled ? "启用" : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2692", "禁用");
        var skipNotes = new List<string>();
        if (readonlySkipped > 0) skipNotes.Add(readonlySkipped + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2693", " 项只读"));
        if (adminSkipped > 0) skipNotes.Add(adminSkipped + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2694", " 项需要管理员权限"));
        string skipText = skipNotes.Count > 0 ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2695", "\n\n将跳过：") + string.Join("、", skipNotes) + "。" : string.Empty;
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = single ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2696", "确认右键菜单操作") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2697", "批量") + action + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2698", "项目"),
            Content = new TextBlock
            {
                Text = single
                    ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2699", "将“") + targets[0].Name + "”" + action + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2700", "？\n\n工具会先保存原值，操作后可在恢复中心还原。")
                    : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2701", "将批量") + action + " " + targets.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2702", " 个项目？") + skipText
                        + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2703", "\n\n工具会为每一项单独保存原值，操作后可在恢复中心逐项还原。"),
                TextWrapping = TextWrapping.Wrap
            },
            PrimaryButtonText = single ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2704", "确定") : "全部" + action,
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2705", "取消"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

        _specialToggleBusy = true;
        try
        {
            var service = new SpecialContextMenuMutationService(_store);
            int done = 0;
            var failures = new List<string>();
            for (int i = 0; i < targets.Count; i++)
            {
                SpecialMenuEntry entry = targets[i];
                if (targets.Count > 1)
                    SpecialStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2706", "正在") + action + " " + (i + 1) + " / " + targets.Count + "：" + entry.Name + "…";
                try
                {
                    await Task.Run(() => service.SetEnabled(entry, enabled));
                    entry.Enabled = enabled;
                    entry.Status = enabled ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2707", "已启用") : "已禁用";
                    done++;
                }
                catch (Exception ex)
                {
                    Logger.Error("修改专用右键菜单失败", ex);
                    failures.Add(entry.Name + "：" + ex.Message);
                }
            }

            // 就地更新：重建当前模块的列表源刷出新状态，不重新枚举（滚动位置会回到顶部）。
            ApplySpecialFilter();
            SpecialStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2708", "已") + action + " " + done + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2709", " 项")
                + (failures.Count > 0 ? "，" + failures.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2710", " 项失败：") + string.Join("；", failures) : "")
                + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2711", "，恢复记录已生成。右键菜单未立即变化时，请点主视图上方「重启资源管理器」。");
            if (failures.Count > 0 && single) await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2712", "操作失败"), failures[0]);
        }
        finally
        {
            _specialToggleBusy = false;
        }
    }

    private async void SpecialDelete_Click(object sender, RoutedEventArgs e)
    {
        var entry = SpecialList.SelectedItem as SpecialMenuEntry;
        if (entry == null) return;
        if (entry.RequiresAdmin && !AdminUtil.IsAdministrator()) { await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2713", "需要管理员权限"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2714", "该项目属于所有用户范围，需要管理员权限。")); return; }
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2715", "删除专用菜单项"),
            Content = new TextBlock { Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2716", "删除“") + entry.Name + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2717", "”？操作前会备份。"), TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2718", "删除"),
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2719", "取消"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        try
        {
            new SpecialContextMenuMutationService(_store).Delete(entry);
            RefreshSpecial();
        }
        catch (Exception ex) { await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2720", "删除失败"), ex.Message); }
    }

    private async void SpecialAdd_Click(object sender, RoutedEventArgs e)
    {
        string selected = SpecialMenuDisplay.Key(Convert.ToString(SpecialModuleCombo.SelectedItem));
        if (selected == "全部模块" || selected == "OpenWith 应用程序")
        {
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2721", "请先选择模块"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2722", "请先选择新建菜单、发送到菜单、打开方式或组件屏蔽。"));
            return;
        }
        string firstLabel = selected.StartsWith("ShellNew") || selected.StartsWith("OpenWith") ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2723", "文件扩展名") : selected.StartsWith("SendTo") ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2724", "显示名称") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2725", "组件编号");
        string secondLabel = selected.StartsWith("ShellNew") ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2726", "模板文件（可空）") : selected.StartsWith("OpenWith") ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2727", "程序关联标识") : selected.StartsWith("SendTo") ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2728", "目标路径") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2729", "说明（可空）");
        var firstBox = new TextBox { Header = firstLabel, Width = 320, HorizontalAlignment = HorizontalAlignment.Left };
        var secondBox = new TextBox { Header = secondLabel, Width = 320, HorizontalAlignment = HorizontalAlignment.Left };
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2730", "添加 ") + SpecialMenuDisplay.Name(selected),
            Content = new StackPanel { Spacing = 8, Children = { firstBox, secondBox } },
            PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2731", "添加"),
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2732", "取消"),
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        if (string.IsNullOrWhiteSpace(firstBox.Text) || (!selected.StartsWith("ShellNew") && !selected.StartsWith("GUID") && string.IsNullOrWhiteSpace(secondBox.Text)))
        {
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2733", "请填写必填项"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2734", "请填写必填项。"));
            return;
        }
        try
        {
            var service = new SpecialContextMenuMutationService(_store);
            if (selected == "ShellNew 新建菜单") service.AddShellNew(firstBox.Text, secondBox.Text);
            else if (selected == "SendTo 发送到") service.AddSendTo(firstBox.Text, secondBox.Text);
            else if (selected == "OpenWith 打开方式") service.AddOpenWith(firstBox.Text, secondBox.Text);
            else service.AddBlockedGuid(firstBox.Text, secondBox.Text);
            RefreshSpecial();
        }
        catch (Exception ex) { await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2735", "添加失败"), ex.Message); }
    }

    // ---------- 高级兼容视图（对应原版 AdvancedContextMenuForm） ----------

    private void InitAdvancedView()
    {
        if (AdvancedModuleCombo.Items.Count == 0)
        {
            foreach (var m in new[] { "全部模块", "系统快捷菜单", "Windows 现代菜单", "IE 旧式菜单", "安全增强菜单" })
                AdvancedModuleCombo.Items.Add(m);
            AdvancedModuleCombo.SelectedIndex = 0;
        }
        RefreshAdvanced();
    }

    private void AdvancedModuleCombo_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyAdvancedFilter();

    private void AdvRefresh_Click(object sender, RoutedEventArgs e) => RefreshAdvanced();

    private void RefreshAdvanced()
    {
        if (!AdvRefreshBtn.IsEnabled) return;
        AdvRefreshBtn.IsEnabled = false;
        int generation = ++_advancedRefreshGeneration;
        AdvancedStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2736", "正在后台枚举高级菜单，不阻塞鼠标……");
        Task.Run(() => new AdvancedMenuInventoryService(_store).Enumerate())
            .ContinueWith(t =>
            {
                DispatcherQueue.TryEnqueue(() =>
                {
                    AdvRefreshBtn.IsEnabled = true;
                    if (generation != _advancedRefreshGeneration) return; // 已有更新的刷新，丢弃陈旧结果
                    if (t.IsFaulted)
                    {
                        Logger.Error("高级菜单枚举失败", t.Exception);
                        AdvancedStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2737", "枚举失败：") + (t.Exception?.GetBaseException().Message ?? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2738", "未知错误"));
                        return;
                    }
                    _advancedEntries = t.Result?.Entries ?? [];
                    foreach (var entry in _advancedEntries) { entry.SoftwareIcon = null; entry.SoftwareName = "正在识别…"; }
                    ApplyAdvancedFilter();
                    SoftwarePresentationQueue.Hydrate(DispatcherQueue, _advancedEntries, () =>
                    {
                        if (generation == _advancedRefreshGeneration) _ = ConvertMenuIconsAsync();
                    });
                    AdvancedStatusText.Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2739", "共发现 ") + _advancedEntries.Count + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2740", " 项；") + (t.Result?.Warnings?.Count ?? 0) + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2741", " 个位置已安全跳过。现代菜单仅列出应用包清单明确声明的文件资源管理器命令。");
                });
            }, TaskScheduler.Default);
    }

    private void ApplyAdvancedFilter()
    {
        bool searching = !string.IsNullOrWhiteSpace(_cmSearchKeyword);
        if (searching)
        {
            // 搜索模式：忽略模块下拉框，在全部高级模块里匹配
            _visibleAdvancedEntries = _advancedEntries.Where(e => RogueCleanerViewFilters.MatchesKeyword(e, _cmSearchKeyword)).ToList();
        }
        else
        {
            string selected = AdvancedMenuDisplay.Key(Convert.ToString(AdvancedModuleCombo.SelectedItem));
            _visibleAdvancedEntries = _advancedEntries.Where(e => selected == "全部模块" || e.Module == selected).ToList();
        }
        AdvancedList.ItemsSource = null;
        AdvancedList.ItemsSource = _visibleAdvancedEntries;
        UpdateAdvancedActions();
        UpdateCmSearchHint();
    }

    private void AdvancedList_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateAdvancedActions();

    private void UpdateAdvancedActions()
    {
        var entry = AdvancedList.SelectedItem as AdvancedMenuEntry;
        AdvEnableBtn.IsEnabled = entry != null && !entry.ReadOnly && !entry.Enabled;
        AdvDisableBtn.IsEnabled = entry != null && !entry.ReadOnly && entry.Enabled;
        AdvEditBtn.IsEnabled = entry != null && entry.Module == "IE 旧式菜单";
        AdvDeleteBtn.IsEnabled = entry != null && (entry.Module == "WinX 快捷菜单" || entry.Module == "IE 旧式菜单" || (entry.Module == "安全增强菜单" && entry.Enabled));
        AdvUpBtn.IsEnabled = AdvDownBtn.IsEnabled = entry != null && entry.Module == "WinX 快捷菜单" && entry.Enabled;
        string selected = AdvancedMenuDisplay.Key(Convert.ToString(AdvancedModuleCombo.SelectedItem));
        AdvAddBtn.IsEnabled = selected == "全部模块" || selected == "IE 旧式菜单";
    }

    private async void AdvEnable_Click(object sender, RoutedEventArgs e) => await AdvancedToggle(true);

    private async void AdvDisable_Click(object sender, RoutedEventArgs e) => await AdvancedToggle(false);

    private async Task AdvancedToggle(bool value)
    {
        var entry = AdvancedList.SelectedItem as AdvancedMenuEntry;
        if (entry == null) return;
        if (entry.RequiresAdmin && !AdminUtil.IsAdministrator()) { await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2742", "需要管理员权限"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2743", "该项目属于所有用户范围，需要管理员权限。")); return; }
        try
        {
            new AdvancedContextMenuMutationService(_store).SetEnabled(entry, value);
            RefreshAdvanced();
        }
        catch (Exception ex) { await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2744", "操作失败"), ex.Message); }
    }

    private async void AdvDelete_Click(object sender, RoutedEventArgs e)
    {
        var entry = AdvancedList.SelectedItem as AdvancedMenuEntry;
        if (entry == null) return;
        if (entry.RequiresAdmin && !AdminUtil.IsAdministrator()) { await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2745", "需要管理员权限"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2746", "该项目属于所有用户范围，需要管理员权限。")); return; }
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2747", "高级右键兼容"),
            Content = new TextBlock { Text = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2748", "删除“") + entry.Name + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2749", "”？操作前会完整备份。"), TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2750", "删除"),
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2751", "取消"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        try
        {
            new AdvancedContextMenuMutationService(_store).Delete(entry);
            RefreshAdvanced();
        }
        catch (Exception ex) { await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2752", "删除失败"), ex.Message); }
    }

    private async void AdvEdit_Click(object sender, RoutedEventArgs e)
    {
        var entry = AdvancedList.SelectedItem as AdvancedMenuEntry;
        if (entry != null && entry.Module == "IE 旧式菜单") await ShowIeEditorDialog(entry);
    }

    private async void AdvAdd_Click(object sender, RoutedEventArgs e) => await ShowIeEditorDialog(null);

    private async Task ShowIeEditorDialog(AdvancedMenuEntry? existing)
    {
        var nameBox = new TextBox { Header = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2753", "菜单名称"), Text = existing?.Name ?? "", Width = 320, HorizontalAlignment = HorizontalAlignment.Left };
        var urlBox = new TextBox { Header = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2754", "脚本或页面地址"), Text = existing?.Detail ?? "", Width = 320, HorizontalAlignment = HorizontalAlignment.Left };
        var contextsBox = new NumberBox { Header = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2755", "适用位置代码"), Minimum = 0, Maximum = int.MaxValue, Value = existing?.Contexts ?? 0, Width = 320, HorizontalAlignment = HorizontalAlignment.Left };
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = existing == null ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2756", "添加 IE 旧式菜单") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2757", "编辑 IE 旧式菜单"),
            Content = new StackPanel { Spacing = 8, Children = { nameBox, urlBox, contextsBox } },
            PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2758", "保存"),
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2759", "取消"),
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        if (string.IsNullOrWhiteSpace(nameBox.Text) || string.IsNullOrWhiteSpace(urlBox.Text))
        {
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2760", "名称和地址不能为空"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2761", "名称和地址不能为空。"));
            return;
        }
        try
        {
            new AdvancedContextMenuMutationService(_store).AddOrEditIe(existing, nameBox.Text, urlBox.Text, (int)contextsBox.Value);
            RefreshAdvanced();
        }
        catch (Exception ex) { await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2762", "保存失败"), ex.Message); }
    }

    private async void AdvUp_Click(object sender, RoutedEventArgs e) => await MoveWinX(-1);

    private async void AdvDown_Click(object sender, RoutedEventArgs e) => await MoveWinX(1);

    private async Task MoveWinX(int direction)
    {
        var entry = AdvancedList.SelectedItem as AdvancedMenuEntry;
        if (entry == null) return;
        if (entry.RequiresAdmin && !AdminUtil.IsAdministrator()) { await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2763", "需要管理员权限"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2764", "该项目属于所有用户范围，需要管理员权限。")); return; }
        try
        {
            new AdvancedContextMenuMutationService(_store).MoveWinX(entry, direction);
            RefreshAdvanced();
        }
        catch (Exception ex) { await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2765", "调整失败"), ex.Message); }
    }
    #endregion

    #region 恢复中心

    private void RefreshRecovery()
    {
        Task.Run(() => _cleaner.LoadBatches())
            .ContinueWith(t =>
            {
                DispatcherQueue.TryEnqueue(() =>
                {
                    try { _batches = t.IsFaulted ? [] : (t.Result ?? []); } catch { _batches = []; }
                    var prev = BatchList.SelectedItem;
                    BatchList.ItemsSource = null;
                    BatchList.ItemsSource = _batches;
                    if (prev is CleanupBatch batch && _batches.Any(b => b.Id == batch.Id)) BatchList.SelectedItem = batch;
                    else if (_batches.Count > 0) BatchList.SelectedIndex = 0;
                });
            }, TaskScheduler.Default);
    }

    private void BatchList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var batch = BatchList.SelectedItem as CleanupBatch;
        BatchItemsList.ItemsSource = batch?.Results ?? [];
        BatchItemsTitle.Text = batch is null ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2766", "恢复对象") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2767", "恢复对象 · ") + batch.CreatedAt + " · " + (batch.Results?.Count ?? 0) + TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2768", " 项");
        RecoveryRestoreBtn.IsEnabled = batch != null;
        RecoveryDeleteBtn.IsEnabled = batch != null;
    }

    private async void RecoveryRestore_Click(object sender, RoutedEventArgs e)
    {
        var batch = BatchList.SelectedItem as CleanupBatch;
        if (batch is null) return;
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2769", "确认恢复该批次？"),
            Content = new TextBlock { Text = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2770", "批次 {0}，共 {1} 项。\n\n将还原注册表项/值、文件、服务与计划任务到处理前的状态。", batch.CreatedAt, (batch.Results?.Count ?? 0)), TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2771", "恢复"),
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2772", "取消"),
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        try
        {
            var summary = await Task.Run(() => _cleaner.RestoreBatch(batch));
            var message = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2773", "成功恢复 {0} 项，失败 {1} 项。\n\n", summary.Succeeded, summary.Failed) + string.Join("\n", summary.Messages.Take(10).ToArray());
            if (summary.Failed > 0) message += TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2774", "\n\n失败的条目会保留在批次中，可稍后重试。");
            await ShowInfo(summary.AllSucceeded ? TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2775", "恢复完成") : TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2776", "部分恢复失败"), message);
            RefreshRecovery();
        }
        catch (Exception ex)
        {
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2777", "恢复失败"), ex.Message);
        }
    }

    private async void RecoveryDelete_Click(object sender, RoutedEventArgs e)
    {
        var batch = BatchList.SelectedItem as CleanupBatch;
        if (batch is null) return;
        long size = 0;
        try { size = _cleaner.GetBatchStorageBytes(batch); } catch { }
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2778", "确认删除该批次？"),
            Content = new TextBlock { Text = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2779", "将永久删除批次 {0} 的备份数据（{1}），删除后无法恢复。\n\n建议先确认其中项目已不需要还原。", batch.CreatedAt, (size > 0 ? FormatSize(size) : "无法计算大小")), TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2780", "永久删除"),
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2781", "取消"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        try
        {
            _cleaner.DeleteBatchRecord(batch);
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2782", "已删除"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2783", "批次备份已删除。"));
            RefreshRecovery();
        }
        catch (Exception ex)
        {
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2784", "删除失败"), ex.Message);
        }
    }

    private async void RecoveryPrune_Click(object sender, RoutedEventArgs e)
    {
        var old = _cleaner.FindOldBatchRecords(_batches, DateTime.Now, 20, 30);
        if (old.Count == 0)
        {
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2785", "清理旧记录"), TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2786", "没有超过 30 天且不在最近 20 批内的旧记录。"));
            return;
        }
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            Title = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2787", "清理旧记录"),
            Content = new TextBlock { Text = TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2788", "将删除 {0} 个旧批次（超过 30 天且不在最近 20 批内）。删除后无法恢复。", old.Count), TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2789", "清理"),
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2790", "取消"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        try
        {
            foreach (var batch in old) _cleaner.DeleteBatchRecord(batch);
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2791", "已清理"), TubaWinUi3.Services.LocalizationService.F("RogueCleanerPage_K2792", "已删除 {0} 个旧批次。", old.Count));
            RefreshRecovery();
        }
        catch (Exception ex)
        {
            await ShowInfo(TubaWinUi3.Services.LocalizationService.L("RogueCleanerPage_K2793", "清理失败"), ex.Message);
        }
    }

    private async void RecoveryRefresh_Click(object sender, RoutedEventArgs e) => RefreshRecovery();

    private static string FormatSize(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB" };
        double value = bytes;
        int unit = 0;
        while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
        return value.ToString(unit == 0 ? "0" : "0.0") + " " + units[unit];
    }

    #endregion

    #region 扫描进度

    private sealed class PageProgressSink : IProgressSink
    {
        private readonly DispatcherQueue _queue;
        private readonly Action<string> _onStage;
        private readonly Action<Finding> _onFinding;

        public PageProgressSink(DispatcherQueue queue, Action<string> onStage, Action<Finding> onFinding)
        {
            _queue = queue;
            _onStage = onStage;
            _onFinding = onFinding;
        }

        public void Stage(string text)
        {
            try { _queue.TryEnqueue(() => _onStage(text)); } catch { }
        }

        public void Finding(Finding finding)
        {
            try { _queue.TryEnqueue(() => _onFinding(finding)); } catch { }
        }
    }

    #endregion
}

#region 转换器

/// <summary>风险等级 → 徽章颜色（高红/中橙/低蓝/仅提示灰）。</summary>
public sealed class RiskToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var risk = value as string;
        var color = risk switch
        {
            "高" => ThemeColors.AccentRed,
            "中" => ThemeColors.AccentOrange,
            "低" => ThemeColors.AccentBlue,
            _ => ThemeColors.Neutral
        };
        return new SolidColorBrush(color);
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}

/// <summary>状态 → 徽章颜色。</summary>
public sealed class StatusToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var status = value as string;
        var color = status switch
        {
            "已处理" or "已启用" or "Restored" or "Done" => ThemeColors.AccentGreen,
            "失败" or "恢复失败" or "RestoreFailed" or "Failed" => ThemeColors.AccentRed,
            "已打开卸载窗口" or "Launched" => ThemeColors.AccentBlue,
            "已禁用" => ThemeColors.AccentOrange,
            "已白名单" => ThemeColors.AccentBlue,
            _ => ThemeColors.Neutral
        };
        return new SolidColorBrush(color);
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}

/// <summary>恢复状态 → 中文显示。</summary>
public sealed class StatusTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) => ChineseDisplayText.CleanupStatus(value as string);

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}

/// <summary>主动拦截动作 → 徽章颜色。</summary>
public sealed class ActionToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var action = value as string;
        var color = action switch
        {
            "Blocked" or "Reblocked" => ThemeColors.AccentRed,
            "Allowed" or "Unblocked" => ThemeColors.AccentGreen,
            "BlockedFailed" => ThemeColors.AccentOrange,
            _ => ThemeColors.Neutral
        };
        return new SolidColorBrush(color);
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}

/// <summary>字符串非空 → Visible。</summary>
public sealed class StringToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
        => string.IsNullOrWhiteSpace(value as string) ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}

/// <summary>bool → Visible。</summary>
#endregion
