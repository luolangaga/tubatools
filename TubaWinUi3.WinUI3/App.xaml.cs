using System.Diagnostics;
using System.Security.Principal;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.Pages;
using TubaWinUi3.Services;
using TubaWinUi3.Services.ActiveIntercept;
using TubaWinUi3.Services.Agent;
using TubaWinUi3.Services.Ai;
using TubaWinUi3.Services.Telemetry;
using TubaWinUi3.ShellIntegration;
using TubaWinUi3.Models;
namespace TubaWinUi3;

public partial class App : Application
{
    private MainWindow? _window;
    public static MainWindow? MainWindow => (Current as App)?._window;
    public static bool IsLiteMode { get; set; } = false;

    /// <summary>本次启动是「登录自启 + 隐藏界面」：不弹向导、不弹引导、不显示主窗口。</summary>
    internal static bool IsHiddenStartup { get; private set; }

    /// <summary>
    /// 本次启动来自系统任务管理器接管（IFEO 劫持 taskmgr.exe）：
    /// 不显示工具箱主窗口，直接打开「详细信息」独立窗口。
    /// </summary>
    internal static bool IsTaskManagerLaunch { get; private set; }

    private static bool _exiting;

    /// <summary>是否已进入退出流程（托盘「退出」等明确退出请求）——窗口关闭拦截据此放行，不再隐藏到托盘。</summary>
    public static bool IsExiting => _exiting;

    private static readonly TaskCompletionSource<string?> _toolkitToastActivation =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static void OnToolkitToastActivated(Microsoft.Toolkit.Uwp.Notifications.ToastNotificationActivatedEventArgsCompat e)
        => _toolkitToastActivation.TrySetResult(e.Argument);

    public App()
    {
        Services.StartupTiming.Mark("App ctor start");
        Environment.SetEnvironmentVariable("MICROSOFT_WINDOWSAPPRUNTIME_BASE_DIRECTORY", AppContext.BaseDirectory);

        // 切勿设置 WEBVIEW2_USER_DATA_FOLDER：它优先级高于一切，会覆盖进程内所有 WebView2 环境
        // 的用户数据目录（包括 CreateWithOptionsAsync 显式传入的 userDataFolder），把不同用途的
        // WebView2 挤进同一目录；而一个 UDF 同时只能有一个会话，后创建的环境会静默失败（返回
        // null 环境，不抛异常），表现为页面收不到消息、内容区空白。工具箱自己的 WebView2 统一经
        // WebView2EnvironmentService.GetAsync() 指定可写目录（%LocalAppData%\TubaWinUi3\WebView2）。
        InitializeComponent();
        Services.StartupTiming.Mark("ctor: InitializeComponent done");

        // The computer-use MCP bridge is a stdio proxy: no settings, telemetry, UI or mutex.
        if (Services.AiAgent.ComputerUseMcpProxy.IsInvocation(Environment.GetCommandLineArgs()))
            return;

        // External Agent helpers return JSON without starting UI services or acquiring the main mutex.
        if (Services.AgentCli.AgentCliService.IsInvocation(Environment.GetCommandLineArgs()))
            return;

        // This UI workload helper must not start monitoring, notifications, telemetry or the main-instance gate.
        if (Environment.GetCommandLineArgs().Any(a => string.Equals(a, WinBenchmarkWorkerService.WorkerArgument, StringComparison.OrdinalIgnoreCase)))
            return;

        // LiveCharts/SkiaSharp 不再于启动时初始化：首个图表页面首次访问时才配置（ChartInitializer）。
        // LiveCharts.Configure 在 App() 中已移除，启动不再加载 SkiaSharp 原生库。

        // MSIX 版本不支持修改配置存储位置：旧版本改过的标记必须在读取设置前收回默认目录，
        // 否则本进程会继续从旧位置加载配置，界面里又看不到切换入口。
        ConfigManager.EnsurePackagedDefaultLocation();

        AppSettings.EnsureLoaded();
        Services.StartupTiming.Mark("ctor: AppSettings.Load done");
        LocalizationService.Prepare();

        // 匿名遥测（在线用户统计 + 错误日志）：默认开启，可在设置中关闭。
        // 初始化只构建对象、不做网络等待，上传全在后台进行，失败静默落盘续传。
        TelemetryService.Initialize();

        // 界面语言必须在任何打了 Uid 的控件创建前就绪（MainWindow 在 OnLaunched 里创建）。
        LocalizationService.Initialize();
        Services.StartupTiming.Mark("ctor: Localization done");
        // 旧版本把「逐次确认」当成默认写进了设置；默认应为全部权限，这里只修正一次。
        Services.AiAgent.AgentPermissionPolicy.MigrateLegacyDefault();
        AiProviderStore.SaveFailed += QueueProviderNotice;
        AiProviderStore.LoadWarning += QueueProviderNotice;

        // 通知身份（图吧工具箱）与点击回跳注册必须早于任何 Toast；工具包通知激活通道一并订阅。
        PhoneLinkNotifier.EnsureRegistered();
        Services.StartupTiming.Mark("ctor: PhoneLink registered");
        try { Microsoft.Toolkit.Uwp.Notifications.ToastNotificationManagerCompat.OnActivated += OnToolkitToastActivated; } catch { }

        // 「关闭主窗口 → 最小化到系统托盘」：注销/关机时必须放行关闭，否则会拖住系统注销
        CloseToTrayService.AttachSessionEndingWatch();

        BuiltinToolRegistry.RegisterDefaults();
        Services.StartupTiming.Mark("ctor: BuiltinRegistry done");

        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        UnhandledException += OnWinUIUnhandledException;
        Services.StartupTiming.Mark("App ctor end");
    }

    private static int _providerNoticePending;
    private static void QueueProviderNotice(string message) => MainWindow?.DispatcherQueue.TryEnqueue(async () =>
    {
        if (Interlocked.Exchange(ref _providerNoticePending, 1) != 0) return;
        try
        {
            // Settings may already own a ContentDialog; show the notice after it closes.
            for (var attempt = 0; attempt < 120 && !IsExiting; attempt++)
            {
                try
                {
                    if (MainWindow?.Content is not FrameworkElement { XamlRoot: { } root }) return;
                    await new TubaWinUi3.Controls.FluentContentDialog
                    {
                        XamlRoot = root, RequestedTheme = ThemeService.CurrentElementTheme,
                        Title = LocalizationService.L("Ai_ConfigNotice", "AI 配置提示"),
                        Content = message, CloseButtonText = LocalizationService.L("Common_Close", "关闭")
                    }.ShowAsync();
                    return;
                }
                catch { await Task.Delay(1000); }
            }
        }
        finally { Interlocked.Exchange(ref _providerNoticePending, 0); }
    });

    internal static bool IsRunningAsAdmin() => LaunchElevation.IsRunningAsAdmin();

    /// <summary>
    /// 「以管理员身份重新启动」按钮的提权重启（按需提权，不叠加原命令行参数）。
    /// - 非打包：直接 ShellExecute runas（用户取消 UAC 时同步抛异常，返回失败）；
    /// - 打包（MSIX）：打包进程无法直接 ShellExecute runas（ERROR_NOT_SUPPORTED 0x32），
    ///   改走 PowerShell 载体的 Start-Process -Verb RunAs（仓库既有实测写法）。提权进程会丢失
    ///   包身份，因此同时传 --msix-admin-session（命令行）与 TUBA_MSIX_LOCALSTATE（数据根），
    ///   由 RuntimeHelper 恢复打包语义。本方法同步等待 UAC 结果（最长 90s），应在后台线程调用。
    /// </summary>
    internal static bool TryRelaunchElevated(IReadOnlyList<string> extraArgs, out string detail)
    {
        detail = string.Empty;
        var exePath = Process.GetCurrentProcess().MainModule?.FileName;
        if (string.IsNullOrWhiteSpace(exePath))
        {
            detail = TubaWinUi3.Services.LocalizationService.L("App_K1", "无法定位程序自身路径。");
            return false;
        }

        if (!RuntimeHelper.IsMsixPackaged)
        {
            try
            {
                // 追加 --takeover：本方法由「当前实例」自己调用，提权子进程启动时旧实例仍在运行，
                // 必须等旧实例退出后接管，否则会被自己的旧实例当成重复启动转发走。
                var args = extraArgs.Append(LaunchIntent.TakeoverArg);
                var arguments = string.Join(" ", args.Select(a => a.Contains(' ') ? $"\"{a}\"" : a));
                Process.Start(new ProcessStartInfo(exePath)
                {
                    Arguments = arguments,
                    Verb = "runas",
                    UseShellExecute = true
                });
                return true;
            }
            catch (Exception ex)
            {
                detail = ex.Message;
                return false;
            }
        }

        try
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var alias = Path.Combine(localAppData, "Microsoft", "WindowsApps", FileLockShellMenuContract.ExecutionAlias);
            var target = File.Exists(alias) ? alias : Path.Combine(AppContext.BaseDirectory, "TubaWinUi3.exe");
            if (!File.Exists(target))
            {
                detail = TubaWinUi3.Services.LocalizationService.L("App_K2", "找不到可启动的程序（执行别名与包内 exe 均不可用）。");
                return false;
            }

            var arguments = new List<string>(extraArgs)
            {
                FileLockShellMenuContract.MsixAdminSessionArg,
                LaunchIntent.TakeoverArg,
            };
            var script = FileLockShellMenuContract.BuildElevatedRelaunchScript(
                target, RuntimeHelper.GetLocalAppDataRoot(), arguments);

            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand {FileLockShellMenuContract.EncodePowerShellCommand(script)}",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var process = Process.Start(psi);
            if (process is null)
            {
                detail = TubaWinUi3.Services.LocalizationService.L("App_K3", "PowerShell 载体启动失败。");
                return false;
            }

            if (!process.WaitForExit(90000))
            {
                try { process.Kill(true); } catch { }
                detail = TubaWinUi3.Services.LocalizationService.L("App_K4", "等待提权结果超时。");
                return false;
            }

            if (process.ExitCode == 0) return true;

            detail = TubaWinUi3.Services.LocalizationService.L("App_K5", "提权请求未成功（可能取消了 UAC，或系统拒绝了请求）。商店（MSIX）版受系统限制，必要时可改用便携版以管理员身份运行。");
            return false;
        }
        catch (Exception ex)
        {
            detail = ex.Message;
            return false;
        }
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        // 兜底：启动路径上的任何异常都不能让进程直接崩溃。从 OnLaunched 逃出去的托管异常
        // 会被 WinUI 转成 STOWED_EXCEPTION（空引用异常跨 ABI 映射为 0x80004003 E_POINTER）
        // 直接结束进程，在应用商店崩溃报告里表现为
        // STOWED_EXCEPTION_80004003_Microsoft.UI.Xaml.dll!DirectUI::FrameworkApplicationGenerated::OnLaunchedProtected
        // —— 用户看到的是闪退，开发者连堆栈都拿不到。这里统一捕获并留下可上报的诊断日志。
        try
        {
            OnLaunchedCore(args);
        }
        catch (Exception ex)
        {
            HandleLaunchFailure(ex);
        }
    }

    private void OnLaunchedCore(LaunchActivatedEventArgs args)
    {
        Services.StartupTiming.Mark("OnLaunchedCore start");
        // 流氓软件的克星「安全增强菜单 - 复制完整路径」配方通过 --copy-path <路径>
        // 唤醒本程序复制路径到剪贴板（后台模式，不显示主窗口）。
        // 用 LaunchArgs：计划任务实例的原始意图参数在 Program.Main 已合并进来。
        var cmdLine = Services.LaunchArgs.WithExe;

        // 系统任务管理器接管（IFEO）：Ctrl+Shift+Esc 等入口拉起本程序时，
        // 不先显示工具箱主窗再跳转，直接打开「详细信息」独立窗口。
        IsTaskManagerLaunch = Services.TaskManagerReplacementService.IsTaskManagerLaunch(cmdLine);

        // 登录自启：便携版由计划任务传 --autostart；商店版由 StartupTask 激活。
        // 只有「自启 + 用户选择隐藏」才隐藏窗口；手动双击永远显示主界面。
        var isAutoStartLaunch = AutoStartService.IsStartupLaunch(cmdLine);
        IsHiddenStartup = isAutoStartLaunch &&
            (LaunchIntent.HasHideUi(cmdLine) || AutoStartService.HideUiOnStartup);

        // stdio MCP bridge in front of the official Hybrid Computer Use server.
        // Runs before elevation and the single-instance gate: the bridge must never open a
        // window, forward a launch intent or pop UAC.
        if (Services.AiAgent.ComputerUseMcpProxy.IsInvocation(cmdLine))
        {
            Environment.ExitCode = Services.AiAgent.ComputerUseMcpProxy.Run();
            Exit();
            return;
        }

        if (Services.AgentCli.AgentCliService.IsInvocation(cmdLine))
        {
            RunAgentCliAndExit(cmdLine);
            return;
        }
        var winWorkerIndex = Array.FindIndex(cmdLine, a => string.Equals(a, WinBenchmarkWorkerService.WorkerArgument, StringComparison.OrdinalIgnoreCase));
        if (winWorkerIndex >= 0)
        {
            if (winWorkerIndex + 3 < cmdLine.Length && int.TryParse(cmdLine[winWorkerIndex + 2], out int parentId))
                WinBenchmarkWorkerService.StartWorker(cmdLine[winWorkerIndex + 1], parentId, cmdLine[winWorkerIndex + 3] == "dark");
            else Exit();
            return;
        }
        var copyPathIndex = Array.FindIndex(cmdLine, a => string.Equals(a, "--copy-path", StringComparison.OrdinalIgnoreCase));
        if (copyPathIndex >= 0)
        {
            if (copyPathIndex + 1 < cmdLine.Length && !string.IsNullOrWhiteSpace(cmdLine[copyPathIndex + 1]))
            {
                // 统一走 ClipboardService：占用时重试，失败只记日志（本进程马上 Exit，
                // 没有窗口可以承载错误提示）。flush 保证进程退出后剪贴板内容依然可粘贴。
                ClipboardService.TrySetText(cmdLine[copyPathIndex + 1], flush: true);
            }
            Exit();
            return;
        }

        // 本地 AI 试炼场：EP/模型兼容性探测子进程模式。非 QNN 的 NPU（Intel OpenVINO NPU 等）
        // 对不支持的模型会让原生 VPUX 编译器 abort（0xC0000409，托管拦不住）或卡死，
        // 因此主进程先让本子进程（--ai-ep-probe）试编译一次，结果写 JSON 后立即退出，不显示窗口。
        var aiProbeIndex = Array.FindIndex(cmdLine, a => string.Equals(a, Services.AiPlayground.AiEpProbe.ProbeArg, StringComparison.OrdinalIgnoreCase));
        if (aiProbeIndex >= 0 && aiProbeIndex + 6 < cmdLine.Length)
        {
            try
            {
                Services.AiPlayground.AiEpProbe.RunChild(
                    cmdLine[aiProbeIndex + 1], cmdLine[aiProbeIndex + 2], cmdLine[aiProbeIndex + 3],
                    int.Parse(cmdLine[aiProbeIndex + 4]), int.Parse(cmdLine[aiProbeIndex + 5]),
                    cmdLine[aiProbeIndex + 6]);
            }
            catch
            {
                Exit();
            }
            return;
        }

        // 右键菜单「技术位置」的动态命令文字探测子进程模式：
        // 主程序以自身 --context-title-probe 做 COM 隔离（挂死的扩展 COM 调用只拖垮这个子进程），
        // 结果写入 --probe-out 指定的 JSON 文件后立即退出，不显示主窗口。
        var probeIndex = Array.FindIndex(cmdLine, a => string.Equals(a, "--context-title-probe", StringComparison.OrdinalIgnoreCase));
        if (probeIndex >= 0 && probeIndex + 3 < cmdLine.Length)
        {
            var probeOut = string.Empty;
            var probeOutIndex = Array.FindIndex(cmdLine, a => string.Equals(a, "--probe-out", StringComparison.OrdinalIgnoreCase));
            if (probeOutIndex >= 0 && probeOutIndex + 1 < cmdLine.Length) probeOut = cmdLine[probeOutIndex + 1];
            try
            {
                var probe = Services.RogueCleaner.ContextCommandTitleProbe.ProbeForChildProcess(
                    cmdLine[probeIndex + 1], cmdLine[probeIndex + 2], cmdLine[probeIndex + 3]);
                if (!string.IsNullOrWhiteSpace(probeOut))
                {
                    File.WriteAllText(probeOut, System.Text.Json.JsonSerializer.Serialize(probe), new System.Text.UTF8Encoding(false));
                }
            }
            catch
            {
                // 探测异常也写出失败结果，父进程据此降级，不弹出错误上报窗口
                try
                {
                    if (!string.IsNullOrWhiteSpace(probeOut))
                    {
                        File.WriteAllText(probeOut, TubaWinUi3.Services.LocalizationService.L("App_K6", "{\"Title\":null,\"Icon\":null,\"Error\":\"探测过程出错。\",\"Source\":null}"), new System.Text.UTF8Encoding(false));
                    }
                }
                catch
                {
                }
            }
            Exit();
            return;
        }

        // 「连接手机」Toast 点击：Windows 通过注册的 COM 服务器启动本程序（--phone-toast-handler + key=value 参数）。
        // 主实例已在运行 → 写激活文件交给它（恢复窗口 + 打开聊天/任务弹窗）后退出；
        // 没有主实例 → 记下待处理目标，继续正常启动流程（后续自动提权、建窗、导航并消费）。
        var phoneHandlerIndex = Array.FindIndex(cmdLine, a => string.Equals(a, PhoneLinkNotifier.HandlerArg, StringComparison.OrdinalIgnoreCase));
        if (phoneHandlerIndex >= 0)
        {
            var (action, target, jobId) = PhoneLinkNotifier.ParseHandlerArgs(cmdLine.Skip(phoneHandlerIndex + 1));
            if (action.Equals("phone-link", StringComparison.OrdinalIgnoreCase))
            {
                if (SingleInstanceService.IsRunning())
                {
                    PhoneLinkActivation.WriteRequestFile(target, jobId);
                    Exit();
                    return;
                }
                PhoneLinkActivation.SetPending(target, jobId);
            }
            else
            {
                // 注册共存保底：主动拦截的通知若被路由到本处理器，转交正常入口
                if (action.Equals("show-active-intercept", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = Environment.ProcessPath!,
                            Arguments = "--show-active-intercept",
                            UseShellExecute = true
                        });
                    }
                    catch { }
                }
                Exit();
                return;
            }
        }

        // Toolkit 通知激活通道（防御）：本进程由通知/按钮点击拉起（工具包自建身份挂的钩子）时，
        // 等 OnActivated 参数（最多 3 秒）后走与 --phone-toast-handler 相同的转发逻辑。
        if (Microsoft.Toolkit.Uwp.Notifications.ToastNotificationManagerCompat.WasCurrentProcessToastActivated())
        {
            var argument = _toolkitToastActivation.Task.Wait(TimeSpan.FromSeconds(3)) ? _toolkitToastActivation.Task.Result : null;
            var (toolkitAction, toolkitTarget, toolkitJob) = PhoneLinkNotifier.ParseArgumentString(argument);
            if (toolkitAction.Equals("show-active-intercept", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = Environment.ProcessPath!,
                        Arguments = "--show-active-intercept",
                        UseShellExecute = true
                    });
                }
                catch { }
                Exit();
                return;
            }
            if (toolkitAction.Equals("phone-link", StringComparison.OrdinalIgnoreCase))
            {
                if (SingleInstanceService.IsRunning())
                {
                    PhoneLinkActivation.WriteRequestFile(toolkitTarget, toolkitJob);
                    Exit();
                    return;
                }
                PhoneLinkActivation.SetPending(toolkitTarget, toolkitJob);
            }
        }

        // EnergyStar silent auto-start (scheduled-task launched this instance
        // in the background — silently enable EcoQoS without showing the main UI).
        var silentEnergyStar = cmdLine
            .Any(a => string.Equals(a, EnergyStarStartupService.SilentArg, StringComparison.OrdinalIgnoreCase));

        if (silentEnergyStar)
        {
            try { EnergyStarService.Initialize(); } catch { /* swallow so OS keeps the task happy */ }
            // No main window: keep this process throttling in the background.
            // Active throttling is driven by the static service; the process can
            // stay alive without a WinUI window (the dispatcher here is unused).
            return;
        }

        // MSIX 默认以普通权限启动；需要管理员权限时由用户在工具页面主动重启提权。
        // 非打包版的自动提权已前移到 Program.Main（LaunchElevation，XAML 初始化之前，
        // 避免首个普通权限进程白付一遍完整启动成本）；走到这里仍非管理员的，只会是
        // 前置允许清单放行的启动（Toast 激活但无主实例、带未知参数等），此块作为兜底。
        if (!RuntimeHelper.IsPackagedContext && !IsRunningAsAdmin()
            && Environment.GetEnvironmentVariable("TUBA_SCREENSHOT_NOELEVATE") != "1")
        {
            LaunchElevation.RelaunchElevated();
            Exit();
            return;
        }

        // ───────────────────────── 单实例闸门 ─────────────────────────
        // 任何方式重复启动工具箱（双击 exe / 快捷方式 / 搜索 / 右键菜单 / 后端 Toast）都
        // 不再开第二个实例：转发导航意图给已运行实例并退出。
        // 闸门只能在非打包版的自动提权块之后（MSIX 默认普通权限）；且此前的 --copy-path /
        // --context-title-probe / --phone-toast-handler / --energystar-silent
        // 等无窗口辅助模式都已 return，绝不能被误拦。
        var intent = LaunchIntent.Parse(cmdLine);
        if (!SingleInstanceService.TryEnter(LaunchIntent.HasTakeover(cmdLine)))
        {
            // 登录自启的第二个实例：用户已经登录且工具箱已在运行，静默退出即可，
            // 绝不能把主窗口叫到前台（登录瞬间抢焦点比「没启动」更烦人）。
            if (isAutoStartLaunch)
            {
                Exit();
                return;
            }

            // 其余重复启动：写激活文件唤醒已运行实例（按本次意图导航），随后退出。
            SingleInstanceService.Forward(intent);
            Exit();
            return;
        }

        // ETW 会话不随进程强杀回收：上次崩溃/被杀遗留的采样会话会占住内核采样通道，
        // 让本次核心分析以 0x800705AA 失败并被误报成权限问题。启动时清一次（只动本程序死进程）。
        // Enumerating ETW sessions loads TraceEvent and can block this UI thread.
        // Only remove this application's dead owners. Starting a live profile still
        // performs the same cleanup synchronously immediately before it is needed.
        _ = StartupMaintenance.ScheduleAsync("CPU profile session cleanup", TimeSpan.FromSeconds(4), () =>
        {
            Services.ResourceMonitor.CpuCoreAttributionService.CleanStaleCoreProfileSessions();
            return Task.CompletedTask;
        }, skipInFastMode: false);
        try { Services.ResourceMonitor.WorkingSetTrimmer.AttachIdleWatch(); } catch { }

        // 插件安全模式：命令行/上次选择一次性判定，并记下「本次尚未干净退出」。
        // 必须早于任何插件加载；恢复提示弹窗要等主窗口出来（没有 XamlRoot 弹不了），
        // 因此真正的加载在下面创建窗口、问过用户之后才开始。
        Services.Plugins.PluginSafeMode.Initialize(cmdLine);

        Services.StartupTiming.Mark("before MainWindow");
        _window = new MainWindow();
        Services.StartupTiming.Mark("MainWindow constructed");
        if (IsHiddenStartup || IsTaskManagerLaunch)
        {
            // 登录自启 + 隐藏界面 = 原生后台启动：WinUI 窗口在 Activate 之前不会显示，
            // 这里索性不 Activate，直接注册托盘入口。旧写法「先 Activate 再 Hide」会让窗口
            // 在登录时亮一下再收起（闪屏），这里从根上不产生首帧。
            // 任务管理器接管同理：只呈现「详细信息」独立窗口，工具箱主窗留在托盘。
            _window.StartHidden();
            Services.StartupTiming.Mark("started hidden (window never shown)");
            Services.StartupTiming.Flush();
        }
        else
        {
            _window.Activate();
            Services.StartupTiming.Mark("Activate called");
        }
        if (Services.StartupTiming.IsEnabled && !IsHiddenStartup && !IsTaskManagerLaunch && _window.Content is FrameworkElement timingRoot)
        {
            // Loaded only means the element is attached. A XAML rendering callback is
            // not proof of DWM presentation either; label each milestone precisely.
            bool loaded = timingRoot.IsLoaded, rendered = false, idle = false, done = false;
            var timeout = timingRoot.DispatcherQueue.CreateTimer();
            timeout.Interval = TimeSpan.FromSeconds(5);
            timeout.IsRepeating = false;
            void Finish(bool timedOut)
            {
                if (done || (!timedOut && !(loaded && rendered && idle))) return;
                done = true;
                timingRoot.Loaded -= OnLoaded;
                Microsoft.UI.Xaml.Media.CompositionTarget.Rendering -= OnRendering;
                timeout.Stop();
                if (timedOut) Services.StartupTiming.Mark("presentation probe timed out (not all milestones observed)");
                Services.StartupTiming.Flush();
            }
            void OnLoaded(object sender, RoutedEventArgs e)
            {
                loaded = true;
                timingRoot.Loaded -= OnLoaded;
                Services.StartupTiming.Mark("root Loaded");
                Finish(false);
            }
            void OnRendering(object? sender, object e)
            {
                if (!loaded) return;
                rendered = true;
                Microsoft.UI.Xaml.Media.CompositionTarget.Rendering -= OnRendering;
                Services.StartupTiming.Mark("first XAML Rendering callback after root Loaded");
                Finish(false);
            }
            if (loaded) Services.StartupTiming.Mark("root already Loaded at probe attachment");
            else timingRoot.Loaded += OnLoaded;
            Microsoft.UI.Xaml.Media.CompositionTarget.Rendering += OnRendering;
            timingRoot.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
            {
                if (done) return;
                idle = true;
                Services.StartupTiming.Mark("first low-priority dispatcher callback");
                Finish(false);
            });
            timeout.Tick += (_, _) => Finish(true);
            timeout.Start();
            // Measure the first actual routed input, including handled child events.
            // This includes user think time and is not a latency benchmark.
            Microsoft.UI.Xaml.Input.PointerEventHandler pointer = null!;
            Microsoft.UI.Xaml.Input.KeyEventHandler key = null!;
            pointer = OnInput;
            key = OnInput;
            timingRoot.AddHandler(UIElement.PointerPressedEvent, pointer, true);
            timingRoot.AddHandler(UIElement.KeyDownEvent, key, true);
            void OnInput(object sender, RoutedEventArgs args)
            {
                timingRoot.RemoveHandler(UIElement.PointerPressedEvent, pointer);
                timingRoot.RemoveHandler(UIElement.KeyDownEvent, key);
                StartupTiming.Mark("first routed pointer press or key down");
            }
        }

        ToolItem.SetUIDispatcher(_window.DispatcherQueue);
        PhoneLinkService.PairApprovalHandler = RequestPairApprovalAsync;
        var intentNeedsPlugins = intent.Kind == LaunchIntentKind.OpenBuiltin &&
            intent.Arg?.StartsWith("plugin:", StringComparison.OrdinalIgnoreCase) == true;

        // Preserve the initial theme before the first frame.
        _window.DispatcherQueue.TryEnqueue(() => ThemeService.ApplySavedTheme());
        ScheduleStartup(_window, intentNeedsPlugins ? intent : null);
        if (!intentNeedsPlugins)
            ApplyLaunchIntent(intent);
    }

    private void ScheduleStartup(MainWindow window, LaunchIntent? deferredIntent)
    {
        void Begin()
        {
            if (IsExiting) return;
            StartupTiming.Mark("deferred startup begins");
            // First low-priority turn after rendering (or the bounded fallback):
            // the saved desktop membership is already hydrated, so release only
            // the native card restoration queue. Hidden mode already restored it.
            try { ComputerPage.RestoreWidgets(); }
            catch (Exception ex) { Debug.WriteLine($"[Startup] Desktop widget restore failed: {ex}"); }
            _ = CompletePluginLoadingAsync(StartPluginLoadingAsync(), deferredIntent);
            QueueStartupSteps(window,
                StartupTiming.TraceAction("service single-instance watcher", () => SingleInstanceService.StartWatcher(req => window.DispatcherQueue.TryEnqueue(() => ActivateExisting(req)))),
                StartupTiming.TraceAction("service tray icon", () => CloseToTrayService.EnsureTrayIconForEnabledSetting()),
                StartupTiming.TraceAction("service agent broker", () => Services.AgentCli.AgentQueryBroker.StartForMainInstance()),
                StartupTiming.TraceAction("service computer control", () => Services.AiAgent.ComputerControlService.Attach(window)),
                StartupTiming.TraceAction("service AI browser", () => Services.AiAgent.AiBrowserHostService.Start(window)),
                StartupTiming.TraceAction("service phone notifier", () => PhoneLinkNotifier.Initialize()),
                StartupTiming.TraceAction("service phone activation watcher", () =>
                {
                    PhoneLinkActivation.StartWatcher(req => window.DispatcherQueue.TryEnqueue(() => OpenPhoneLinkActivation(req)));
                    if (PhoneLinkActivation.HasPending)
                        window.DispatcherQueue.TryEnqueue(() => OpenPhoneLinkActivation(null));
                }),
                StartupTiming.TraceAction("service game overlay", () => { if (Services.ActiveIntercept.GameMonitorAutoService.IsEnabled) Services.GameOverlayAutoService.Instance.Start(); }),
                StartupTiming.TraceAction("service environment watcher", () => Services.EnvVars.EnvironmentChangeWatcher.EnsureInstalled(WinRT.Interop.WindowNative.GetWindowHandle(window))),
                () => { StartupTiming.Mark("service registration pass finished"); _ = RunStartupSequenceAsync(); });
        }

        // Hidden launches may never render. A minimized window may also stop receiving frames.
        if (IsHiddenStartup || IsTaskManagerLaunch || window.Content is not FrameworkElement root)
        {
            QueueStartupSteps(window, Begin);
            return;
        }

        var fallback = window.DispatcherQueue.CreateTimer();
        fallback.Interval = TimeSpan.FromSeconds(2);
        fallback.IsRepeating = false;
        bool released = false;
        void Release()
        {
            if (released) return;
            released = true;
            fallback.Stop();
            fallback.Tick -= OnTimeout;
            Microsoft.UI.Xaml.Media.CompositionTarget.Rendering -= OnRendering;
            QueueStartupSteps(window, Begin);
        }
        void OnRendering(object? sender, object args)
        {
            if (root.IsLoaded) Release();
        }
        void OnTimeout(Microsoft.UI.Dispatching.DispatcherQueueTimer timer, object args) => Release();
        fallback.Tick += OnTimeout;
        Microsoft.UI.Xaml.Media.CompositionTarget.Rendering += OnRendering;
        fallback.Start();
    }

    // Post only the next step so normal input can run between independent services.
    private static void QueueStartupSteps(MainWindow window, params Action[] steps) =>
        StartupSteps.Schedule(steps, () => IsExiting, next =>
            window.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () => next()));

    /// <summary>
    /// 插件加载入口：先等主窗口内容 Loaded（弹窗需要 XamlRoot），再在异常退出时询问是否
    /// 以安全模式启动，最后才真正开始异步加载。返回的任务在加载结束后完成，
    /// <see cref="CompletePluginLoadingAsync"/> 依赖它来决定何时刷新导航。
    /// </summary>
    private async Task StartPluginLoadingAsync()
    {
        var root = await WaitForContentXamlRootAsync();
        if (IsExiting) return;
        var safeMode = false;
        try { safeMode = await Services.Plugins.PluginSafeMode.AskOnUncleanExitAsync(root?.XamlRoot); }
        catch { }
        if (IsExiting) return;
        if (safeMode) _window?.DispatcherQueue.TryEnqueue(() => _window?.RefreshToolCategories());
        try { await Services.Plugins.PluginManager.LoadInstalledAsync(); }
        catch { }
        StartupTiming.Mark("plugin discovery pass finished");
    }

    /// <summary>
    /// 后台插件加载完成后的收尾：刷新导航分类，（插件工具的 --open-builtin）补做首次导航。
    /// 隐藏自启时只有声明 startWhenHidden 的后台插件可提前启动，主题类插件仍等 Loaded。
    /// </summary>
    private async Task CompletePluginLoadingAsync(Task pluginLoad, LaunchIntent? deferredIntent)
    {
        try { await pluginLoad; } catch { }
        var window = _window;
        if (window is null || IsExiting) return;

        var steps = new List<Action> { StartupTiming.TraceAction("plugin catalog refresh", () => window.RefreshToolCategories()) };
        // Hidden launches need a second pass when the window is first shown.
        if (window.Content is FrameworkElement root && !root.IsLoaded)
        {
            void OnLoaded(object sender, RoutedEventArgs args)
            {
                root.Loaded -= OnLoaded;
                QueueStartupSteps(window, StartupTiming.TraceActions("plugin hook synchronous dispatch", Services.Plugins.PluginManager.GetStartupSteps()).ToArray());
            }
            root.Loaded += OnLoaded;
        }
        steps.AddRange(StartupTiming.TraceActions("plugin hook synchronous dispatch", Services.Plugins.PluginManager.GetStartupSteps()));
        steps.Add(StartupTiming.TraceAction("schedule pending desktop widgets", () => ComputerPage.RestorePendingWidgets()));
        steps.Add(() =>
        {
            StartupTiming.Mark("plugin hooks dispatched and pending widget restore requested");
            if (deferredIntent is not null) ApplyLaunchIntent(deferredIntent);
        });
        QueueStartupSteps(window, steps.ToArray());
    }

    /// <summary>
    /// 按启动意图导航主窗口。首次启动与「重复启动转发」都走这里，保证两条路径行为一致：
    /// --show-active-intercept → 主动拦截审核页；--open-builtin &lt;id&gt; → 内置工具页并自动执行；
    /// --file-lock &lt;路径&gt; → 文件占用查看并预填路径（更具体，最后判定）。
    /// </summary>
    private void ApplyLaunchIntent(LaunchIntent intent)
    {
        switch (intent.Kind)
        {
            case LaunchIntentKind.ActiveIntercept:
                // 主动拦截 Toast 点击：跳转「流氓软件的克星 → 主动拦截」审核页。
                _window?.NavigateToToolPage(typeof(Pages.RogueCleanerPage), "activeintercept");
                break;

            case LaunchIntentKind.OpenBuiltin:
                // Windows 搜索索引 / 桌面快捷方式启动内置工具。
                if (!string.IsNullOrWhiteSpace(intent.Arg))
                    _window?.NavigateToToolPage(typeof(Pages.BuiltinToolsPage), intent.Arg);
                break;

            case LaunchIntentKind.FileLock:
                // 右键菜单「检测文件占用」：直达工具页，预填路径并自动扫描一次。
                if (!string.IsNullOrWhiteSpace(intent.Arg))
                    _window?.NavigateToToolPage(typeof(Pages.FileLockPage), intent.Arg);
                break;

            case LaunchIntentKind.TaskManagerDetails:
            {
                // 系统任务管理器接管：直接打开「详细信息」独立窗口（与 TaskPeek 同一套界面），
                // 不先显示工具箱主窗再跳转。若本次进程就是被 taskmgr.exe 拉起的，
                // 关闭该窗口即退出，行为与系统任务管理器一致。
                var details = TaskManagerWindow.ShowOrActivate();
                if (details is not null && IsTaskManagerLaunch)
                {
                    details.Closed += (_, _) =>
                    {
                        if (!IsExiting) RequestExit();
                    };
                }
                break;
            }
        }
    }

    /// <summary>
    /// 收到另一个进程的激活请求：唤醒主窗口（从托盘恢复 + 置前），并按请求意图导航。
    /// 在 UI 线程调用；登录自启（--autostart/--hide-ui）已在单实例分支静默退出，不会走到这里。
    /// </summary>
    private void ActivateExisting(LaunchIntent intent)
    {
        var window = _window;
        if (window is null) return;

        try
        {
            // 任务管理器接管：只打开/激活「详细信息」窗口，不把工具箱主窗叫到前台。
            if (intent.Kind == LaunchIntentKind.TaskManagerDetails)
            {
                ApplyLaunchIntent(intent);
                return;
            }

            window.ActivateFromExternal();
            if (intent.Kind != LaunchIntentKind.Normal)
                ApplyLaunchIntent(intent);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SingleInstance] 处理激活请求失败：{ex.Message}");
        }
    }

    /// <summary>处理连接手机的通知点击：恢复窗口并打开连接手机页面（页面 Loaded 时消费待处理目标弹聊天/任务弹窗）。</summary>
    private void OpenPhoneLinkActivation(PhoneLinkActivationRequest? request)
    {
        var window = _window;
        if (window is null) return;
        try
        {
            window.RestoreFromTray();
            var target = request?.Target ?? "";
            if (target == "chat" && PhoneLinkUiState.ChatDialogVisible) return;
            if (target == "jobs" && PhoneLinkUiState.JobsDialogVisible) return;
            if (request is not null) PhoneLinkActivation.SetPending(request.Target, request.JobId);
            window.NavigateToToolPage(typeof(Pages.BuiltinToolsPage), "phone-link");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[PhoneLink] 处理通知点击失败：{ex.Message}");
        }
    }

    /// <summary>
    /// 「第一次连接需要电脑端授权」：手机配对码验证通过后，在电脑上弹窗请用户允许/拒绝。
    /// 无窗口或 60 秒未确认按拒绝处理（手机端会收到 403「电脑端未允许本次连接」）。
    /// </summary>
    private Task<bool> RequestPairApprovalAsync(string deviceName)
    {
        var window = _window;
        if (window is null) return Task.FromResult(false);

        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        window.DispatcherQueue.TryEnqueue(async () =>
        {
            try
            {
                window.RestoreFromTray();
                var confirmed = false;
                var dialog = new TubaWinUi3.Controls.FluentContentDialog
                {
                    XamlRoot = window.Content?.XamlRoot,
                    RequestedTheme = ThemeService.CurrentElementTheme,
                    Title = TubaWinUi3.Services.LocalizationService.L("App_K7", "手机请求连接这台电脑"),
                    Content = new TextBlock
                    {
                        TextWrapping = TextWrapping.Wrap,
                        Text = TubaWinUi3.Services.LocalizationService.F("App_K8", "「{0}」正在请求连接。\n\n允许后，这台手机可以查看电脑信息、执行 PowerShell 命令、安装软件并互传文件；该设备会被记住，下次连接不再询问。", deviceName)
                    },
                    PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("App_K9", "允许"),
                    CloseButtonText = TubaWinUi3.Services.LocalizationService.L("App_K10", "拒绝"),
                    DefaultButton = ContentDialogButton.Primary
                };
                dialog.PrimaryButtonClick += (_, _) => confirmed = true;
                var shown = await ContentDialogGuard.ShowWhenIdleAsync(dialog, TimeSpan.FromSeconds(10));
                tcs.TrySetResult(shown && confirmed);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PhoneLink] 授权弹窗失败：{ex.Message}");
                tcs.TrySetResult(false);
            }
        });

        _ = Task.Run(async () =>
        {
            await Task.Delay(TimeSpan.FromSeconds(60));
            tcs.TrySetResult(false);
        });
        return tcs.Task;
    }

    /// <summary>
    /// 启动失败兜底：把异常写进可上报的日志（错误报告打包会收录 日志目录/crash.log），
    /// 并尽力给用户一个能复制堆栈/打包日志/重新打开的窗口，而不是静默闪退。
    /// </summary>
    private void HandleLaunchFailure(Exception ex)
    {
        // XamlParseException 几乎只有一个来源：主窗口 XBF / 资源包与程序文件不是同一份产物
        // （更新中途被打断、覆盖安装时程序仍在运行、杀软隔离）。点名为用户给出可执行的修复指引。
        var integrity = BuildIntegrityDiagnostic(ex);

        var detail = TubaWinUi3.Services.LocalizationService.F("App_K11", "[{0:yyyy-MM-dd HH:mm:ss.fff}] 启动失败（App.OnLaunched）:\n", DateTime.Now) +
                     TubaWinUi3.Services.LocalizationService.F("App_K12", "版本: {0}  打包: {1}  ", UpdateService.CurrentVersion, RuntimeHelper.IsMsixPackaged) +
                     TubaWinUi3.Services.LocalizationService.F("App_K13", "管理员: {0}  系统: {1}\n", IsRunningAsAdmin(), WindowsVersionText()) +
                     TubaWinUi3.Services.LocalizationService.F("App_K14", "程序: {0}\n", Environment.ProcessPath) +
                     $"{ex}\n" +
                     (integrity.Length > 0 ? integrity + "\n" : string.Empty) +
                     new string('-', 80) + "\n";

        LogService.WriteBlock(LogService.Crash, detail);
        try { Services.GameOverlayAutoService.Log($"启动失败: {ex.Message}\n{ex.StackTrace}"); } catch { }
        Debug.WriteLine(detail);

        _pendingException = ex;
        _pendingFailureHint = integrity;

        // 主窗口没建起来也要留住进程：错误窗口提供复制/打包/重开，是用户唯一能求助的入口
        try
        {
            var errorWindow = new Pages.ErrorWindow();
            _errorWindowOpen = true;
            errorWindow.Closed += (_, _) => _errorWindowOpen = false;
            errorWindow.Activate();
            return;
        }
        catch (Exception fallbackEx)
        {
            Debug.WriteLine($"[Startup] 错误窗口也未能启动: {fallbackEx.Message}");
        }

        // XAML 整体不可用时退回 Win32 消息框，至少让用户知道发生了什么、日志在哪
        try
        {
            MessageBoxW(IntPtr.Zero,
                TubaWinUi3.Services.LocalizationService.F("App_K15", "图吧工具箱启动失败：\n\n{0}: {1}\n\n", ex.GetType().Name, ex.Message) +
                TubaWinUi3.Services.LocalizationService.F("App_K16", "诊断日志：{0}\n", LogService.PathFor(LogService.Crash)) +
                TubaWinUi3.Services.LocalizationService.L("App_K17", "请在「设置 → 错误报告」中打包日志并反馈。"),
                TubaWinUi3.Services.LocalizationService.L("App_K18", "图吧工具箱"), MB_OK | MB_ICONERROR);
        }
        catch { }

        // 连错误窗口都起不来时，提示看完就主动结束：宁可退出，也不要留下无窗口的僵尸进程
        Environment.Exit(1);
    }

    private static string WindowsVersionText()
    {
        try
        {
            var v = Environment.OSVersion.Version;
            return $"{v.Major}.{v.Minor}.{v.Build}";
        }
        catch
        {
            return "未知";
        }
    }

    /// <summary>退出兜底短超时：主窗口不存在 / 关闭请求排不进 UI 队列时，清理根本跑不起来，不必久等。</summary>
    private const int ExitWatchdogShortMs = 3000;

    /// <summary>退出兜底：等待 <c>MainWindow_Closed</c> 清理完成的上限。清理是最重要的收尾，宁可多等。</summary>
    private const int ExitCleanupWaitMs = 20000;

    /// <summary>清理完成后留给 <c>Application.Exit()</c> 自己收尾的时间。</summary>
    private const int ExitPostCleanupGraceMs = 2000;

    private static volatile bool _cleanupFinished;

    /// <summary><c>MainWindow_Closed</c> 的收尾清理已完成（退出看门狗据此判断何时可以强制结束进程）。</summary>
    public static void NotifyCleanupFinished() => _cleanupFinished = true;

    /// <summary>
    /// 请求真正退出程序（托盘菜单「退出」等）。任意线程可调用。
    ///
    /// 流程：关掉主窗口 → <c>MainWindow_Closed</c> 走完整清理（FPS 的 ETW 会话、LiteMonitor 句柄、
    /// 遥测收尾、设置落盘、托盘图标移除）→ 结束进程。绝不能再退回 Process.Kill：
    /// 内核 ETW 会话不会随进程终止回收，残留会让下次启动的帧率采集失效。
    /// </summary>
    public static void RequestExit()
    {
        if (_exiting) return;
        _exiting = true;
        _cleanupFinished = false;

        var window = MainWindow;
        var queue = window?.DispatcherQueue;

        bool cleanupWillRun;
        if (queue is null || queue.HasThreadAccess)
        {
            ExitCore(window);
            cleanupWillRun = window is not null;
        }
        else
        {
            cleanupWillRun = queue.TryEnqueue(() => ExitCore(window));
        }

        // 兜底：第三方控件（WebView2 等）偶尔会拖住消息循环，让 Exit() 迟迟不返回，
        // 留下一个没有窗口的僵尸进程。硬退必须等清理跑完 —— 固定 3 秒硬超时会砍在
        // LiteMonitor/ETW 释放的中途，而那正是这里最不能丢的一步。
        _ = Task.Run(async () =>
        {
            if (cleanupWillRun)
            {
                var deadline = Environment.TickCount64 + ExitCleanupWaitMs;
                while (!_cleanupFinished && Environment.TickCount64 < deadline)
                    await Task.Delay(100);

                if (_cleanupFinished)
                    await Task.Delay(ExitPostCleanupGraceMs);
            }
            else
            {
                await Task.Delay(ExitWatchdogShortMs);
            }

            Environment.Exit(0);
        });
    }

    private static void ExitCore(MainWindow? window)
    {
        try
        {
            window?.CloseForExit();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[App] 关闭主窗口失败（继续退出）: {ex.Message}");
        }

        try
        {
            Current.Exit();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[App] Application.Exit 失败（已忽略）: {ex.Message}");
        }
    }

    /// <summary>
    /// 重启自身（安全模式切换、配置目录切换等）。
    /// <list type="bullet">
    /// <item>必须带 <see cref="LaunchIntent.TakeoverArg"/>：新进程启动时旧实例还在跑，
    /// 不带的话会被单实例闸门当成重复启动转发掉，「重启」变成什么都没发生。</item>
    /// <item>打包版优先用执行别名启动，保留包身份（直接起安装目录里的 exe 会丢身份）。</item>
    /// </list>
    /// 返回 true 表示已拉起新进程并开始退出本进程。
    /// </summary>
    internal static bool TryRestart(params string[] extraArgs)
    {
        try
        {
            var exePath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exePath)) return false;

            var target = exePath;
            if (RuntimeHelper.IsMsixPackaged)
            {
                var alias = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Microsoft", "WindowsApps", FileLockShellMenuContract.ExecutionAlias);
                if (File.Exists(alias)) target = alias;
            }

            var arguments = string.Join(" ", extraArgs.Append(LaunchIntent.TakeoverArg)
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Select(a => a.Contains(' ') ? $"\"{a}\"" : a));

            Process.Start(new ProcessStartInfo(target)
            {
                Arguments = arguments,
                UseShellExecute = true
            });
            RequestExit();
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[App] 重启失败: {ex.Message}");
            return false;
        }
    }

    private const uint MB_OK = 0x00000000;
    private const uint MB_ICONERROR = 0x00000010;

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, EntryPoint = "MessageBoxW")]
    private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    private static async Task RunStartupSequenceAsync()
    {
        // MSIX 下包身份解析失败会回滚到共享 %LocalAppData%（非打包路径）：
        // 工具根/数据目录将指向旧安装版位置，可能启动非打包路径的程序，输出诊断日志
        if (RuntimeHelper.IsPackagedContext && RuntimeHelper.LocalAppDataRootUsedFallback)
        {
            System.Diagnostics.Debug.WriteLine("[Startup] 警告：MSIX 包身份路径解析失败，数据根已回滚到共享 %LocalAppData%，工具根可能指向非打包路径");
        }

        // Steam 加速恢复要读 Hosts / 证书、必要时刷新 DNS：放后台，不占启动首帧。
        _ = Task.Run(() =>
        {
            try { SteamAccelerationService.RecoverOnStartup(); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine("[Steam] 加速恢复失败：" + ex.Message); }
        });
        // 保留硬件预热，与硬件页共用缓存和盘点锁。低配模式跳过后台维护。
        if (!FastModeService.IsFastModeEnabled())
        {
            _ = StartupMaintenance.ScheduleAsync(TubaWinUi3.Services.LocalizationService.L("App_K19", "硬件预热"), TimeSpan.FromSeconds(20), HardwareInfoService.PreloadAsync);
            _ = StartupMaintenance.ScheduleAsync(TubaWinUi3.Services.LocalizationService.L("App_K20", "图标缓存清理"), TimeSpan.FromSeconds(45), () =>
            {
                ToolIconService.CleanExpiredCache();
                return Task.CompletedTask;
            });
        }
        _ = StartupMaintenance.ScheduleAsync(TubaWinUi3.Services.LocalizationService.L("App_K21", "日志与临时文件清理"), TimeSpan.FromSeconds(60), () => Task.Run(() =>
        {
            try { LogService.Prepare(); } catch { }
            try { LogService.EnforceQuota(); } catch { }
            UpdateService.PruneDownloadedUpdates();
            TempCleanupService.CleanTempFiles(olderThanUtc: DateTime.UtcNow.AddDays(-7));
        }), skipInFastMode: false);
        _ = Task.Run(() => ConfigManager.AutoMigratePathsIfNeeded());

        // AI 运行库相关注册一律按需：加速包（NPU/GPU EP）注册会加载 Windows ML 原生运行时，
        // 改为首次使用本地推理前调用 AiRuntimeService.EnsureProvidersRegisteredAsync（见 AiRuntimeGate）。

        // 规则：分类下没有工具就删除。启动时清理历史遗留的空白分类目录
        // （扫描放后台线程，删除与设置写入回 UI 线程）。
        // 低配模式：跳过历史空白分类清理（后台磁盘扫描）。
        if (!FastModeService.IsFastModeEnabled())
        {
            _ = StartupMaintenance.ScheduleAsync(TubaWinUi3.Services.LocalizationService.L("App_K22", "空分类清理"), TimeSpan.FromSeconds(90), () => Task.Run(async () =>
            {
                if (FastModeService.IsFastModeEnabled()) return;

                List<string> emptyCategories;
                try
                {
                    // 与首页共享 single-flight 扫描，避免冷启动并发 GetTools 重复扫盘。
                    await ToolCatalog.GetAllToolsAsync();
                    emptyCategories = ToolCatalog.FindEmptyCategories();
                }
                catch
                {
                    return;
                }

                if (emptyCategories.Count == 0 || MainWindow?.DispatcherQueue is null)
                    return;

                MainWindow.DispatcherQueue.TryEnqueue(() =>
                {
                    var removed = 0;
                    foreach (var name in emptyCategories)
                    {
                        if (ToolCatalog.PruneCategoryIfEmpty(name))
                            removed++;
                    }

                    if (removed > 0)
                    {
                        ToolCatalog.InvalidateTagsCache();
                        if (MainWindow is MainWindow mw)
                            mw.RefreshToolCategories();
                    }
                });
            }));
        }

        // 主动拦截 / 游戏自动监控的进程内运行时统一入口（不再拉起独立后端进程）。
        // 升级后先清理旧版后端计划任务与残留进程，再按设置装配本进程内的运行时。
        if (!RuntimeHelper.IsPackagedContext) ActiveInterceptRuntime.CleanupLegacyBackend();
        using (StartupTiming.Measure("service active intercept sync")) ActiveInterceptService.SyncBackend();

        // 开机自启对账（后台）：迁移旧插件设置、修复指向旧路径/旧版参数的计划任务。
        _ = AutoStartService.ReconcileOnStartupAsync();

        var wizardShown = false;
        try
        {
            // 登录自启 + 隐藏界面时绝不弹首次设置向导：窗口不可见，弹窗等于卡住后台。
            // 任务管理器接管同理：用户要的是任务管理器，不是配置向导。
            if (!IsHiddenStartup && !IsTaskManagerLaunch && AppSettings.Get("SetupCompleted") == null)
            {
                // 等待主窗口内容挂载（XamlRoot 就绪）后再显示向导：
                // Activate() 返回时 XAML 树可能尚未挂载，直接 ShowAsync 会因
                // XamlRoot 为空抛 ArgumentException，导致向导被静默跳过。
                var root = await WaitForContentXamlRootAsync();
                if (root?.XamlRoot is { } xamlRoot)
                {
                    var wizard = new SetupWizardDialog
                    {
                        XamlRoot = xamlRoot,
                        RequestedTheme = ThemeService.CurrentElementTheme
                    };
                    await wizard.ShowAsync();
                    wizardShown = true;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Setup] Wizard failed: {ex.Message}");
        }
        finally
        {
            // 仅当向导确实展示过（用户完成/跳过，或 ContentDialog 正常关闭）才标记完成；
            // 若因 XamlRoot 未就绪等导致根本没有展示机会，保留未完成状态，下次启动再试。
            if (wizardShown)
                AppSettings.Set("SetupCompleted", true);
        }

        if (RuntimeHelper.IsPackagedContext)
        {
            if (!IsHiddenStartup && !IsTaskManagerLaunch && !ToolsBundleService.IsToolsBundleReady())
            {
                await ShowToolsBundleDownloadDialogAsync();
            }
            _ = CheckForToolsUpdateSilentAsync();
        }
        else if (RuntimeHelper.IsLiteBuild)
        {
            // 精简版随包内置必要工具，首启无需下载内核包；
            // 仅当用户此前通过内核包安装过（有版本记录）才静默检查更新。
            if (ToolsBundleService.GetCurrentVersion() is not null)
            {
                _ = CheckForToolsUpdateSilentAsync();
            }
        }

        if (!RuntimeHelper.IsPackagedContext)
        {
            // 更新检查延后 10s 发起，避开启动窗口期的磁盘/网络竞争。
            // 低配模式：跳过全部更新检查，避免启动期联网/扫盘。
            if (!FastModeService.IsFastModeEnabled())
            {
                _ = DelayThenRunAsync(TimeSpan.FromSeconds(10), () =>
                {
                    if (FastModeService.IsFastModeEnabled()) return Task.CompletedTask;
                    return CheckForToolUpdatesSilentAsync();
                });
                _ = DelayThenRunAsync(TimeSpan.FromSeconds(10), () =>
                {
                    if (FastModeService.IsFastModeEnabled()) return Task.CompletedTask;
                    return CheckForUpdateSilentAsync();
                });
            }
        }
        else
        {
            // 低配模式：同样跳过工具更新检查。
            if (!FastModeService.IsFastModeEnabled())
            {
                _ = DelayThenRunAsync(TimeSpan.FromSeconds(10), () =>
                {
                    if (FastModeService.IsFastModeEnabled()) return Task.CompletedTask;
                    return CheckForToolUpdatesSilentAsync();
                });
            }
        }

        // 若用户已启用 Windows 搜索索引注册，启动时刷新快捷方式
        if (ToolVisibilityService.HasSearchSelection)
        {
            _ = DelayThenRunAsync(TimeSpan.FromSeconds(15), () => WindowsSearchIndexService.RegisterAllToolsAsync());
        }
        ToolCatalog.ToolsChanged += () =>
        {
            if (ToolVisibilityService.HasSearchSelection)
                _ = WindowsSearchIndexService.RefreshAsync();
        };
    }

    private static async Task DelayThenRunAsync(TimeSpan delay, Func<Task> action)
    {
        try
        {
            await Task.Delay(delay);
            if (IsExiting) return;
            await action();
        }
        catch { }
    }

    /// <summary>
    /// 等待主窗口内容挂载完成并返回其根 FrameworkElement。
    /// Activate() 返回时 XAML 树可能尚未挂载（XamlRoot 为空），
    /// 等待 Loaded 事件（带超时兜底）以确保拿到有效的 XamlRoot。
    /// </summary>
    private static async Task<FrameworkElement?> WaitForContentXamlRootAsync()
    {
        var window = MainWindow;
        if (window?.Content is not FrameworkElement content)
            return null;

        if (content.XamlRoot is not null)
            return content;

        var tcs = new TaskCompletionSource<FrameworkElement?>(TaskCreationOptions.RunContinuationsAsynchronously);
        RoutedEventHandler handler = null!;
        handler = (_, _) =>
        {
            content.Loaded -= handler;
            tcs.TrySetResult(content);
        };
        content.Loaded += handler;

        var timeout = Task.Delay(TimeSpan.FromSeconds(15));
        var done = await Task.WhenAny(tcs.Task, timeout);
        if (done != tcs.Task)
        {
            content.Loaded -= handler;
            return content.XamlRoot is not null ? content : null;
        }
        return await tcs.Task;
    }

    private static async Task ShowToolsBundleDownloadDialogAsync()
    {
        for (int i = 0; i < 3; i++)
        {
            try
            {
                await Task.Delay(i == 0 ? 300 : 1000);

                if (MainWindow?.Content is FrameworkElement root)
                {
                    // 用户已标记「跳过此版本」时不再自动弹出（仍可手动检查/下载）
                    ToolsBundleUpdateInfo? info = null;
                    try { info = await ToolsBundleService.CheckForToolsUpdateAsync(); }
                    catch { }
                    if (info is not null && info.HasUpdate &&
                        ToolsBundleService.GetSkippedVersion() == info.Version)
                        return;

                    var dialog = new ToolsBundleDownloadDialog
                    {
                        XamlRoot = root.XamlRoot,
                        RequestedTheme = ThemeService.CurrentElementTheme
                    };
                    await dialog.ShowDownloadAsync(info);
                    return;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ToolsBundle] Download dialog attempt {i + 1} failed: {ex.Message}");
            }
        }
    }

    private static async Task CheckForToolsUpdateSilentAsync()
    {
        try
        {
            // 精简版（Lite）便携：内置工具不经 LocalAppData 内核目录，以是否下载过内核包为准
            if (RuntimeHelper.IsLiteBuild)
            {
                if (ToolsBundleService.GetCurrentVersion() is null) return;
            }
            else if (!ToolsBundleService.IsToolsBundleReady())
            {
                return;
            }

            var info = await ToolsBundleService.CheckForToolsUpdateAsync();
            if (info is null || !info.HasUpdate) return;
            if (ToolsBundleService.GetSkippedVersion() == info.Version) return;

            if (MainWindow?.DispatcherQueue is null) return;

            MainWindow.DispatcherQueue.TryEnqueue(async () =>
            {
                try
                {
                    if (MainWindow?.Content is not FrameworkElement root) return;
                    var dialog = new ToolsBundleDownloadDialog
                    {
                        XamlRoot = root.XamlRoot,
                        RequestedTheme = ThemeService.CurrentElementTheme
                    };
                    dialog.SetDescription(TubaWinUi3.Services.LocalizationService.L("App_K23", "发现工具包新版本，建议更新以获取最新工具。"));
                    // ShowDownloadAsync 内部会等已有对话框关闭（如刚弹过的「下载完成」提示）；
                    // 这里再兜一层异常，保证静默检查的 async 回调永远不会把异常抛到全局。
                    await dialog.ShowDownloadAsync(info);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[ToolsBundle] Silent update dialog failed: {ex.Message}");
                }
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ToolsBundle] Update check failed: {ex.Message}");
        }
    }

    private static async Task<bool> CheckForUpdateSilentAsync()
    {
        try
        {
            var update = await UpdateService.CheckForUpdateAsync();
            if (update is null) return false;

            var skipped = UpdateService.GetSkippedVersion();
            if (skipped == update.Version) return false;

            if (MainWindow?.DispatcherQueue is null) return false;

            if (UpdateService.IsUpdateAlreadyDownloaded(update))
            {
                MainWindow.DispatcherQueue.TryEnqueue(() =>
                {
                    if (MainWindow is MainWindow mw)
                        mw.ShowUpdateAlreadyDownloaded(update);
                });
                return true;
            }

            var autoDownload = false;

            MainWindow.DispatcherQueue.TryEnqueue(() =>
            {
                if (MainWindow is MainWindow mw)
                    mw.ShowUpdateBanner(update, autoDownload);
            });

            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Update] Silent check failed: {ex.Message}");
            return false;
        }
    }

    private static async Task CheckForToolUpdatesSilentAsync()
    {
        try
        {
            var updates = await ToolUpdateService.CheckForToolUpdatesAsync();
            if (updates is null || updates.Count == 0) return;

            ToolUpdateService.EnqueueToolUpdates(updates);
        }
        catch { }
    }

    private static Exception? _pendingException;
    private static string _pendingFailureHint = string.Empty;
    private static bool _errorWindowOpen;
    private static bool _errorWindowQueued;

    /// <summary>
    /// 已知的 AI 助手面板（FieldCure ChatPanel）销毁竞态：面板已从界面移除、本轮回复作废，
    /// 异常来自第三方组件对已关闭 WebView2 的收尾渲染（async void 事件里抛出，宿主拦不住），
    /// 记日志留痕即可，不该再弹错误窗口打断用户（Issue #194，详见 ChatPanelCrashFilter）。
    ///
    /// <para><b>两个未处理异常入口都必须先过这里</b>：WinUI 的 Application.UnhandledException
    /// 与 AppDomain 的 UnhandledException。此前只判了前者，用户报告里那条 ChatPanel
    /// 异常正是从 AppDomain 入口漏过去、弹了错误窗口。</para>
    /// </summary>
    private static bool IsIgnorableAiPanelTeardownRace(Exception? ex)
    {
        if (!ChatPanelCrashFilter.IsTeardownRace(ex)) return false;

        try
        {
            TubaWinUi3.Services.Agent.AgentDebugLog.Error(
                TubaWinUi3.Services.LocalizationService.L("App_K24", "[App] AI 面板销毁竞态异常（已忽略，不影响使用）"), ex);
        }
        catch { }

        return true;
    }

    private void OnUnhandledException(object sender, System.UnhandledExceptionEventArgs e)
    {
        var ex = e.ExceptionObject as Exception ?? new Exception(e.ExceptionObject?.ToString() ?? TubaWinUi3.Services.LocalizationService.L("App_K25", "未知错误"));

        // 先过已知噪声过滤，再决定要不要把错误窗口弹给用户
        var ignorable = IsIgnorableAiPanelTeardownRace(ex);
        TelemetryService.TrackException(ex, ignorable ? "AppDomain.ChatPanelTeardownRace" : "AppDomain", fatal: true);
        if (ignorable) return;

        _pendingException = ex;
        NavigateToErrorPage();
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        // 未观察异常（多为第三方库内部后台任务，如 OpenAI SDK 的 SSE 分页在网络
        // 失败重试耗尽后遗留）不应打断用户：记日志并标记已观察即可。
        // 业务路径（provider 流/页面回调）的异常均已各自处理并展示错误气泡。
        TubaWinUi3.Services.Agent.AgentDebugLog.Error(
            TubaWinUi3.Services.LocalizationService.L("App_K26", "[App] 未观察任务异常（已标记观察，不影响使用）"), e.Exception);
        TelemetryService.TrackException(e.Exception, "Task");
        e.SetObserved();
    }

    private void OnWinUIUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        var detail = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] WinUI Unhandled Exception (Handled={e.Handled}):\n" +
                     $"Message: {e.Message}\n{e.Exception}\n" +
                     $"StackTrace:\n{e.Exception?.StackTrace}\n" +
                     $"Inner: {e.Exception?.InnerException}\n" +
                     new string('-', 80) + "\n";
        try
        {
            // 追加而非覆盖：连续崩溃时历史记录都在
            LogService.WriteBlock(LogService.Crash, detail);
            try
            {
                Services.GameOverlayAutoService.Log($"WinUI 未处理异常: {e.Message}\n{e.Exception?.StackTrace}");
            }
            catch { }
        }
        catch { }

        // 未处理异常上报（文本已脱敏，不含用户名/路径）；已知的 AI 面板销毁竞态带专门
        // 来源标记，便于在后台一眼分辨是第三方组件噪声还是真问题。
        try
        {
            var source = ChatPanelCrashFilter.IsTeardownRace(e.Exception) ? "WinUI.ChatPanelTeardownRace" : "WinUI";
            TelemetryService.TrackException(e.Exception, source);
        }
        catch { }

        e.Handled = true;

        if (IsIgnorableAiPanelTeardownRace(e.Exception)) return;

        _pendingException = e.Exception ?? new Exception(
            string.IsNullOrWhiteSpace(e.Message)
                ? TubaWinUi3.Services.LocalizationService.L("App_K27", "XAML 原生层未提供异常对象与消息（可能为 stowed exception / fail-fast）")
                : e.Message);
        NavigateToErrorPage();
    }

    public static Exception? ConsumePendingException()
    {
        var ex = _pendingException;
        _pendingException = null;
        return ex;
    }

    /// <summary>启动失败时附带的文件完整性说明（与 <see cref="ConsumePendingException"/> 同批次消费）。</summary>
    public static string ConsumePendingFailureHint()
    {
        var hint = _pendingFailureHint;
        _pendingFailureHint = string.Empty;
        return hint;
    }

    /// <summary>
    /// 只有 XAML 解析失败才值得做安装完整性检查；其余启动异常与文件无关。
    /// XAML 失败时一定返回一段可照做的修复说明——查不出具体文件也要给步骤，
    /// 否则用户只能看到一个「XAML parsing failed.」的堆栈（Issue #281）。
    /// 检查本身异常时才返回空串。
    /// </summary>
    private static string BuildIntegrityDiagnostic(Exception ex)
    {
        try
        {
            if (!IsXamlParseFailure(ex)) return string.Empty;
            var problems = InstallIntegrityCheck.Inspect(AppContext.BaseDirectory);
            return InstallIntegrityCheck.DescribeXamlFailure(problems);
        }
        catch
        {
            return string.Empty;
        }
    }

    private static bool IsXamlParseFailure(Exception? ex)
    {
        for (var current = ex; current is not null; current = current.InnerException)
        {
            if (current is Microsoft.UI.Xaml.Markup.XamlParseException) return true;
            if (current.Message.Contains("XAML parsing failed", StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private void NavigateToErrorPage()
    {
        // 一次未处理异常往往会在紧接着的多个 DispatcherTimer / 布局回调里重复出现。
        // 这里合并成单个错误窗口，避免几十个 ErrorWindow 同时构建把 UI 线程彻底压死。
        if (_errorWindowQueued || _errorWindowOpen) return;

        var window = _window;
        if (window is null) return;

        _errorWindowQueued = true;
        var enqueued = window.DispatcherQueue.TryEnqueue(() =>
        {
            _errorWindowQueued = false;
            if (_errorWindowOpen) return;

            try
            {
                var errorWindow = new Pages.ErrorWindow();
                _errorWindowOpen = true;
                errorWindow.Closed += (_, _) => _errorWindowOpen = false;
                errorWindow.Activate();
            }
            catch (Exception ex)
            {
                _errorWindowOpen = false;
                Debug.WriteLine($"[ErrorWindow] 错误窗口创建失败: {ex}");
                // XAML 已经不可用时退回 Win32 消息框，至少让用户拿到异常与日志位置。
                try
                {
                    MessageBoxW(IntPtr.Zero,
                        TubaWinUi3.Services.LocalizationService.F("App_K28", "图吧工具箱遇到未处理异常：\n\n{0}: {1}\n\n", ex.GetType().Name, ex.Message) +
                        TubaWinUi3.Services.LocalizationService.F("App_K29", "诊断日志：{0}", LogService.PathFor(LogService.Crash)),
                        TubaWinUi3.Services.LocalizationService.L("App_K30", "图吧工具箱CE - 错误报告"),
                        MB_OK | MB_ICONERROR);
                }
                catch { }
            }
        });
        if (!enqueued) _errorWindowQueued = false;
    }
}

internal static class StartupSteps
{
    internal static void Schedule(Action[] steps, Func<bool> exiting, Action<Action> post)
    {
        var index = 0;
        void Next()
        {
            if (exiting()) return;
            try { steps[index](); }
            catch (Exception ex) { Debug.WriteLine($"[Startup] Step {index} failed: {ex}"); }
            if (++index < steps.Length) post(Next);
        }
        if (steps.Length > 0) post(Next);
    }
}
