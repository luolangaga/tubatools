using System.Diagnostics;
using System.IO.Compression;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.Models;
using TubaWinUi3.Services;
using Windows.Graphics;
using Windows.UI;

namespace TubaWinUi3.Pages;

/// <summary>
/// 社区工具提交（单窗口）：表单 → 校验 → 提交进度 → 成功/失败。
/// plugin.json 由 CommunityToolService.BuildPluginJson 单源生成，预览与上传内容完全一致。
/// 布局刻意保持精简：来源 + 工具信息两张卡片，其余字段收进「更多选项」。
/// </summary>
public sealed partial class CommunitySubmitWindow : Window
{
    private CancellationTokenSource _cts = new();
    private string _errorDetail = "";
    private string? _userName;
    private bool _submitting;
    private bool _sourceReady;
    private bool _isZipMode = true;

    // 表单状态（跨视图保留）
    private string? _packagePath;
    private string? _iconFilePath;
    private bool _urlVerified;
    private IReadOnlyList<ImportableExecutable> _executables = [];
    private CommunityPluginDraft? _pendingDraft;

    /// <summary>手动选图标的覆盖标记：用户选过之后，换主程序不再自动替换图标。</summary>
    private bool _iconPickedManually;

    public event Action? SubmitSucceeded;

    public CommunitySubmitWindow()
    {
        InitializeComponent();
            TubaWinUi3.Services.LocalizationService.RegisterForLanguageRefresh(this, ApplyGeneratedLocalization);

        AppWindow.Title = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K424", "图吧工具箱 - 提交社区工具");
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico"));

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd);
        var displayArea = DisplayArea.GetFromWindowId(windowId, DisplayAreaFallback.Primary);
        var screenArea = displayArea.WorkArea;
        // 表单精简后不需要超大窗口：优先 860×820，屏幕较小时再按比例收缩。
        var width = Math.Min(860, (int)(screenArea.Width * 0.62));
        var height = Math.Min(820, (int)(screenArea.Height * 0.82));
        AppWindow.Resize(new SizeInt32(width, height));
        AppWindow.Move(new PointInt32(
            (screenArea.Width - width) / 2 + screenArea.X,
            (screenArea.Height - height) / 2 + screenArea.Y));

        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = true;
            presenter.IsMaximizable = true;
        }

        if (Content is FrameworkElement root) root.RequestedTheme = ThemeService.CurrentElementTheme;

        SourceSelector.SelectedItem = ZipSourceItem;
        _sourceReady = true;
        PopulateCategories();
        _ = LoadAccountAsync();
    }

    private async Task LoadAccountAsync()
    {
        try { _userName = (await GitHubAuthService.GetCurrentUserAsync())?.Login; }
        catch { }

        if (string.IsNullOrWhiteSpace(_userName))
        {
            AccountIcon.Glyph = "\uE7BA";
            AccountIcon.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(ThemeColors.AccentRed);
            AccountText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K425", "未登录 GitHub，提交前请先到设置页登录");
        }
        else
        {
            AccountIcon.Glyph = "\uE73E";
            AccountText.Text = TubaWinUi3.Services.LocalizationService.F("CommunitySubmitWindow_K426", "已登录：{0}", _userName);
        }
    }

    private void PopulateCategories()
    {
        var standardCategories = new[]
        {
            "处理器工具", "显卡工具", "内存工具", "硬盘工具", "显示器工具", "声卡工具",
            "网卡工具", "外设工具", "综合工具", "系统工具", "游戏工具", "其他工具"
        };

        var allCategories = ToolCatalog.GetCategories()
            .Concat(standardCategories)
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .OrderBy(c => c, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        foreach (var category in allCategories)
            CategoryComboBox.Items.Add(category);

        CategoryComboBox.SelectedIndex = 0;
    }

    /// <summary>状态色只用在页头图标与说明上，正文不再跟着变色。</summary>
    private void ApplyHeaderAccent(Color accent) => AccountIcon.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(accent);

    // ---------- 来源 ----------

    private void SourceSelector_SelectionChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        if (!_sourceReady) return;
        _isZipMode = ReferenceEquals(SourceSelector.SelectedItem, ZipSourceItem);
        ZipPanel.Visibility = _isZipMode ? Visibility.Visible : Visibility.Collapsed;
        UrlPanel.Visibility = _isZipMode ? Visibility.Collapsed : Visibility.Visible;
        ClearFormError();
    }

    private async void PickPackageButton_Click(object sender, RoutedEventArgs e)
    {
        var picked = Win32Dialogs.PickOpen("压缩包\0*.zip\0所有文件\0*.*\0\0", TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K427", "选择工具压缩包"));
        if (string.IsNullOrWhiteSpace(picked)) return;

        PickPackageButton.IsEnabled = false;
        _packagePath = null;
        SetExecutables([]);
        PackageInfoText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K428", "正在读取…");
        try
        {
            var info = new FileInfo(picked);
            if (info.Length > CommunityToolService.MaxUploadSizeBytes)
            {
                ShowFormError(TubaWinUi3.Services.LocalizationService.F("CommunitySubmitWindow_K429", "压缩包大小不能超过 {0} MB（当前 {1}）", CommunityToolService.MaxUploadSizeBytes / 1024 / 1024, FormatSize(info.Length)));
                PackageInfoText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K430", "未选择文件");
                return;
            }

            var inspection = await Task.Run(() =>
            {
                var success = CustomToolPackageService.TryGetExecutables(picked, out var files, out var error);
                return (success, files, error);
            });
            if (!inspection.success)
            {
                ShowFormError(inspection.error!);
                PackageInfoText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K431", "未选择文件");
                return;
            }

            var exes = inspection.files;
            if (exes.Count == 0)
            {
                ShowFormError(TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K432", "压缩包里需要至少包含一个 .exe 文件。"));
                PackageInfoText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K433", "未选择文件");
                return;
            }

            _packagePath = picked;
            SetExecutables(exes);
            PackageInfoText.Text = TubaWinUi3.Services.LocalizationService.F("CommunitySubmitWindow_K434", "{0}  ·  {1}  ·  {2} 个可执行文件", Path.GetFileName(picked), FormatSize(info.Length), exes.Count);
            PackageHintText.Text = exes.Count > 1
                ? TubaWinUi3.Services.LocalizationService.F("CommunitySubmitWindow_K435", "入口程序：{0}（可在「更多选项」中修改）", exes[0].FileName)
                : TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K436", "包内只发现一个可执行文件，已自动设为入口程序");

            if (string.IsNullOrWhiteSpace(NameBox.Text))
                NameBox.Text = Path.GetFileNameWithoutExtension(exes[0].FileName);

            ClearFormError();

            // 图标直接从主程序提取，省掉用户单独准备图标的步骤
            await TryAutoExtractIconAsync(picked, exes[0].EntryPath);
        }
        catch (InvalidDataException)
        {
            ShowFormError(LocalizationService.L("Community_InvalidZip",
                "无法读取 ZIP 压缩包：文件可能损坏、下载不完整，或并非 ZIP 格式。请重新下载或重新打包后选择。"));
            PackageInfoText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K437", "未选择文件");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            ShowFormError(string.Format(LocalizationService.L("Community_UnreadableZip",
                "无法读取压缩包，请确认文件仍存在且有读取权限：{0}"), ex.Message));
            PackageInfoText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K438", "未选择文件");
        }
        finally { PickPackageButton.IsEnabled = true; }
    }

    private async void VerifyButton_Click(object sender, RoutedEventArgs e)
    {
        var url = DownloadUrlBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(url))
        {
            ShowFormError(TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K439", "请输入下载链接"));
            return;
        }

        if (!url.StartsWith("gh:", StringComparison.OrdinalIgnoreCase) &&
            !url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            ShowFormError(TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K440", "链接需要以 https:// 或 gh: 开头"));
            return;
        }

        VerifyButton.IsEnabled = false;
        VerifyProgress.Visibility = Visibility.Visible;
        VerifyProgress.IsIndeterminate = true;
        VerifyStatusText.Visibility = Visibility.Visible;
        VerifyStatusText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K441", "正在解析下载链接...");
        _urlVerified = false;

        var verifyDir = Path.Combine(Path.GetTempPath(), $"TubaCommunityVerify_{Guid.NewGuid():N}");
        try
        {
            var filter = DownloadFilterBox.Text.Trim();

            var info = await ToolDownloaderService.ResolveDownloadUrlAsync(
                url, string.IsNullOrWhiteSpace(filter) ? null : filter);
            if (info is null)
            {
                VerifyStatusText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K442", "无法解析链接（gh: 位置不存在或链接无效）");
                return;
            }

            Directory.CreateDirectory(verifyDir);
            VerifyStatusText.Text = TubaWinUi3.Services.LocalizationService.F("CommunitySubmitWindow_K443", "正在下载 {0}...", info.FileName);

            var progress = new Progress<ToolDownloadProgress>(p => DispatcherQueue.TryEnqueue(() =>
            {
                VerifyProgress.IsIndeterminate = false;
                if (p.Percentage > 0) VerifyProgress.Value = p.Percentage;
                VerifyStatusText.Text = TubaWinUi3.Services.LocalizationService.F("CommunitySubmitWindow_K444", "正在下载... {0:F0}%  {1}", p.Percentage, ToolDownloaderService.FormatSpeed(p.SpeedMbps));
            }));

            var filePath = await ToolDownloaderService.DownloadToFileAsync(info.DownloadUrl, verifyDir, info.FileName, progress);

            VerifyStatusText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K445", "正在检查文件...");

            if (filePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                var extractDir = Path.Combine(verifyDir, "extracted");
                Directory.CreateDirectory(extractDir);
                await ToolDownloaderService.ExtractArchiveAsync(filePath, extractDir);

                var exes = Directory.GetFiles(extractDir, "*.exe", SearchOption.AllDirectories)
                    .Select(f => new ImportableExecutable(Path.GetRelativePath(extractDir, f).Replace('\\', '/')))
                    .OrderBy(x => x.EntryPath, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();

                if (exes.Count == 0)
                {
                    VerifyStatusText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K446", "下载的压缩包里没有 .exe 文件");
                    return;
                }

                SetExecutables(exes);
                if (string.IsNullOrWhiteSpace(NameBox.Text))
                    NameBox.Text = Path.GetFileNameWithoutExtension(info.FileName);
                VerifyStatusText.Text = TubaWinUi3.Services.LocalizationService.F("CommunitySubmitWindow_K447", "下载完成，发现 {0} 个可执行文件", exes.Count);

                var primaryPath = Path.Combine(extractDir, exes[0].EntryPath.Replace('/', Path.DirectorySeparatorChar));
                await TryAutoExtractIconAsyncFromFileAsync(primaryPath);
            }
            else
            {
                SetExecutables([new ImportableExecutable(info.FileName)]);
                if (string.IsNullOrWhiteSpace(NameBox.Text))
                    NameBox.Text = Path.GetFileNameWithoutExtension(info.FileName);
                VerifyStatusText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K448", "下载完成");

                await TryAutoExtractIconAsyncFromFileAsync(filePath);
            }

            _urlVerified = true;
            ClearFormError();
        }
        catch (Exception ex)
        {
            VerifyStatusText.Text = TubaWinUi3.Services.LocalizationService.F("CommunitySubmitWindow_K449", "验证失败：{0}", ex.InnerException?.Message ?? ex.Message);
        }
        finally
        {
            // 验证用的临时下载不再需要（提交只记录链接，不上传文件）
            try { if (Directory.Exists(verifyDir)) Directory.Delete(verifyDir, true); } catch { }

            VerifyButton.IsEnabled = true;
            VerifyProgress.Visibility = Visibility.Collapsed;
        }
    }

    private void SetExecutables(IReadOnlyList<ImportableExecutable> executables)
    {
        _executables = executables;
        PrimaryComboBox.ItemsSource = executables;
        VariantsList.ItemsSource = executables;
        if (executables.Count > 0)
        {
            PrimaryComboBox.SelectedIndex = 0;
            PrimaryComboBox.SelectionChanged -= PrimaryComboBox_SelectionChanged;
            PrimaryComboBox.SelectionChanged += PrimaryComboBox_SelectionChanged;
        }
    }

    /// <summary>换入口程序时重新提取图标（用户手动选过图标则不覆盖）。</summary>
    private async void PrimaryComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_iconPickedManually || _packagePath is null) return;
        if (PrimaryComboBox.SelectedItem is not ImportableExecutable primary) return;
        await TryAutoExtractIconAsync(_packagePath, primary.EntryPath);
    }

    // ---------- 图标：默认从主程序 exe 自动提取 ----------

    /// <summary>从压缩包内取出主程序（只解这一个文件）并提取图标。</summary>
    private async Task TryAutoExtractIconAsync(string packagePath, string entryPath)
    {
        if (_iconPickedManually) return;

        var tempDir = Path.Combine(Path.GetTempPath(), $"TubaCommunityIcon_{Guid.NewGuid():N}");
        try
        {
            var extracted = await Task.Run(() =>
            {
                Directory.CreateDirectory(tempDir);
                using var archive = ZipFile.OpenRead(packagePath);
                var entry = archive.Entries.FirstOrDefault(x =>
                    string.Equals(NormalizeEntry(x.FullName), entryPath, StringComparison.OrdinalIgnoreCase));
                if (entry is null) return null;

                var target = Path.Combine(tempDir, Path.GetFileName(entryPath));
                entry.ExtractToFile(target, overwrite: true);
                return target;
            });

            if (extracted is not null) await TryAutoExtractIconAsyncFromFileAsync(extracted);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[CommunitySubmit] 自动提取图标失败: {ex.Message}");
        }
        finally
        {
            try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
        }
    }

    /// <summary>磁盘上的 exe → 临时 PNG → 预览。文件名带上工具名，提交时会按这个名字上传到仓库。</summary>
    private async Task TryAutoExtractIconAsyncFromFileAsync(string executablePath)
    {
        if (_iconPickedManually || !File.Exists(executablePath)) return;

        var stem = string.IsNullOrWhiteSpace(NameBox.Text) ? "icon" : NameBox.Text.Trim();
        var safe = string.Join("_", stem.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries)).Trim();
        if (safe.Length == 0) safe = "icon";

        var iconPath = Path.Combine(Path.GetTempPath(), "TubaCommunityIcons", $"{safe}.png");
        var result = await Task.Run(() => CommunityIconExtractor.ExtractToPng(executablePath, iconPath));
        if (result is null) return;

        _iconFilePath = result;
        ShowIconPreview(result);
    }

    private void IconPickButton_Click(object sender, RoutedEventArgs e)
    {
        var picked = Win32Dialogs.PickOpen(
            "图标文件\0*.png;*.ico;*.jpg;*.jpeg;*.bmp\0所有文件\0*.*\0\0", TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K450", "选择工具图标"));
        if (string.IsNullOrWhiteSpace(picked) || !File.Exists(picked)) return;

        _iconFilePath = picked;
        _iconPickedManually = true;
        ShowIconPreview(picked);
    }

    private void ShowIconPreview(string path)
    {
        try
        {
            IconPreviewImage.Source = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri(path));
            IconPreviewImage.Visibility = Visibility.Visible;
            IconFallbackGlyph.Visibility = Visibility.Collapsed;
        }
        catch { }
    }

    // ---------- 预览 ----------

    private void PreviewExpander_Expanding(Expander sender, ExpanderExpandingEventArgs args)
    {
        var draft = TryBuildDraft(out _);
        PreviewJsonText.Text = draft is null
            ? TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K451", "（完善必填信息后即可预览）")
            : CommunityToolService.BuildPluginJson(draft, _userName ?? TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K452", "(未登录)"));
    }

    // ---------- 提交 ----------

    private void SubmitButton_Click(object sender, RoutedEventArgs e)
    {
        if (_submitting) return;

        if (string.IsNullOrWhiteSpace(_userName))
        {
            ShowFormError(TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K453", "请先到设置页登录 GitHub 后再提交"));
            return;
        }

        var draft = TryBuildDraft(out var error);
        if (draft is null)
        {
            ShowFormError(error ?? TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K454", "请完善信息"));
            return;
        }

        ClearFormError();
        _pendingDraft = draft;
        BeginSubmit(draft);
    }

    private CommunityPluginDraft? TryBuildDraft(out string? error)
    {
        error = null;

        if (string.IsNullOrWhiteSpace(NameBox.Text))
        {
            NameBox.Focus(FocusState.Programmatic);
            error = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K455", "请填写工具名称（必填）");
            return null;
        }

        if (_isZipMode)
        {
            if (string.IsNullOrWhiteSpace(_packagePath))
            {
                PickPackageButton.Focus(FocusState.Programmatic);
                error = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K456", "请选择工具压缩包（包含 .exe 的 .zip）");
                return null;
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(DownloadUrlBox.Text))
            {
                DownloadUrlBox.Focus(FocusState.Programmatic);
                error = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K457", "请填写下载链接");
                return null;
            }
            if (!_urlVerified)
            {
                VerifyButton.Focus(FocusState.Programmatic);
                error = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K458", "请先点击「解析并检查」确认链接可用");
                return null;
            }
        }

        if (_executables.Count == 0)
        {
            error = _isZipMode ? TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K459", "请选择包含 .exe 的压缩包") : TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K460", "请先解析下载链接");
            return null;
        }

        var primary = PrimaryComboBox.SelectedItem as ImportableExecutable ?? _executables[0];
        var category = CategoryComboBox.SelectedItem as string ?? "其他工具";
        var launchTarget = string.IsNullOrWhiteSpace(LaunchTargetBox.Text)
            ? primary.FileName
            : LaunchTargetBox.Text.Trim();

        var archVariants = VariantsList.SelectedItems
            .OfType<ImportableExecutable>()
            .Select(item => new ImportArchVariant(item.EntryPath, GuessArch(item.EntryPath)))
            .Where(v => !string.IsNullOrWhiteSpace(v.Arch))
            .ToList();

        return new CommunityPluginDraft(
            NameBox.Text.Trim(),
            DescBox.Text.Trim(),
            category,
            CommunityToolService.ParseTagList(TagsBox.Text),
            _isZipMode ? _packagePath : null,
            launchTarget,
            string.IsNullOrWhiteSpace(PublisherBox.Text) ? null : PublisherBox.Text.Trim(),
            string.IsNullOrWhiteSpace(HomepageBox.Text) ? null : HomepageBox.Text.Trim(),
            string.IsNullOrWhiteSpace(VersionBox.Text) ? null : VersionBox.Text.Trim(),
            _iconFilePath,
            _isZipMode ? null : DownloadUrlBox.Text.Trim(),
            _isZipMode || string.IsNullOrWhiteSpace(DownloadFilterBox.Text) ? null : DownloadFilterBox.Text.Trim(),
            archVariants);
    }

    private void BeginSubmit(CommunityPluginDraft draft)
    {
        _submitting = true;
        _cts = new CancellationTokenSource();

        FormPanel.Visibility = Visibility.Collapsed;
        ProgressCard.Visibility = Visibility.Visible;
        SuccessCard.Visibility = Visibility.Collapsed;
        ErrorCard.Visibility = Visibility.Collapsed;

        ApplyHeaderAccent(ThemeColors.AccentBlue);
        TitleText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K461", "正在提交");
        SubtitleText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K462", "正在将你的工具提交到社区仓库...");
        AccountText.Text = TubaWinUi3.Services.LocalizationService.F("CommunitySubmitWindow_K463", "提交者：{0}", _userName);
        FooterHint.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K464", "提交过程中请不要关闭窗口。");
        SubmitProgressBar.IsIndeterminate = true;
        ProgressText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K465", "正在准备...");

        SubmitButton.Visibility = Visibility.Collapsed;
        CancelButton.Visibility = Visibility.Visible;
        CloseButton.Visibility = Visibility.Collapsed;
        RetryButton.Visibility = Visibility.Collapsed;

        var progress = new Progress<string>(msg => DispatcherQueue.TryEnqueue(() =>
        {
            try { ProgressText.Text = msg; } catch { }
        }));

        _ = Task.Run(async () =>
        {
            try
            {
                var prUrl = await CommunityToolService.SubmitPluginAsync(draft, progress, _cts.Token);
                DispatcherQueue.TryEnqueue(() => ShowSuccess(prUrl));
            }
            catch (OperationCanceledException)
            {
                DispatcherQueue.TryEnqueue(() => ShowError(TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K466", "已取消提交")));
            }
            catch (Exception ex)
            {
                var message = ex.Message;
                if (string.IsNullOrWhiteSpace(message)) message = ex.GetType().Name;
                if (ex.InnerException is { } inner && !string.IsNullOrWhiteSpace(inner.Message))
                    message += $"\n{inner.Message}";
                if (!string.IsNullOrWhiteSpace(ex.StackTrace))
                    message += $"\n\n{ex.StackTrace}";
                DispatcherQueue.TryEnqueue(() => ShowError(message));
            }
        }, _cts.Token);
    }

    private void ShowSuccess(string? prUrl)
    {
        _submitting = false;

        TitleText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K467", "提交成功");
        SubtitleText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K468", "已提交到社区仓库，审核通过后即可展示");
        FooterHint.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K469", "审核进度可在 Pull Request 页面查看。");

        ProgressCard.Visibility = Visibility.Collapsed;
        SuccessCard.Visibility = Visibility.Visible;
        ErrorCard.Visibility = Visibility.Collapsed;

        if (!string.IsNullOrWhiteSpace(prUrl))
        {
            try
            {
                PrLink.NavigateUri = new Uri(prUrl);
                PrLink.Visibility = Visibility.Visible;
            }
            catch { }
        }

        CancelButton.Visibility = Visibility.Collapsed;
        CloseButton.Visibility = Visibility.Visible;
        RetryButton.Visibility = Visibility.Collapsed;

        SubmitSucceeded?.Invoke();
    }

    private void ShowError(string error)
    {
        _submitting = false;
        _errorDetail = error;

        TitleText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K470", "提交失败");
        SubtitleText.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K471", "提交过程中出现错误，请查看详情后重试");
        FooterHint.Text = TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K472", "常见原因：未登录、网络中断、仓库权限或分支冲突。");

        ProgressCard.Visibility = Visibility.Collapsed;
        SuccessCard.Visibility = Visibility.Collapsed;
        ErrorCard.Visibility = Visibility.Visible;
        ErrorText.Text = error;

        CancelButton.Visibility = Visibility.Collapsed;
        CloseButton.Visibility = Visibility.Visible;
        RetryButton.Visibility = Visibility.Visible;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        _cts.Cancel();
        Close();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void RetryButton_Click(object sender, RoutedEventArgs e)
    {
        if (_pendingDraft is null)
        {
            Close();
            return;
        }

        _errorDetail = "";
        BeginSubmit(_pendingDraft);
    }

    private void CopyErrorButton_Click(object sender, RoutedEventArgs e)
    {
        // 剪贴板写入失败不得让窗口本身崩溃（详见 ClipboardService）
        var result = ClipboardService.TrySetText(_errorDetail);
        CopyErrorButtonText.Text = result.Success ? TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K473", "已复制") : TubaWinUi3.Services.LocalizationService.L("CommunitySubmitWindow_K474", "复制失败，请重试");
    }

    // ---------- 工具方法 ----------

    private void ShowFormError(string message)
    {
        FormErrorBar.Message = message;
        FormErrorBar.IsOpen = true;
    }

    private void ClearFormError() => FormErrorBar.IsOpen = false;

    private static string NormalizeEntry(string path) => path.Replace('\\', '/').TrimStart('/');

    private static string GuessArch(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        if (name.Contains("arm64", StringComparison.OrdinalIgnoreCase))
            return "ARM64";
        if (name.Contains("x64", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("64", StringComparison.OrdinalIgnoreCase))
            return "x64";
        if (name.Contains("x86", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("32", StringComparison.OrdinalIgnoreCase))
            return "x86";
        return "";
    }

    private static string FormatSize(long bytes)
    {
        if (bytes >= 1L << 30) return $"{(double)bytes / (1L << 30):F2} GB";
        if (bytes >= 1L << 20) return $"{(double)bytes / (1L << 20):F1} MB";
        if (bytes >= 1L << 10) return $"{(double)bytes / (1L << 10):F1} KB";
        return $"{bytes} B";
    }
}
