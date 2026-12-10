using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using TubaWinUi3.Services;
using Tubatools.MinecraftLauncher.Services;
using Windows.UI;
using Color = Windows.UI.Color;

namespace Tubatools.MinecraftLauncher.Ui;

internal sealed partial class McSkinPage
{
    private string AutosavePath => Path.Combine(SkinsDirectory, ".autosave.png");
    private string TourMarkerPath => Path.Combine(SkinsDirectory, ".tour-shown");

    private void RestoreDraftOrTemplate()
    {
        try { Directory.CreateDirectory(SkinsDirectory); } catch { }

        if (File.Exists(AutosavePath))
        {
            var draft = McSkinDocument.Load(AutosavePath, out var error);
            if (draft is not null)
            {
                draft.FilePath = null;
                draft.Dirty = true;
                LoadDocument(draft, false);
                UpdateStatus("已恢复上次自动保存的草稿。想从干净模板开始，点「新建」。");
                ShowTourIfNeeded();
                return;
            }

            CreateTemplate("neon-runner");
            UpdateStatus("上次的草稿读取失败（" + error + "），已打开霓虹跑者模板。", true);
            ShowTourIfNeeded();
            return;
        }

        CreateTemplate("neon-runner");
        UpdateStatus("已为你打开「霓虹跑者」模板。可以直接改色，或点「新建」换模板 / 「导入」用现成皮肤。");
        ShowTourIfNeeded();
    }

    private void CreateTemplate(string id)
    {
        var document = McSkinTemplates.Create(id);
        LoadDocument(document, false);
    }

    private void LoadDocument(McSkinDocument document, bool keepHistory)
    {
        _document = document;
        var maxZoom = Math.Clamp(1024 / document.Width, 2, 16);
        var zoom = Math.Min(document.Width >= 256 ? 2 : document.Width >= 128 ? 3 : 4, maxZoom);
        _zoomSlider.Maximum = maxZoom;
        _syncingZoom = true;
        _zoomSlider.Value = zoom;
        _syncingZoom = false;
        _zoomLabel.Text = zoom + "×";
        _canvas.SetDocument(document, zoom);
        _preview.SetDocument(document);
        _fitPending = true;
        _canvas.Scroller.DispatcherQueue.TryEnqueue(() => FitCanvasZoom());

        _syncingModel = true;
        _modelBox.SelectedIndex = document.Model == McSkinModel.Slim ? 1 : 0;
        _syncingModel = false;
        _modelBox.IsEnabled = !document.Legacy;
        ToolTipService.SetToolTip(_modelBox, document.Legacy
            ? "旧版 64×32 皮肤只有一套手臂 / 腿，不能切换纤细模型"
            : "经典 = Steve 的 4 像素手臂；纤细 = Alex 的 3 像素手臂");
        if (_upgradeButton is not null)
            _upgradeButton.Visibility = document.Legacy ? Visibility.Visible : Visibility.Collapsed;

        if (!keepHistory)
        {
            _undo.Clear();
            _redo.Clear();
        }

        _last2DX = -1;
        _last2DY = -1;
        UpdateDocChip();
        UpdateUndoButtons();
    }

    private void ShowTourIfNeeded()
    {
        try
        {
            if (File.Exists(TourMarkerPath)) return;
        }
        catch { }

        _tour.IsOpen = true;
    }

    private void WriteTourMarker()
    {
        try
        {
            Directory.CreateDirectory(SkinsDirectory);
            File.WriteAllText(TourMarkerPath, DateTime.Now.ToString("O"));
        }
        catch { }
    }

    private void OnCanvasPaint(SkinPixelEvent e)
    {
        if (_document is null) return;

        if (e.IsStart)
        {
            _last2DX = -1;
            _last2DY = -1;
            if (_tool is SkinTool.Brush or SkinTool.Eraser) PushUndo(ToolLabel);
        }

        switch (_tool)
        {
            case SkinTool.Picker:
                if (e.IsStart) PickColorAt(e.X, e.Y);
                return;
            case SkinTool.Fill:
                if (e.IsStart) FillAt(e.X, e.Y);
                return;
        }

        if (e.IsStart || _last2DX < 0)
        {
            PaintAt(e.X, e.Y);
        }
        else
        {
            PaintLine(_last2DX, _last2DY, e.X, e.Y);
        }

        _last2DX = e.X;
        _last2DY = e.Y;
        CommitPaint();
    }

    private void OnPreviewPaint(Skin3DEvent e)
    {
        if (_document is null) return;
        if (e.IsStart) PushUndo("3D 涂色");
        var changed = PaintCells(e.X, e.Y);
        RefreshCells(e.X, e.Y);
        CommitPaint();
        _hoverText.Text = $"{McSkinRenderer.PartName(e.PartId)} · {e.X},{e.Y}";
        if (e.IsStart && !changed)
        {
            UpdateStatus("这一格已经是当前颜色了。换一个颜色，或者点模型上别的格子试试。", true);
        }
    }

    private void OnPreviewPaintMissed()
    {
        _hoverText.Text = "";
        UpdateStatus("没点到人物：请把鼠标放在模型的脸、衣服、手臂或腿上再按左键；旁边的棋盘格背景不能涂。", true);
    }

    private void OnCanvasHover(int x, int y)
    {
        if (_document is null || x < 0 || y < 0)
        {
            _hoverText.Text = "";
            return;
        }

        var scale = _document.Scale;
        _hoverText.Text = $"{_document.Describe(x, y)} · {x / scale},{y / scale}";
    }

    private void OnPreviewHover(int x, int y, int partId)
    {
        _hoverText.Text = partId >= 0
            ? $"{McSkinRenderer.PartName(partId)} · {x},{y}"
            : "";
    }

    private void PaintAt(int x, int y)
    {
        if (_document is null) return;
        var scale = _document.Scale;
        PaintCells(x / scale, y / scale);
        RefreshCells(x / scale, y / scale);
    }

    /// <summary>
    /// 以 64 网格为单位涂色：高清皮肤（128/256）一次涂满整格，不会只改到 1/4 个像素。
    /// </summary>
    private bool PaintCells(int cellX, int cellY)
    {
        if (_document is null) return false;
        var revision = _document.Revision;
        var color = _tool == SkinTool.Eraser ? new Color { A = 0 } : _color;
        var scale = _document.Scale;
        var gridHeight = _document.Height / scale;
        var start = _brushSize / 2;
        for (var oy = 0; oy < _brushSize; oy++)
        for (var ox = 0; ox < _brushSize; ox++)
        {
            var cx = cellX - start + ox;
            var cy = cellY - start + oy;
            if (cx < 0 || cy < 0 || cx >= McSkinDocument.Grid || cy >= gridHeight) continue;
            for (var sy = 0; sy < scale; sy++)
            for (var sx = 0; sx < scale; sx++)
                _document.SetPixel(cx * scale + sx, cy * scale + sy, color);
        }

        return _document.Revision != revision;
    }

    private void RefreshCells(int cellX, int cellY)
    {
        if (_document is null) return;
        var scale = _document.Scale;
        var gridHeight = _document.Height / scale;
        var start = _brushSize / 2;
        for (var oy = 0; oy < _brushSize; oy++)
        for (var ox = 0; ox < _brushSize; ox++)
        {
            var cx = cellX - start + ox;
            var cy = cellY - start + oy;
            if (cx < 0 || cy < 0 || cx >= McSkinDocument.Grid || cy >= gridHeight) continue;
            for (var sy = 0; sy < scale; sy++)
            for (var sx = 0; sx < scale; sx++)
                _canvas.RefreshPixel(cx * scale + sx, cy * scale + sy);
        }
    }

    private void PaintLine(int x0, int y0, int x1, int y1)
    {
        var dx = Math.Abs(x1 - x0);
        var sx = x0 < x1 ? 1 : -1;
        var dy = -Math.Abs(y1 - y0);
        var sy = y0 < y1 ? 1 : -1;
        var error = dx + dy;
        while (true)
        {
            PaintAt(x0, y0);
            if (x0 == x1 && y0 == y1) break;
            var doubled = error * 2;
            if (doubled >= dy)
            {
                error += dy;
                x0 += sx;
            }

            if (doubled <= dx)
            {
                error += dx;
                y0 += sy;
            }
        }
    }

    private void CommitPaint()
    {
        _preview.RequestRender();
        UpdateDocChip();
        ScheduleAutosave();
    }

    private void PickColorAt(int x, int y)
    {
        if (_document is null) return;
        // 画布事件给的是皮肤原始像素；高清皮肤先换算到 64 网格，再取该格中心，
        // 避免 256 皮肤把 x 当成格号后越界吸到透明像素。
        var scale = _document.Scale;
        var cellX = x / scale;
        var cellY = y / scale;
        var color = _document.GetPixel(cellX * scale + scale / 2, cellY * scale + scale / 2);
        SetColor(color);
        SetTool(SkinTool.Brush);
        UpdateStatus(color.A == 0
            ? "吸到的是透明像素。已切回画笔；现在画出来就是擦除。"
            : $"已吸取颜色 #{color.R:X2}{color.G:X2}{color.B:X2}，并切回画笔。");
    }

    private void FillAt(int x, int y)
    {
        if (_document is null) return;
        var before = _document.Snapshot();
        // 油漆桶同样先把原始像素换算到 64 网格，再取该格中心。
        var scale = _document.Scale;
        var cellX = x / scale;
        var cellY = y / scale;
        if (!_document.FloodFill(cellX * scale + scale / 2, cellY * scale + scale / 2, _color))
        {
            UpdateStatus("这块区域已经是当前颜色，不用再填充。");
            return;
        }

        _undo.Add((before, "油漆桶填充"));
        TrimHistory();
        _redo.Clear();
        RefreshAll();
        UpdateStatus("已把相连的同色区域换成当前颜色。");
    }

    private void PushUndo(string label)
    {
        if (_document is null) return;
        _undo.Add((_document.Snapshot(), label));
        TrimHistory();
        _redo.Clear();
        UpdateUndoButtons();
    }

    private void TrimHistory()
    {
        while (_undo.Count > MaxHistory) _undo.RemoveAt(0);
    }

    private void Undo()
    {
        if (_document is null || _undo.Count == 0)
        {
            UpdateStatus("没有可以撤销的操作了。");
            return;
        }

        var last = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        _redo.Add((_document.Snapshot(), last.Label));
        _document.Restore(last.Data);
        RefreshAll();
        UpdateStatus("已撤销：" + last.Label);
    }

    private void Redo()
    {
        if (_document is null || _redo.Count == 0)
        {
            UpdateStatus("没有可以重做的操作了。");
            return;
        }

        var next = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        _undo.Add((_document.Snapshot(), next.Label));
        _document.Restore(next.Data);
        RefreshAll();
        UpdateStatus("已重做：" + next.Label);
    }

    private void UpdateUndoButtons()
    {
        if (_undoButton is not null) _undoButton.IsEnabled = _undo.Count > 0;
        if (_redoButton is not null) _redoButton.IsEnabled = _redo.Count > 0;
    }

    private void RefreshAll()
    {
        _canvas.Refresh();
        _preview.RenderNow();
        UpdateDocChip();
        UpdateUndoButtons();
        ScheduleAutosave();
    }

    private void ScheduleAutosave()
    {
        if (_document is null || !_document.Dirty) return;
        _autosaveTimer.Stop();
        _autosaveTimer.Start();
    }

    private void SaveAutosaveNow()
    {
        if (_document is null || !_document.Dirty) return;
        try
        {
            Directory.CreateDirectory(SkinsDirectory);
            var filePath = _document.FilePath;
            var dirty = _document.Dirty;
            _document.Save(AutosavePath);
            _document.FilePath = filePath;
            _document.Dirty = dirty;
        }
        catch
        {
            // 自动草稿失败不打扰用户，手动保存仍会给出明确错误。
        }
    }

    private void SaveDocument(bool saveAs)
    {
        if (_document is null)
        {
            UpdateStatus("还没有打开皮肤，先点「新建」或「导入」。", true);
            return;
        }

        var path = _document.FilePath;
        if (saveAs || string.IsNullOrWhiteSpace(path))
        {
            try { Directory.CreateDirectory(SkinsDirectory); } catch { }
            var suggested = string.IsNullOrWhiteSpace(path)
                ? (_shell.Accounts.Selected?.Name ?? "我的皮肤") + ".png"
                : Path.GetFileName(path);
            path = Win32Dialogs.PickSave("PNG 皮肤图片\0*.png\0\0", "png", Path.Combine(SkinsDirectory, suggested));
            if (string.IsNullOrWhiteSpace(path)) return;
            if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) path += ".png";
        }

        try
        {
            _document.Save(path);
            _autosaveTimer.Stop();
            UpdateDocChip();
            UpdateStatus("已保存：" + path);
            _shell.Notify("皮肤已保存：" + Path.GetFileName(path), InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            UpdateStatus("保存失败：" + ex.Message, true);
            _ = ShowInfoAsync("保存失败",
                "无法写入这个位置。\n\n" + ex.Message + "\n\n可以换一个文件夹，或直接保存到皮肤库（Skins 文件夹）。");
        }
    }

    private async Task ImportAsync()
    {
        var path = Win32Dialogs.PickOpen(
            "Minecraft 皮肤图片\0*.png;*.jpg;*.jpeg;*.bmp;*.webp\0所有文件\0*.*\0\0",
            "导入皮肤图片");
        if (string.IsNullOrWhiteSpace(path)) return;

        var extension = Path.GetExtension(path).ToLowerInvariant();
        if (extension is not (".png" or ".jpg" or ".jpeg" or ".bmp" or ".webp"))
        {
            UpdateStatus("这个文件不是支持的图片格式。请选择 PNG / JPG / BMP / WebP。", true);
            await ShowInfoAsync("不支持的图片格式",
                "皮肤工坊支持：PNG、JPG、JPEG、BMP、WebP。\n\n你选择的是：" + extension + "\n\n建议使用 PNG，透明背景能正确保留。");
            return;
        }

        var document = McSkinDocument.Load(path, out var error);
        if (document is null)
        {
            UpdateStatus("导入失败：" + error, true);
            await ShowInfoAsync("导入失败",
                error + "\n\n皮肤尺寸必须是：\n· 64×64（现代）\n· 64×32（旧版）\n· 128×128、256×256 等 64 的整倍数高清图\n\n如果图片是 100×100 之类的尺寸，请先用图片工具裁成 64×64。");
            return;
        }

        // 导入的图片只作为内容来源：不记住原路径，避免新手点「保存」时直接覆盖原文件。
        document.FilePath = null;
        document.Dirty = true;
        LoadDocument(document, false);
        var legacyHint = document.Legacy
            ? " 这是旧版 64×32 皮肤；想要独立左臂 / 左腿，点下方「升级到 64×64」。"
            : "";
        UpdateStatus($"已导入 {Path.GetFileName(path)}（{document.FormatLabel} · {document.ModelLabel}）。改完点「保存」，会先让你选保存位置。{legacyHint}");
        _shell.Notify("已导入皮肤：" + Path.GetFileName(path), InfoBarSeverity.Success);
    }

    private async Task CreateNewAsync()
    {
        if (_dialogOpen) return;
        _dialogOpen = true;
        try
        {
            var panel = new StackPanel { Spacing = 10, MinWidth = 460 };
            panel.Children.Add(new TextBlock
            {
                Text = "选一个模板开始。模板只是起点，所有像素都可以改。",
                FontSize = 12.5,
                Foreground = _palette.Secondary,
                TextWrapping = TextWrapping.Wrap
            });

            var radios = new List<RadioButton>();
            var first = true;
            foreach (var template in McSkinTemplates.All)
            {
                var content = new StackPanel { Spacing = 2 };
                content.Children.Add(new TextBlock
                {
                    Text = template.Name,
                    FontSize = 13.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = _palette.Text
                });
                content.Children.Add(new TextBlock
                {
                    Text = template.Description,
                    FontSize = 11.5,
                    Foreground = _palette.Secondary,
                    TextWrapping = TextWrapping.Wrap
                });
                var radio = new RadioButton
                {
                    GroupName = "skinTemplate",
                    Content = content,
                    Tag = template.Id,
                    IsChecked = first,
                    Padding = new Thickness(10, 6, 8, 6)
                };
                first = false;
                Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(radio, template.Name);
                radios.Add(radio);
                panel.Children.Add(radio);
            }

            var options = new Grid { ColumnSpacing = 10, Margin = new Thickness(0, 6, 0, 0) };
            options.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            options.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var modelLabel = new TextBlock
            {
                Text = "手臂模型",
                FontSize = 12,
                Foreground = _palette.Secondary,
                VerticalAlignment = VerticalAlignment.Center
            };
            options.Children.Add(modelLabel);
            var modelBox = new ComboBox { Width = 160, Height = 32 };
            modelBox.Items.Add(new ComboBoxItem { Content = "经典（4 像素）" });
            modelBox.Items.Add(new ComboBoxItem { Content = "纤细（3 像素）" });
            modelBox.SelectedIndex = 0;
            Grid.SetColumn(modelBox, 1);
            options.Children.Add(modelBox);
            panel.Children.Add(options);

            var legacy = new CheckBox
            {
                Content = "同时兼容旧版 64×32（给很老的服务器用）",
                FontSize = 12,
                Foreground = _palette.Secondary
            };
            panel.Children.Add(legacy);

            var dialog = new ContentDialog
            {
                XamlRoot = _root.XamlRoot,
                RequestedTheme = _root.ActualTheme,
                Title = "新建皮肤",
                Content = new ScrollViewer
                {
                    MaxHeight = 460,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Content = panel
                },
                PrimaryButtonText = "创建",
                CloseButtonText = "取消",
                DefaultButton = ContentDialogButton.Primary
            };

            if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

            var selectedId = radios.FirstOrDefault(radio => radio.IsChecked == true)?.Tag as string ?? "neon-runner";
            var document = McSkinTemplates.Create(selectedId);
            document.Model = modelBox.SelectedIndex == 1 ? McSkinModel.Slim : McSkinModel.Classic;
            if (legacy.IsChecked == true)
            {
                var legacyDocument = McSkinDocument.CreateBlank(document.Model, true);
                Array.Copy(document.Pixels, legacyDocument.Pixels,
                    Math.Min(document.Pixels.Length, legacyDocument.Pixels.Length));
                legacyDocument.Dirty = true;
                document = legacyDocument;
            }

            LoadDocument(document, false);
            UpdateStatus($"已新建「{McSkinTemplates.All.FirstOrDefault(t => t.Id == selectedId).Name}」模板。现在可以直接在画布上画，或打开「3D 涂色」。");
        }
        catch (Exception ex)
        {
            UpdateStatus("新建失败：" + ex.Message, true);
        }
        finally
        {
            _dialogOpen = false;
        }
    }

    private async Task UpgradeLegacyAsync()
    {
        if (_document is null || !_document.Legacy) return;
        var confirm = await McDialogs.ConfirmAsync(
            _root.XamlRoot, _palette, _root.ActualTheme,
            "升级到 64×64 现代皮肤",
            "升级后左臂和左腿会从右臂 / 右腿复制出来，之后就能单独编辑它们了。\n\n升级会清空撤销记录，建议先「另存为」留一份旧版。",
            "升级", "取消");
        if (!confirm) return;

        var upgraded = _document.ToModern();
        upgraded.FilePath = _document.FilePath;
        LoadDocument(upgraded, false);
        UpdateStatus("已升级到 64×64。现在可以分别画左臂和左腿了。");
    }

    private async Task ShowLibraryAsync()
    {
        if (_dialogOpen) return;
        _dialogOpen = true;
        try
        {
            try { Directory.CreateDirectory(SkinsDirectory); } catch { }
            var files = Directory.Exists(SkinsDirectory)
                ? Directory.GetFiles(SkinsDirectory, "*.png")
                    .Where(file => !Path.GetFileName(file).StartsWith(".autosave", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(File.GetLastWriteTime)
                    .ToList()
                : [];

            var list = new StackPanel { Spacing = 6, MinWidth = 500 };
            var header = new TextBlock
            {
                Text = files.Count == 0
                    ? "皮肤库里还没有保存过皮肤。"
                    : $"共 {files.Count} 张皮肤 · 位置：{SkinsDirectory}",
                FontSize = 11.5,
                Foreground = _palette.Secondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(2, 0, 2, 6)
            };
            list.Children.Add(header);

            ContentDialog? dialog = null;
            foreach (var file in files)
            {
                var row = new Grid { ColumnSpacing = 10, Padding = new Thickness(4), MinHeight = 52 };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var thumb = new Image { Width = 46, Height = 46, Stretch = Stretch.Uniform };
                try
                {
                    thumb.Source = new BitmapImage
                    {
                        UriSource = new Uri(file),
                        DecodePixelWidth = 64
                    };
                }
                catch { }
                row.Children.Add(thumb);

                var info = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
                info.Children.Add(new TextBlock
                {
                    Text = Path.GetFileNameWithoutExtension(file),
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = _palette.Text,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                info.Children.Add(new TextBlock
                {
                    Text = McUi.FormatDate(File.GetLastWriteTime(file)),
                    FontSize = 11,
                    Foreground = _palette.Secondary
                });
                Grid.SetColumn(info, 1);
                row.Children.Add(info);

                var use = McUi.Button("使用", _palette, height: 28, glyph: "\uE73E", fontSize: 12);
                use.Click += (_, _) =>
                {
                    var document = McSkinDocument.Load(file, out var error);
                    if (document is null)
                    {
                        UpdateStatus("读取失败：" + error, true);
                        return;
                    }

                    dialog?.Hide();
                    LoadDocument(document, false);
                    UpdateStatus("已载入皮肤：" + Path.GetFileName(file));
                };
                Grid.SetColumn(use, 2);
                row.Children.Add(use);
                list.Children.Add(row);
            }

            if (files.Count == 0)
            {
                var empty = new TextBlock
                {
                    Text = "画好一张皮肤后点「保存」，它就会出现在这里。也可以导入现成皮肤，再「另存为」到皮肤库。",
                    FontSize = 12.5,
                    Foreground = _palette.Tertiary,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(2, 4, 2, 4)
                };
                list.Children.Add(empty);
            }

            dialog = new ContentDialog
            {
                XamlRoot = _root.XamlRoot,
                RequestedTheme = _root.ActualTheme,
                Title = "我的皮肤",
                Content = new ScrollViewer
                {
                    MaxHeight = 440,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Content = list
                },
                PrimaryButtonText = "打开皮肤文件夹",
                CloseButtonText = "关闭",
                DefaultButton = ContentDialogButton.Close
            };
            dialog.PrimaryButtonClick += (_, _) => McLauncherView.OpenFolder(SkinsDirectory);
            await dialog.ShowAsync();
        }
        catch (Exception ex)
        {
            UpdateStatus("打开皮肤库失败：" + ex.Message, true);
        }
        finally
        {
            _dialogOpen = false;
        }
    }

    private async Task ApplyToGameAsync()
    {
        if (_document is null)
        {
            UpdateStatus("还没有打开皮肤。", true);
            return;
        }

        var gameDirectory = _shell.Settings.GameDirectory;
        if (string.IsNullOrWhiteSpace(gameDirectory) || !Directory.Exists(gameDirectory))
        {
            var goSettings = await McDialogs.ConfirmAsync(
                _root.XamlRoot, _palette, _root.ActualTheme,
                "还没有设置游戏目录",
                "「应用到游戏」需要知道你的 .minecraft 文件夹在哪里。\n\n先到「设置」里选择游戏目录，再回来点一次。",
                "去设置", "取消");
            if (goSettings) _shell.ShowPage("settings");
            return;
        }

        var playerName = _shell.Accounts.Selected?.Name ?? "skin";
        var safePlayer = SanitizeFileName(playerName);
        var libraryPath = Path.Combine(SkinsDirectory, safePlayer + ".png");
        try
        {
            Directory.CreateDirectory(SkinsDirectory);
            _document.Save(libraryPath);
            _autosaveTimer.Stop();
            UpdateDocChip();
        }
        catch (Exception ex)
        {
            UpdateStatus("保存到皮肤库失败：" + ex.Message, true);
            await ShowInfoAsync("应用失败", "先把皮肤保存到皮肤库时出错了：\n\n" + ex.Message);
            return;
        }

        var localSkinRoot = Path.Combine(gameDirectory, "CustomSkinLoader", "LocalSkin");
        var targets = new[]
        {
            Path.Combine(localSkinRoot, "skins", safePlayer + ".png"),
            Path.Combine(localSkinRoot, "skin", safePlayer + ".png")
        };
        var copied = new List<string>();
        Exception? lastError = null;
        foreach (var target in targets)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(libraryPath, target, true);
                copied.Add(target);
            }
            catch (Exception ex)
            {
                lastError = ex;
            }
        }

        if (copied.Count == 0)
        {
            UpdateStatus("应用到游戏失败：" + lastError?.Message, true);
            await ShowInfoAsync("应用到游戏失败",
                "没能把皮肤复制到游戏目录。\n\n" + lastError?.Message +
                "\n\n可能原因：游戏正在运行占用文件、目录权限不足，或磁盘已满。");
            return;
        }

        var accountHint = _shell.Accounts.Selected is null
            ? "当前还没有登录账户，文件名使用了 skin。想用玩家名，先在右上角登录账户。"
            : "玩家名：" + playerName;
        var message =
            "已保存到皮肤库：\n" + libraryPath +
            "\n\n已复制到 CustomSkinLoader：\n" + string.Join("\n", copied) +
            "\n\n" + accountHint +
            "\n\n游戏里怎么生效：\n" +
            "1. 确认游戏已安装 CustomSkinLoader（万能皮肤补丁）模组。\n" +
            "2. 启动游戏，模组会自动读取本地皮肤。\n" +
            "3. 多人服务器需要服务器允许自定义皮肤，并且文件名要和你的玩家名一致。\n\n" +
            "如果游戏里没变化：先完全退出游戏再进一次；还不行就检查 CustomSkinLoader 的设置里是否启用了 LocalSkin。";

        UpdateStatus("已应用到游戏：" + safePlayer + ".png");
        await ShowInfoAsync("已应用到游戏", message, "知道了", "打开皮肤文件夹",
            () => McLauncherView.OpenFolder(localSkinRoot));
    }

    private async Task ExportPreviewAsync()
    {
        if (_document is null) return;
        try
        {
            _preview.RenderNow();
            var directory = Path.Combine(SkinsDirectory, "Exports");
            Directory.CreateDirectory(directory);
            var baseName = SanitizeFileName(_document.DisplayName);
            var path = Path.Combine(directory, $"{baseName}-3D预览-{DateTime.Now:MMdd-HHmmss}.png");
            McSkinDocument.SaveBgraAsPng(path, _preview.Snapshot(), McSkinRenderer.Width, McSkinRenderer.Height);
            UpdateStatus("3D 预览已导出：" + path);
            await ShowInfoAsync("3D 预览已导出",
                "图片已保存到：\n" + path + "\n\n可以直接发给朋友看效果，或当作皮肤展示图。",
                "知道了", "打开文件夹", () => McLauncherView.OpenFolder(directory));
        }
        catch (Exception ex)
        {
            UpdateStatus("导出失败：" + ex.Message, true);
            await ShowInfoAsync("导出失败", "无法生成预览图：\n\n" + ex.Message);
        }
    }

    private async Task ShowHelpAsync()
    {
        if (_dialogOpen) return;
        _dialogOpen = true;
        try
        {
            var panel = new StackPanel { Spacing = 10 };
            panel.Children.Add(HelpSection("第 1 步 · 选一张皮肤",
                "点右上角「新建」：内置 5 张 CC0 精选皮肤（霓虹跑者、都市歌姬、合成波骑手、深夜咖啡师、街机少年）和一张空白皮肤。\n" +
                "点「导入」：选择电脑里的皮肤图片。支持 PNG / JPG / BMP / WebP，尺寸 64×64、64×32、128×128、256×256 都可以。\n" +
                "点「我的皮肤」：打开以前保存过的皮肤。"));
            panel.Children.Add(HelpSection("第 2 步 · 改颜色",
                "右边 2D 画布：选「画笔」，点颜色块挑颜色，直接在像素格子上按住左键画。\n" +
                "左边 3D 预览：打开「3D 涂色」，在模型的脸、衣服、鞋子上按住左键涂；涂的时候当前颜色就是画笔颜色。\n" +
                "画错了：Ctrl+Z 撤销，Ctrl+Y 重做；「橡皮」擦成透明；「吸管」从画布取色；「填充」一键换整块同色区域。"));
            panel.Children.Add(HelpSection("第 3 步 · 保存 / 用进游戏",
                "「保存」：存到皮肤库（Skins 文件夹），下次在「我的皮肤」里能找到。\n" +
                "「另存为」：存到桌面或任意文件夹，方便发给朋友。\n" +
                "「应用到游戏」：复制到 CustomSkinLoader/LocalSkin/skins/<玩家名>.png。\n" +
                "注意：游戏里需要先安装 CustomSkinLoader 模组；多人服务器还需要服务器允许自定义皮肤。"));
            panel.Children.Add(HelpSection("小技巧",
                "· 拖动 3D 模型可以旋转，滚轮缩放；「自动旋转」慢慢转一圈看整体。\n" +
                "· 画布右上角可以开关网格、调 2–16 倍缩放。\n" +
                "· 每 1.5 秒自动保存一次草稿，下次打开会自动恢复；正式保存仍需点「保存」。\n" +
                "· 旧版 64×32 皮肤可以点「升级到 64×64」，升级后才能单独画左臂和左腿。\n" +
                "· 快捷键：Ctrl+S 保存、Ctrl+Shift+S 另存为、Ctrl+O 导入、Ctrl+Z 撤销、Ctrl+Y 重做、F1 帮助。"));

            var dialog = new ContentDialog
            {
                XamlRoot = _root.XamlRoot,
                RequestedTheme = _root.ActualTheme,
                Title = "皮肤工坊 · 3 分钟上手",
                Content = new ScrollViewer
                {
                    MaxHeight = 500,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Content = panel
                },
                PrimaryButtonText = "开始画",
                DefaultButton = ContentDialogButton.Primary
            };
            await dialog.ShowAsync();
        }
        catch { }
        finally
        {
            _dialogOpen = false;
        }
    }

    private FrameworkElement HelpSection(string title, string body)
    {
        var panel = new StackPanel { Spacing = 4 };
        panel.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 13.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = _palette.Text
        });
        panel.Children.Add(new TextBlock
        {
            Text = body,
            FontSize = 12.5,
            Foreground = _palette.Secondary,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 19
        });
        return new Border
        {
            Background = _palette.Subtle,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 8, 10, 9),
            Child = panel
        };
    }

    private async Task ShowInfoAsync(string title, string text, string close = "知道了",
        string? primary = null, Action? primaryAction = null)
    {
        if (_dialogOpen) return;
        _dialogOpen = true;
        try
        {
            var dialog = new ContentDialog
            {
                XamlRoot = _root.XamlRoot,
                RequestedTheme = _root.ActualTheme,
                Title = title,
                Content = new ScrollViewer
                {
                    MaxHeight = 440,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Content = new TextBlock
                    {
                        Text = text,
                        FontSize = 13,
                        Foreground = _palette.Text,
                        TextWrapping = TextWrapping.Wrap,
                        LineHeight = 19,
                        IsTextSelectionEnabled = true
                    }
                },
                CloseButtonText = close,
                DefaultButton = ContentDialogButton.Close
            };
            if (primary is not null)
            {
                dialog.PrimaryButtonText = primary;
                dialog.DefaultButton = ContentDialogButton.Primary;
                dialog.PrimaryButtonClick += (_, _) => primaryAction?.Invoke();
            }

            await dialog.ShowAsync();
        }
        catch { }
        finally
        {
            _dialogOpen = false;
        }
    }

    private void UpdateStatus(string text, bool warning = false)
    {
        _statusText.Text = text;
        _statusText.Foreground = warning ? _palette.Warning : _palette.Secondary;
    }

    private void UpdatePreviewHint()
    {
        if (_previewHint is null) return;
        if (_paintToggle?.IsChecked == true)
            _previewHint.Text = "3D 涂色中 · 在模型上按住左键";
        else if (_autoRotateToggle?.IsChecked == true)
            _previewHint.Text = "自动旋转中 · 模型会慢慢转动";
        else
            _previewHint.Text = "拖动旋转 · 滚轮缩放";
    }

    private void UpdateDocChip()
    {
        if (_document is null)
        {
            _docChipText.Text = "未打开皮肤";
            return;
        }

        _docChipText.Text = $"{_document.DisplayName} · {_document.ModelLabel} · {_document.FormatLabel}" +
                            (_document.Dirty ? " · 未保存" : "");
    }

    private void UpdateViewLabel()
    {
        _viewLabel.Text = $"水平 {_preview.Yaw:0}° · 缩放 {_preview.Zoom:0}";
    }

    private string ToolLabel => _tool switch
    {
        SkinTool.Brush => "画笔",
        SkinTool.Eraser => "橡皮",
        SkinTool.Picker => "吸管",
        SkinTool.Fill => "油漆桶",
        _ => "编辑"
    };

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Select(character => invalid.Contains(character) ? '_' : character).ToArray()).Trim();
        if (cleaned.Length == 0) cleaned = "skin";
        return cleaned.Length > 60 ? cleaned[..60] : cleaned;
    }

    private void OnRootUnloaded(object sender, RoutedEventArgs e)
    {
        _autosaveTimer.Stop();
        SaveAutosaveNow();
        _preview.Stop();
    }
}
