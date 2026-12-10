using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Xml.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.Win32;
using TubaWinUi3.Controls;
using Windows.ApplicationModel;
using Windows.Management.Deployment;
using Windows.Storage.Streams;

namespace TubaWinUi3.Services;

/// <summary>
/// 启动项管理（自研实现，不依赖 Autoruns）。
/// 表格式布局对齐任务管理器「启动应用」页：名称 / 发布者 / 状态 / 启动影响。
/// 覆盖 HKCU/HKLM Run、WOW6432 Run、用户与公共启动文件夹；
/// 启用状态读取 Explorer\StartupApproved，切换时写回对应 12 字节块。
/// </summary>
public sealed class StartupManagerTool : IBuiltinTool
{
    public string Id => "startup-manager";
    public string Name => L("Startup_Name", "启动项管理");
    public string Description => L("Startup_Description", "管理登录时自动运行的程序");
    public string Glyph => "\uE945";
    public string Category => L("Startup_Category", "系统");
    public BuiltinToolKind Kind => BuiltinToolKind.Dialog;

    internal static string L(string key, string fallback) => LocalizationService.L(key, fallback);

    private CancellationTokenSource? _cts;
    private StartupView? _embeddedView;

    public Task ExecuteAsync(BuiltinToolContext context)
    {
        var view = BuildViewCore(context, embedded: false);
        var dialog = context.CreateDialog(L("Startup_Name", "启动项管理"), L("Close", "关闭"));
        dialog.Content = view;
        return dialog.ShowAsync().AsTask();
    }

    internal FrameworkElement BuildViewCore(BuiltinToolContext context, bool embedded)
    {
        _cts = new CancellationTokenSource();
        var host = new StartupView(context.XamlRoot, _cts.Token);
        _embeddedView = host;
        return host.Build();
    }

    /// <summary>页头「刷新」：复用已建好的视图重新扫描，避免再次 XamlReader.Load 导致整页空白。</summary>
    internal void RefreshEmbedded()
    {
        _embeddedView?.Refresh();
    }

    internal void ShutdownEmbedded()
    {
        _embeddedView = null;
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    // ================= 视图 =================
    private sealed class StartupView
    {
        private readonly ObservableCollection<StartupEntry> _entries = [];
        private readonly ListView _list = new();
        private readonly CancellationToken _token;
        private readonly XamlRoot _root;
        private readonly TableColumnLayout _columns;
        private readonly TableHeaderView _header;
        private FrameworkElement? _skeleton;
        private Grid? _tableHost;
        private ScrollViewer? _scroll;
        private string? _sortKey = "Name";
        private bool _sortDescending;

        public StartupView(XamlRoot root, CancellationToken token)
        {
            _root = root;
            _token = token;
            _columns = new TableColumnLayout("TableStartupColumns",
            [
                new TableColumn { Key = "Name", TitleKey = "Startup_NameColumn", TitleZh = "名称", Width = 300, IsName = true, HeaderLeftMargin = 10, MaxWidth = 760 },
                new TableColumn { Key = "Publisher", TitleKey = "Startup_Publisher", TitleZh = "发布者", Width = 220, MaxWidth = 420 },
                new TableColumn { Key = "Status", TitleKey = "Startup_Status", TitleZh = "状态", Width = 160, MaxWidth = 240, IsSortable = true },
                new TableColumn { Key = "Impact", TitleKey = "Startup_Impact", TitleZh = "启动影响", Width = 120, MaxWidth = 240 }
            ]);
            _header = new TableHeaderView(_columns);
            _header.SortRequested += OnSortRequested;
            _header.SetSort(_sortKey, _sortDescending);
        }

        public FrameworkElement Build()
        {
            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            _list.SelectionMode = ListViewSelectionMode.Single;
            _list.ItemContainerStyle = BuildItemStyle();
            _list.ItemTemplate = BuildTemplate();
            _list.ItemsSource = _entries;
            _list.RightTapped += OnListRightTapped;
            _list.DoubleTapped += (_, _) => ToggleSelected();
            _list.ContainerContentChanging += OnContainerContentChanging;

            var content = new Grid();
            content.Children.Add(_list);
            _skeleton = SkeletonFactory.Table(ColumnWidths(), 12, SkeletonLeading.SquareIcon);
            content.Children.Add(_skeleton);

            _tableHost = new Grid { HorizontalAlignment = HorizontalAlignment.Left };
            _tableHost.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _tableHost.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Grid.SetRow(_header, 0);
            _tableHost.Children.Add(_header);
            Grid.SetRow(content, 1);
            _tableHost.Children.Add(content);

            var scroll = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollMode = ScrollMode.Enabled,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                VerticalScrollMode = ScrollMode.Disabled,
                ZoomMode = ZoomMode.Disabled,
                Padding = new Thickness(0, 0, 0, 2)
            };
            scroll.Content = _tableHost;
            Grid.SetRow(scroll, 1);
            root.Children.Add(scroll);
            _scroll = scroll;
            scroll.SizeChanged += (_, _) =>
            {
                ApplyTableWidth();
                TableRowLayout.ApplyAll(_list, _columns);
            };

            ApplyTableWidth();
            _columns.StructureChanged += () =>
            {
                ApplyTableWidth();
                TableRowLayout.ApplyAll(_list, _columns);
            };
            _columns.WidthChanged += () =>
            {
                ApplyTableWidth();
                TableRowLayout.ApplyAll(_list, _columns);
            };

            _ = ReloadAsync();
            return root;
        }

        private double[] ColumnWidths() => _columns.VisibleColumns.Select(c => c.Width).ToArray();

        private void ApplyTableWidth()
        {
            if (_tableHost is null) return;
            double viewport = _scroll is { ViewportWidth: > 0 } ? _scroll.ViewportWidth : _scroll?.ActualWidth ?? 0;
            double width = _columns.FillWidth(viewport);
            _tableHost.Width = width;
            _header.Width = width;
            _list.Width = width;
        }

        private static Style BuildItemStyle() => new(typeof(ListViewItem))
        {
            Setters =
            {
                new Setter(ListViewItem.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch),
                new Setter(ListViewItem.PaddingProperty, new Thickness(0)),
                new Setter(ListViewItem.MarginProperty, new Thickness(0)),
                new Setter(ListViewItem.MinHeightProperty, 0.0),
                new Setter(ListViewItem.CornerRadiusProperty, new CornerRadius(6)),
                new Setter(Control.FocusVisualPrimaryThicknessProperty, new Thickness(0)),
                new Setter(Control.FocusVisualSecondaryThicknessProperty, new Thickness(0))
            }
        };

        /// <summary>行模板规格照抄进程表：38 高、18 图标、12.5/12 字号、1px 分隔线。</summary>
        private DataTemplate BuildTemplate()
        {
            const string xaml = """
<DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="http://schemas.tuba.local/columns">
    <Grid Height="38" Padding="10,0,4,0">
        <Grid.ColumnDefinitions>
            <ColumnDefinition Width="300" />
            <ColumnDefinition Width="220" />
            <ColumnDefinition Width="160" />
            <ColumnDefinition Width="120" />
        </Grid.ColumnDefinitions>
        <Grid Tag="c:Name" ColumnSpacing="8" Margin="0,0,10,0">
            <Grid.ColumnDefinitions>
                <ColumnDefinition Width="18" />
                <ColumnDefinition Width="*" />
            </Grid.ColumnDefinitions>
            <Border Width="18" Height="18" CornerRadius="4" VerticalAlignment="Center"
                    Background="{ThemeResource SubtleFillColorSecondaryBrush}">
                <Grid>
                    <TextBlock Text="{Binding FallbackLetter}" FontSize="9" FontWeight="SemiBold"
                               HorizontalAlignment="Center" VerticalAlignment="Center"
                               Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
                    <Image Source="{Binding IconSource}" Width="18" Height="18" Stretch="Uniform" />
                </Grid>
            </Border>
            <TextBlock Grid.Column="1" Text="{Binding DisplayName}" FontSize="12.5"
                       VerticalAlignment="Center" TextTrimming="CharacterEllipsis"
                       Foreground="{ThemeResource TextFillColorPrimaryBrush}" />
        </Grid>
        <TextBlock Tag="c:Publisher" Grid.Column="1" Text="{Binding Publisher}" FontSize="12" Margin="6,0,8,0"
                   VerticalAlignment="Center" TextTrimming="CharacterEllipsis"
                   Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
        <ToggleSwitch Tag="c:Status" Grid.Column="2" IsOn="{Binding Enabled, Mode=OneWay}"
                      OnContent="" OffContent="" MinWidth="0" Width="46" Height="32"
                      HorizontalAlignment="Left" VerticalAlignment="Center"
                      Margin="0" Padding="0" />
        <TextBlock Tag="c:Impact" Grid.Column="3" Text="{Binding ImpactText}" FontSize="12" Margin="6,0,8,0"
                   VerticalAlignment="Center" TextTrimming="CharacterEllipsis"
                   Foreground="{ThemeResource TextFillColorSecondaryBrush}" />
        <Border Tag="c:divider" Grid.ColumnSpan="4" Height="1" VerticalAlignment="Bottom"
                Background="{ThemeResource DividerStrokeColorDefaultBrush}" Opacity="0.55"
                IsHitTestVisible="False" />
    </Grid>
</DataTemplate>
""";
            return (DataTemplate)Microsoft.UI.Xaml.Markup.XamlReader.Load(xaml);
        }

        private TableHeaderView BuildHeader() => _header;

        private static TextBlock HeaderText(string text, int column, double leftMargin)
        {
            var tb = new TextBlock
            {
                Text = text,
                FontSize = 11.5,
                Foreground = new SolidColorBrush(ThemeColors.SecondaryText),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(leftMargin, 0, 8, 0)
            };
            Grid.SetColumn(tb, column);
            return tb;
        }

        internal void Refresh() => _ = ReloadAsync();

        private async Task ReloadAsync()
        {
            ShowSkeleton(true);
            List<StartupEntry> scanned;
            try
            {
                scanned = await Task.Run(StartupScanner.Scan, _token);
            }
            catch (OperationCanceledException) { ShowSkeleton(false); return; }
            catch (Exception ex)
            {
                ShowSkeleton(false);
                await ShowError(L("Startup_ScanFailed", "扫描失败"), ex.Message);
                return;
            }
            if (_token.IsCancellationRequested) { ShowSkeleton(false); return; }

            foreach (var entry in scanned)
                entry.TargetPath = ResolveTarget(entry);

            await Task.Run(() =>
            {
                foreach (var entry in scanned)
                    if (!entry.IsUwp) entry.Publisher = ReadPublisher(entry.TargetPath);
            }, _token);
            if (_token.IsCancellationRequested) { ShowSkeleton(false); return; }

            _entries.Clear();
            foreach (var entry in scanned)
            {
                _entries.Add(entry);
                _ = LoadIconAsync(entry);
            }
            ApplySort();
            ShowSkeleton(false);
        }

        private void OnSortRequested(string key)
        {
            if (_sortKey == key) _sortDescending = !_sortDescending;
            else
            {
                _sortKey = key;
                _sortDescending = false;
            }
            _header.SetSort(_sortKey, _sortDescending);
            ApplySort();
        }

        private void ApplySort()
        {
            if (_entries.Count < 2 || _sortKey is null) return;
            var sorted = _entries.ToList();
            sorted.Sort((a, b) =>
            {
                int result = _sortKey switch
                {
                    "Name" => StringComparer.CurrentCultureIgnoreCase.Compare(a.DisplayName, b.DisplayName),
                    "Publisher" => StringComparer.CurrentCultureIgnoreCase.Compare(a.Publisher, b.Publisher),
                    "Status" => a.Enabled.CompareTo(b.Enabled),
                    "Impact" => StringComparer.CurrentCultureIgnoreCase.Compare(a.ImpactText, b.ImpactText),
                    _ => 0
                };
                return _sortDescending ? -result : result;
            });
            _entries.Clear();
            foreach (var item in sorted) _entries.Add(item);
        }

        private void ShowSkeleton(bool visible)
        {
            if (_skeleton is not null)
                _skeleton.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            _list.IsEnabled = !visible;
        }


        private async Task LoadIconAsync(StartupEntry entry)
        {
            var path = entry.IconPath ?? entry.TargetPath;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            byte[]? png = await Task.Run(() =>
            {
                try
                {
                    if (path!.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                        path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                        path.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                        path.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase))
                        return File.ReadAllBytes(path);
                    using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path!);
                    if (icon is null) return null;
                    using var bmp = icon.ToBitmap();
                    using var ms = new MemoryStream();
                    bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                    return ms.ToArray();
                }
                catch { return null; }
            });
            if (png is null || png.Length == 0) return;
            try
            {
                var image = new BitmapImage();
                var ras = new InMemoryRandomAccessStream();
                using (var writer = new DataWriter(ras))
                {
                    writer.WriteBytes(png);
                    await writer.StoreAsync();
                    await writer.FlushAsync();
                    writer.DetachStream();
                }
                ras.Seek(0);
                await image.SetSourceAsync(ras);
                entry.IconSource = image;
                entry.FallbackLetter = "";
            }
            catch { }
        }

        private static string? ResolveTarget(StartupEntry entry)
        {
            if (entry.IsUwp) return entry.InstallPath;
            var raw = entry.Kind == StartupKind.StartupFolder ? entry.FilePath : entry.Command;
            if (string.IsNullOrWhiteSpace(raw)) return null;
            raw = raw.Trim();
            if (raw.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                return ResolveShortcut(raw) ?? raw;
            return ExtractExecutable(raw);
        }

        private static string ExtractExecutable(string command)
        {
            if (command.StartsWith('"'))
            {
                var end = command.IndexOf('"', 1);
                if (end > 1) return command.Substring(1, end - 1);
            }
            var idx = command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (idx > 0) return command[..(idx + 4)].Trim('"', ' ');
            var space = command.IndexOf(' ');
            return space > 0 ? command[..space].Trim('"') : command;
        }

        private static string? ResolveShortcut(string path)
        {
            object? shell = null;
            object? shortcut = null;
            try
            {
                shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!);
                shortcut = shell!.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, [path]);
                return shortcut!.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, shortcut, null) as string;
            }
            catch { return null; }
            finally
            {
                if (shortcut is not null) Marshal.FinalReleaseComObject(shortcut);
                if (shell is not null) Marshal.FinalReleaseComObject(shell);
            }
        }

        private static string ReadPublisher(string? path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return "";
            try
            {
                var info = FileVersionInfo.GetVersionInfo(path);
                return info.CompanyName?.Trim() ?? "";
            }
            catch { return ""; }
        }

        private StartupEntry? SelectedEntry => _list.SelectedItem as StartupEntry;

        private void ToggleSelected()
        {
            if (SelectedEntry is { } entry) ToggleAsync(entry, !entry.Enabled);
        }

        private void OnContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
        {
            if (args.InRecycleQueue || args.ItemContainer?.ContentTemplateRoot is not DependencyObject root) return;
            if (root is FrameworkElement row) TableRowLayout.Apply(row, _columns);
            var toggle = FindDescendant<ToggleSwitch>(root);
            if (toggle is null) return;
            // Container 会被复用，事件只挂一次；DataContext 变化由 IsOn 绑定同步。
            if (!toggle.Resources.ContainsKey("startup-toggle-hooked"))
            {
                toggle.Resources["startup-toggle-hooked"] = true;
                toggle.AddHandler(UIElement.PointerReleasedEvent,
                    new Microsoft.UI.Xaml.Input.PointerEventHandler(OnRowTogglePointerReleased), true);
            }
        }

        private static T? FindDescendant<T>(DependencyObject? node) where T : DependencyObject
        {
            if (node is null) return null;
            int count = VisualTreeHelper.GetChildrenCount(node);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(node, i);
                if (child is T match) return match;
                var nested = FindDescendant<T>(child);
                if (nested is not null) return nested;
            }
            return null;
        }

        /// <summary>行内原生 ToggleSwitch：只在真实指针点击时读最终 IsOn，避免绑定/复用触发误写。</summary>
        private void OnRowTogglePointerReleased(object sender, PointerRoutedEventArgs e)
        {
            if (sender is not ToggleSwitch toggle || toggle.DataContext is not StartupEntry entry) return;
            if (e.GetCurrentPoint(toggle).Properties.PointerUpdateKind
                != Microsoft.UI.Input.PointerUpdateKind.LeftButtonReleased) return;
            toggle.DispatcherQueue.TryEnqueue(() =>
            {
                if (!toggle.IsLoaded || !ReferenceEquals(toggle.DataContext, entry)) return;
                bool target = toggle.IsOn;
                if (entry.TogglePending || target == entry.Enabled) return;
                ToggleAsync(entry, target);
            });
        }

        private void OnListRightTapped(object sender, RightTappedRoutedEventArgs e)
        {
            if (e.OriginalSource is not DependencyObject source) return;
            var item = FindAncestor<ListViewItem>(source);
            if (item?.Content is not StartupEntry entry) return;
            _list.SelectedItem = entry;
            var flyout = new MenuFlyout();
            var toggle = new MenuFlyoutItem { Text = entry.Enabled ? L("Startup_Disable", "禁用") : L("Startup_Enable", "启用") };
            toggle.Click += (_, _) => ToggleAsync(entry, !entry.Enabled);
            var reveal = new MenuFlyoutItem { Text = L("Startup_OpenLocation", "打开文件所在位置") };
            reveal.Click += (_, _) => Reveal(entry);
            var search = new MenuFlyoutItem { Text = L("Startup_SearchOnline", "在线搜索") };
            search.Click += (_, _) => SearchOnline(entry);
            var properties = new MenuFlyoutItem { Text = L("Startup_Properties", "属性") };
            properties.Click += (_, _) => ShowProperties(entry);
            var delete = new MenuFlyoutItem { Text = L("Startup_Delete", "删除") };
            delete.Click += (_, _) => DeleteAsync(entry);
            var refresh = new MenuFlyoutItem { Text = L("Startup_Refresh", "刷新") };
            refresh.Click += (_, _) => _ = ReloadAsync();
            flyout.Items.Add(toggle);
            flyout.Items.Add(new MenuFlyoutSeparator());
            flyout.Items.Add(reveal);
            flyout.Items.Add(search);
            flyout.Items.Add(properties);
            if (!entry.IsUwp)
            {
                flyout.Items.Add(new MenuFlyoutSeparator());
                flyout.Items.Add(delete);
            }
            flyout.Items.Add(new MenuFlyoutSeparator());
            flyout.Items.Add(refresh);
            flyout.ShowAt(_list, e.GetPosition(_list));
            e.Handled = true;
        }

        private static void SearchOnline(StartupEntry entry)
        {
            try
            {
                var query = Uri.EscapeDataString(entry.DisplayName);
                Process.Start(new ProcessStartInfo($"https://www.bing.com/search?q={query}") { UseShellExecute = true });
            }
            catch { }
        }

        private void ShowProperties(StartupEntry entry)
        {
            try
            {
                if (entry.IsUwp)
                {
                    Process.Start(new ProcessStartInfo("ms-settings:appsfeatures") { UseShellExecute = true });
                    return;
                }
                var path = entry.TargetPath ?? entry.FilePath;
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) { Reveal(entry); return; }
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true, Verb = "properties" });
            }
            catch { Reveal(entry); }
        }

        private static T? FindAncestor<T>(DependencyObject? node) where T : DependencyObject        {
            while (node is not null)
            {
                if (node is T match) return match;
                node = VisualTreeHelper.GetParent(node);
            }
            return null;
        }

        private async void ToggleAsync(StartupEntry entry, bool enable)
        {
            if (entry.TogglePending) return;
            entry.TogglePending = true;
            try
            {
                var result = await Task.Run(() => StartupScanner.SetEnabled(entry, enable));
                if (!result.Ok)
                {
                    entry.RefreshStatus();
                    await ShowError(L("Startup_ActionFailed", "操作失败"), result.Message);
                    return;
                }
                entry.Enabled = enable;
            }
            finally { entry.TogglePending = false; }
        }

        private async void DeleteAsync(StartupEntry entry)
        {
            var dialog = new ContentDialog
            {
                XamlRoot = _root,
                Title = L("Startup_DeleteTitle", "删除启动项？"),
                Content = string.Format(L("Startup_DeleteConfirm", "将从系统中移除 “{0}”。此操作不可撤销。"), entry.DisplayName),
                PrimaryButtonText = L("Startup_Delete", "删除"),
                CloseButtonText = L("Cancel", "取消"),
                DefaultButton = ContentDialogButton.Close
            };
            if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

            var result = await Task.Run(() => StartupScanner.Delete(entry));
            if (!result.Ok) { await ShowError(L("Startup_DeleteFailed", "删除失败"), result.Message); return; }
            _entries.Remove(entry);
        }

        private void Reveal(StartupEntry entry)
        {
            var result = StartupScanner.Reveal(entry);
            if (!result.Ok) _ = ShowError(L("Startup_RevealFailed", "打开位置失败"), result.Message);
        }

        private async Task ShowError(string title, string message)
        {
            var dialog = new ContentDialog
            {
                XamlRoot = _root,
                Title = title,
                Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                CloseButtonText = L("Startup_OK", "知道了")
            };
            await dialog.ShowAsync();
        }
    }

    // ================= 数据 =================
    internal sealed class StartupEntry : INotifyPropertyChanged
    {
        public string Id { get; init; } = "";
        public StartupKind Kind { get; init; }
        public RegistryHive? Hive { get; init; }
        public RegistryView View { get; init; } = RegistryView.Default;
        public string? KeyPath { get; init; }
        public string? ValueName { get; init; }
        public string? FilePath { get; init; }
        public string Command { get; init; } = "";
        public string DisplayName { get; init; } = "";
        public string Source { get; init; } = "";

        public string? TargetPath { get; set; }
        public string? IconPath { get; set; }
        public string Publisher { get; set; } = "";
        public string FallbackLetter { get; set; } = "";

        // UWP 启动任务（AppxManifest 声明）专用字段。
        public string? PackageFamily { get; init; }
        public string? TaskId { get; init; }
        public string? InstallPath { get; init; }
        public bool IsUwp => Kind == StartupKind.UwpStartupTask;

        private ImageSource? _iconSource;
        public ImageSource? IconSource
        {
            get => _iconSource;
            set { _iconSource = value; Raise(); }
        }

        private bool _enabled = true;
        public bool TogglePending;
        public bool Enabled
        {
            get => _enabled;
            set { if (_enabled == value) return; _enabled = value; Raise(); Raise(nameof(StatusText)); Raise(nameof(ImpactText)); }
        }

        public string StatusText => Enabled ? L("Startup_Enabled", "已启用") : L("Startup_Disabled", "已禁用");
        public string ImpactText => Enabled ? L("Startup_NotMeasured", "未计量") : L("Startup_None", "无");

        public void RefreshStatus()
        {
            Raise(nameof(Enabled));
            Raise(nameof(StatusText));
            Raise(nameof(ImpactText));
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void Raise([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    internal enum StartupKind { Run, RunWow64, StartupFolder, UwpStartupTask }

    internal static class StartupScanner
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        private const string ApprovedRun32 = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32";
        private const string ApprovedFolder = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";

        public static List<StartupEntry> Scan()
        {
            var list = new List<StartupEntry>();
            AddRun(list, RegistryHive.CurrentUser, RegistryView.Default);
            AddRun(list, RegistryHive.LocalMachine, RegistryView.Default);
            AddRun(list, RegistryHive.LocalMachine, RegistryView.Registry32);
            AddFolder(list, Environment.SpecialFolder.Startup, L("Startup_UserFolder", "用户启动文件夹"));
            AddFolder(list, Environment.SpecialFolder.CommonStartup, L("Startup_CommonFolder", "公共启动文件夹"));
            AddUwpTasks(list);
            return list.OrderBy(e => e.DisplayName, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        private const string AppModelDataKey =
            @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData";

        /// <summary>
        /// 解析包内图片资源：清单里写的是不带限定符的基名，实际文件通常是
        /// <c>AppList.targetsize-48.png</c> / <c>StoreLogo.scale-200.png</c>。
        /// 精确路径不存在时按限定符优先级挑一张。
        /// </summary>
        private static string? ResolvePackageImage(string installPath, string relative)
        {
            try
            {
                var full = Path.Combine(installPath, relative.Replace('/', '\\').TrimStart('\\'));
                if (File.Exists(full)) return full;
                var dir = Path.GetDirectoryName(full);
                var baseName = Path.GetFileNameWithoutExtension(full);
                if (string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(baseName) || !Directory.Exists(dir))
                    return null;

                string? best = null;
                int bestScore = -1;
                foreach (var file in Directory.EnumerateFiles(dir))
                {
                    var name = Path.GetFileName(file);
                    if (!name.StartsWith(baseName + ".", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!name.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
                    int score = 0;
                    if (name.Contains("targetsize-48", StringComparison.OrdinalIgnoreCase)) score = 10;
                    else if (name.Contains("targetsize-64", StringComparison.OrdinalIgnoreCase)) score = 9;
                    else if (name.Contains("targetsize-40", StringComparison.OrdinalIgnoreCase)) score = 8;
                    else if (name.Contains("scale-200", StringComparison.OrdinalIgnoreCase)) score = 7;
                    else if (name.Contains("scale-150", StringComparison.OrdinalIgnoreCase)) score = 6;
                    else if (name.Contains("scale-100", StringComparison.OrdinalIgnoreCase)) score = 5;
                    else score = 2;
                    if (name.Contains("unplated", StringComparison.OrdinalIgnoreCase)) score++;
                    if (score > bestScore) { bestScore = score; best = file; }
                }
                return best;
            }
            catch { return null; }
        }

        /// <summary>枚举打包应用（UWP/MSIX）在 AppxManifest 里声明的 startupTask。</summary>
        private static void AddUwpTasks(List<StartupEntry> list)
        {
            try
            {
                var manager = new PackageManager();
                foreach (var package in manager.FindPackagesForUser(string.Empty))
                {
                    try
                    {
                        var installPath = package.InstalledLocation.Path;
                        var manifestPath = Path.Combine(installPath, "AppxManifest.xml");
                        if (!File.Exists(manifestPath)) continue;

                        var doc = XDocument.Load(manifestPath);
                        var tasks = doc.Descendants()
                            .Where(e => e.Name.LocalName == "Extension" &&
                                        (string?)e.Attribute("Category") == "windows.startupTask")
                            .SelectMany(e => e.Elements().Where(x => x.Name.LocalName == "StartupTask"))
                            .ToList();
                        if (tasks.Count == 0) continue;

                        var logo = doc.Descendants()
                            .FirstOrDefault(e => e.Name.LocalName == "Logo")?.Value;
                        // 任务管理器用应用磁贴图标；Properties\Logo 常常是高分辨率 StoreLogo，
                        // 优先 VisualElements 的 Square44x44Logo（AppList），没有才退回 StoreLogo。
                        var visual = doc.Descendants()
                            .FirstOrDefault(e => e.Name.LocalName == "VisualElements");
                        var squareLogo = visual?.Attributes()
                            .FirstOrDefault(a => a.Name.LocalName == "Square44x44Logo")?.Value;
                        if (!string.IsNullOrWhiteSpace(squareLogo)) logo = squareLogo;
                        var family = package.Id.FamilyName;
                        var displayName = SafeDisplay(package.DisplayName, package.Id.Name);
                        var publisher = package.PublisherDisplayName ?? "";

                        foreach (var task in tasks)
                        {
                            var taskId = (string?)task.Attribute("TaskId");
                            if (string.IsNullOrWhiteSpace(taskId)) continue;
                            var declared = (string?)task.Attribute("Enabled");
                            var state = ReadUwpState(family, taskId);
                            var enabled = state.HasValue
                                ? state.Value != 0
                                : string.Equals(declared, "true", StringComparison.OrdinalIgnoreCase);

                            var iconPath = string.IsNullOrWhiteSpace(logo)
                                ? null
                                : ResolvePackageImage(installPath, logo);

                            var entry = new StartupEntry
                            {
                                Id = $"uwp|{family}|{taskId}",
                                Kind = StartupKind.UwpStartupTask,
                                PackageFamily = family,
                                TaskId = taskId,
                                InstallPath = installPath,
                                IconPath = iconPath,
                                TargetPath = installPath,
                                Command = installPath,
                                DisplayName = displayName,
                                Publisher = publisher,
                                Source = L("Startup_UwpSource", "UWP 启动任务"),
                                FallbackLetter = FirstLetter(displayName)
                            };
                            entry.Enabled = enabled;
                            list.Add(entry);
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        private static string SafeDisplay(string? display, string fallback)
        {
            if (string.IsNullOrWhiteSpace(display) || display.StartsWith("ms-resource", StringComparison.OrdinalIgnoreCase))
                return fallback;
            return display;
        }

        private static int? ReadUwpState(string family, string taskId)
        {
            try
            {
                using var key = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Default)
                    .OpenSubKey($@"{AppModelDataKey}\{family}\{taskId}");
                return key?.GetValue("State") is int value ? value : null;
            }
            catch { return null; }
        }

        private static void WriteUwpState(string family, string taskId, bool enable)
        {
            using var key = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Default)
                .CreateSubKey($@"{AppModelDataKey}\{family}\{taskId}", writable: true)
                ?? throw new InvalidOperationException(L("Startup_UwpWriteFailed", "无法写入 UWP 启动任务状态。"));
            key.SetValue("State", enable ? 1 : 0, RegistryValueKind.DWord);
        }

        private static void AddRun(List<StartupEntry> list, RegistryHive hive, RegistryView view)
        {
            string source = (hive == RegistryHive.CurrentUser ? "HKCU" : "HKLM") +
                            (view == RegistryView.Registry32 ? L("Startup_32Bit", " · 32 位") : "") + @"\…\Run";
            try
            {
                using var key = RegistryKey.OpenBaseKey(hive, view);
                using var run = key.OpenSubKey(RunKey, writable: false);
                if (run is null) return;
                foreach (var name in run.GetValueNames())
                {
                    var command = run.GetValue(name)?.ToString() ?? "";
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    var entry = new StartupEntry
                    {
                        Id = $"{hive}|{view}|{name}",
                        Kind = view == RegistryView.Registry32 ? StartupKind.RunWow64 : StartupKind.Run,
                        Hive = hive,
                        View = view,
                        KeyPath = RunKey,
                        ValueName = name,
                        Command = command,
                        DisplayName = name,
                        Source = source,
                        FallbackLetter = FirstLetter(name)
                    };
                    entry.Enabled = IsRunApproved(hive, view, name);
                    list.Add(entry);
                }
            }
            catch { }
        }

        private static void AddFolder(List<StartupEntry> list, Environment.SpecialFolder folder, string source)
        {
            try
            {
                var dir = Environment.GetFolderPath(folder);
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
                foreach (var file in Directory.GetFiles(dir))
                {
                    var name = Path.GetFileNameWithoutExtension(file);
                    if (name.Equals("desktop", StringComparison.OrdinalIgnoreCase)) continue;
                    var entry = new StartupEntry
                    {
                        Id = $"folder|{file}",
                        Kind = StartupKind.StartupFolder,
                        FilePath = file,
                        Command = file,
                        DisplayName = name,
                        Source = source,
                        FallbackLetter = FirstLetter(name)
                    };
                    entry.Enabled = IsFolderApproved(Path.GetFileName(file));
                    list.Add(entry);
                }
            }
            catch { }
        }

        private static string FirstLetter(string name)
        {
            var trimmed = name.Trim();
            return trimmed.Length == 0 ? "?" : trimmed[..1].ToUpperInvariant();
        }

        private static bool IsRunApproved(RegistryHive hive, RegistryView view, string valueName)
        {
            try
            {
                using var key = RegistryKey.OpenBaseKey(hive, view);
                using var approved = key.OpenSubKey(view == RegistryView.Registry32 ? ApprovedRun32 : ApprovedKey);
                var blob = approved?.GetValue(valueName) as byte[];
                return blob is null || blob.Length == 0 || (blob[0] & 0x0F) != 0x03;
            }
            catch { return true; }
        }

        private static bool IsFolderApproved(string fileName)
        {
            try
            {
                using var key = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Default);
                using var approved = key.OpenSubKey(ApprovedFolder);
                var blob = approved?.GetValue(fileName) as byte[];
                if (blob is null || blob.Length == 0)
                {
                    using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Default)
                        .OpenSubKey(ApprovedFolder);
                    blob = machine?.GetValue(fileName) as byte[];
                }
                return blob is null || blob.Length == 0 || (blob[0] & 0x0F) != 0x03;
            }
            catch { return true; }
        }

        public static (bool Ok, string Message) SetEnabled(StartupEntry entry, bool enable)
        {
            try
            {
                if (entry.IsUwp)
                {
                    WriteUwpState(entry.PackageFamily!, entry.TaskId!, enable);
                    return (true, enable ? L("Startup_Enabled", "已启用") : L("Startup_Disabled", "已禁用"));
                }
                if (entry.Kind == StartupKind.StartupFolder)
                {
                    var fileName = Path.GetFileName(entry.FilePath);
                    WriteApproved(RegistryHive.CurrentUser, RegistryView.Default, ApprovedFolder, fileName, enable);
                    return (true, enable ? L("Startup_Enabled", "已启用") : L("Startup_Disabled", "已禁用"));
                }

                var hive = entry.Hive ?? RegistryHive.CurrentUser;
                var view = entry.View;
                WriteApproved(hive, view, view == RegistryView.Registry32 ? ApprovedRun32 : ApprovedKey,
                    entry.ValueName ?? "", enable);
                return (true, enable ? L("Startup_Enabled", "已启用") : L("Startup_Disabled", "已禁用"));
            }
            catch (UnauthorizedAccessException)
            {
                return (false, L("Startup_AdminRequired", "需要管理员权限才能修改该项，请以管理员身份重新运行。"));
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        private static void WriteApproved(RegistryHive hive, RegistryView view, string path, string name, bool enable)
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var key = baseKey.CreateSubKey(path, writable: true)
                            ?? throw new InvalidOperationException(L("Startup_WriteFailed", "无法写入 StartupApproved。"));

            byte[] blob;
            if (enable)
            {
                blob = new byte[12];
                blob[0] = 0x02;
            }
            else
            {
                blob = new byte[12];
                blob[0] = 0x03;
                var stamp = DateTime.UtcNow.ToFileTimeUtc();
                BitConverter.GetBytes(stamp).CopyTo(blob);
            }

            key.SetValue(name, blob, RegistryValueKind.Binary);
        }

        public static (bool Ok, string Message) Delete(StartupEntry entry)
        {
            try
            {
                if (entry.IsUwp)
                    return (false, L("Startup_UwpCannotDelete", "打包应用的启动任务不能删除，只能禁用。"));
                if (entry.Kind == StartupKind.StartupFolder)
                {
                    File.Delete(entry.FilePath!);
                    return (true, L("Startup_Deleted", "已删除"));
                }

                var hive = entry.Hive ?? RegistryHive.CurrentUser;
                using var key = RegistryKey.OpenBaseKey(hive, entry.View)
                    .OpenSubKey(RunKey, writable: true);
                key?.DeleteValue(entry.ValueName ?? "");
                return (true, L("Startup_Deleted", "已删除"));
            }
            catch (UnauthorizedAccessException)
            {
                return (false, L("Startup_DeleteAdmin", "需要管理员权限才能删除该项。"));
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public static (bool Ok, string Message) Reveal(StartupEntry entry)
        {
            try
            {
                if (entry.IsUwp)
                {
                    if (string.IsNullOrEmpty(entry.InstallPath) || !Directory.Exists(entry.InstallPath))
                        return (false, L("Startup_NoInstallDir", "找不到安装目录"));
                    Process.Start(new ProcessStartInfo("explorer.exe", $"\"{entry.InstallPath}\"") { UseShellExecute = true });
                    return (true, "");
                }
                string? path = entry.FilePath;
                if (entry.Kind != StartupKind.StartupFolder)
                {
                    var command = entry.Command.Trim();
                    path = command.StartsWith('"')
                        ? command.Substring(1, Math.Max(1, command.IndexOf('"', 1) - 1))
                        : command.Split(' ')[0];
                }
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return (false, L("Startup_FileNotFound", "找不到该文件"));
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
                return (true, "");
            }
            catch (Exception ex) { return (false, ex.Message); }
        }
    }
}


