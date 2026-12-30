using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.Models;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

/// <summary>
/// 主机向导：选游戏 → 确认端口 → 拿到地址和邀请方式。
/// 环境没准备好时由调用方先跑 <see cref="GameTunnelSetupDialog"/>，这里不再嵌套对话框。
/// </summary>
public sealed partial class GameTunnelHostDialog : ContentDialog
{
    private const int TotalSteps = 3;

    private int _step = 1;
    private TunnelGameCard? _selected;
    private InviteInfo? _invite;
    private bool _busy;
    private bool _inviteReady;
    private int _editingCustomGameIndex = -1;

    /// <summary>主页点某张游戏卡进来时预选的游戏；null = 沿用上次选的那个。</summary>
    private readonly string? _initialPresetId;

    /// <summary>主页点「查看当前邀请」进来：直接落到第 3 步，用同一份联机信息重建邀请面板。</summary>
    private readonly bool _resumeInvite;

    /// <summary>关闭时是否已经拿到可用的邀请（主页据此显示「联机中」）。</summary>
    public bool InviteReady => _inviteReady;

    /// <summary>本次联机信息，供主页复用（再次邀请朋友时用）。</summary>
    public InviteInfo? Invite => _invite;

    public GameTunnelHostDialog(XamlRoot xamlRoot, string? presetId = null, bool resumeInvite = false)
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);
        TubaWinUi3.Services.FluentDialogLayout.Attach(this);
        XamlRoot = xamlRoot;
        RequestedTheme = ThemeService.CurrentElementTheme;
        _initialPresetId = presetId;
        _resumeInvite = resumeInvite;

        // 邀请码没生成出来时必须说清楚「朋友现在还用不了」，
        // 否则用户会以为地址给出去了就能连（之前就是这样误导人的）
        InvitePanel.InviteStateChanged += (_, ready) => UpdateInviteStatus(ready);
    }

    private void UpdateInviteStatus(bool roomReady)
    {
        RoomStatusText.Text = roomReady
            ? TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1357", "房间已开启 ✓ 把房间码或邀请文案发给朋友，他加入后在游戏里填上面的地址即可。你保持游戏开着就行。")
            : TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1358", "房间还在准备中——等网络就绪后这里会变成可用的邀请。");
    }

    public async Task<bool> RunAsync()
    {
        LoadGames();

        // 「查看当前房间」：房间已经在运行，直接用现成的信息画第 3 步。
        if (_resumeInvite && TunnelSession.Instance is { IsActive: true, Invite: { } invite })
        {
            PortBox.Value = invite.Port;
            PrefillStep3(invite);
            _ = ResumeInviteAsync();
        }

        await ShowAsync();
        return _inviteReady;
    }

    /// <summary>恢复时后台补齐防火墙与邀请面板；失败就地提示，不打断已经显示出来的页面。</summary>
    private async Task ResumeInviteAsync()
    {
        try
        {
            if (!TunnelSession.Instance.IsActive)
            {
                await StartRoomAsync();
                return;
            }

            _invite = TunnelSession.Instance.Invite;
            if (_invite is null) return;

            FirewallText.Text = TunnelSession.Instance.FirewallMessage ?? "";
            UpdateInviteStatus(true);
            await InvitePanel.InitializeAsync(_invite);
            _inviteReady = true;
        }
        catch (Exception ex)
        {
            StatusText(TubaWinUi3.Services.LocalizationService.F("GameTunnelHostDialog_K1359", "准备房间信息失败：{0}", ex.Message));
        }
    }

    /// <summary>用已有的联机信息直接画出第 3 步，不用再等一次状态查询。</summary>
    private void PrefillStep3(InviteInfo invite)
    {
        RoomAddressText.Text = invite.RoomCode;
        GameAddressText.Text = invite.Port > 0 ? TubaWinUi3.Services.LocalizationService.F("GameTunnelHostDialog_K1360", "游戏里填：{0}", invite.Address) : "";
        UpdateInviteStatus(true);
        UpdateGuestSteps();
        _step = 3;
        Step1Panel.Visibility = Visibility.Collapsed;
        Step2Panel.Visibility = Visibility.Collapsed;
        Step3Panel.Visibility = Visibility.Visible;
        UpdateStepChrome();
    }

    // ══════════════════ 第 1 步：游戏列表 ══════════════════

    private void LoadGames()
    {
        var cards = GameTunnelCatalog.Presets.Select(TunnelGameCard.FromPreset).ToList();
        cards.AddRange(GameTunnelCatalog.LoadCustomGames().Select(TunnelGameCard.FromCustom));
        cards.Add(TunnelGameCard.AddCard());

        GameGrid.ItemsSource = cards;
        _ = LoadLogosAsync(cards);

        // 主页点进来的游戏优先，其次「查看当前邀请」时选回当初那个游戏，最后恢复上次选的
        var index = -1;
        if (_initialPresetId is { Length: > 0 } initialId)
            index = cards.FindIndex(c => c.Id == initialId);

        if (index < 0 && _resumeInvite && GameTunnelCatalog.CurrentInvite?.Game is { Length: > 0 } gameName)
            index = cards.FindIndex(c => c.Name == gameName);

        if (index < 0)
        {
            var settings = GameTunnelCatalog.LoadSettings();
            index = 0;
            if (settings.LastPresetId is { Length: > 0 } lastId)
            {
                var found = cards.FindIndex(c => c.Id == lastId);
                if (found >= 0) index = found;
            }
        }
        GameGrid.SelectedIndex = index;

        UpdateStepChrome();
    }

    /// <summary>真实 Logo 异步补齐：先显示图标字形，图片到位后每张卡片各自就地换掉。</summary>
    private static async Task LoadLogosAsync(IEnumerable<TunnelGameCard> cards)
    {
        try
        {
            await Task.WhenAll(cards.Select(card => card.LoadLogoAsync()));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GameLogo] 加载失败：{ex.Message}");
        }
    }

    private void GameGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selected = GameGrid.SelectedItem as TunnelGameCard;
        if (_selected is null) return;

        if (_selected.IsAddCard)
        {
            GameHintCard.Visibility = Visibility.Collapsed;
            ShowCustomGameForm(null);
        }
        else
        {
            CustomGameForm.Visibility = Visibility.Collapsed;
            ShowGameHint();
        }

        UpdateStepChrome();
    }

    private void ShowGameHint()
    {
        if (_selected is null) return;

        GameHintCard.Visibility = Visibility.Visible;
        GameHintTitle.Text = $"{_selected.Name} · {_selected.ProtocolText} {_selected.Port}";
        GameHintAction.Text = _selected.Preset?.HostAction ?? TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1361", "在游戏里建房或启动服务器，然后确认端口。");
        GameHintNote.Text = _selected.Preset?.Note ?? _selected.Custom?.Note ?? "";
        GameHintNote.Visibility = string.IsNullOrWhiteSpace(GameHintNote.Text) ? Visibility.Collapsed : Visibility.Visible;

        // 自定义游戏提供编辑与删除
        CustomGameActions.Visibility = _selected.Custom is not null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowCustomGameForm(CustomGame? editing)
    {
        _editingCustomGameIndex = editing is null
            ? -1
            : GameTunnelCatalog.LoadCustomGames().FindIndex(g => g.Id == editing.Id);

        CustomGameFormTitle.Text = editing is null ? TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1362", "新建自定义游戏") : TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1363", "编辑自定义游戏");
        CustomNameBox.Text = editing?.Name ?? "";
        CustomPortBox.Text = editing?.Port > 0 ? editing.Port.ToString() : "";
        CustomProtocolBox.SelectedIndex = editing?.Protocol switch
        {
            GameTunnelProtocol.Udp => 1,
            GameTunnelProtocol.TcpAndUdp => 2,
            _ => 0
        };
        CustomGameError.Visibility = Visibility.Collapsed;
        CustomGameForm.Visibility = Visibility.Visible;
    }

    private void SaveCustomGame_Click(object sender, RoutedEventArgs e)
    {
        var name = CustomNameBox.Text.Trim();
        if (name.Length == 0)
        {
            ShowCustomGameError(TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1364", "给游戏起个名字吧"));
            return;
        }

        if (!int.TryParse(CustomPortBox.Text.Trim(), out var port) || !GameTunnelCatalog.IsValidPort(port))
        {
            ShowCustomGameError(TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1365", "端口需要是 1-65535 之间的数字"));
            return;
        }

        var protocol = CustomProtocolBox.SelectedIndex switch
        {
            1 => GameTunnelProtocol.Udp,
            2 => GameTunnelProtocol.TcpAndUdp,
            _ => GameTunnelProtocol.Tcp
        };

        var games = GameTunnelCatalog.LoadCustomGames();
        var existing = _editingCustomGameIndex >= 0 && _editingCustomGameIndex < games.Count ? games[_editingCustomGameIndex] : null;

        CustomGame game;
        if (existing is not null)
        {
            existing.Name = name;
            existing.Port = port;
            existing.Protocol = protocol;
            game = existing;
        }
        else
        {
            game = new CustomGame
            {
                Id = GameTunnelCatalog.NewCustomGameId(),
                Name = name,
                Port = port,
                Protocol = protocol
            };
            games.Add(game);
        }

        GameTunnelCatalog.SaveCustomGames(games);
        CustomGameForm.Visibility = Visibility.Collapsed;

        // 重新加载列表并选中刚保存的游戏（放在「自定义游戏」入口之前）
        var cards = GameTunnelCatalog.Presets.Select(TunnelGameCard.FromPreset).ToList();
        cards.AddRange(games.Select(TunnelGameCard.FromCustom));
        cards.Add(TunnelGameCard.AddCard());
        GameGrid.ItemsSource = cards;
        _ = LoadLogosAsync(cards);
        GameGrid.SelectedIndex = cards.FindIndex(c => c.Id == game.Id);
    }

    private void CancelCustomGame_Click(object sender, RoutedEventArgs e)
    {
        CustomGameForm.Visibility = Visibility.Collapsed;
        if (_selected?.IsAddCard != true) ShowGameHint();
    }

    private void EditCustomGame_Click(object sender, RoutedEventArgs e)
    {
        if (_selected?.Custom is not { } custom) return;
        GameHintCard.Visibility = Visibility.Collapsed;
        ShowCustomGameForm(custom);
    }

    private void DeleteCustomGame_Click(object sender, RoutedEventArgs e)
    {
        if (_selected?.Custom is not { } custom) return;

        var games = GameTunnelCatalog.LoadCustomGames();
        games.RemoveAll(g => g.Id == custom.Id);
        GameTunnelCatalog.SaveCustomGames(games);

        GameGrid.SelectedIndex = 0;
        LoadGames();
    }

    private void ShowCustomGameError(string message)
    {
        CustomGameError.Text = message;
        CustomGameError.Visibility = Visibility.Visible;
    }

    // ══════════════════ 第 2 步：端口与游戏内准备 ══════════════════

    private void EnterStep2()
    {
        if (_selected is null || _selected.IsAddCard) return;

        _step = 2;
        Step1Panel.Visibility = Visibility.Collapsed;
        Step2Panel.Visibility = Visibility.Visible;
        Step3Panel.Visibility = Visibility.Collapsed;

        Step2GameName.Text = _selected.Name;
        Step2GameMeta.Text = TubaWinUi3.Services.LocalizationService.F("GameTunnelHostDialog_K1366", "{0} · 默认端口 {1}", _selected.ProtocolText, _selected.Port);

        var settings = GameTunnelCatalog.LoadSettings();
        var port = _selected.Port > 0 ? _selected.Port : settings.LastPort > 0 ? settings.LastPort : 25565;
        PortBox.Value = port;

        var preset = _selected.Preset;
        HostStepsList.ItemsSource = preset?.HostSteps ?? ["在游戏里建房或启动服务器", TubaWinUi3.Services.LocalizationService.F("GameTunnelHostDialog_K1367", "确认端口是 {0}", port), TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1368", "把这个窗口里的地址发给朋友")];
        UpdateGuestSteps();
        GuestEntryText.Text = preset is not null ? TubaWinUi3.Services.LocalizationService.F("GameTunnelHostDialog_K1369", "游戏内的位置：{0}", preset.GuestEntryPoint) : "";

        CheckPort();
        UpdateStepChrome();
    }

    private void PortBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_step != 2) return;
        CheckPort();
        UpdateGuestSteps();
    }

    private void UpdateGuestSteps()
    {
        var port = _selected?.Port ?? 0;
        if (PortBox.Value is double value && !double.IsNaN(value)) port = (int)value;

        var preset = _selected?.Preset;
        if (preset is null)
        {
            GuestStepsList.ItemsSource = new List<string>
            {
                TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1370", "运行一键加入脚本，或者在工具箱里粘贴房间码（直接加入，双方都不需要点同意）"),
                TubaWinUi3.Services.LocalizationService.F("GameTunnelHostDialog_K1371", "打开游戏，在联机界面里填 {0}:{1}", InviteInfo.HostAddress, port),
                TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1372", "首次连接可能需要多试一次（网络还在打洞直连）")
            };
            return;
        }

        // 预设步骤是「游戏里怎么操作」，最后补一句加入方式的说明
        var steps = preset.GuestSteps
            .Select(step => step.Replace("{host}", InviteInfo.HostAddress).Replace("{port}", port.ToString()))
            .ToList();
        steps.Add(preset.UsesLanDiscovery
            ? TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1373", "房间码 / 一键加入脚本会把他直接加进这个房间；我的世界会直接出现在局域网列表里")
            : TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1374", "房间码 / 一键加入脚本会把他直接加进这个房间，不需要任何人批准"));
        GuestStepsList.ItemsSource = steps;
    }

    private void RecheckPort_Click(object sender, RoutedEventArgs e) => CheckPort();

    private void CheckPort()
    {
        var port = (int)(PortBox.Value is double value && !double.IsNaN(value) ? value : 0);
        if (!GameTunnelCatalog.IsValidPort(port))
        {
            PortCheckIcon.Glyph = "\uE783";
            PortCheckText.Text = TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1375", "请填一个 1-65535 之间的端口");
            return;
        }

        var protocol = _selected?.Protocol ?? GameTunnelProtocol.Tcp;
        var status = GameTunnelProbe.Check(port, protocol);
        PortCheckIcon.Glyph = status.Listening ? "\uE73E" : "\uE7BA";
        PortCheckText.Text = status.Message;
    }

    // ══════════════════ 第 3 步：邀请朋友 ══════════════════

    private async Task StartRoomAsync()
    {
        if (_selected is null) return;

        var port = (int)(PortBox.Value is double value && !double.IsNaN(value) ? value : 0);
        if (!GameTunnelCatalog.IsValidPort(port))
        {
            ShowStatus(InfoBarSeverity.Error, TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1376", "端口不合法，请回到上一步修改"));
            return;
        }

        SetBusy(true, TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1377", "正在创建房间…"));
        try
        {
            if (!EasyTierPackage.IsReady)
            {
                ShowStatus(InfoBarSeverity.Error, TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1378", "联机组件还没准备好，请先回主页点「准备联机组件」"));
                return;
            }

            var protocol = _selected.Protocol;
            StatusText(TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1379", "正在启动虚拟网络…"));
            await TunnelSession.Instance.StartHostAsync(_selected.Name, port, protocol, _selected.Preset?.UsesLanDiscovery == true);

            _invite = TunnelSession.Instance.Invite;
            if (_invite is null)
            {
                ShowStatus(InfoBarSeverity.Error, TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1380", "房间没有成功建立，请重试"));
                return;
            }

            FirewallText.Text = TunnelSession.Instance.FirewallMessage ?? "";
            RoomAddressText.Text = _invite.RoomCode;
            GameAddressText.Text = TubaWinUi3.Services.LocalizationService.F("GameTunnelHostDialog_K1381", "游戏里填：{0}（本机游戏端口 {1}）", _invite.Address, port);
            UpdateInviteStatus(true);
            UpdateGuestSteps();

            _step = 3;
            Step1Panel.Visibility = Visibility.Collapsed;
            Step2Panel.Visibility = Visibility.Collapsed;
            Step3Panel.Visibility = Visibility.Visible;
            UpdateStepChrome();

            await InvitePanel.InitializeAsync(_invite);

            var settings = GameTunnelCatalog.LoadSettings();
            settings.LastPresetId = _selected.Id;
            settings.LastPort = port;
            GameTunnelCatalog.SaveSettings(settings);

            _inviteReady = true;
        }
        catch (Exception ex)
        {
            ShowStatus(InfoBarSeverity.Error, TubaWinUi3.Services.LocalizationService.F("GameTunnelHostDialog_K1382", "创建房间失败：{0}", ex.Message));
        }
        finally
        {
            SetBusy(false, null);
        }
    }

    private void CopyRoomAddress_Click(object sender, RoutedEventArgs e)
    {
        if (_invite is null) return;
        // 失败重试与诊断由 ClipboardService 统一负责（剪贴板被占用时不得崩溃）
        if (ClipboardService.TrySetText(_invite.RoomCode).Success)
            ShowStatus(InfoBarSeverity.Success, TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1383", "房间码已复制"));
        else
            ShowStatus(InfoBarSeverity.Error, TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1384", "复制失败，请手动选中文本复制"));
    }

    // ══════════════════ 步骤外壳 ══════════════════

    private void UpdateStepChrome()
    {
        StepText.Text = TubaWinUi3.Services.LocalizationService.F("GameTunnelHostDialog_K1385", "第 {0} 步 / 共 {1} 步", _step, TotalSteps);
        StepNameText.Text = _step switch
        {
            1 => TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1386", "· 选择游戏"),
            2 => TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1387", "· 确认端口"),
            _ => TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1388", "· 邀请朋友")
        };

        SecondaryButtonText = _step > 1 && _step < 3 ? TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1389", "上一步") : null;
        CloseButtonText = _step == 3 ? null : TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1390", "取消");
        PrimaryButtonText = _step switch
        {
            1 => TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1391", "下一步"),
            2 => TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1392", "开始联机"),
            _ => TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1393", "完成")
        };

        // 第 1 步没选到有效游戏时不让走
        var canContinue = _step != 1 || (_selected is { IsAddCard: false });
        IsPrimaryButtonEnabled = !_busy && canContinue;
        IsSecondaryButtonEnabled = !_busy;
    }

    private void SetBusy(bool busy, string? message)
    {
        _busy = busy;
        UpdateStepChrome();
        if (message is { Length: > 0 }) StatusText(message);
    }

    private void StatusText(string message) => ShowStatus(InfoBarSeverity.Informational, message);

    private void ShowStatus(InfoBarSeverity severity, string message)
    {
        StatusBar.Severity = severity;
        StatusBar.Message = message;
        StatusBar.IsOpen = false;
        StatusBar.IsOpen = true;
    }

    private async void OnPrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        if (_busy)
        {
            args.Cancel = true;
            return;
        }

        try
        {
            switch (_step)
            {
                case 1:
                {
                    var card = GameGrid.SelectedItem as TunnelGameCard;
                    if (card is null || card.IsAddCard)
                    {
                        args.Cancel = true;
                        ShowStatus(InfoBarSeverity.Warning, TubaWinUi3.Services.LocalizationService.L("GameTunnelHostDialog_K1394", "先选一个游戏，或者用「自定义游戏」自己填一个"));
                        return;
                    }
                    _selected = card;
                    args.Cancel = true;
                    EnterStep2();
                    break;
                }

                case 2:
                    args.Cancel = true;
                    await StartRoomAsync();
                    break;

                default:
                    // 第 3 步点「完成」直接关闭
                    break;
            }
        }
        catch (Exception ex)
        {
            // async void 事件处理器不能让异常逃逸，否则会直接崩掉应用
            args.Cancel = true;
            ShowStatus(InfoBarSeverity.Error, TubaWinUi3.Services.LocalizationService.F("GameTunnelHostDialog_K1395", "操作失败：{0}", ex.Message));
        }
    }

    private void OnSecondaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        if (_step != 2) return;
        args.Cancel = true;
        _step = 1;
        Step1Panel.Visibility = Visibility.Visible;
        Step2Panel.Visibility = Visibility.Collapsed;
        Step3Panel.Visibility = Visibility.Collapsed;
        UpdateStepChrome();
    }
}
