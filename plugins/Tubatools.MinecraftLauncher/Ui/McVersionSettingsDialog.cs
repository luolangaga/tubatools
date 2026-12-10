using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Tubatools.MinecraftLauncher.Services;

namespace Tubatools.MinecraftLauncher.Ui;

/// <summary>
/// 实例（版本）独立设置对话框，对齐 PCL / HMCL 的「版本设置」：
/// 每项可跟随全局或单独覆盖，保存到版本目录的 tuba-instance.json。
/// </summary>
internal sealed class McVersionSettingsDialog
{
    private readonly McLauncherView _shell;
    private readonly McVersion _version;
    private readonly ContentDialog _dialog;

    private readonly CheckBox _memoryOverride = new() { Content = "自定义内存" };
    private readonly NumberBox _memory = new()
    {
        Minimum = 512, Maximum = 32768, SmallChange = 256,
        SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact, Width = 150
    };
    private readonly CheckBox _javaOverride = new() { Content = "自定义 Java" };
    private readonly ComboBox _java = new() { Width = 320 };
    private readonly CheckBox _windowOverride = new() { Content = "自定义窗口尺寸" };
    private readonly NumberBox _width = new()
    {
        Minimum = 320, Maximum = 3840, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact, Width = 120
    };
    private readonly NumberBox _height = new()
    {
        Minimum = 240, Maximum = 2160, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact, Width = 120
    };
    private readonly CheckBox _fullScreen = new() { Content = "启动后全屏" };
    private readonly ComboBox _isolation = new() { Width = 200 };
    private readonly CheckBox _jvmOverride = new() { Content = "自定义 JVM 参数" };
    private readonly TextBox _jvm = new() { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 52, PlaceholderText = "-Dfile.encoding=UTF-8" };
    private readonly CheckBox _gameOverride = new() { Content = "自定义游戏参数" };
    private readonly TextBox _game = new() { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 52, PlaceholderText = "--fullscreen" };
    private readonly TextBox _server = new() { PlaceholderText = "示例：mc.example.com 或 mc.example.com:25565" };

    public McVersionSettingsDialog(McLauncherView shell, McVersion version, XamlRoot root)
    {
        _shell = shell;
        _version = version;
        var palette = shell.Palette;
        var instance = version.Instance;

        var panel = new StackPanel { Spacing = 14, MinWidth = 520, MaxWidth = 620 };

        var info = new StackPanel { Spacing = 3 };
        info.Children.Add(McUi.Text(version.Id, 16, FontWeights.SemiBold, palette.Text));
        info.Children.Add(McUi.Text($"{version.VersionLabel} · {version.TypeLabel}", 12.5, FontWeights.Normal, palette.Secondary, true));
        info.Children.Add(McUi.Text(version.Directory, 11, FontWeights.Normal, palette.Tertiary, true));
        panel.Children.Add(info);
        panel.Children.Add(McUi.Separator(palette));

        // 内存
        _memory.Value = instance.MemoryMb ?? shell.Settings.MemoryMb;
        _memoryOverride.IsChecked = instance.MemoryMb.HasValue;
        _memory.IsEnabled = instance.MemoryMb.HasValue;
        _memoryOverride.Checked += (_, _) => _memory.IsEnabled = true;
        _memoryOverride.Unchecked += (_, _) => _memory.IsEnabled = false;
        var memoryRow = new StackPanel { Spacing = 8, HorizontalAlignment = HorizontalAlignment.Left };
        memoryRow.Children.Add(_memory);
        var presets = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (var (label, megabytes) in new[] { ("原版 4G", 4096), ("模组 6G", 6144), ("整合包 8G", 8192) })
        {
            var preset = new Button { Content = label, Height = 30, FontSize = 12 };
            preset.Click += (_, _) =>
            {
                _memoryOverride.IsChecked = true;
                _memory.IsEnabled = true;
                _memory.Value = megabytes;
            };
            presets.Children.Add(preset);
        }

        var memoryHint = McUi.Text($"全局默认 {shell.Settings.MemoryMb} MB，可按玩法选推荐值。",
            11, FontWeights.Normal, palette.Tertiary, true);
        memoryRow.Children.Add(presets);
        memoryRow.Children.Add(memoryHint);
        panel.Children.Add(Row(palette, _memoryOverride, memoryRow, null));
        _memory.ValueChanged += (_, _) =>
        {
            if (double.IsNaN(_memory.Value)) return;
            var mb = (int)_memory.Value;
            memoryHint.Text = mb > shell.Settings.MemoryMb
                ? $"已分配 {mb} MB，高于全局默认；机器紧张时可能影响系统流畅度。"
                : $"当前分配 {mb} MB。";
        };

        // Java
        _java.Items.Add(new ComboBoxItem { Content = "自动选择（推荐）", Tag = null });
        foreach (var runtime in shell.Javas)
            _java.Items.Add(new ComboBoxItem { Content = runtime.Detail, Tag = runtime.Home });
        var javaIndex = 0;
        if (!string.IsNullOrWhiteSpace(instance.JavaPath))
        {
            for (var i = 0; i < _java.Items.Count; i++)
                if (_java.Items[i] is ComboBoxItem { Tag: string home } &&
                    string.Equals(home, instance.JavaPath, StringComparison.OrdinalIgnoreCase))
                {
                    javaIndex = i;
                    break;
                }

            if (javaIndex == 0)
            {
                _java.Items.Add(new ComboBoxItem { Content = "手动：" + instance.JavaPath, Tag = instance.JavaPath });
                javaIndex = _java.Items.Count - 1;
            }
        }

        _java.SelectedIndex = javaIndex;
        _javaOverride.IsChecked = !string.IsNullOrWhiteSpace(instance.JavaPath);
        _java.IsEnabled = _javaOverride.IsChecked == true;
        _javaOverride.Checked += (_, _) => _java.IsEnabled = true;
        _javaOverride.Unchecked += (_, _) => _java.IsEnabled = false;
        panel.Children.Add(Row(palette, _javaOverride, _java,
            $"当前版本需要 Java {McJava.RequiredMajor(version.Json, version.ReleaseTime)}"));

        // 窗口
        _width.Value = instance.WindowWidth ?? shell.Settings.WindowWidth;
        _height.Value = instance.WindowHeight ?? shell.Settings.WindowHeight;
        _windowOverride.IsChecked = instance.WindowWidth.HasValue || instance.WindowHeight.HasValue;
        _width.IsEnabled = _height.IsEnabled = _windowOverride.IsChecked == true;
        _windowOverride.Checked += (_, _) => _width.IsEnabled = _height.IsEnabled = true;
        _windowOverride.Unchecked += (_, _) => _width.IsEnabled = _height.IsEnabled = false;
        var sizeRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        sizeRow.Children.Add(_width);
        sizeRow.Children.Add(McUi.Text("×", 13, FontWeights.Normal, palette.Secondary));
        sizeRow.Children.Add(_height);
        panel.Children.Add(Row(palette, _windowOverride, sizeRow, null));
        _fullScreen.IsChecked = instance.FullScreen;
        panel.Children.Add(_fullScreen);

        // 隔离
        _isolation.Items.Add(new ComboBoxItem { Content = "跟随全局", Tag = "inherit" });
        _isolation.Items.Add(new ComboBoxItem { Content = "开启隔离", Tag = "on" });
        _isolation.Items.Add(new ComboBoxItem { Content = "关闭隔离", Tag = "off" });
        _isolation.SelectedIndex = instance.VersionIsolation switch { null => 0, true => 1, false => 2 };
        panel.Children.Add(Labeled(palette, "版本隔离", _isolation,
            "开启后存档 / 模组放在版本自身目录，互不干扰。"));

        // 参数（收进 Expander，和 Fluent 设置页一样默认收起高级项）
        var advanced = new StackPanel { Spacing = 12 };
        _jvm.Text = instance.JvmArgs ?? "";
        _jvmOverride.IsChecked = instance.JvmArgs is not null;
        _jvm.IsEnabled = _jvmOverride.IsChecked == true;
        _jvmOverride.Checked += (_, _) => _jvm.IsEnabled = true;
        _jvmOverride.Unchecked += (_, _) => _jvm.IsEnabled = false;
        advanced.Children.Add(Row(palette, _jvmOverride, _jvm, null));

        _game.Text = instance.GameArgs ?? "";
        _gameOverride.IsChecked = instance.GameArgs is not null;
        _game.IsEnabled = _gameOverride.IsChecked == true;
        _gameOverride.Checked += (_, _) => _game.IsEnabled = true;
        _gameOverride.Unchecked += (_, _) => _game.IsEnabled = false;
        advanced.Children.Add(Row(palette, _gameOverride, _game, null));

        // 直连服务器
        _server.Text = instance.ServerIp ?? "";
        advanced.Children.Add(Labeled(palette, "启动后直连服务器（可选）", _server, null));

        panel.Children.Add(new Expander
        {
            Header = "高级参数（JVM / 游戏参数 / 自动进服）",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            IsExpanded = false,
            Content = advanced
        });

        _dialog = new ContentDialog
        {
            XamlRoot = root,
            RequestedTheme = ElementTheme.Default,
            Title = "版本设置 · " + version.Id,
            Content = new ScrollViewer
            {
                MaxHeight = 520,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = panel
            },
            PrimaryButtonText = "保存",
            SecondaryButtonText = "恢复全局",
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Primary
        };
        _dialog.PrimaryButtonClick += async (_, _) => await SaveAsync(false);
        _dialog.SecondaryButtonClick += async (_, _) => await SaveAsync(true);
    }

    private static FrameworkElement Row(McPalette palette, CheckBox toggle, FrameworkElement control, string? hint)
    {
        var panel = new StackPanel { Spacing = 5 };
        panel.Children.Add(toggle);
        control.HorizontalAlignment = HorizontalAlignment.Left;
        panel.Children.Add(control);
        if (hint is not null)
            panel.Children.Add(McUi.Text(hint, 11, FontWeights.Normal, palette.Tertiary, true));
        return panel;
    }

    private static FrameworkElement Labeled(McPalette palette, string label, FrameworkElement control, string? hint)
    {
        var panel = new StackPanel { Spacing = 5 };
        panel.Children.Add(McUi.Text(label, 13, FontWeights.SemiBold, palette.Text));
        control.HorizontalAlignment = HorizontalAlignment.Left;
        panel.Children.Add(control);
        if (hint is not null)
            panel.Children.Add(McUi.Text(hint, 11, FontWeights.Normal, palette.Tertiary, true));
        return panel;
    }

    private async Task SaveAsync(bool reset)
    {
        var instance = _version.Instance;
        if (reset)
        {
            instance.Reset();
        }
        else
        {
            instance.MemoryMb = _memoryOverride.IsChecked == true && !double.IsNaN(_memory.Value)
                ? (int)_memory.Value : null;
            instance.JavaPath = _javaOverride.IsChecked == true
                ? (_java.SelectedItem as ComboBoxItem)?.Tag as string : null;
            instance.WindowWidth = _windowOverride.IsChecked == true && !double.IsNaN(_width.Value)
                ? (int)_width.Value : null;
            instance.WindowHeight = _windowOverride.IsChecked == true && !double.IsNaN(_height.Value)
                ? (int)_height.Value : null;
            instance.FullScreen = _fullScreen.IsChecked == true;
            instance.VersionIsolation = ((_isolation.SelectedItem as ComboBoxItem)?.Tag as string) switch
            {
                "on" => true,
                "off" => false,
                _ => null
            };
            instance.JvmArgs = _jvmOverride.IsChecked == true ? _jvm.Text.Trim() : null;
            instance.GameArgs = _gameOverride.IsChecked == true ? _game.Text.Trim() : null;
            instance.ServerIp = string.IsNullOrWhiteSpace(_server.Text) ? null : _server.Text.Trim();
        }

        try
        {
            instance.Save(_version.Directory);
            _version.Instance = instance;
            await _shell.RefreshVersionsAsync(true);
            _shell.Notify(reset ? "已恢复为全局设置。" : "版本设置已保存。", InfoBarSeverity.Success, "版本设置");
        }
        catch (Exception ex)
        {
            _shell.Notify("保存失败：" + ex.Message, InfoBarSeverity.Error);
        }
    }

    public async Task ShowAsync()
    {
        try { await _dialog.ShowAsync(); }
        catch (Exception) { }
    }
}