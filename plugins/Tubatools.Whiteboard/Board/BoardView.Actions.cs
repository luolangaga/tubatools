using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

internal sealed partial class BoardView
{
    private bool _eraserMode;
    private bool _exporting;
    private Storyboard? _pageFade;

    private void ApplyToolState()
    {
        foreach (var page in _document.Pages)
        {
            page.SetBrush(_document.Brush, _document.Color, _document.WidthOf(_document.Brush));
            page.SetEraser(_eraserMode, _document.EraserSize);
            page.SetPanMode(_panMode);
            page.SetSelectMode(_selectMode);
            // 手型时卡片可编辑；画笔/橡皮/选择时卡片压到墨迹下面，笔和选框可以覆盖卡片。
            page.SetCardLayerAboveInk(_panMode);
        }
        ApplyToolSelection();
        // 画笔/荧光笔时尺身让开命中测试，笔可直接落在尺边并吸附成直线；
        // 手型和橡皮再把尺身恢复成可拖动状态。
        _ruler.SetBodyHitTestVisible(_panMode || _eraserMode);
        // 画笔模式下把直尺压到墨迹下面，画出的直线才不会被尺身挡住；
        // 手型/橡皮模式抬回卡片上方，便于拖动和旋转。
        Canvas.SetZIndex(_ruler.Root, _panMode || _eraserMode ? 30 : 5);
    }

    private void ApplyToolSelection()
    {
        foreach (var view in _brushButtons)
        {
            bool selected = !_eraserMode && !_panMode && !_selectMode && _document.Brush == view.Spec.Kind;
            view.Border.Background = selected ? _palette.AccentSoft : new SolidColorBrush(Colors.Transparent);
            view.Border.BorderBrush = selected ? _palette.AccentStroke : new SolidColorBrush(Colors.Transparent);
        }

        if (_selectButton is not null)
        {
            _selectButton.Background = _selectMode ? _palette.AccentSoft : new SolidColorBrush(Colors.Transparent);
            _selectButton.BorderBrush = _selectMode ? _palette.AccentStroke : new SolidColorBrush(Colors.Transparent);
        }

        if (_eraserButton is not null)
        {
            _eraserButton.Background = _eraserMode ? _palette.AccentSoft : new SolidColorBrush(Colors.Transparent);
            _eraserButton.BorderBrush = _eraserMode ? _palette.AccentStroke : new SolidColorBrush(Colors.Transparent);
        }

        if (_panButton is not null)
        {
            _panButton.Background = _panMode ? _palette.AccentSoft : new SolidColorBrush(Colors.Transparent);
            _panButton.BorderBrush = _panMode ? _palette.AccentStroke : new SolidColorBrush(Colors.Transparent);
        }

        foreach (var swatch in _swatches)
        {
            bool selected = !_eraserMode && ColorUtil.SameRgb(_document.Color, swatch.Color);
            swatch.Ring.BorderBrush = selected ? _palette.Accent : new SolidColorBrush(Colors.Transparent);
            swatch.Ring.BorderThickness = new Thickness(selected ? 2 : 2);
        }

        if (_customSwatch is not null)
        {
            bool custom = !InkPalette.Swatches.Any(color => ColorUtil.SameRgb(color, _document.Color));
            _customSwatch.BorderBrush = custom ? _palette.Accent : _palette.CardStroke;
            _customSwatch.BorderThickness = new Thickness(custom ? 2 : 1);
        }

        UpdateSizePreview();
        ApplyInkLayerOrder();
    }

    private void UpdateSizePreview()
    {
        if (_sizePreview is null) return;
        double size = _eraserMode ? _document.EraserSize : _document.WidthOf(_document.Brush);
        size = Math.Clamp(size, 2, 40);
        _sizePreview.Width = Math.Clamp(size * 0.62, 7, 22);
        _sizePreview.Height = _sizePreview.Width;
        _sizePreview.Fill = new SolidColorBrush(_eraserMode
            ? ColorHelper.FromArgb(0x99, 0x5A, 0x64, 0x72)
            : _document.Color);
    }

    private void SelectBrush(BrushKind kind)
    {
        _eraserMode = false;
        _panMode = false;
        _selectMode = false;
        _document.Brush = kind;
        ApplyToolState();
        MarkDirty();
    }

    private void SelectEraser()
    {
        _eraserMode = true;
        _panMode = false;
        _selectMode = false;
        ApplyToolState();
        MarkDirty();
    }

    private void SelectPan()
    {
        _panMode = !_panMode;
        if (_panMode)
        {
            _eraserMode = false;
            _selectMode = false;
        }
        ApplyToolState();
    }

    private void SelectColor(Color color)
    {
        // 选颜色即回到画笔：避免橡皮/手型/选择仍处于选中态、颜色却已经变了的错位感。
        _eraserMode = false;
        _panMode = false;
        _selectMode = false;
        _document.Color = color;
        ApplyToolState();
        MarkDirty();
    }

    private void SetWidth(double value)
    {
        _panMode = false;
        _selectMode = false;
        if (_eraserMode) _document.EraserSize = Math.Clamp(value, 6, 96);
        else _document.Widths[_document.Brush] = Math.Clamp(value, 1, 64);

        foreach (var page in _document.Pages)
        {
            page.SetEraser(_eraserMode, _document.EraserSize);
            page.SetPanMode(false);
            page.SetSelectMode(false);
        }
        if (!_eraserMode)
        {
            foreach (var page in _document.Pages)
                page.SetBrush(_document.Brush, _document.Color, _document.WidthOf(_document.Brush));
        }

        if (_widthLabel is not null) _widthLabel.Text = $"{value:0.#} px";
        ApplyToolSelection();
        MarkDirty();
    }

    private void ShowWidthFlyout(Border anchor)
    {
        if (_widthFlyout is null)
        {
            _widthLabel = new TextBlock
            {
                Text = "4 px",
                FontSize = 12,
                Foreground = _palette.Secondary,
                VerticalAlignment = VerticalAlignment.Center
            };

            var header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var headerText = new TextBlock
            {
                Text = Loc.T("笔触粗细", "Stroke size"),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            header.Children.Add(headerText);
            Grid.SetColumn(_widthLabel, 1);
            header.Children.Add(_widthLabel);

            _widthSlider = new Slider
            {
                Minimum = 1,
                Maximum = 64,
                StepFrequency = 1,
                Width = 220,
                Margin = new Thickness(0, 2, 0, 0)
            };
            _widthSlider.ValueChanged += (_, args) =>
            {
                if (_suspendWidthSlider) return;
                if (_widthLabel is not null) _widthLabel.Text = $"{args.NewValue:0.#} px";
                SetWidth(args.NewValue);
            };

            var presets = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            foreach (double preset in new[] { 2d, 6d, 14d, 26d })
            {
                double value = preset;
                var button = new Button
                {
                    Content = $"{value:0}",
                    Width = 52,
                    Height = 30,
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(0)
                };
                button.Click += (_, _) =>
                {
                    if (_widthSlider is null) return;
                    _widthSlider.Value = _eraserMode ? Math.Max(8, value * 2.4) : value;
                };
                presets.Children.Add(button);
            }

            var panel = new StackPanel
            {
                Width = 248,
                Spacing = 12,
                Padding = new Thickness(16, 14, 16, 16)
            };
            panel.Children.Add(header);
            panel.Children.Add(_widthSlider);
            panel.Children.Add(presets);
            _widthFlyout = new Flyout { Content = panel, Placement = FlyoutPlacementMode.Top };
        }

        _suspendWidthSlider = true;
        if (_widthSlider is not null)
        {
            _widthSlider.Minimum = _eraserMode ? 8 : 1;
            _widthSlider.Maximum = _eraserMode ? 96 : 64;
            _widthSlider.Value = _eraserMode ? _document.EraserSize : _document.WidthOf(_document.Brush);
        }
        _suspendWidthSlider = false;
        if (_widthLabel is not null)
            _widthLabel.Text = $"{(_eraserMode ? _document.EraserSize : _document.WidthOf(_document.Brush)):0.#} px";
        _widthFlyout.ShowAt(anchor);
    }

    private void ShowColorPicker(Border anchor)
    {
        var picker = new ColorPicker
        {
            Color = _document.Color,
            IsAlphaEnabled = false,
            IsAlphaSliderVisible = false,
            IsAlphaTextInputVisible = false,
            IsColorChannelTextInputVisible = true,
            IsHexInputVisible = true,
            IsMoreButtonVisible = false,
            ColorSpectrumShape = ColorSpectrumShape.Ring,
            Width = 300
        };
        picker.ColorChanged += (_, args) => SelectColor(args.NewColor);

        var panel = new StackPanel { Spacing = 10, Padding = new Thickness(16, 14, 16, 16) };
        panel.Children.Add(new TextBlock
        {
            Text = Loc.T("自定义颜色", "Custom color"),
            FontSize = 14,
            FontWeight = FontWeights.SemiBold
        });
        panel.Children.Add(picker);

        var flyout = new Flyout { Content = panel, Placement = FlyoutPlacementMode.Top };
        flyout.ShowAt(anchor);
    }

    private void ShowMoreMenu(Button? anchor = null)
    {
        var menu = new MenuFlyout();

        menu.Items.Add(MenuItem(Loc.T("新建白板", "New board"), GlyphAdd, () => _ = NewBoardAsync()));
        menu.Items.Add(MenuItem(Loc.T("导出当前视图为 PNG…", "Export current view as PNG…"), GlyphExport, () => _ = ExportCurrentPageAsync()));
        menu.Items.Add(new MenuFlyoutSeparator());

        var themeMenu = new MenuFlyoutSubItem { Text = Loc.T("界面主题", "Appearance") };
        AddThemeItem(themeMenu, Loc.T("跟随系统", "System"), ElementTheme.Default);
        AddThemeItem(themeMenu, Loc.T("浅色", "Light"), ElementTheme.Light);
        AddThemeItem(themeMenu, Loc.T("深色", "Dark"), ElementTheme.Dark);
        menu.Items.Add(themeMenu);

        menu.Items.Add(MenuItem(Loc.T("键盘快捷键", "Keyboard shortcuts"), GlyphHelp, () => _ = ShowHelpAsync()));
        menu.Items.Add(MenuItem(Loc.T("关于白板", "About"), GlyphPen, () => _ = ShowAboutAsync()));
        menu.ShowAt(anchor ?? _settingsButton);
    }

    private MenuFlyoutItem MenuItem(string text, string glyph, Action action)
    {
        var item = new MenuFlyoutItem
        {
            Text = text,
            Icon = new FontIcon { Glyph = glyph, FontFamily = new FontFamily("Segoe Fluent Icons") }
        };
        item.Click += (_, _) => action();
        return item;
    }

    private void AddThemeItem(MenuFlyoutSubItem parent, string text, ElementTheme theme)
    {
        var item = new ToggleMenuFlyoutItem
        {
            Text = text,
            IsChecked = _document.Theme == theme
        };
        item.Click += (_, _) => ApplyTheme(theme, persist: true);
        parent.Items.Add(item);
    }

    private void ShowPagesFlyout()
    {
        _pagesFlyout?.Hide();
        var flyout = new Flyout { Placement = FlyoutPlacementMode.Top };
        _pagesFlyout = flyout;

        var panel = new StackPanel { Spacing = 8, Width = 344 };
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(new TextBlock
        {
            Text = Loc.T("页面", "Pages"),
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        });
        var addButton = new Button
        {
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 4,
                Children =
                {
                    new FontIcon { Glyph = GlyphAdd, FontSize = 11 },
                    new TextBlock { Text = Loc.T("新建", "New"), FontSize = 12 }
                }
            },
            Height = 28,
            Padding = new Thickness(10, 0, 10, 0),
            CornerRadius = new CornerRadius(8)
        };
        addButton.Click += (_, _) =>
        {
            // 面板保持打开：连续新建、复制、删除多页时不用每次重新点页码。
            AddPage();
            RefreshPagesPanel(flyout);
        };
        Grid.SetColumn(addButton, 1);
        header.Children.Add(addButton);
        panel.Children.Add(header);

        var list = new StackPanel { Spacing = 5 };
        _pagesListPanel = list;
        var scroller = new ScrollViewer
        {
            MaxHeight = 440,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = list
        };
        _pagesScrollViewer = scroller;
        panel.Children.Add(scroller);

        flyout.Content = panel;
        BuildPageRows(flyout, list);
        flyout.ShowAt(_pageChip);
    }

    private void RefreshPagesPanel(Flyout flyout, double? scrollOffset = null)
    {
        if (_pagesListPanel is null) return;
        double offset = scrollOffset ?? _pagesScrollViewer?.VerticalOffset ?? 0;
        // 只替换列表内容，不替换 Flyout.Content：替换整个内容会让弹出层在视觉上消失。
        _pagesListPanel.Children.Clear();
        BuildPageRows(flyout, _pagesListPanel);
        if (_pagesScrollViewer is not null)
        {
            _pagesScrollViewer.UpdateLayout();
            _pagesScrollViewer.ChangeView(null, offset, null, true);
        }
    }

    private void BuildPageRows(Flyout flyout, StackPanel list)
    {
        for (int i = 0; i < _document.Pages.Count; i++)
        {
            int index = i;
            var page = _document.Pages[i];
            var row = new Grid { ColumnSpacing = 2 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var select = new Button
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(4),
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(0),
                Background = index == _document.CurrentIndex ? _palette.AccentSoft : new SolidColorBrush(Colors.Transparent)
            };
            var content = new Grid { ColumnSpacing = 10 };
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var preview = PageThumbnail.Create(page, _palette, index == _document.CurrentIndex,
                paperColor: BackgroundPreviewColor);
            content.Children.Add(preview);

            var info = new StackPanel
            {
                Spacing = 3,
                VerticalAlignment = VerticalAlignment.Center
            };
            info.Children.Add(new TextBlock
            {
                Text = Loc.T($"第 {index + 1} 页", $"Page {index + 1}"),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = index == _document.CurrentIndex ? _palette.Accent : _palette.Text
            });
            info.Children.Add(new TextBlock
            {
                Text = page.StrokeCount == 0
                    ? Loc.T("0 笔 · 空白", "0 strokes · blank")
                    : Loc.T($"{page.StrokeCount} 笔", $"{page.StrokeCount} strokes"),
                FontSize = 10.5,
                Foreground = _palette.Tertiary
            });
            Grid.SetColumn(info, 1);
            content.Children.Add(info);
            select.Content = content;
            select.Click += (_, _) =>
            {
                SwitchPage(index);
                RefreshPagesPanel(flyout);
            };
            row.Children.Add(select);

            var copy = MakeIconButton(GlyphCopy, Loc.T("复制本页", "Duplicate page"), () =>
            {
                DuplicatePage(index);
                RefreshPagesPanel(flyout);
            }, 28);
            Grid.SetColumn(copy, 1);
            row.Children.Add(copy);

            var delete = MakeIconButton(GlyphDelete, Loc.T("删除本页", "Delete page"), () =>
            {
                DeletePage(index);
                // 删到最后一页时 DeletePage 会拒绝；面板仍保留，用户可以继续删别的页。
                RefreshPagesPanel(flyout);
            }, 28);
            delete.IsEnabled = _document.Pages.Count > 1;
            Grid.SetColumn(delete, 2);
            row.Children.Add(delete);

            list.Children.Add(row);
        }
    }

    private void SwitchPage(int index)
    {
        if (_document.Pages.Count == 0) return;
        index = Math.Clamp(index, 0, _document.Pages.Count - 1);
        if (index == _document.CurrentIndex) return;
        _document.CurrentIndex = index;
        ShowCurrentPage();
        MarkDirty();
    }

    private void ShowCurrentPage(bool animate = true)
    {
        _document.CurrentIndex = Math.Clamp(_document.CurrentIndex, 0, Math.Max(0, _document.Pages.Count - 1));
        for (int i = 0; i < _document.Pages.Count; i++)
            _document.Pages[i].Root.Visibility = i == _document.CurrentIndex ? Visibility.Visible : Visibility.Collapsed;

        _pageFade?.Stop();
        _pageFade = null;
        var page = _document.CurrentPage.Root;
        if (animate)
        {
            AnimateCurrentPage(page);
        }
        else
        {
            // 撤销/重做/删除页不是「翻页」；把可能残留的淡入动画停下来，避免整张画布闪一下。
            page.Opacity = 1;
        }

        UpdatePageChrome();
    }

    private void AnimateCurrentPage(FrameworkElement page)
    {
        page.Opacity = 0.4;
        var fade = new DoubleAnimation
        {
            From = 0.4,
            To = 1,
            Duration = new Duration(TimeSpan.FromMilliseconds(170)),
            EnableDependentAnimation = true,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(fade, page);
        Storyboard.SetTargetProperty(fade, "Opacity");
        var story = new Storyboard();
        story.Children.Add(fade);
        _pageFade = story;
        story.Begin();
    }

    private void UpdatePageChrome()
    {
        int current = Math.Clamp(_document.CurrentIndex, 0, Math.Max(0, _document.Pages.Count - 1));
        _pageLabel.Text = $"{current + 1} / {Math.Max(1, _document.Pages.Count)}";
        _previousButton.IsEnabled = current > 0;
        _nextButton.IsEnabled = current < _document.Pages.Count - 1;
    }

    private void AddPage()
    {
        var page = new InkPage();
        WirePage(page);
        page.SetBrush(_document.Brush, _document.Color, _document.WidthOf(_document.Brush));
        page.SetEraser(_eraserMode, _document.EraserSize);
        page.SetPanMode(_panMode);

        int insert = Math.Clamp(_document.CurrentIndex + 1, 0, _document.Pages.Count);
        _document.Pages.Insert(insert, page);
        _pageHost.Children.Insert(Math.Min(insert, _pageHost.Children.Count), page.Root);
        _document.CurrentIndex = insert;
        ShowCurrentPage();
        MarkDirty();
        ShowToast(Loc.T($"已新建第 {insert + 1} 页", $"Page {insert + 1} added"));
    }

    private void DuplicatePage(int index)
    {
        if (index < 0 || index >= _document.Pages.Count) return;
        var copy = new InkPage();
        WirePage(copy);
        copy.LoadStrokes(_document.Pages[index].CopyStrokes());
        copy.SetBrush(_document.Brush, _document.Color, _document.WidthOf(_document.Brush));
        copy.SetEraser(_eraserMode, _document.EraserSize);
        copy.SetPanMode(_panMode);

        int insert = index + 1;
        _document.Pages.Insert(insert, copy);
        _pageHost.Children.Insert(Math.Min(insert, _pageHost.Children.Count), copy.Root);
        _document.CurrentIndex = insert;
        ShowCurrentPage();
        MarkDirty();
        ShowToast(Loc.T($"已复制为第 {insert + 1} 页", $"Duplicated to page {insert + 1}"));
    }

    private void DeletePage(int index)
    {
        if (_document.Pages.Count <= 1)
        {
            ShowToast(Loc.T("至少保留一页", "At least one page is required"));
            return;
        }
        if (index < 0 || index >= _document.Pages.Count) return;

        var page = _document.Pages[index];
        page.Edited -= OnPageEdited;
        page.ContentChanged -= OnPageContentChanged;
        page.Dispose();
        _pageHost.Children.Remove(page.Root);
        _document.Pages.RemoveAt(index);

        if (_document.CurrentIndex > index) _document.CurrentIndex--;
        else if (_document.CurrentIndex >= _document.Pages.Count) _document.CurrentIndex = _document.Pages.Count - 1;

        // 删除页面后，旧历史里可能还引用被移除的页面；整体清空最安全。
        _undo.Clear();
        _redo.Clear();
        UpdateHistoryButtons();
        ShowCurrentPage(animate: false);
        MarkDirty();
        ShowToast(Loc.T($"已删除第 {index + 1} 页", $"Page {index + 1} deleted"));
    }

    private void OnPageEdited(InkPage page, IReadOnlyList<InkStroke> before)
    {
        _undo.Add(new HistoryEntry(page, before, page.Snapshot()));
        if (_undo.Count > 120) _undo.RemoveAt(0);
        _redo.Clear();
        UpdateHistoryButtons();
        MarkDirty();
    }

    private void OnPageContentChanged() => MarkDirty();

    private void Undo()
    {
        if (_undo.Count == 0)
        {
            ShowToast(Loc.T("没有可撤销的操作", "Nothing to undo"));
            return;
        }

        var entry = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        int index = _document.Pages.IndexOf(entry.Page);
        if (index < 0) return;

        _document.CurrentIndex = index;
        ShowCurrentPage(animate: false);
        entry.Page.LoadStrokes(entry.Before);
        _redo.Add(entry);
        UpdateHistoryButtons();
        MarkDirty();
        ShowToast(Loc.T("已撤销", "Undone"));
    }

    private void Redo()
    {
        if (_redo.Count == 0)
        {
            ShowToast(Loc.T("没有可重做的操作", "Nothing to redo"));
            return;
        }

        var entry = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        int index = _document.Pages.IndexOf(entry.Page);
        if (index < 0) return;

        _document.CurrentIndex = index;
        ShowCurrentPage(animate: false);
        entry.Page.LoadStrokes(entry.After);
        _undo.Add(entry);
        UpdateHistoryButtons();
        MarkDirty();
        ShowToast(Loc.T("已重做", "Redone"));
    }

    private void UpdateHistoryButtons()
    {
        if (_undoButton is null || _redoButton is null) return;
        _undoButton.IsEnabled = _undo.Count > 0;
        _redoButton.IsEnabled = _redo.Count > 0;
    }

    private void ClearCurrentPage()
    {
        var page = _document.CurrentPage;
        var before = page.ClearPage();
        if (before is null)
        {
            ShowToast(Loc.T("本页已经是空白", "This page is already blank"));
            return;
        }

        _undo.Add(new HistoryEntry(page, before, []));
        _redo.Clear();
        UpdateHistoryButtons();
        MarkDirty();
        ShowToast(Loc.T("已清空本页 · Ctrl+Z 可撤销", "Page cleared · Ctrl+Z to undo"));
    }

    private void MarkDirty()
    {
        if (_disposed) return;
        _dirty = true;
        _saveState.Text = Loc.T("正在保存…", "Saving…");
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private async Task SaveNowAsync(bool force = false)
    {
        if (_disposed || (!_dirty && !_viewDirty && !force)) return;
        _saveTimer.Stop();

        BoardFileDto dto;
        try
        {
            dto = _document.ToDto();
            _dirty = false;
            _viewDirty = false;
        }
        catch
        {
            return;
        }

        await _saveGate.WaitAsync();
        try
        {
            string directory = _services.DataDirectory;
            await Task.Run(() => BoardStore.Save(directory, dto));
            _lastSaved = DateTime.Now;
            _saveState.Text = Loc.T($"已保存 {_lastSaved:HH:mm}", $"Saved {_lastSaved:HH:mm}");
        }
        catch
        {
            _dirty = true;
            _saveState.Text = Loc.T("保存失败", "Save failed");
        }
        finally
        {
            _saveGate.Release();
        }
    }

    private void SaveSynchronously()
    {
        bool acquired = false;
        try
        {
            // 关闭窗口时等正在进行的异步保存落盘，避免「刚写完就退出」丢最后一笔。
            acquired = _saveGate.Wait(TimeSpan.FromSeconds(3));
            if (!_dirty && !_viewDirty) return;
            BoardStore.Save(_services.DataDirectory, _document.ToDto());
            _dirty = false;
            _viewDirty = false;
        }
        catch
        {
            // 关闭阶段没有可用的提示入口，保留磁盘上的上一份。
        }
        finally
        {
            if (acquired) _saveGate.Release();
        }
    }

    private async Task NewBoardAsync()
    {
        bool confirmed = await ConfirmAsync(
            Loc.T("新建白板", "New board"),
            Loc.T("当前白板的所有页面会被清空，且无法撤销。", "All pages in this board will be cleared and cannot be undone."));
        if (!confirmed) return;

        foreach (var page in _document.Pages)
        {
            page.Edited -= OnPageEdited;
            page.ContentChanged -= OnPageContentChanged;
            page.Dispose();
        }
        _document.Pages.Clear();
        _pageHost.Children.Clear();

        var fresh = new InkPage();
        WirePage(fresh);
        fresh.SetBrush(_document.Brush, _document.Color, _document.WidthOf(_document.Brush));
        fresh.SetEraser(_eraserMode, _document.EraserSize);
        fresh.SetPanMode(_panMode);
        _document.Pages.Add(fresh);
        _pageHost.Children.Add(fresh.Root);
        _document.CurrentIndex = 0;
        _document.Title = "";
        _viewZoom = 1;
        ResetViewCenter();
        ApplyView(markDirty: false);
        _suspendTitle = true;
        _titleBox.Text = "";
        _suspendTitle = false;
        _undo.Clear();
        _redo.Clear();
        UpdateHistoryButtons();
        ShowCurrentPage(animate: false);
        MarkDirty();
        ShowToast(Loc.T("已新建空白白板", "New blank board"));
    }

    private async Task ExportCurrentPageAsync()
    {
        if (_exporting) return;
        _exporting = true;
        try
        {
            var picker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.PicturesLibrary,
                SuggestedFileName = Loc.T($"白板-{DateTime.Now:yyyyMMdd-HHmm}", $"Whiteboard-{DateTime.Now:yyyyMMdd-HHmm}")
            };
            picker.FileTypeChoices.Add(Loc.T("PNG 图片", "PNG image"), new List<string> { ".png" });
            try
            {
                WinRT.Interop.InitializeWithWindow.Initialize(picker, _windowHandle());
            }
            catch
            {
                // 某些宿主没有窗口句柄时仍让选择器尝试默认初始化。
            }

            StorageFile? file = await picker.PickSaveFileAsync();
            if (file is null) return;

            var bitmap = new RenderTargetBitmap();
            int exportWidth = Math.Max(1, (int)Math.Round(_viewport.ActualWidth));
            int exportHeight = Math.Max(1, (int)Math.Round(_viewport.ActualHeight));
            await bitmap.RenderAsync(_viewport, exportWidth, exportHeight);
            var buffer = await bitmap.GetPixelsAsync();
            var bytes = new byte[buffer.Length];
            System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeBufferExtensions.CopyTo(buffer, bytes);

            using var stream = await file.OpenAsync(FileAccessMode.ReadWrite);
            var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
            encoder.SetPixelData(
                BitmapPixelFormat.Bgra8,
                BitmapAlphaMode.Premultiplied,
                (uint)bitmap.PixelWidth,
                (uint)bitmap.PixelHeight,
                96,
                96,
                bytes);
            await encoder.FlushAsync();
            ShowToast(Loc.T($"已导出 {file.Name}", $"Exported {file.Name}"));
        }
        catch (Exception ex)
        {
            ShowToast(Loc.T($"导出失败：{ex.Message}", $"Export failed: {ex.Message}"));
        }
        finally
        {
            _exporting = false;
        }
    }

    private async Task ShowHelpAsync()
    {
        var lines = Loc.Chinese
            ? "滚轮　　缩放画布\n双指　　缩放 / 平移\n中键 / 右键拖动　　平移画布\n手型工具　　单指/鼠标拖动画布\nCtrl + 0　　重置为 100%\nCtrl + Z　　撤销\nCtrl + Y　　重做\nCtrl + N　　新建页面\nCtrl + PageUp / PageDown　　切换页面\nCtrl + Delete　　清空本页\nCtrl + S　　立即保存\nEsc　　退出全屏\n\n压感笔支持压力感应，手指和鼠标也能直接书写。"
            : "Wheel    Zoom\nTwo fingers    Zoom / pan\nMiddle / right drag    Pan\nPan tool    Drag with one finger or mouse\nCtrl + 0    Reset to 100%\nCtrl + Z    Undo\nCtrl + Y    Redo\nCtrl + N    New page\nCtrl + PageUp / PageDown    Switch page\nCtrl + Delete    Clear page\nCtrl + S    Save now\nEsc    Exit full screen\n\nPen pressure is supported; touch and mouse also draw.";
        await ShowInfoAsync(Loc.T("键盘快捷键", "Keyboard shortcuts"), lines);
    }

    private async Task ShowAboutAsync()
    {
        var text = Loc.Chinese
            ? "白板 1.2\n\n近乎无限的全屏教学画布：五种常用笔刷、触控与压感、多页、缩放平移、函数图像、便签、几何图形、直尺、撤销重做与自动保存。\n界面遵循 Fluent Design，跟随系统浅色/深色主题。"
            : "Whiteboard 1.2\n\nAn almost infinite full-screen teaching canvas with five core brushes, touch and pen pressure, pages, zoom/pan, function plots, sticky notes, geometry cards, a ruler, undo/redo and autosave.\nBuilt with Fluent Design and follows the system light/dark theme.";
        await ShowInfoAsync(Loc.T("关于白板", "About Whiteboard"), text);
    }

    private async Task ShowInfoAsync(string title, string text)
    {
        if (_dialogOpen || _root.XamlRoot is null) return;
        _dialogOpen = true;
        try
        {
            var dialog = new ContentDialog
            {
                XamlRoot = _root.XamlRoot,
                Title = title,
                Content = new ScrollViewer
                {
                    MaxHeight = 420,
                    Content = new TextBlock
                    {
                        Text = text,
                        TextWrapping = TextWrapping.Wrap,
                        LineHeight = 22
                    }
                },
                CloseButtonText = Loc.T("知道了", "Got it"),
                DefaultButton = ContentDialogButton.Close,
                RequestedTheme = _root.ActualTheme
            };
            await dialog.ShowAsync();
        }
        finally
        {
            _dialogOpen = false;
        }
    }

    private async Task<bool> ConfirmAsync(string title, string message)
    {
        if (_dialogOpen || _root.XamlRoot is null) return false;
        _dialogOpen = true;
        try
        {
            var dialog = new ContentDialog
            {
                XamlRoot = _root.XamlRoot,
                Title = title,
                Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                PrimaryButtonText = Loc.T("继续", "Continue"),
                CloseButtonText = Loc.T("取消", "Cancel"),
                DefaultButton = ContentDialogButton.Close,
                RequestedTheme = _root.ActualTheme
            };
            return await dialog.ShowAsync() == ContentDialogResult.Primary;
        }
        finally
        {
            _dialogOpen = false;
        }
    }

    private void ShowToast(string text)
    {
        if (_disposed || _root.XamlRoot is null) return;
        _toastText.Text = text;
        _toast.Visibility = Visibility.Visible;
        _toast.Opacity = 1;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void FadeToast()
    {
        var fade = new DoubleAnimation
        {
            To = 0,
            Duration = new Duration(TimeSpan.FromMilliseconds(220)),
            EnableDependentAnimation = true
        };
        Storyboard.SetTarget(fade, _toast);
        Storyboard.SetTargetProperty(fade, "Opacity");
        var story = new Storyboard();
        story.Children.Add(fade);
        story.Completed += (_, _) => _toast.Visibility = Visibility.Collapsed;
        story.Begin();
    }

    private void ShowFirstRunHint()
    {
        if (_hintShown || _root.XamlRoot is null) return;
        _hintShown = true;
        if (_document.TotalStrokes == 0)
        {
            ShowToast(Loc.T("选一个笔刷直接书写 · 滚轮缩放 · 中键/双指平移",
                "Pick a brush and write · wheel to zoom · middle-drag or pinch to pan"));
        }
        else
        {
            ShowToast(Loc.T("已恢复上次的白板 · 滚轮缩放 · Esc 退出",
                "Your last board was restored · wheel to zoom · Esc to exit"));
        }
    }
}

internal sealed record HistoryEntry(InkPage Page, IReadOnlyList<InkStroke> Before, IReadOnlyList<InkStroke> After);
