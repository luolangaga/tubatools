using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Controls;
using Windows.UI;

namespace TubaWinUi3.Services;

public sealed class LanFileShareTool : IBuiltinTool
{
    public string Id => "lan-file-share";
    public string Name => LocalizationService.L("Builtin_lan-file-share_Name", "局域网文件分享");
    public string Description => LocalizationService.L("Builtin_lan-file-share_Desc", "在局域网内创建加密文件分享服务，其他设备可通过浏览器访问和下载文件，支持拖拽上传。");
    public string Glyph => "\uE8F1";
    public string Category => "网络工具";
    public BuiltinToolKind Kind => BuiltinToolKind.Dialog;

    public Task ExecuteAsync(BuiltinToolContext context)
    {
        App.MainWindow?.NavigateToToolPage(typeof(LanFileSharePage));
        return Task.CompletedTask;
    }
}

public sealed partial class LanFileSharePage : Page
{
    private WebView2? _webView;
    private StackPanel _controlBar = null!;
    private TextBlock _statusText = null!;
    private TextBlock _urlText = null!;
    private Button _startBtn = null!;
    private Button _stopBtn = null!;
    private Button _openBrowserBtn = null!;
    private Button _copyUrlBtn = null!;
    private Button _openDirBtn = null!;
    private NumberBox _portBox = null!;
    private TextBlock _fileCountText = null!;
    private Grid _webViewHost = null!;
    private StackPanel _loadingPanel = null!;
    private ProgressRing _loadingRing = null!;
    private TextBlock _loadingText = null!;
    private StackPanel _errorPanel = null!;
    private TextBlock _errorTitle = null!;
    private TextBlock _errorMessage = null!;
    private Button _retryBtn = null!;
    private bool _closed = true;
    private CancellationTokenSource? _pageLifetime;
    private int _operation;

    public LanFileSharePage()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        Content = BuildContent();

        Loaded += OnPageLoaded;
        Unloaded += OnPageUnloaded;
        UpdateUI();
    }

    private void OnPageLoaded(object sender, RoutedEventArgs e)
    {
        if (!_closed) return;
        _closed = false;
        _pageLifetime = new();
        _loadingRing.IsActive = false;
        _loadingPanel.Visibility = Visibility.Collapsed;
        _errorPanel.Visibility = Visibility.Collapsed;
        LanFileShareService.StateChanged += OnStateChanged;
        UpdateUI();
    }

    private bool IsCurrent(int operation) => !_closed && operation == _operation;

    private void OnPageUnloaded(object sender, RoutedEventArgs e) => OnClosed(sender, e);

    private Grid BuildContent()
    {
        var header = new ToolPageHeader
        {
            ToolId = "lan-file-share",
            Title = TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3435", "局域网文件分享"),
            Subtitle = TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3436", "复制完整链接分享；浏览器首次访问请核对地址提示中的证书指纹"),
            Glyph = "\uE8F1"
        };

        _statusText = new TextBlock { FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };

        _urlText = new TextBlock
        {
            FontSize = 12,
            Foreground = new SolidColorBrush(ThemeColors.AccentBlue),
            VerticalAlignment = VerticalAlignment.Center,
            IsTextSelectionEnabled = true
        };

        _portBox = new NumberBox
        {
            Minimum = 1024, Maximum = 65535, Value = LanFileShareService.Port,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact,
            MinWidth = 100
        };
        _portBox.ValueChanged += (_, _) => LanFileShareService.SetPort((int)_portBox.Value);

        _startBtn = new Button
        {
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { new FontIcon { Glyph = "\uE768", FontSize = 12 }, new TextBlock { Text = "启动" } } },
            Style = App.Current.Resources["AccentButtonStyle"] as Style
        };
        _startBtn.Click += async (_, _) => await StartServerAsync();

        _stopBtn = new Button
        {
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { new FontIcon { Glyph = "\uE71A", FontSize = 12 }, new TextBlock { Text = TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3437", "停止") } } },
            Visibility = Visibility.Collapsed
        };
        _stopBtn.Click += async (_, _) => await StopServerAsync();

        _openBrowserBtn = new Button
        {
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { new FontIcon { Glyph = "\uE774", FontSize = 12 }, new TextBlock { Text = TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3438", "在浏览器打开") } } },
            Visibility = Visibility.Collapsed
        };
        _openBrowserBtn.Click += (_, _) => OpenInBrowser();

        _copyUrlBtn = new Button
        {
            Content = new FontIcon { Glyph = "\uE8C8", FontSize = 12 },
            Visibility = Visibility.Collapsed,
            Padding = new Thickness(6, 4, 6, 4)
        };
        ToolTipService.SetToolTip(_copyUrlBtn, TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3439", "复制地址"));
        _copyUrlBtn.Click += (_, _) => CopyUrl();

        _openDirBtn = new Button
        {
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { new FontIcon { Glyph = "\uED25", FontSize = 12 }, new TextBlock { Text = TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3440", "打开目录") } } },
            Visibility = Visibility.Collapsed
        };
        _openDirBtn.Click += (_, _) => OpenShareDir();

        _fileCountText = new TextBlock { FontSize = 12, Opacity = 0.68, VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed };

        var leftStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { _statusText, _portBox, _urlText, _copyUrlBtn, _fileCountText } };
        var rightStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { _openDirBtn, _openBrowserBtn, _startBtn, _stopBtn } };

        var controlRow = new Grid { Padding = new Thickness(24, 0, 24, 8) };
        controlRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        controlRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        controlRow.Children.Add(leftStack); Grid.SetColumn(leftStack, 0);
        controlRow.Children.Add(rightStack); Grid.SetColumn(rightStack, 1);

        _controlBar = new StackPanel { Spacing = 4, Children = { header, controlRow } };

        _loadingRing = new ProgressRing { Width = 40, Height = 40, IsActive = true };
        _loadingText = new TextBlock { Text = TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3441", "正在启动服务..."), FontSize = 14, Opacity = 0.68 };
        _loadingPanel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Spacing = 8, Visibility = Visibility.Collapsed, Children = { _loadingRing, _loadingText } };

        _errorTitle = new TextBlock { Text = TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3442", "启动失败"), FontSize = 18, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        _errorMessage = new TextBlock { FontSize = 14, Opacity = 0.78, TextWrapping = TextWrapping.Wrap, MaxWidth = 400 };
        _retryBtn = new Button { Content = TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3443", "重试"), Style = App.Current.Resources["AccentButtonStyle"] as Style };
        _retryBtn.Click += async (_, _) => await StartServerAsync();
        _errorPanel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Spacing = 12, Visibility = Visibility.Collapsed, Children = { new FontIcon { Glyph = "\uE783", FontSize = 48, Foreground = new SolidColorBrush(ThemeColors.AccentRed) }, _errorTitle, _errorMessage, _retryBtn } };

        _webViewHost = new Grid();

        var root = new Grid { RowSpacing = 0 };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        root.Children.Add(_controlBar); Grid.SetRow(_controlBar, 0);
        root.Children.Add(_loadingPanel); Grid.SetRow(_loadingPanel, 1);
        root.Children.Add(_errorPanel); Grid.SetRow(_errorPanel, 1);
        root.Children.Add(_webViewHost); Grid.SetRow(_webViewHost, 1);

        return root;
    }

    private async Task StartServerAsync()
    {
        if (_closed || _pageLifetime == null || LanFileShareService.IsStarting ||
            LanFileShareService.IsStopping || LanFileShareService.IsRunning) return;
        int operation = ++_operation;
        var cancellationToken = _pageLifetime.Token;
        _loadingText.Text = TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3444", "正在启动服务...");
        _loadingRing.IsActive = true;
        _loadingPanel.Visibility = Visibility.Visible;
        _errorPanel.Visibility = Visibility.Collapsed;
        _webViewHost.Visibility = Visibility.Collapsed;

        try
        {
            var start = LanFileShareService.StartAsync(cancellationToken);
            UpdateUI();
            await start;
            if (!IsCurrent(operation) || !LanFileShareService.IsRunning) return;
            _loadingPanel.Visibility = Visibility.Collapsed;
            _loadingRing.IsActive = false;
            _webViewHost.Visibility = Visibility.Visible;
            await InitWebViewAsync(operation, cancellationToken);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (!IsCurrent(operation)) return;
            _errorTitle.Text = TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3445", "启动失败");
            _errorPanel.Visibility = Visibility.Visible;
            _errorMessage.Text = ex.Message;
        }
        finally
        {
            if (IsCurrent(operation))
            {
                _loadingPanel.Visibility = Visibility.Collapsed;
                _loadingRing.IsActive = false;
                UpdateUI();
            }
        }
    }

    private async Task StopServerAsync()
    {
        if (_closed || LanFileShareService.IsStopping) return;
        int operation = ++_operation;
        _loadingText.Text = TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3446", "正在停止服务...");
        _loadingRing.IsActive = true;
        _loadingPanel.Visibility = Visibility.Visible;
        _errorPanel.Visibility = Visibility.Collapsed;
        // Revoke the sharing link before closing browser content. This returns
        // immediately even while a start or active transfer is being cancelled.
        var stopping = LanFileShareService.StopAsync();
        CloseWebView();
        UpdateUI();
        try { await stopping; }
        catch (Exception ex)
        {
            if (!IsCurrent(operation)) return;
            _errorTitle.Text = TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3447", "停止失败");
            _errorMessage.Text = ex.Message;
            _errorPanel.Visibility = Visibility.Visible;
        }
        finally
        {
            if (IsCurrent(operation))
            {
                _loadingPanel.Visibility = Visibility.Collapsed;
                _loadingRing.IsActive = false;
                UpdateUI();
            }
        }
    }

    private void CloseWebView()
    {
        _webViewHost.Visibility = Visibility.Collapsed;
        var view = _webView;
        _webView = null; // stale initialization must not navigate a new view
        if (view == null) return;
        _webViewHost.Children.Remove(view);
        // WebView2 must close on its UI thread, but do not perform its COM
        // teardown inside the button/pagenavigation event itself.
        void Close()
        {
            try { view.CoreWebView2?.Stop(); } catch { }
            try { view.Close(); } catch { }
        }
        if (!DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low,Close)) Close();
    }

    private async Task InitWebViewAsync(int operation, CancellationToken cancellationToken)
    {
        if (_webView is not null || !IsCurrent(operation)) return;
        var view = new WebView2
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        _webView = view;
        _webViewHost.Children.Clear();
        _webViewHost.Children.Add(view);

        bool Current() => IsCurrent(operation) && !cancellationToken.IsCancellationRequested &&
            ReferenceEquals(_webView, view) && LanFileShareService.IsRunning;
        try
        {
            var environment = await WebView2EnvironmentService.GetAsync();
            if (!Current()) return;
            await view.EnsureCoreWebView2Async(environment);
            if (!Current()) return;
            view.CoreWebView2.ServerCertificateErrorDetected += (_, args) =>
            {
                args.Action = Current() && Uri.TryCreate(args.RequestUri, UriKind.Absolute, out var uri)
                    && uri.Scheme == "https" && uri.Host == "127.0.0.1" && uri.Port == LanFileShareService.Port
                    && LanHttpsServer.MatchesCertificate(args.ServerCertificate.ToPemEncoding())
                    ? Microsoft.Web.WebView2.Core.CoreWebView2ServerCertificateErrorAction.AlwaysAllow
                    : Microsoft.Web.WebView2.Core.CoreWebView2ServerCertificateErrorAction.Cancel;
            };
            var url = LanFileShareService.BuildAccessUrl("127.0.0.1");
            view.CoreWebView2.Navigate(url);
        }
        catch (Exception ex)
        {
            if (!Current()) return;
            _errorTitle.Text = TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3448", "WebView2 初始化失败");
            _errorMessage.Text = TubaWinUi3.Services.LocalizationService.F("LanFileSharePage_K3449", "请确保已安装 WebView2 Runtime。\n\n{0}", ex.Message);
            _webViewHost.Visibility = Visibility.Collapsed;
            _errorPanel.Visibility = Visibility.Visible;
        }
    }

    private void OpenInBrowser()
    {
        if (!LanFileShareService.IsRunning) return;
        var url = LanFileShareService.BuildAccessUrl();
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = url, UseShellExecute = true });
        }
        catch { }
    }

    private void CopyUrl()
    {
        if (!LanFileShareService.IsRunning) return;
        var url = LanFileShareService.BuildAccessUrl();
        // 统一走 ClipboardService（占用重试 + 失败留痕），不再直连 WinRT 剪贴板
        ClipboardService.TrySetText(url);
    }

    private void OpenShareDir()
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = LanFileShareService.ShareDir, UseShellExecute = true });
        }
        catch { }
    }

    private void OnStateChanged()
    {
        if (_closed) return;
        DispatcherQueue.TryEnqueue(() =>
        {
            if (_closed) return;
            UpdateUI();
        });
    }

    private void UpdateUI()
    {
        var running = LanFileShareService.IsRunning;
        var starting = LanFileShareService.IsStarting;
        var stopping = LanFileShareService.IsStopping;

        _statusText.Text = stopping ? TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3450", "正在停止") : starting ? TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3451", "正在启动") : running ? TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3452", "● 运行中") : TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3453", "○ 已停止");
        _statusText.Foreground = new SolidColorBrush(running ? ThemeColors.AccentGreen : ThemeColors.DimText);

        if (running)
        {
            var ip = LanFileShareService.GetLocalIp();
            var port = LanFileShareService.Port;
            _urlText.Text = $"https://{ip}:{port}/";
            ToolTipService.SetToolTip(_urlText, TubaWinUi3.Services.LocalizationService.L("LanFileSharePage_K3454", "请复制完整分享链接。浏览器首次访问时核对证书 SHA-256：\n") + LanFileShareService.CertificateFingerprint);
            _fileCountText.Text = TubaWinUi3.Services.LocalizationService.F("LanFileSharePage_K3455", "{0} 个文件", LanFileShareService.SharedFiles.Count);
        }
        else
        {
            _urlText.Text = "";
            _fileCountText.Text = "";
        }

        _startBtn.Visibility = running || starting || stopping ? Visibility.Collapsed : Visibility.Visible;
        _stopBtn.Visibility = running || starting || stopping ? Visibility.Visible : Visibility.Collapsed;
        _stopBtn.IsEnabled = !stopping;
        _openBrowserBtn.Visibility = running ? Visibility.Visible : Visibility.Collapsed;
        _copyUrlBtn.Visibility = running ? Visibility.Visible : Visibility.Collapsed;
        _openDirBtn.Visibility = running ? Visibility.Visible : Visibility.Collapsed;
        _fileCountText.Visibility = running ? Visibility.Visible : Visibility.Collapsed;
        _portBox.IsEnabled = !running && !starting && !stopping;
    }

    private async void OnClosed(object sender, RoutedEventArgs e)
    {
        if (_closed) return;
        _closed = true;
        ++_operation; // prevent late Start/WebView continuations touching this page
        LanFileShareService.StateChanged -= OnStateChanged;
        var lifetime = _pageLifetime;
        _pageLifetime = null;
        _loadingRing.IsActive = false;
        var stopping = LanFileShareService.StopAsync();
        CloseWebView();
        try { if (lifetime != null) await lifetime.CancelAsync(); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.GetType().Name); }
        try { await stopping; }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.GetType().Name); }
        finally { lifetime?.Dispose(); }
    }
}
