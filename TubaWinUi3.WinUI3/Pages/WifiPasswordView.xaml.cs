using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using TubaWinUi3.Services;
using Windows.Storage.Streams;

namespace TubaWinUi3.Pages;

public sealed partial class WifiPasswordView : UserControl
{
    private List<WifiNetwork> _all = [];
    private WifiNetwork? _selected;
    private bool _busy;
    private bool _closed;
    private ContentDialog? _shareDialog;
    private ContentDialog? _detailsDialog;
    private TaskCompletionSource? _detailsClosed;
    private readonly WifiSecretRequests _secretRequests = new();
    private readonly WifiSecretRequests _refreshRequests = new();
    private long _selectionVersion;
    private long _viewVersion;
    private bool _wide;
    private Image? _shareImage;
    private byte[]? _shareBytes;
    private const string MaskedPassword = "••••••••••••";

    private bool _lanBusy;
    private bool _lanScanned;
    private LanNetwork? _lanNetwork;
    private CancellationTokenSource? _lanCts;
    private ContentDialog? _lanDialog;
    private IReadOnlyList<LanDevice> _lanDeviceList = [];

    public WifiPasswordView()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        RegisterPropertyChangedCallback(VisibilityProperty, (_, _) =>
        {
            if (Visibility != Visibility.Visible) InvalidateWifiSelection();
        });
    }

    private void Root_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        bool wide = e.NewSize.Width >= 800;
        if (_wide && !wide) InvalidateWifiSelection(); // the wide detail panel has been hidden
        _wide = wide;
        VisualStateManager.GoToState(this, wide ? "Wide" : "Narrow", false);
    }
    private async void View_Loaded(object sender, RoutedEventArgs e)
    {
        ++_viewVersion;
        _closed = false;
        await RefreshAsync();
        if (!_closed && Sections.SelectedIndex == 1 && !_lanScanned) await ScanLanAsync();
    }
    private void View_Unloaded(object sender, RoutedEventArgs e) => ClearSensitiveData();
    public void ClearSensitiveData()
    {
        ++_viewVersion;
        _closed = true;
        _refreshRequests.Cancel();
        _busy = false;
        InvalidateWifiSelection();
        _detailsDialog?.Hide();
        _lanDialog?.Hide();
        _shareDialog = null;
        // The old narrow dialog owns its detached child until its own finally.
        _lanDialog = null;
        Password.Text = "";
        _all.Clear();
        _selected = null;
        Networks.ItemsSource = null;
        CancelLanScan();
        _lanScanned = false;
        _lanNetwork = null;
        _lanDeviceList = [];
        LanDevices.ItemsSource = null;
    }
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshAsync();
    private async Task RefreshAsync()
    {
        if (_busy || _closed) return;
        _busy = true;
        InvalidateWifiSelection();
        var request = _refreshRequests.Begin();
        RefreshButton.IsEnabled = false;
        LoadingRing.IsActive = true;
        LoadingRing.Visibility = Visibility.Visible;
        Empty.Visibility = Visibility.Collapsed;
        Notice.IsOpen = false;
        try
        {
            var networks = await WifiPasswordService.GetNetworksAsync(request);
            if (_closed || !_refreshRequests.IsCurrent(request)) return;
            _all = networks;
            var current = _all.FirstOrDefault(n => n.IsConnected);
            ConnectionTitle.Text = current is null ? TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3219", "当前未连接已保存的 WiFi") : current.Ssid;
            Summary.Text = TubaWinUi3.Services.LocalizationService.F("WifiPasswordView_K3220", "{0} 个已保存网络  ·  {1} 个已连接  ·  {2} 个开放网络", _all.Count, _all.Count(n => n.IsConnected), _all.Count(n => n.IsOpen));
            ApplyFilter();
        }
        catch (OperationCanceledException) { }
        catch (Exception)
        {
            if (!_closed && _refreshRequests.IsCurrent(request))
            {
                ConnectionTitle.Text = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3221", "无法读取 WiFi 网络");
                Summary.Text = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3222", "请检查无线网卡和 WLAN AutoConfig 服务后重试");
                _all.Clear();
                ApplyFilter();
                ShowNotice(TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3223", "读取网络失败，请检查 WLAN 服务或权限。"), InfoBarSeverity.Error);
            }
        }
        finally
        {
            if (_refreshRequests.IsCurrent(request))
            {
                _refreshRequests.Cancel();
                _busy = false;
                RefreshButton.IsEnabled = true;
                LoadingRing.IsActive = false;
                LoadingRing.Visibility = Visibility.Collapsed;
            }
        }
    }
    private void Search_Changed(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args) => ApplyFilter();
    private void Options_Changed(object sender, SelectionChangedEventArgs e) => ApplyFilter();
    private void ApplyFilter()
    {
        if (Networks is null || Search is null || Filter is null || Sort is null) return;
        var query = Search.Text.Trim();
        var items = _all.Where(n => (n.Ssid.Contains(query, StringComparison.OrdinalIgnoreCase) || n.Authentication.Contains(query, StringComparison.OrdinalIgnoreCase))
            && (Filter.SelectedIndex switch { 1 => n.IsConnected, 2 => n.HasPassword, 3 => n.IsOpen, _ => true }));
        items = Sort.SelectedIndex switch
        {
            1 => items.OrderBy(n => n.Ssid, StringComparer.CurrentCultureIgnoreCase),
            2 => items.OrderByDescending(n => n.Ssid, StringComparer.CurrentCultureIgnoreCase),
            _ => items.OrderByDescending(n => n.IsConnected).ThenBy(n => n.Ssid, StringComparer.CurrentCultureIgnoreCase)
        };
        var visible = items.ToList();
        var previous = _selected;
        Networks.ItemsSource = visible;
        Networks.SelectedItem = visible.Contains(previous!) ? previous : visible.FirstOrDefault();
        ResultCount.Text = TubaWinUi3.Services.LocalizationService.F("WifiPasswordView_K3224", "已保存的网络  ·  {0} / {1}", visible.Count, _all.Count);
        Empty.Visibility = visible.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Text = _all.Count == 0 ? TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3225", "未找到已保存的 WiFi 网络") : TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3226", "没有匹配的网络，试试其他关键词或筛选条件");
        if (visible.Count == 0) SetDetail(null);
    }
    private void Network_Selected(object sender, SelectionChangedEventArgs e) => SetDetail(Networks.SelectedItem as WifiNetwork);
    private void SetDetail(WifiNetwork? network)
    {
        InvalidateWifiSelection();
        _selected = network;
        Reveal.IsChecked = false;
        DetailsButton.IsEnabled = network is not null;
        DetailContent.Visibility = network is null ? Visibility.Collapsed : Visibility.Visible;
        DetailName.Text = network?.Ssid ?? TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3227", "选择一个网络");
        Password.Text = network?.HasPassword == true ? MaskedPassword : "";
        if (network is null) return;
        DetailStatus.Text = network.Status;
        Auth.Text = network.Authentication;
        Cipher.Text = network.Cipher;
        Adapter.Text = network.Adapter;
        AutoConnect.Text = network.AutoConnect ? TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3228", "开启") : TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3229", "关闭");
        HiddenNetwork.Text = network.Hidden ? TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3230", "是") : TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3231", "否");
        PasswordHint.Text = network.IsOpen ? TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3232", "开放网络无需密码，请留意连接安全。") : network.HasPassword ? TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3233", "点击眼睛、复制或分享时，仅读取此网络密码；可能需要读取权限。") : TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3234", "此网络没有已知共享密码，可能使用企业认证或受权限限制。");
        Reveal.IsEnabled = CopyPassword.IsEnabled = network.HasPassword;
        Share.IsEnabled = network.CanShare;
        ToolTipService.SetToolTip(Share, network.CanShare ? TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3235", "使用手机扫码连接") : TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3236", "通用二维码支持开放网络和 WPA/WPA2 共享密码网络"));
    }
    private bool CanAccess(WifiNetwork network) => !_closed && !_busy && Visibility == Visibility.Visible
        && Sections.SelectedIndex == 0 && ReferenceEquals(_selected, network);

    private bool IsCurrent(WifiNetwork network, CancellationToken request) =>
        CanAccess(network) && _secretRequests.IsCurrent(request);

    private void ClearSecret()
    {
        _secretRequests.Cancel();
        // Explicit copy belongs to the user; do not erase unrelated clipboard data.
        if (Password is not null) Password.Text = _selected?.HasPassword == true ? MaskedPassword : "";
        if (Reveal is not null)
        {
            Reveal.IsChecked = false;
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(Reveal, TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3237", "显示密码"));
        }
        if (_shareImage is not null) _shareImage.Source = null;
        _shareImage = null;
        if (_shareBytes is not null) Array.Clear(_shareBytes);
        _shareBytes = null;
        var dialog = _shareDialog;
        _shareDialog = null;
        dialog?.Hide();
    }

    private void InvalidateWifiSelection()
    {
        ++_selectionVersion;
        ClearSecret();
    }

    private CancellationToken BeginSecret()
    {
        ++_selectionVersion;
        ClearSecret();
        return _secretRequests.Begin();
    }

    private async void Reveal_Click(object sender, RoutedEventArgs e)
    {
        var network = _selected;
        bool reveal = Reveal.IsChecked == true;
        if (!reveal || network?.HasPassword != true || !CanAccess(network))
        {
            InvalidateWifiSelection();
            return;
        }

        var request = BeginSecret();
        Reveal.IsChecked = true;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(Reveal, TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3238", "隐藏密码"));
        try
        {
            var password = await WifiPasswordService.GetPasswordAsync(network, request);
            if (IsCurrent(network, request) && Reveal.IsChecked == true) Password.Text = password;
        }
        catch (OperationCanceledException) { }
        catch (Exception)
        {
            if (IsCurrent(network, request))
            {
                ClearSecret();
                ShowNotice(TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3239", "无法读取此网络的密码，请检查权限或刷新后重试。"), InfoBarSeverity.Warning);
            }
        }
    }

    private async void CopyPassword_Click(object sender, RoutedEventArgs e)
    {
        var network = _selected;
        if (network?.HasPassword != true || !CanAccess(network)) return;
        var request = BeginSecret();
        try
        {
            var password = await WifiPasswordService.GetPasswordAsync(network, request);
            if (IsCurrent(network, request)) Copy(password, TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3240", "密码已复制"));
        }
        catch (OperationCanceledException) { }
        catch (Exception)
        {
            if (IsCurrent(network, request))
                ShowNotice(TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3241", "无法读取此网络的密码，请检查权限或刷新后重试。"), InfoBarSeverity.Warning);
        }
        finally
        {
            if (IsCurrent(network, request)) ClearSecret();
        }
    }
    private void CopyName_Click(object sender, RoutedEventArgs e) { if (_selected is not null) Copy(_selected.Ssid, TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3242", "网络名称已复制")); }
    private void Copy(string text, string message)
    {
        if (CopyText(text)) ShowNotice(message, InfoBarSeverity.Success);
        else ShowNotice(TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3243", "复制失败：剪贴板当前不可用，请重试。"), InfoBarSeverity.Error);
    }
    private static bool CopyText(string text) => ClipboardService.TrySetText(text).Success;
    private async void Details_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is not { } network || !CanAccess(network) || _detailsClosed is not null) return;
        var view = _viewVersion;
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _detailsClosed = completion;
        var content = DetailPanel.Child;
        DetailPanel.Child = null;
        ContentDialog? dialog = null;
        try
        {
            dialog = new ContentDialog { XamlRoot = XamlRoot, Title = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3244", "网络详情"), Content = content, CloseButtonText = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3245", "关闭") };
            _detailsDialog = dialog;
            await dialog.ShowAsync();
        }
        catch (Exception) { if (!_closed && _viewVersion == view) ShowNotice(TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3246", "无法打开网络详情。"), InfoBarSeverity.Error); }
        finally
        {
            if (dialog is not null) dialog.Content = null;
            DetailPanel.Child = content;
            if (ReferenceEquals(_detailsDialog, dialog)) _detailsDialog = null;
            // Closing the narrow detail dialog hides any displayed or pending secret.
            if (_viewVersion == view) ClearSecret();
            if (ReferenceEquals(_detailsClosed, completion)) _detailsClosed = null;
            completion.TrySetResult();
        }
    }
    private async void Share_Click(object sender, RoutedEventArgs e)
    {
        var network = _selected;
        if (network?.CanShare != true || _shareDialog is not null || !CanAccess(network)) return;
        var version = ++_selectionVersion;
        var detailsClosed = _detailsClosed?.Task;
        _detailsDialog?.Hide();
        if (detailsClosed is not null) await detailsClosed;
        if (!CanAccess(network) || _selectionVersion != version) return;

        var request = BeginSecret();
        byte[]? bytes = null;
        Image? image = null;
        ContentDialog? dialog = null;
        try
        {
            // Open networks require no key read. Each protected QR fetches only this profile.
            string? password = network.IsOpen ? null : await WifiPasswordService.GetPasswordAsync(network, request);
            if (!IsCurrent(network, request)) return;
            bytes = QrCodeGenerator.GeneratePng(network.QrPayload(password), 360);
            password = null;
            _shareBytes = bytes;
            using (var stream = new InMemoryRandomAccessStream())
            {
                await stream.WriteAsync(bytes.AsBuffer());
                if (!IsCurrent(network, request)) return;
                stream.Seek(0);
                var bitmap = new BitmapImage();
                await bitmap.SetSourceAsync(stream);
                if (!IsCurrent(network, request)) return;
                image = new Image { Source = bitmap, Width = 260, Height = 260 };
            }
            _shareImage = image;
            var panel = new StackPanel { Spacing = 16, Children =
            {
                new TextBlock { Text = network.Ssid, FontSize = 20, TextWrapping = TextWrapping.Wrap },
                image,
                new TextBlock { Text = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3247", "用手机相机扫码连接。二维码包含此网络凭据，请仅向信任的人展示。"), TextWrapping = TextWrapping.Wrap }
            }};
            dialog = new ContentDialog { XamlRoot = XamlRoot, Title = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3248", "扫码连接 WiFi"), Content = panel, CloseButtonText = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3249", "关闭"), PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3250", "保存二维码") };
            _shareDialog = dialog;
            var result = await dialog.ShowAsync();
            if (result == ContentDialogResult.Primary && IsCurrent(network, request))
            {
                var path = Win32Dialogs.PickSave("PNG 图片\0*.png\0", "png", TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3251", "WiFi-二维码.png"));
                if (path is not null && IsCurrent(network, request))
                {
                    // An explicit save owns a temporary independent buffer while the user-visible one is cleared.
                    var saved = bytes.ToArray();
                    try
                    {
                        await System.IO.File.WriteAllBytesAsync(path, saved, request);
                        if (IsCurrent(network, request)) ShowNotice(TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3252", "二维码已保存"), InfoBarSeverity.Success);
                    }
                    finally { Array.Clear(saved); }
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception)
        {
            if (IsCurrent(network, request))
                ShowNotice(TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3253", "无法生成或保存此网络的二维码，请检查读取权限或重试。"), InfoBarSeverity.Warning);
        }
        finally
        {
            if (image is not null) image.Source = null;
            if (dialog is not null) dialog.Content = null;
            if (bytes is not null) Array.Clear(bytes);
            if (ReferenceEquals(_shareDialog, dialog)) _shareDialog = null;
            if (ReferenceEquals(_shareImage, image)) _shareImage = null;
            if (ReferenceEquals(_shareBytes, bytes)) _shareBytes = null;
            if (IsCurrent(network, request)) ClearSecret();
        }
    }
    private async void Settings_Click(object sender, RoutedEventArgs e)
    {
        try { if (!await Windows.System.Launcher.LaunchUriAsync(new Uri("ms-settings:network-wifi"))) ShowNotice(TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3254", "无法打开 Windows WiFi 设置"), InfoBarSeverity.Warning); }
        catch (Exception ex) { ShowNotice(ex.Message, InfoBarSeverity.Error); }
    }
    private void ShowNotice(string message, InfoBarSeverity severity) { Notice.Message = message; Notice.Severity = severity; Notice.IsOpen = true; }

    #region 局域网设备

    private async void Sections_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Sections.SelectedIndex != 0) InvalidateWifiSelection();
        if (Sections.SelectedIndex == 1 && !_lanScanned && !_closed) await ScanLanAsync();
    }
    private async void ScanLan_Click(object sender, RoutedEventArgs e) => await ScanLanAsync();
    private async void Router_Click(object sender, RoutedEventArgs e) => await OpenRouterAsync();

    private async Task ScanLanAsync()
    {
        if (_lanBusy || _closed) return;
        _lanBusy = true;
        ScanLanButton.IsEnabled = false;
        LanLoading.IsActive = true;
        LanLoading.Visibility = Visibility.Visible;
        LanEmpty.Visibility = Visibility.Collapsed;
        LanNotice.IsOpen = false;
        LanDevices.ItemsSource = null;
        _lanDeviceList = [];
        LanCount.Text = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3255", "正在扫描局域网…");

        var cts = new CancellationTokenSource();
        _lanCts = cts;
        try
        {
            var network = LanDeviceService.GetActiveNetwork();
            if (network is null)
            {
                LanTitle.Text = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3256", "未找到局域网连接");
                LanSummary.Text = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3257", "请先连接 WiFi 或网线后重试");
                RouterButton.IsEnabled = false;
                LanCount.Text = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3258", "局域网设备");
                LanEmptyText.Text = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3259", "没有可扫描的网络");
                LanEmpty.Visibility = Visibility.Visible;
                return;
            }

            _lanNetwork = network;
            RouterButton.IsEnabled = true;
            LanTitle.Text = $"{network.InterfaceName}  ·  {network.SubnetLabel}";
            RouterButton.IsEnabled = network.Gateway is not null;

            var progress = new Progress<string>(text => { if (!_closed) LanSummary.Text = text; });
            var result = await LanDeviceService.ScanAsync(progress, cts.Token);
            if (_closed) return;

            _lanNetwork = result.Network;
            _lanScanned = true;
            _lanDeviceList = result.Devices;
            LanDevices.ItemsSource = _lanDeviceList;

            var gateway = result.Network.Gateway is { } address ? TubaWinUi3.Services.LocalizationService.F("WifiPasswordView_K3260", "网关 {0}", address) : TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3261", "未找到网关");
            LanSummary.Text = TubaWinUi3.Services.LocalizationService.F("WifiPasswordView_K3262", "本机 {0} · {1} · 探测 {2} 个地址", result.Network.LocalAddress, gateway, result.ProbedHosts)
                + (result.Truncated ? TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3263", "（网段较大，已限制扫描数量）") : "");
            LanCount.Text = TubaWinUi3.Services.LocalizationService.F("WifiPasswordView_K3264", "局域网设备  ·  {0} 台", result.Devices.Count);
            LanEmptyText.Text = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3265", "没有发现局域网设备，对方可能处于休眠，或已开启网络隔离");
            LanEmpty.Visibility = result.Devices.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            // 反查主机名不绑定扫描的 CTS：扫描结束时 CTS 会被释放，而 DNS 查询还在后台跑。
            // 每次查询 800ms 超时 + 并发 16，独立完成即可（只回填 HostName，无 UI 副作用）。
            _ = LanDeviceService.ResolveHostNamesAsync(result.Devices);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (!_closed)
            {
                LanCount.Text = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3266", "局域网设备");
                LanTitle.Text = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3267", "扫描失败");
                ShowLanNotice(TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3268", "扫描失败：") + ex.Message, InfoBarSeverity.Error);
                LanEmptyText.Text = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3269", "扫描未完成，请重试");
                LanEmpty.Visibility = Visibility.Visible;
            }
        }
        finally
        {
            if (ReferenceEquals(_lanCts, cts)) _lanCts = null;
            cts.Dispose();
            _lanBusy = false;
            ScanLanButton.IsEnabled = true;
            LanLoading.IsActive = false;
            LanLoading.Visibility = Visibility.Collapsed;
        }
    }

    private void CancelLanScan()
    {
        var cts = _lanCts;
        _lanCts = null;
        try { cts?.Cancel(); } catch { }
    }

    private async Task OpenRouterAsync()
    {
        var gateway = _lanNetwork?.Gateway;
        if (gateway is null)
        {
            ShowLanNotice(TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3270", "未找到默认网关，请手动在浏览器打开路由器地址"), InfoBarSeverity.Warning);
            return;
        }

        var url = $"http://{gateway}/";
        try
        {
            if (!await Windows.System.Launcher.LaunchUriAsync(new Uri(url)))
                ShowLanNotice(TubaWinUi3.Services.LocalizationService.F("WifiPasswordView_K3271", "无法打开浏览器，请手动访问 {0}", url), InfoBarSeverity.Warning);
        }
        catch (Exception ex) { ShowLanNotice(TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3272", "打开路由器管理页失败：") + ex.Message, InfoBarSeverity.Error); }
    }

    private async void LanDevice_Click(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is LanDevice device) await ShowLanDeviceDialogAsync(device);
    }

    private async Task ShowLanDeviceDialogAsync(LanDevice device)
    {
        if (_closed || _lanDialog is not null) return;

        var facts = new Grid { ColumnSpacing = 18, RowSpacing = 8 };
        facts.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        facts.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        void AddFact(string label, string value)
        {
            var row = facts.RowDefinitions.Count;
            facts.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var labelBlock = new TextBlock { Text = label, Opacity = 0.7, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Top };
            var valueBlock = new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true };
            Grid.SetRow(labelBlock, row);
            Grid.SetRow(valueBlock, row);
            Grid.SetColumn(valueBlock, 1);
            facts.Children.Add(labelBlock);
            facts.Children.Add(valueBlock);
        }

        AddFact("IP 地址", device.Ip);
        AddFact("MAC 地址", device.Mac);
        if (device.Vendor.Length > 0) AddFact("厂商", device.Vendor);
        if (device.HostName.Length > 0) AddFact(TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3273", "主机名"), device.HostName);
        AddFact("类型", device.IsSelf ? TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3274", "本机") : device.IsGateway ? TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3275", "网关 / 路由器") : TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3276", "局域网设备"));

        var routerHelp = device.CanKick;
        var panel = new StackPanel { Spacing = 14 };
        panel.Children.Add(facts);
        if (routerHelp)
        {
            panel.Children.Add(new TextBlock
            {
                Text = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3277", "如果要限制这台设备联网，需要在路由器上操作：把上面的 MAC 地址加入「设备管理 / 访问控制 / MAC 过滤」黑名单，路由器就会拒绝它连入，重启路由器后依然有效。\n\n不同品牌的菜单名称略有差异；路由器管理页通常就是同一网段的网关地址。"),
                TextWrapping = TextWrapping.Wrap
            });
        }

        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            RequestedTheme = ThemeService.CurrentElementTheme,
            Title = device.DisplayName,
            Content = panel,
            CloseButtonText = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3278", "关闭")
        };
        if (routerHelp)
        {
            dialog.PrimaryButtonText = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3279", "复制 MAC");
            dialog.SecondaryButtonText = TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3280", "打开路由器");
        }

        _lanDialog = dialog;
        try
        {
            var result = await dialog.ShowAsync();
            if (result == ContentDialogResult.Primary)
            {
                if (CopyText(device.Mac)) ShowLanNotice(TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3281", "MAC 地址已复制，在路由器黑名单中粘贴即可"), InfoBarSeverity.Success);
                else ShowLanNotice(TubaWinUi3.Services.LocalizationService.L("WifiPasswordView_K3282", "复制失败：剪贴板当前不可用"), InfoBarSeverity.Error);
            }
            else if (result == ContentDialogResult.Secondary)
            {
                await OpenRouterAsync();
            }
        }
        catch (Exception ex) { if (!_closed) ShowLanNotice(ex.Message, InfoBarSeverity.Error); }
        finally
        {
            dialog.Content = null;
            _lanDialog = null;
        }
    }

    private void ShowLanNotice(string message, InfoBarSeverity severity)
    {
        LanNotice.Message = message;
        LanNotice.Severity = severity;
        LanNotice.IsOpen = true;
    }

    #endregion
}
