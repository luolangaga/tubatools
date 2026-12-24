using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

public sealed partial class SettingsPage
{
    private static string HotkeyText(string key, string fallback) =>
        LocalizationService.L("Settings_DesktopWidgetHotkey_" + key, fallback);

    private void DesktopWidgetHotkeyButton_Loaded(object sender, RoutedEventArgs e)
    {
        DesktopWidgetHotkey.StatusChanged -= RefreshDesktopWidgetHotkey;
        DesktopWidgetHotkey.StatusChanged += RefreshDesktopWidgetHotkey;
        RefreshDesktopWidgetHotkey();
    }

    private void DesktopWidgetHotkeyButton_Unloaded(object sender, RoutedEventArgs e) =>
        DesktopWidgetHotkey.StatusChanged -= RefreshDesktopWidgetHotkey;

    private void RefreshDesktopWidgetHotkey()
    {
        if (DesktopWidgetHotkeyButton == null) return;
        int configured = DesktopWidgetHotkey.ConfiguredBinding;
        string value = configured == 0 ? HotkeyText("Disabled", "已关闭") : NativeDesktopHotkey.Format(configured);
        if (configured != 0 && DesktopWidgetHotkey.RegisteredBinding != configured && DesktopWidgetHotkey.StartupError != 0)
            value += " · " + HotkeyText("Unavailable", "未启用");
        DesktopWidgetHotkeyButton.Content = value;
        AutomationProperties.SetName(DesktopWidgetHotkeyButton,
            HotkeyText("Title", "桌面卡片快捷键") + " " + value);
    }

    private async void DesktopWidgetHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        if (App.MainWindow is { } window) DesktopWidgetHotkey.Attach(window);
        int current = DesktopWidgetHotkey.ConfiguredBinding;
        int selected = current == 0 ? NativeDesktopHotkey.DefaultBinding : current;
        var enabled = new ToggleSwitch { Header = HotkeyText("Enable", "启用全局快捷键"), IsOn = current != 0 };
        AutomationProperties.SetAutomationId(enabled, "DesktopWidgetHotkeyEnabled");
        var modifiers = new ComboBox
        {
            Header = HotkeyText("Modifiers", "修饰键"),
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        AutomationProperties.SetAutomationId(modifiers, "DesktopWidgetHotkeyModifiers");
        foreach (int mod in new[] { 3, 6, 5, 7 })
            modifiers.Items.Add(new ComboBoxItem { Tag = mod, Content = NativeDesktopHotkey.Format((mod << 8) | 'W').Replace(" + W", "") });
        modifiers.SelectedItem = modifiers.Items.OfType<ComboBoxItem>().First(x => (int)x.Tag == selected >> 8);
        var key = new ComboBox
        {
            Header = HotkeyText("Key", "按键"),
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        AutomationProperties.SetAutomationId(key, "DesktopWidgetHotkeyKey");
        foreach (int vk in Enumerable.Range('A', 26).Concat(Enumerable.Range('0', 10)).Concat(Enumerable.Range(0x70, 11)))
            key.Items.Add(new ComboBoxItem { Tag = vk, Content = NativeDesktopHotkey.KeyName(vk) });
        key.SelectedItem = key.Items.OfType<ComboBoxItem>().First(x => (int)x.Tag == (selected & 255));
        modifiers.IsEnabled = key.IsEnabled = enabled.IsOn;
        enabled.Toggled += (_, _) => modifiers.IsEnabled = key.IsEnabled = enabled.IsOn;

        var error = new InfoBar { Severity = InfoBarSeverity.Warning, IsClosable = false };
        void ShowError(int code)
        {
            error.Message = code == NativeDesktopHotkey.ErrorAlreadyRegistered
                ? HotkeyText("Conflict", "此组合键已被其他程序占用，请选择其他组合。原快捷键不会被替换。")
                : HotkeyText("Error", "无法注册此快捷键，请选择其他组合或重试。") + $" ({code})";
            error.IsOpen = true;
        }
        if (DesktopWidgetHotkey.StartupError != 0) ShowError(DesktopWidgetHotkey.StartupError);
        var visibility = new Button();
        AutomationProperties.SetAutomationId(visibility, "DesktopWidgetVisibilityToggle");
        void RefreshVisibilityAction() => visibility.Content = ComputerPage.DesktopWidgetsHidden
            ? HotkeyText("ShowNow", "立即显示桌面卡片")
            : HotkeyText("HideNow", "立即隐藏桌面卡片");
        RefreshVisibilityAction();
        visibility.Click += (_, _) => DesktopWidgetHotkey.ToggleWidgetsNow();
        var content = new StackPanel { Spacing = 12, Children =
        {
            new TextBlock { Text = HotkeyText("Hint", "快捷键适用于全部固定到桌面的卡片，不影响软件内卡片，也不会取消固定。"),
                TextWrapping = TextWrapping.Wrap },
            enabled, modifiers, key, visibility, error,
        }};
        var dialog = new TubaWinUi3.Controls.FluentContentDialog
        {
            XamlRoot = XamlRoot, RequestedTheme = ThemeService.CurrentElementTheme,
            Title = HotkeyText("Title", "桌面卡片快捷键"),
            PrimaryButtonText = HotkeyText("Save", "保存"),
            CloseButtonText = HotkeyText("Cancel", "取消"),
            DefaultButton = ContentDialogButton.Primary, Content = content,
        };
        dialog.PrimaryButtonClick += (_, args) =>
        {
            int binding = enabled.IsOn
                ? ((int)((ComboBoxItem)modifiers.SelectedItem).Tag << 8) | (int)((ComboBoxItem)key.SelectedItem).Tag
                : 0;
            if (DesktopWidgetHotkey.TrySet(binding, out int code)) return;
            args.Cancel = true;
            ShowError(code);
        };
        DesktopWidgetHotkey.StatusChanged += RefreshVisibilityAction;
        try { await dialog.ShowAsync(); }
        finally { DesktopWidgetHotkey.StatusChanged -= RefreshVisibilityAction; }
        RefreshDesktopWidgetHotkey();
    }
}
