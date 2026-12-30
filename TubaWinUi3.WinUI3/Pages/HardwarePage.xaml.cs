using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.UI.Xaml.Hosting;
using TubaWinUi3.Models;
using TubaWinUi3.Services;
using Windows.ApplicationModel.DataTransfer;

namespace TubaWinUi3.Pages;

public sealed partial class HardwarePage : Page, ILocalizablePage
{
    private DispatcherTimer? _uptimeTimer;
    private bool _animateUptimeClock;
    /// <summary>导航离开后为 false：后台 WMI 盘点、延迟动画与尺寸回调都必须停下来，
    /// 否则会在已卸载的视觉树上启动 Storyboard / TransformToVisual，触发 WinUI 未处理异常。</summary>
    private bool _pageAlive = true;
    private readonly List<DispatcherTimer> _delayedUiTimers = [];
    private bool _nicknameMode;
    private bool _isAnimatingNickname;
    private IReadOnlyList<HardwareInfoSection>? _currentSections;
    private readonly Dictionary<HardwareInfoItem, string> _originalValues = [];

    /// <summary>本次刷新里刚拿到真实值的行标签：只给这些行播数据填充动画，其余行静止落位。</summary>
    private readonly HashSet<string> _fillingLabels = [];
    /// <summary>上一帧每行显示的值：值没变就不重播动画，避免整张列表跟着闪。</summary>
    private readonly Dictionary<string, string> _shownValues = [];

    private static SvgImageSource? IntelLogo;
    private static SvgImageSource? AmdLogo;
    private static SvgImageSource? NvidiaLogo;
    private static SvgImageSource? AppleLogo;
    private static SvgImageSource? QualcommLogo;
    private static bool _logosLoaded;

    public HardwarePage()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        Loaded += HardwarePage_Loaded;
        Unloaded += HardwarePage_Unloaded;
        LoadBrandLogos();
        ApplyCardToolTips();
        ActualThemeChanged += (_, _) =>
        {
            if (!_pageAlive) return;
            ApplySceneBackground();
            if (_sceneReady)
                _scene?.Post(System.Text.Json.JsonSerializer.Serialize(
                    new { type = "theme", dark = ActualTheme == ElementTheme.Dark }));
            DrawHardwareConnectors();
        };
    }

    private void OnSettingChanged(string key)
    {
        if (!_pageAlive) return;
        if (key == "FastModeEnabled")
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                if (!_pageAlive) return;
                _animateUptimeClock = CanAnimateUptimeClock();
                UpdateUptime(true);
            });
            return;
        }
        if (key == "HardwareDiagramStyle")
        {
            DispatcherQueue.TryEnqueue(ApplyHardwareStyle);
            return;
        }
        if (key == "UseCpuzDataSource" || key == "HardwareFitScreen" || key == "HardwareMultiDeviceNewLine")
        {
            if (key == "HardwareFitScreen")
                _currentLayoutFitScreen = null;
            _ = LoadHardwareInfoAsync(forceRefresh: true);
        }
    }

    private static void LoadBrandLogos()
    {
        if (_logosLoaded) return;
        _logosLoaded = true;

        var brandsDir = Path.Combine(AppContext.BaseDirectory, "Assets", "Brands");
        IntelLogo = LoadSvg(Path.Combine(brandsDir, "intel.svg"));
        AmdLogo = LoadSvg(Path.Combine(brandsDir, "amd.svg"));
        NvidiaLogo = LoadSvg(Path.Combine(brandsDir, "nvidia.svg"));
        AppleLogo = LoadSvg(Path.Combine(brandsDir, "apple.svg"));
        QualcommLogo = LoadSvg(Path.Combine(brandsDir, "qualcomm.svg"));
    }

    private static SvgImageSource? LoadSvg(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            var uri = new Uri($"ms-appx:///Assets/Brands/{Path.GetFileName(path)}");
            return new SvgImageSource(uri);
        }
        catch { return null; }
    }

    private static SvgImageSource? GetBrandLogo(string? brandKey) => brandKey?.ToLowerInvariant() switch
    {
        "intel" => IntelLogo,
        "amd" => AmdLogo,
        "nvidia" => NvidiaLogo,
        "apple" => AppleLogo,
        "qualcomm" => QualcommLogo,
        _ => null
    };

    private void HardwarePage_Loaded(object sender, RoutedEventArgs e)
    {
        _pageAlive = true;
        // Loaded/OnNavigatedTo 由 XAML 直接调用：异常穿透 ABI 边界会变成
        // stowed exception（0xc000027b）直接终止进程，因此就地兜住。
        UiGuard.Run("硬件信息页初始化", () =>
        {
            AppSettings.SettingChanged -= OnSettingChanged;
            AppSettings.SettingChanged += OnSettingChanged;
            ApplyHardwareStyle();
            StartUptimeTimer();
        });
    }

    private void StartUptimeTimer()
    {
        _animateUptimeClock = CanAnimateUptimeClock();
        UpdateUptime(true);
        if (_uptimeTimer is not null) return;
        _uptimeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _uptimeTimer.Tick += (_, _) =>
        {
            if (!_pageAlive) return;
            UpdateUptime();
        };
        _uptimeTimer.Start();
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _pageAlive = true;
        StopDelayedUiActions();
        _isAnimatingNickname = false;
        StartUptimeTimer();
        // WMI 盘点在首次打开本页时后台执行（LoadAsync 自带缓存与并发合并，页面显示 loading）
        _ = LoadHardwareInfoAsync();
    }

    protected override void OnNavigatedFrom(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        _pageAlive = false;
        StopDelayedUiActions();
        _isAnimatingNickname = false;
        SuspendHardwareScene();
        _uptimeTimer?.Stop();
        _uptimeTimer = null;
    }

    private void HardwarePage_Unloaded(object sender, RoutedEventArgs e)
    {
        _pageAlive = false;
        StopDelayedUiActions();
        ReleaseHardwareScene();
        _uptimeTimer?.Stop();
        _uptimeTimer = null;
        AppSettings.SettingChanged -= OnSettingChanged;
    }

    /// <summary>
    /// 页面级延迟动画的唯一入口：定时器统一登记，导航离开 / 卸载时能一次性停掉。
    /// 返回值供少量需要单独 Stop 的状态栏定时器使用；页面已销毁时返回 null。
    /// </summary>
    private DispatcherTimer? ScheduleUiAction(TimeSpan delay, Action action)
    {
        if (!_pageAlive) return null;

        var timer = new DispatcherTimer { Interval = delay };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            _delayedUiTimers.Remove(timer);
            if (!_pageAlive) return;
            try
            {
                action();
            }
            catch (Exception ex)
            {
                // 动画是装饰性的：单帧失败不应升级成 UI 线程未处理异常。
                Debug.WriteLine($"[Hardware] 延迟动画失败: {ex.Message}");
            }
        };
        _delayedUiTimers.Add(timer);
        timer.Start();
        return timer;
    }

    private void StopDelayedUiActions()
    {
        foreach (var timer in _delayedUiTimers)
            timer.Stop();
        _delayedUiTimers.Clear();
    }

    private static bool CanAnimateUptimeClock()
    {
        if (FastModeService.IsFastModeEnabled()) return false;
        try { return new Windows.UI.ViewManagement.UISettings().AnimationsEnabled; }
        catch { return false; }
    }

    private void UpdateUptime(bool forceClockUpdate = false)
    {
        var uptime = TimeSpan.FromMilliseconds(Environment.TickCount64);
        UptimeText.Text = string.Format(LocalizationService.L("Hw_UptimeFormat", "{0}天{1}小时{2}分钟{3}秒"), uptime.Days, uptime.Hours, uptime.Minutes, uptime.Seconds);
        SettingsStyleUptime.Text = LocalizationService.L("Hw_UptimeCard.Text", "运行时间") + " · " + UptimeText.Text;
        if (_animateUptimeClock || forceClockUpdate)
        {
            UptimeSecondHand.Angle = uptime.Seconds * 6;
            UptimeMinuteHand.Angle = (uptime.Minutes + uptime.Seconds / 60d) * 6;
            UptimeHourHand.Angle = ((uptime.Hours % 12) + uptime.Minutes / 60d) * 30;
        }
    }

    /// <summary>语言切换后刷新卡片提示与详情列表（卡片 ToolTip 是附加属性，不能走 Uid）。</summary>
    public void ApplyLocalization()
    {
        ApplyGeneratedLocalization();
        if (!_pageAlive) return;
        ApplyCardToolTips();
        if (_currentSections is not null)
            ApplySections(_currentSections);
    }

    private void ApplyCardToolTips()
    {
        var hint = LocalizationService.L("Hw_CopyHint", "点击复制");
        ToolTipService.SetToolTip(Card1, hint);
        ToolTipService.SetToolTip(Card2, hint);
        ToolTipService.SetToolTip(Card3, hint);
    }
    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        _ = LoadHardwareInfoAsync(forceRefresh: true);
    }

    private void DetailButton_Click(object sender, RoutedEventArgs e)
    {
        // 「详细信息」= 与 TaskPeek 同一套界面的独立窗口（本进程内创建，
        // 不是再启动一个 TaskPeek.exe）。窗口里就是 TaskPeek 的导航、概览、
        // 表格铺满与性能图拉伸，并且这个窗口同样可以被任务管理器接管。
        HardwareDetailPage.ShowDetachedWindow();
    }

    private void TitleText_Tapped(object sender, TappedRoutedEventArgs e)
    {
        _ = ToggleNicknameWithAnimationAsync();
    }

    private async Task ToggleNicknameWithAnimationAsync()
    {
        if (!_pageAlive || _currentSections is null || _isAnimatingNickname) return;
        _isAnimatingNickname = true;
        _nicknameMode = !_nicknameMode;

        var details = _currentSections[2].Items;

        foreach (var item in details)
        {
            if (!_originalValues.ContainsKey(item))
                _originalValues[item] = item.Value;
            if (item.NicknameValue is null)
                item.NicknameValue = BrandNicknameService.ApplyNickname(_originalValues[item]);
        }

        var summary = _currentSections[0].Items;
        var modelItem = summary.FirstOrDefault(i => i.Label == "设备型号");
        if (modelItem is not null)
        {
            if (!_originalValues.ContainsKey(modelItem))
                _originalValues[modelItem] = modelItem.Value;
            if (modelItem.NicknameValue is null)
                modelItem.NicknameValue = BrandNicknameService.ApplyNickname(_originalValues[modelItem]);
        }

        var valueTexts = new List<TextBlock>();
        for (int i = 0; i < DetailsRepeater.ItemsSourceView.Count; i++)
        {
            if (DetailsRepeater.TryGetElement(i) is Grid row)
            {
                var vt = FindChildByName<TextBlock>(row, "ValueText");
                if (vt is not null)
                    valueTexts.Add(vt);
            }
        }

        var eraseDuration = 180;
        var writeDuration = 250;
        var stagger = 40;

        foreach (var vt in valueTexts)
        {
            var sb = new Storyboard();
            var anim = new DoubleAnimation
            {
                To = 0,
                Duration = TimeSpan.FromMilliseconds(eraseDuration),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };
            Storyboard.SetTarget(anim, vt);
            Storyboard.SetTargetProperty(anim, "(UIElement.RenderTransform).(ScaleTransform.ScaleY)");
            sb.Children.Add(anim);
            sb.Begin();
        }

        if (valueTexts.Count > 0)
            await Task.Delay(eraseDuration + 20);

        if (!_pageAlive) return;

        for (int i = 0; i < valueTexts.Count && i < details.Count; i++)
        {
            var newText = _nicknameMode ? details[i].NicknameValue! : _originalValues[details[i]];
            valueTexts[i].Text = newText;
            details[i].Value = newText;
        }

        if (modelItem is not null)
            ModelText.Text = _nicknameMode ? modelItem.NicknameValue! : _originalValues[modelItem];

        for (int i = 0; i < valueTexts.Count; i++)
        {
            var vt = valueTexts[i];
            ScheduleUiAction(TimeSpan.FromMilliseconds(i * stagger), () =>
            {
                var sb = new Storyboard();
                var anim = new DoubleAnimation
                {
                    From = 0,
                    To = 1,
                    Duration = TimeSpan.FromMilliseconds(writeDuration),
                    EasingFunction = new BackEase { Amplitude = 0.3, EasingMode = EasingMode.EaseOut }
                };
                Storyboard.SetTarget(anim, vt);
                Storyboard.SetTargetProperty(anim, "(UIElement.RenderTransform).(ScaleTransform.ScaleY)");
                sb.Children.Add(anim);
                sb.Begin();
            });
        }

        var totalWriteTime = valueTexts.Count * stagger + writeDuration;
        await Task.Delay(totalWriteTime);

        _isAnimatingNickname = false;
        if (!_pageAlive) return;

        ShowStatusBar(
            _nicknameMode ? LocalizationService.L("Hw_NicknameModeOn", "彩蛋模式") : LocalizationService.L("Hw_NicknameModeOff", "正常模式"),
            _nicknameMode ? LocalizationService.L("Hw_NicknameOnHint", "品牌戏称已开启，点击标题恢复") : LocalizationService.L("Hw_NicknameOffHint", "品牌戏称已关闭"),
            _nicknameMode ? InfoBarSeverity.Informational : InfoBarSeverity.Success);
    }

    private void Card_PointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (FastModeService.IsFastModeEnabled()) return;
        if (sender is not Border { RenderTransform: ScaleTransform transform }) return;
        var sb = new Storyboard();
        var scaleX = new DoubleAnimation { To = 1.02, Duration = TimeSpan.FromMilliseconds(120), EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
        var scaleY = new DoubleAnimation { To = 1.02, Duration = TimeSpan.FromMilliseconds(120), EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
        Storyboard.SetTarget(scaleX, transform);
        Storyboard.SetTarget(scaleY, transform);
        Storyboard.SetTargetProperty(scaleX, nameof(ScaleTransform.ScaleX));
        Storyboard.SetTargetProperty(scaleY, nameof(ScaleTransform.ScaleY));
        sb.Children.Add(scaleX);
        sb.Children.Add(scaleY);
        sb.Begin();
    }

    private void Card_PointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (FastModeService.IsFastModeEnabled()) return;
        if (sender is not Border { RenderTransform: ScaleTransform transform }) return;
        var sb = new Storyboard();
        var scaleX = new DoubleAnimation { To = 1.0, Duration = TimeSpan.FromMilliseconds(180), EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
        var scaleY = new DoubleAnimation { To = 1.0, Duration = TimeSpan.FromMilliseconds(180), EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
        Storyboard.SetTarget(scaleX, transform);
        Storyboard.SetTarget(scaleY, transform);
        Storyboard.SetTargetProperty(scaleX, nameof(ScaleTransform.ScaleX));
        Storyboard.SetTargetProperty(scaleY, nameof(ScaleTransform.ScaleY));
        sb.Children.Add(scaleX);
        sb.Children.Add(scaleY);
        sb.Begin();
    }

    /// <summary>当前这轮加载的序号：刷新与逐项补齐的快照可能交错到达，旧一轮的回调必须丢弃。</summary>
    private int _loadGeneration;

    /// <summary>已展示的详情行数。详情项只增不减，晚到的旧帧行数更少，直接丢弃避免列表回退。</summary>
    private int _appliedDetailRows;

    private async Task LoadHardwareInfoAsync(bool forceRefresh = false)
    {
        if (!_pageAlive) return;
        var generation = ++_loadGeneration;
        _appliedDetailRows = 0;
        if (forceRefresh)
        {
            _hardwareFocusData = null;
            _hardwareFocusForceRefresh = true;
            // 主动刷新时清空已展示值：这样一轮刷新也是「逐行填进来」，而不是整块文本替换。
            _shownValues.Clear();
        }

        SetLoading(true);

        // 「先展开，再填充」：首帧之前就把骨架铺满（三个分区 + 全部详情行都在最终位置），
        // 之后每一帧只是往已有的行里填值，版面不会从空长到满、也不会反复伸缩。
        if (_currentSections is null)
        {
            ApplySections(HardwareInfoService.BuildSkeletonSections());
            SetLoading(false);
        }

        // 不再有整页入场/退场动画：内容一帧就位，唯一的动效是每行数据的填充。
        var dispatcher = DispatcherQueue;

        void ShowSections(IReadOnlyList<HardwareInfoSection> sections, bool isFinal)
        {
            if (!_pageAlive || generation != _loadGeneration) return;
            // 3D 全景按整页重排标注与聚焦，逐帧刷新会打断正在进行的旋转/选中：
            // 该视图只在整份数据就绪时刷新一次。经典视图才享受「先到先显示」。
            if (UseSettingsStyle && !isFinal) return;
            // 多个详情项可能同时完成，后到的旧帧行数更少：丢弃它，别让列表倒回去。
            var loadedRows = sections[2].Items.Count(item => !item.IsPending);
            if (!isFinal && loadedRows < _appliedDetailRows) return;
            _appliedDetailRows = loadedRows;

            // 这是逐项补齐的帧回调，跑在 UI 线程上：一帧渲染出错会直接升级成
            // 全局未处理异常（进程崩溃）。单帧失败只丢掉这一帧，下一帧照常补齐。
            try
            {
                ApplySections(sections);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Hardware] 详情帧渲染失败: {ex.Message}");
                return;
            }

            // 内容已经出来，转圈会挡住卡片；未完成的慢项作为占位行留在列表末尾继续补齐。
            SetLoading(false);
        }

        try
        {
            var sections = await HardwareInfoService.LoadForDisplayAsync(forceRefresh, snapshot =>
                dispatcher.TryEnqueue(() => ShowSections(snapshot, isFinal: false)));

            // 冷启动时 WMI 盘点可能耗时数秒；用户可能已经点了「详细信息」。
            // 这时绝不能在已卸载的页面上重排布局或启动动画。
            if (!_pageAlive || generation != _loadGeneration) return;

            ShowSections(sections, isFinal: true);

            var useCpuz = AppSettings.GetBool("UseCpuzDataSource", false);
            HardwareSourceText.Text = TubaWinUi3.Services.LocalizationService.F("HardwarePage_K1567", "数据来源：{0} / LibreHardwareMonitor · 系统查询时间：{1:f}。温度为本次刷新读数；共享显存为上限。", (useCpuz && CpuzInfoService.CachedInfo is not null ? "WMI / DXGI，CPU-Z 补充" : "WMI / DXGI"), HardwareInfoService.LastCapturedAt);
            UpdateDiagramSource();
            StatusBar.IsOpen = false;
        }
        catch (Exception ex)
        {
            if (!_pageAlive || generation != _loadGeneration) return;
            // 整份盘点失败：卡片与列表都退化为「读取失败」，而不是留一半数据或直接闪退。
            ShowLoadFailure(ex);
        }
        finally
        {
            if (_pageAlive && generation == _loadGeneration) SetLoading(false);
        }
    }

    /// <summary>整份盘点失败时的收尾：所有位置都写明「读取失败」，并在状态栏给出原因。</summary>
    private void ShowLoadFailure(Exception ex)
    {
        var failed = LocalizationService.L("Hw_ReadFailedValue", "读取失败");
        try
        {
            ModelText.Text = failed;
            SystemText.Text = failed;
            UpdateUptime(true);
            DetailsRepeater.ItemsSource = new[]
            {
                new HardwareInfoItem { Label = LocalizationService.L("Hw_DetailsHeader.Text", "详细信息"), Value = failed }
            };
        }
        catch (Exception renderEx)
        {
            Debug.WriteLine($"[Hardware] 读取失败提示渲染失败: {renderEx.Message}");
        }

        ShowStatusBar(LocalizationService.L("Hw_LoadFailed", "硬件信息读取失败"), ex.Message, InfoBarSeverity.Error);
    }

    /// <summary>
    /// 渲染一帧硬件信息。没有整页动画：页面元素保持静止，只有本帧真正拿到新值的行播填充动画。
    /// </summary>
    private void ApplySections(IReadOnlyList<HardwareInfoSection> sections)
    {
        if (!_pageAlive) return;
        // 整页重排（布局结构切换 + 详情列表重建）都在这里：任何一步失败都不能
        // 抛回 Snapshot 回调 / 主题切换这类 ABI 边界，否则进程直接终止。
        UiGuard.Run("硬件信息页渲染", () => ApplySectionsCore(sections));
    }

    private void ApplySectionsCore(IReadOnlyList<HardwareInfoSection> sections)
    {
        UpdateLayoutStructure();

        _currentSections = sections;
        _nicknameMode = false;
        _originalValues.Clear();

        var summary = sections[0].Items;
        var system = sections[1].Items;
        var details = sections[2].Items;

        // 仍在采集的行：服务层只给占位标记，文案由界面按当前语言补齐。
        // 占位行不算「填充」——它们只是骨架，拿到真值的那一帧才播动画。
        _fillingLabels.Clear();
        var pendingText = LocalizationService.L("Hw_ReadingPending", "正在读取…");
        foreach (var item in details)
        {
            if (item.IsPending)
            {
                item.Value = pendingText;
                continue;
            }
            // 采集失败的行按当前语言显示失败文案（服务层只给标记，值仍是中文数据值）。
            if (item.IsFailed)
                item.Value = LocalizationService.L("Hw_ReadFailedValue", "读取失败");
            if (!_shownValues.TryGetValue(item.Label, out var shown) ||
                !string.Equals(shown, item.Value, StringComparison.Ordinal))
                _fillingLabels.Add(item.Label);
            _shownValues[item.Label] = item.Value;
        }

        SetCardText(ModelText, SummaryValue(summary, "设备型号", pendingText));
        SetCardText(SystemText, SummaryValue(system, "系统", pendingText));
        UpdateUptime();
        DetailsRepeater.ItemsSource = null;
        DetailsRepeater.ItemsSource = details;
        ApplyHardwareStyle();

        CpuzBadge.Visibility = details.Any(it => it.IsVerified)
            ? Visibility.Visible
            : Visibility.Collapsed;

        // 页面元素保持静止：整页入场/退场动画已移除，唯一的动效由每行的数据填充提供。
    }

    private void DetailRowGrid_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is Grid g && g.ColumnDefinitions.Count > 0)
        {
            bool zhUi = LocalizationService.CurrentLanguage.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
            g.ColumnDefinitions[0].Width = new GridLength(zhUi ? 90 : 152);
        }
    }

    /// <summary>摘要/系统分区的取值：仍在采集时显示「正在读取…」，避免骨架里出现「未知」。</summary>
    private static string SummaryValue(IReadOnlyList<HardwareInfoItem> items, string label, string pendingText)
    {
        var item = items.FirstOrDefault(candidate => candidate.Label == label);
        if (item is null) return LocalizationService.L("Hw_Unknown", "未知");
        return item.IsPending ? pendingText : LocalizationService.TranslateHardwareValue(item.Value);
    }

    /// <summary>指标卡文字：值变了就地换新值，并播一次「填进来」的动画（空 → 正在读取… 也算一次填充）。</summary>
    private void SetCardText(TextBlock target, string value)
    {
        if (string.Equals(target.Text, value, StringComparison.Ordinal)) return;
        var animate = !string.IsNullOrEmpty(target.Text) && !FastModeService.IsFastModeEnabled();
        target.Text = value;
        if (animate) PlayTextFill(target);
    }

    /// <summary>指标卡数值的填充动画：淡入 + 轻微上浮。</summary>
    private static void PlayTextFill(TextBlock target)
    {
        try
        {
            ElementCompositionPreview.SetIsTranslationEnabled(target, true);
            var visual = ElementCompositionPreview.GetElementVisual(target);
            visual.StopAnimation("Opacity");
            visual.StopAnimation("Translation");
            // 基值保持可见：动画被下一次刷新打断时不能留下透明的文字。
            visual.Opacity = 1;
            target.Opacity = 1;

            var compositor = visual.Compositor;
            var ease = compositor.CreateCubicBezierEasingFunction(new Vector2(0.16f, 1f), new Vector2(0.3f, 1f));

            var fade = compositor.CreateScalarKeyFrameAnimation();
            fade.InsertKeyFrame(0f, 0f);
            fade.InsertKeyFrame(1f, 1f, ease);
            fade.Duration = TimeSpan.FromMilliseconds(220);
            visual.StartAnimation("Opacity", fade);

            var rise = compositor.CreateVector3KeyFrameAnimation();
            rise.InsertKeyFrame(0f, new Vector3(0f, 8f, 0f));
            rise.InsertKeyFrame(1f, Vector3.Zero, ease);
            rise.Duration = TimeSpan.FromMilliseconds(320);
            visual.StartAnimation("Translation", rise);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Hardware] 指标卡填充动画失败: {ex.Message}");
            target.Opacity = 1;
        }
    }

    private bool _hardwareInfoLoading;

    private void SetLoading(bool isLoading)
    {
        _hardwareInfoLoading = isLoading;
        if (!_pageAlive) return;
        var showIndicator = isLoading && !UseSettingsStyle;
        LoadingRing.IsActive = showIndicator;
        LoadingRing.Visibility = showIndicator ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Card1_Tapped(object sender, TappedRoutedEventArgs e) => TryCopyToClipboard(ModelText.Text);
    private void Card2_Tapped(object sender, TappedRoutedEventArgs e) => TryCopyToClipboard(SystemText.Text);
    private void Card3_Tapped(object sender, TappedRoutedEventArgs e) => TryCopyToClipboard(UptimeText.Text);

    private void DetailItem_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
    }

    private void DetailItem_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe) return;
        if (fe.DataContext is not HardwareInfoItem item) return;
        TryCopyToClipboard(item.Value);
    }

    /// <summary>
    /// 复制并给出反馈。剪贴板被占用是瞬时状态，失败重试由 ClipboardService 负责；
    /// 这里只负责把最终结果翻译成用户能看懂的状态栏提示（失败也不抛，避免闪退）。
    /// </summary>
    private bool TryCopyToClipboard(string text)
    {
        var result = ClipboardService.TrySetText(text);
        if (result.Success)
        {
            ShowCopyToast(text);
            return true;
        }

        ShowStatusBar(
            LocalizationService.L("Hw_CopyFailed", "复制失败"),
            LocalizationService.L("Hw_CopyBusyRetry", "复制失败：剪贴板被其他程序占用，请稍后重试"),
            InfoBarSeverity.Warning);
        return false;
    }

    private DispatcherTimer? _statusBarTimer;

    private void ShowCopyToast(string text)
    {
        if (!_pageAlive) return;
        StatusBar.Title = LocalizationService.L("Hw_Copied", "已复制");
        StatusBar.Message = text.Length > 80 ? text[..80] + "…" : text;
        StatusBar.Severity = InfoBarSeverity.Success;
        StatusBar.IsOpen = true;

        _statusBarTimer?.Stop();
        _statusBarTimer = ScheduleUiAction(TimeSpan.FromSeconds(5), () => StatusBar.IsOpen = false);
    }

    private void DetailsRepeater_ElementPrepared(ItemsRepeater sender, ItemsRepeaterElementPreparedEventArgs args)
    {
        if (args.Index < 0 || args.Element is not Grid el) return;

        if (!_pageAlive)
        {
            ResetRowVisual(el, dimmed: false);
            return;
        }

        if (args.Index % 2 == 1)
        {
            var brush = App.Current.Resources.TryGetValue("SubtleFillColorSecondaryBrush", out var b) ? b : null;
            if (brush is not null) el.Background = (Microsoft.UI.Xaml.Media.Brush)brush;
        }
        else
        {
            // 元素会被回收复用，偶数行必须清掉上一行留下的条纹底色。
            el.Background = null;
        }

        HardwareInfoItem? row = null;
        if (DetailsRepeater.ItemsSource is IReadOnlyList<HardwareInfoItem> items && args.Index < items.Count)
        {
            row = items[args.Index];

            // 功能图标在标签内部；品牌标志仍只更新行末的专用 Image。
            var logoImage = el.Children.OfType<Microsoft.UI.Xaml.Controls.Image>().FirstOrDefault(image => image.Name == "HardwareBrandLogo");
            if (logoImage is not null)
            {
                var showLogo = AppSettings.GetBool("ShowBrandLogo", true);
                if (showLogo && !string.IsNullOrEmpty(row.BrandKey))
                {
                    var logo = GetBrandLogo(row.BrandKey);
                    if (logo is not null)
                    {
                        logoImage.Source = logo;
                        logoImage.Visibility = Visibility.Visible;
                    }
                    else
                    {
                        logoImage.Visibility = Visibility.Collapsed;
                    }
                }
                else
                {
                    logoImage.Visibility = Visibility.Collapsed;
                }
            }
        }

        // 数据填充动画：这一帧真正拿到新值的行点亮；还没拿到的行保持骨架的弱化状态。
        if (row is not null && _fillingLabels.Contains(row.Label) && !FastModeService.IsFastModeEnabled())
            PlayRowFill(el, (int)args.Index);
        else
            ResetRowVisual(el, row?.IsPending == true);
    }

    /// <summary>
    /// 这一行刚拿到真实值：内容淡入 + 轻微上浮 + 一道柔和的高光衬底淡出（约 650ms）。
    /// 同一帧里到手多行时按行号错开 24ms（最多 5 档），读起来像数据一行行落位。
    /// </summary>
    private static void PlayRowFill(Grid row, int index)
    {
        var stagger = Math.Min(Math.Max(index, 0), 5) * 24;
        const double fadeMs = 220;
        const double riseMs = 340;
        var fadeTotal = stagger + fadeMs;
        var riseTotal = stagger + riseMs;
        try
        {
            ElementCompositionPreview.SetIsTranslationEnabled(row, true);
            var visual = ElementCompositionPreview.GetElementVisual(row);
            visual.StopAnimation("Opacity");
            visual.StopAnimation("Translation");
            // 合成层的基值必须始终是「行静止时可见」：动画被中断（元素回收复用、下一次
            // 刷新重置）时会回落到基值，基值若被写成 0，这一行就永久透明、只剩布局高度，
            // 看上去就是行间凭空多出一大片空白，而且每次刷新都会累积更多行。
            visual.Opacity = 1;
            row.Opacity = 1;

            var compositor = visual.Compositor;
            var ease = compositor.CreateCubicBezierEasingFunction(new Vector2(0.16f, 1f), new Vector2(0.3f, 1f));

            // 错开时间写进关键帧，而不是用 DelayTime：DelayTime 期间显示的是基值，
            // 那样会先整行闪一下再淡入。
            var fade = compositor.CreateScalarKeyFrameAnimation();
            fade.InsertKeyFrame(0f, 0f);
            if (stagger > 0) fade.InsertKeyFrame((float)(stagger / fadeTotal), 0f);
            fade.InsertKeyFrame(1f, 1f, ease);
            fade.Duration = TimeSpan.FromMilliseconds(fadeTotal);
            visual.StartAnimation("Opacity", fade);

            var slide = compositor.CreateVector3KeyFrameAnimation();
            slide.InsertKeyFrame(0f, new Vector3(0f, 10f, 0f));
            if (stagger > 0) slide.InsertKeyFrame((float)(stagger / riseTotal), new Vector3(0f, 10f, 0f));
            slide.InsertKeyFrame(1f, Vector3.Zero, ease);
            slide.Duration = TimeSpan.FromMilliseconds(riseTotal);
            visual.StartAnimation("Translation", slide);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Hardware] 数据填充动画失败: {ex.Message}");
            ResetRowVisual(row, dimmed: false);
            return;
        }

        // 高光衬底：一层很淡的底色从有到无，像数据刚落进这一行。
        if (FindChildByName<Border>(row, "FillFlash") is { } flash)
        {
            flash.Opacity = 0;
            var sb = new Storyboard { BeginTime = TimeSpan.FromMilliseconds(stagger) };
            var wash = new DoubleAnimation
            {
                From = 0.55,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(650),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(wash, flash);
            Storyboard.SetTargetProperty(wash, "Opacity");
            sb.Children.Add(wash);
            sb.Begin();
        }
    }

    /// <summary>把行恢复成静止状态（元素回收复用后必须清掉上一行残留的动画与位移）。</summary>
    private static void ResetRowVisual(Grid row, bool dimmed)
    {
        // 还在采集的行整体压暗一点：骨架在位、内容待填。
        var target = dimmed ? 0.62 : 1;
        try
        {
            var visual = ElementCompositionPreview.GetElementVisual(row);
            visual.StopAnimation("Opacity");
            visual.StopAnimation("Translation");
            visual.Properties.InsertVector3("Translation", Vector3.Zero);
            // StopAnimation 会让不透明度回落到合成层基值，而基值在动画里被写成过 0。
            // 必须直接写合成层：动画期间 DP 的 row.Opacity 一直是 1（值没变），
            // 再赋一次 1 是空操作，不会把基值推回可见值 —— 那一行就会永久透明，
            // 只剩布局高度，看上去就是行间凭空多出空白，且每次刷新累积更多行。
            visual.Opacity = (float)target;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Hardware] 重置行视觉失败: {ex.Message}");
        }
        row.Opacity = target;

        if (FindChildByName<Border>(row, "FillFlash") is { } flash)
            flash.Opacity = 0;
    }

    private bool _isScreenshotting;

    private void CopyTextButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (TryCopyToClipboard(BuildTextExport()))
                ShowStatusBar(LocalizationService.L("Hw_PlainCopied", "纯文字已复制"), LocalizationService.L("Hw_PlainCopiedMsg", "硬件信息文本已复制到剪贴板"), InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowStatusBar(LocalizationService.L("Hw_CopyFailed", "复制失败"), ex.Message, InfoBarSeverity.Error);
        }
    }

    private void CopyMarkdownButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (TryCopyToClipboard(BuildMarkdownExport()))
                ShowStatusBar(LocalizationService.L("Hw_MarkdownCopied", "Markdown 已复制"), LocalizationService.L("Hw_MarkdownCopiedMsg", "硬件信息 Markdown 已复制到剪贴板"), InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowStatusBar(LocalizationService.L("Hw_CopyFailed", "复制失败"), ex.Message, InfoBarSeverity.Error);
        }
    }

    /// <summary>将当前硬件信息汇总为纯文字文本。</summary>
    private string BuildTextExport()
    {
        var sections = _currentSections;
        if (sections == null || sections.Count == 0)
            return LocalizationService.L("Hw_NoData", "暂无硬件信息");

        var sb = new StringBuilder();
        var isFirst = true;
        foreach (var section in sections)
        {
            if (!isFirst) sb.AppendLine();
            isFirst = false;
            sb.AppendLine($"【{section.Title}】");
            foreach (var item in section.Items)
            {
                sb.AppendLine($"{item.Label}: {item.Value}");
            }
        }
        return sb.ToString().TrimEnd();
    }

    /// <summary>将当前硬件信息汇总为 Markdown 文本。</summary>
    private string BuildMarkdownExport()
    {
        var sections = _currentSections;
        if (sections == null || sections.Count == 0)
            return LocalizationService.L("Hw_NoData", "暂无硬件信息");

        var sb = new StringBuilder();
        var isFirst = true;
        foreach (var section in sections)
        {
            if (!isFirst) sb.AppendLine();
            isFirst = false;
            sb.AppendLine($"## {section.Title}");
            sb.AppendLine();
            sb.AppendLine(LocalizationService.L("Hw_MarkdownHeader", "| 项目 | 详情 |"));
            sb.AppendLine("| --- | --- |");
            foreach (var item in section.Items)
            {
                sb.AppendLine($"| {EscapeMarkdownCell(item.Label)} | {EscapeMarkdownCell(item.Value)} |");
            }
        }
        return sb.ToString().TrimEnd();
    }

    private static string EscapeMarkdownCell(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        return text
            .Replace("\\", "\\\\")
            .Replace("|", "\\|")
            .Replace("\r", " ")
            .Replace("\n", "<br>");
    }

    private async void ScreenshotButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isScreenshotting) return;
        _isScreenshotting = true;

        try
        {
            var statusWasOpen = StatusBar.IsOpen;
            StatusBar.IsOpen = false;

            HeaderButtons.Visibility = Visibility.Collapsed;
            SettingsStyleActions.Visibility = Visibility.Collapsed;
            if (UseSettingsStyle) await PrepareHardwareSceneScreenshotAsync();

            var rtb = new RenderTargetBitmap();
            await rtb.RenderAsync(UseSettingsStyle ? SettingsStyleRoot : LayoutRoot);

            HeaderButtons.Visibility = Visibility.Visible;
            SettingsStyleActions.Visibility = Visibility.Visible;

            if (statusWasOpen) StatusBar.IsOpen = true;

            var pixelWidth = rtb.PixelWidth;
            var pixelHeight = rtb.PixelHeight;
            var pixels = await GetPixelsAsync(rtb);

            using var contentBmp = new Bitmap(pixelWidth, pixelHeight, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            var bmpData = contentBmp.LockBits(new System.Drawing.Rectangle(0, 0, pixelWidth, pixelHeight), ImageLockMode.WriteOnly, contentBmp.PixelFormat);
            Marshal.Copy(pixels, 0, bmpData.Scan0, pixels.Length);
            contentBmp.UnlockBits(bmpData);

            Bitmap? bgBmp = null;
            float bgOpacity = 0.15f;
            var mainWindowBg = (App.MainWindow as MainWindow)?.GetBackgroundImage();
            if (mainWindowBg is { Visibility: Visibility.Visible } && mainWindowBg.Source is not null)
            {
                bgOpacity = (float)mainWindowBg.Opacity;
                var bgRtb = new RenderTargetBitmap();
                await bgRtb.RenderAsync(mainWindowBg);
                var bgPixels = await GetPixelsAsync(bgRtb);
                bgBmp = new Bitmap(bgRtb.PixelWidth, bgRtb.PixelHeight, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                var bgBmpData = bgBmp.LockBits(new System.Drawing.Rectangle(0, 0, bgRtb.PixelWidth, bgRtb.PixelHeight), ImageLockMode.WriteOnly, bgBmp.PixelFormat);
                Marshal.Copy(bgPixels, 0, bgBmpData.Scan0, bgPixels.Length);
                bgBmp.UnlockBits(bgBmpData);
            }

            using var backgroundBitmap = bgBmp;
            var padding = 56;
            var totalW = pixelWidth + padding * 2;
            var totalH = pixelHeight + padding * 2;

            var isDark = ActualTheme == ElementTheme.Dark;

            var outerBg1 = isDark
                ? System.Drawing.Color.FromArgb(255, 32, 32, 32)
                : System.Drawing.Color.FromArgb(255, 243, 243, 243);
            var outerBg2 = isDark
                ? System.Drawing.Color.FromArgb(255, 24, 24, 40)
                : System.Drawing.Color.FromArgb(255, 235, 238, 248);
            var watermarkBarBg = isDark
                ? System.Drawing.Color.FromArgb(40, 0, 0, 0)
                : System.Drawing.Color.FromArgb(30, 0, 0, 0);
            var watermarkTextColor = isDark
                ? System.Drawing.Color.FromArgb(140, 255, 255, 255)
                : System.Drawing.Color.FromArgb(120, 0, 0, 0);

            using var finalBmp = new Bitmap(totalW, totalH, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(finalBmp);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;

            using (var bgBrush = new System.Drawing.Drawing2D.LinearGradientBrush(
                new System.Drawing.Point(0, 0),
                new System.Drawing.Point(totalW, totalH),
                outerBg1, outerBg2))
            {
                g.FillRectangle(bgBrush, 0, 0, totalW, totalH);
            }

            if (bgBmp is not null)
            {
                var bgColorMatrix = new System.Drawing.Imaging.ColorMatrix(new float[][]
                {
                    new float[] {1, 0, 0, 0, 0},
                    new float[] {0, 1, 0, 0, 0},
                    new float[] {0, 0, 1, 0, 0},
                    new float[] {0, 0, 0, bgOpacity, 0},
                    new float[] {0, 0, 0, 0, 1}
                });
                using var bgImgAttr = new System.Drawing.Imaging.ImageAttributes();
                bgImgAttr.SetColorMatrix(bgColorMatrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                g.DrawImage(bgBmp,
                    new System.Drawing.Rectangle(padding, padding, pixelWidth, pixelHeight),
                    0, 0, bgBmp.Width, bgBmp.Height,
                    GraphicsUnit.Pixel, bgImgAttr);
            }

            g.DrawImage(contentBmp, padding, padding, pixelWidth, pixelHeight);

            var showWatermark = AppSettings.GetBool("ScreenshotWatermark", true);
            if (showWatermark)
            {
                var watermarkText = AppSettings.Get("ScreenshotWatermarkText") ?? LocalizationService.L("App_Title", "图吧工具箱CE");
                var watermarkFont = AppSettings.Get("ScreenshotWatermarkFont") ?? "微软雅黑";
                DrawWatermark(g, totalW, totalH, watermarkText, watermarkFont, watermarkBarBg, watermarkTextColor);
            }

            using var ms = new MemoryStream();
            finalBmp.Save(ms, ImageFormat.Png);
            var bytes = ms.ToArray();

            var result = await ClipboardService.TrySetBitmapAsync(
                _ => ClipboardService.CreateBitmapReferenceAsync(bytes), flush: true);
            if (!result.Success)
            {
                ShowStatusBar(LocalizationService.L("Hw_ScreenshotFailed", "截图失败"),
                    LocalizationService.L("Hw_CopyBusyRetry", "复制失败：剪贴板被其他程序占用，请稍后重试"),
                    InfoBarSeverity.Warning);
                return;
            }

            ShowStatusBar(LocalizationService.L("Hw_ScreenshotCopied", "截图已复制到剪贴板"), LocalizationService.L("Hw_ScreenshotCopiedMsg", "可直接粘贴使用"), InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowStatusBar(LocalizationService.L("Hw_ScreenshotFailed", "截图失败"), ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            RestoreHardwareSceneAfterScreenshot();
            HeaderButtons.Visibility = Visibility.Visible;
            SettingsStyleActions.Visibility = Visibility.Visible;
            _isScreenshotting = false;
        }
    }

    private static System.Drawing.Drawing2D.GraphicsPath CreateRoundedRectPath(int x, int y, int w, int h, int r)
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        var d = r * 2;
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static void DrawWatermark(Graphics g, int totalW, int totalH, string text, string fontFamilyName,
        System.Drawing.Color barBg, System.Drawing.Color textColor)
    {
        float fontSize = Math.Clamp(totalH / 70f, 13f, 28f);
        using var font = new System.Drawing.Font(fontFamilyName, fontSize, System.Drawing.FontStyle.Regular, GraphicsUnit.Pixel);
        var size = g.MeasureString(text, font);
        float padH = 10;
        float padV = 5;
        float barW = size.Width + padH * 2;
        float barH = size.Height + padV * 2;
        float barX = totalW - barW - 20;
        float barY = totalH - barH - 16;

        using (var barPath = CreateRoundedRectPath((int)barX, (int)barY, (int)barW, (int)barH, 6))
        {
            using var barBrush = new SolidBrush(barBg);
            g.FillPath(barBrush, barPath);
        }

        using var textBrush = new SolidBrush(textColor);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        g.DrawString(text, font, textBrush, barX + padH, barY + padV);
    }

    private static async Task<int[]> GetPixelsAsync(RenderTargetBitmap rtb)
    {
        var buffer = await rtb.GetPixelsAsync();
        var bytes = new byte[buffer.Length];
        System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeBufferExtensions.CopyTo(buffer, bytes);
        var pixels = new int[bytes.Length / 4];
        Buffer.BlockCopy(bytes, 0, pixels, 0, bytes.Length);
        for (var i = 0; i < pixels.Length; i++)
        {
            var c = pixels[i];
            var a = (c >> 24) & 0xFF;
            var r = (c >> 16) & 0xFF;
            var g = (c >> 8) & 0xFF;
            var b = c & 0xFF;
            pixels[i] = (a << 24) | (r << 16) | (g << 8) | b;
        }
        return pixels;
    }


    private static T? FindChild<T>(DependencyObject parent) where T : FrameworkElement
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T found) return found;
            var result = FindChild<T>(child);
            if (result is not null) return result;
        }
        return null;
    }

    private static T? FindChildByName<T>(DependencyObject parent, string name) where T : FrameworkElement
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T found && found.Name == name) return found;
            var result = FindChildByName<T>(child, name);
            if (result is not null) return result;
        }
        return null;
    }

    private bool? _currentLayoutFitScreen;

    private void UpdateLayoutStructure()
    {
        var fitScreen = AppSettings.GetBool("HardwareFitScreen", true);
        if (_currentLayoutFitScreen == fitScreen) return;
        _currentLayoutFitScreen = fitScreen;

        if (LayoutRoot.Parent is Viewbox parentViewbox)
            parentViewbox.Child = null;
        else if (LayoutRoot.Parent is ScrollViewer parentScroll)
            parentScroll.Content = null;

        RootHost.Child = null;

        if (!fitScreen)
        {
            LayoutRoot.Width = double.NaN;
            LayoutRoot.MaxWidth = 1100;
            LayoutRoot.HorizontalAlignment = HorizontalAlignment.Center;

            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            RootHost.Child = scroll;
            scroll.Content = LayoutRoot;
        }
        else
        {
            LayoutRoot.Width = 1100;
            LayoutRoot.MaxWidth = 1100;
            LayoutRoot.HorizontalAlignment = HorizontalAlignment.Stretch;

            var viewbox = new Viewbox
            {
                Stretch = Stretch.Uniform,
                StretchDirection = StretchDirection.DownOnly
            };
            RootHost.Child = viewbox;
            viewbox.Child = LayoutRoot;
        }
    }

    private DispatcherTimer? _statusBarAutoCloseTimer;

    private void ShowStatusBar(string title, string message, InfoBarSeverity severity)
    {
        if (!_pageAlive) return;
        StatusBar.Title = title;
        StatusBar.Message = message;
        StatusBar.Severity = severity;
        StatusBar.IsOpen = true;

        _statusBarAutoCloseTimer?.Stop();
        _statusBarAutoCloseTimer = ScheduleUiAction(TimeSpan.FromSeconds(5), () => StatusBar.IsOpen = false);
    }
}
