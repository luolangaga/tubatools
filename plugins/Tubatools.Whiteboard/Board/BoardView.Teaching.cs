using System.Globalization;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.System;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

/// <summary>教学工具：函数小黑板、便签、几何图形和直尺。三类卡片共用 FloatingCard 外壳。</summary>
internal sealed partial class BoardView
{
    private readonly List<NoteCard> _noteCards = [];
    private readonly List<ShapeBoard> _shapeBoards = [];

    /// <summary>教学卡片层跟随当前页，翻页时自然随页面根节点一起隐藏。</summary>
    private Canvas FloatingLayer => _document.CurrentPage.CardHost;

    private async Task ShowFunctionDialogAsync(FunctionBoard? editing = null)
    {
        if (_dialogOpen || _root.XamlRoot is null) return;
        _dialogOpen = true;
        try
        {
            double dialogWidth = Math.Clamp((_viewport.ActualWidth > 0 ? _viewport.ActualWidth : 640) - 96, 280, 470);
            double rangeBoxWidth = Math.Clamp((dialogWidth - 92) / 2, 64, 110);
            var formula = new TextBox
            {
                Text = editing?.Expression ?? "sin(x)",
                PlaceholderText = Loc.T("例如 sin(x)、x^2/4、1/x", "e.g. sin(x), x^2/4, 1/x"),
                FontFamily = new FontFamily("Cambria Math"),
                FontSize = 15
            };
            var minX = new TextBox
            {
                Text = editing is null ? "-10" : editing.MinX.ToString("0.##", CultureInfo.InvariantCulture),
                Width = rangeBoxWidth,
                FontFamily = new FontFamily("Cambria Math")
            };
            var maxX = new TextBox
            {
                Text = editing is null ? "10" : editing.MaxX.ToString("0.##", CultureInfo.InvariantCulture),
                Width = rangeBoxWidth,
                FontFamily = new FontFamily("Cambria Math")
            };
            var error = new TextBlock
            {
                Foreground = _palette.Danger,
                TextWrapping = TextWrapping.Wrap,
                Visibility = Visibility.Collapsed
            };
            var examples = new TextBlock
            {
                Text = Loc.T("支持 π、√、x²、^、sin/cos/tan、ln/log、abs、e；下面的符号键盘可以点按插入。",
                    "Supports π, √, x², ^, sin/cos/tan, ln/log, abs, e; use the symbol keypad below."),
                Foreground = _palette.Secondary,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap
            };
            var rangeRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            rangeRow.Children.Add(new TextBlock
            {
                Text = "x ∈ [",
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = _palette.Text
            });
            rangeRow.Children.Add(minX);
            rangeRow.Children.Add(new TextBlock
            {
                Text = "，",
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = _palette.Text
            });
            rangeRow.Children.Add(maxX);
            rangeRow.Children.Add(new TextBlock
            {
                Text = "]",
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = _palette.Text
            });

            var content = new StackPanel { Width = dialogWidth, Spacing = 9 };
            content.Children.Add(new TextBlock
            {
                Text = Loc.T("函数表达式", "Function expression"),
                Foreground = _palette.Secondary,
                FontSize = 12
            });
            content.Children.Add(formula);
            content.Children.Add(new TextBlock
            {
                Text = Loc.T("符号键盘（点按插入）", "Symbol keypad (tap to insert)"),
                Foreground = _palette.Secondary,
                FontSize = 12,
                Margin = new Thickness(0, 2, 0, 0)
            });
            content.Children.Add(CreateFormulaKeypad(formula, dialogWidth));
            content.Children.Add(new TextBlock
            {
                Text = Loc.T("x 范围", "x range"),
                Foreground = _palette.Secondary,
                FontSize = 12,
                Margin = new Thickness(0, 3, 0, 0)
            });
            content.Children.Add(rangeRow);
            content.Children.Add(examples);
            content.Children.Add(error);

            Func<double, double>? pendingFunction = null;
            string pendingExpression = "";
            double pendingMin = 0;
            double pendingMax = 0;
            var dialog = new ContentDialog
            {
                XamlRoot = _root.XamlRoot,
                Title = editing is null
                    ? Loc.T("插入函数小黑板", "Insert function board")
                    : Loc.T("编辑函数小黑板", "Edit function board"),
                Content = content,
                PrimaryButtonText = editing is null ? Loc.T("插入", "Insert") : Loc.T("保存", "Save"),
                CloseButtonText = Loc.T("取消", "Cancel"),
                DefaultButton = ContentDialogButton.Primary,
                RequestedTheme = _root.ActualTheme
            };
            dialog.PrimaryButtonClick += (_, args) =>
            {
                if (!double.TryParse(minX.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double from) ||
                    !double.TryParse(maxX.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double to) ||
                    to <= from)
                {
                    error.Text = Loc.T("x 范围无效：请填写两个数字，且上限大于下限。",
                        "Invalid x range: enter two numbers with the upper bound greater than the lower bound.");
                    error.Visibility = Visibility.Visible;
                    args.Cancel = true;
                    return;
                }

                if (!FunctionExpression.TryParse(formula.Text, out var parsed, out string message))
                {
                    error.Text = message;
                    error.Visibility = Visibility.Visible;
                    args.Cancel = true;
                    return;
                }

                pendingFunction = parsed;
                pendingExpression = formula.Text.Trim();
                pendingMin = from;
                pendingMax = to;
            };

            var result = await dialog.ShowAsync();
            if (result != ContentDialogResult.Primary || pendingFunction is null) return;
            if (editing is not null)
            {
                editing.Update(pendingExpression, pendingFunction, pendingMin, pendingMax);
                ShowToast(Loc.T("函数小黑板已更新", "Function board updated"));
            }
            else
            {
                InsertFunctionSketch(pendingExpression, pendingFunction, pendingMin, pendingMax);
            }
        }
        finally
        {
            _dialogOpen = false;
        }
    }

    private Grid CreateFormulaKeypad(TextBox formula, double width = 470)
    {
        (string Label, string Token)[] keys =
        [
            ("π", "π"), ("√", "√("), ("x²", "x²"), ("sin", "sin("), ("cos", "cos("),
            ("tan", "tan("), ("ln", "ln("), ("log", "log("), ("abs", "abs("), ("x", "x"),
            ("^", "^"), ("(", "("), (")", ")"), ("+", "+"), ("−", "-"),
            ("×", "*"), ("÷", "/"), (".", "."), ("e", "e"), ("⌫", "\b")
        ];

        var grid = new Grid
        {
            Width = width,
            ColumnSpacing = 4,
            RowSpacing = 4
        };
        for (int c = 0; c < 5; c++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (int r = 0; r < 4; r++) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        for (int i = 0; i < keys.Length; i++)
        {
            var key = keys[i];
            var button = new Button
            {
                Content = key.Label,
                Height = 28,
                MinWidth = 0,
                Padding = new Thickness(4, 0, 4, 0),
                FontSize = 12,
                FontFamily = new FontFamily(key.Label is "π" or "√" or "x²" ? "Cambria Math" : "Segoe UI"),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Background = _palette.ControlFill,
                Foreground = _palette.Text,
                CornerRadius = new CornerRadius(7)
            };
            ToolTipService.SetToolTip(button, key.Label == "⌫"
                ? Loc.T("退格", "Backspace")
                : Loc.T($"插入 {key.Label}", $"Insert {key.Label}"));
            button.Click += (_, _) =>
            {
                if (key.Token == "\b") BackspaceFormula(formula);
                else InsertFormulaToken(formula, key.Token);
            };
            Grid.SetColumn(button, i % 5);
            Grid.SetRow(button, i / 5);
            grid.Children.Add(button);
        }
        return grid;
    }

    private static void InsertFormulaToken(TextBox formula, string token)
    {
        int start = Math.Clamp(formula.SelectionStart, 0, formula.Text.Length);
        int length = Math.Clamp(formula.SelectionLength, 0, formula.Text.Length - start);
        string text = formula.Text ?? "";
        formula.Text = text[..start] + token + text[(start + length)..];
        formula.SelectionStart = start + token.Length;
        formula.SelectionLength = 0;
        formula.Focus(FocusState.Programmatic);
    }

    private static void BackspaceFormula(TextBox formula)
    {
        string text = formula.Text ?? "";
        int start = Math.Clamp(formula.SelectionStart, 0, text.Length);
        int length = Math.Clamp(formula.SelectionLength, 0, text.Length - start);
        if (length > 0)
        {
            formula.Text = text[..start] + text[(start + length)..];
            formula.SelectionStart = start;
        }
        else if (start > 0)
        {
            formula.Text = text[..(start - 1)] + text[start..];
            formula.SelectionStart = start - 1;
        }
        formula.SelectionLength = 0;
        formula.Focus(FocusState.Programmatic);
    }

    private (double Top, double Bottom) GetInsertChrome()
    {
        // 不再用固定的 180 猜底栏高度：窗口模式/小窗口下底栏实际高度会变化，
        // 用已经布局出来的顶栏、底栏高度算净空，图形才不会被底栏盖住。
        double height = _viewport.ActualHeight > 0 ? _viewport.ActualHeight : 800;
        double top = Math.Max(62, _topBar.ActualHeight + 16);
        double bottomBar = _bottomBar.ActualHeight > 1 ? _bottomBar.ActualHeight : 52;
        double bottom = Math.Max(120, bottomBar + 36);
        if (height < 620)
        {
            // 小窗口的视口是逻辑像素（高 DPI 下 700×520 物理窗口可能只有 225 逻辑像素高）。
            // 320 以上的短窗口给提示条留到 118，图形不会被提示条盖住；再矮的窗口
            // 直接省略插入提示（见 ShowInsertToast），把全部净空让给图形。
            top = Math.Max(top, Math.Min(height < 320 ? 84 : 118, height * 0.42));
            bottom = Math.Max(58, Math.Min(100, height * 0.30));
            if (height < 420) bottom = Math.Max(bottom, bottomBar + 32);
            if (top + bottom > height - 40)
            {
                top = Math.Max(48, height * 0.30);
                bottom = Math.Max(50, height * 0.24);
            }
        }
        return (top, bottom);
    }

    /// <summary>
    /// 插入图形的提示：极矮窗口里提示条本身就会盖住图形，直接省略并把已有提示收起。
    /// </summary>
    private void ShowInsertToast(string message)
    {
        if (_viewport.ActualHeight is > 0 and < 320)
        {
            _toast.Visibility = Visibility.Collapsed;
            return;
        }
        ShowToast(message);
    }

    private void InsertFunctionSketch(string expression, Func<double, double> function, double minX, double maxX)
    {
        double viewWidth = _viewport.ActualWidth > 0 ? _viewport.ActualWidth : 1280;
        double viewHeight = _viewport.ActualHeight > 0 ? _viewport.ActualHeight : 800;
        double zoom = Math.Max(0.01, _viewZoom);
        var (topChrome, bottomChrome) = GetInsertChrome();
        double availableHeight = Math.Max(1, viewHeight - topChrome - bottomChrome);
        // 以屏幕像素算目标大小，再换算到世界坐标：缩放高低不改变插入后的视觉尺寸。
        double screenWidth = Math.Max(1, Math.Min(Math.Min(viewWidth * 0.55, availableHeight * 0.85), 820));
        double screenHeight = Math.Min(screenWidth * 0.60, availableHeight * 0.78);
        double worldWidth = screenWidth / zoom;
        double worldHeight = screenHeight / zoom;
        var center = ScreenToWorld(new Point(viewWidth / 2, topChrome + availableHeight * 0.38));
        bool darkPaper = BoardBackground.IsDark(_document);
        string groupId = $"fn-{Guid.NewGuid():N}";
        var strokes = FunctionSketch.Build(
            function,
            minX,
            maxX,
            center,
            darkPaper ? InkPalette.Chalk : _palette.Text.Color,
            darkPaper ? ColorHelper.FromArgb(0x78, 0xFF, 0xFF, 0xFF) : ColorUtil.FromHex("#D5DDE8"),
            darkPaper ? ColorUtil.FromHex("#F5C451") : ColorUtil.FromHex("#D99A00"),
            worldWidth,
            worldHeight,
            groupId,
            1 / zoom);
        if (strokes.Count == 0) return;
        if (_document.CurrentPage.AddStrokes(strokes))
        {
            ShowInsertToast(Loc.T($"已插入函数图形 ƒ(x)={expression} · 用选择工具可整体缩放",
                $"Function ƒ(x)={expression} inserted · use Select to scale it"));
        }
    }

    private void EnterCardInteractionMode()
    {
        // 刚插入卡片时先给手型，卡片可以立刻拖动、缩放、右键编辑；要批注再点画笔。
        if (_panMode && !_eraserMode) return;
        _panMode = true;
        _eraserMode = false;
        ApplyToolState();
    }

    private void RemoveFunctionBoard(FunctionBoard board)
    {
        _functionBoards.Remove(board);
        FloatingLayer.Children.Remove(board.Root);
        ShowToast(Loc.T("函数小黑板已移除", "Function board removed"));
    }

    private void AttachFunctionContextMenu(FunctionBoard board)
    {
        var menu = new MenuFlyout();
        var edit = new MenuFlyoutItem
        {
            Text = Loc.T("编辑函数内容…", "Edit function…"),
            Icon = new FontIcon { Glyph = GlyphPen, FontFamily = new FontFamily("Segoe Fluent Icons") }
        };
        edit.Click += async (_, _) => await ShowFunctionDialogAsync(board);
        var front = new MenuFlyoutItem
        {
            Text = Loc.T("移到最前", "Bring to front"),
            Icon = new FontIcon { Glyph = GlyphCopy, FontFamily = new FontFamily("Segoe Fluent Icons") }
        };
        front.Click += (_, _) => BringFloatingCardToFront(board.Root);
        var remove = new MenuFlyoutItem
        {
            Text = Loc.T("删除小黑板", "Remove board"),
            Icon = new FontIcon { Glyph = GlyphDelete, FontFamily = new FontFamily("Segoe Fluent Icons") }
        };
        remove.Click += (_, _) => RemoveFunctionBoard(board);
        menu.Items.Add(edit);
        menu.Items.Add(front);
        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(remove);
        board.Root.ContextFlyout = menu;
    }

    private void PositionFloatingCard(FrameworkElement card, double width, double height)
    {
        double viewWidth = _viewport.ActualWidth > 0 ? _viewport.ActualWidth : 1280;
        double viewHeight = _viewport.ActualHeight > 0 ? _viewport.ActualHeight : 800;
        var viewCenter = ScreenToWorld(new Point(viewWidth / 2, viewHeight / 2));

        // 卡片位置现在是世界坐标：插入时放在当前视口中心；缩放/平移后仍属于纸面，
        // 而不是固定在屏幕中间。
        double centerX = viewCenter.X - width / 2;
        double centerY = viewCenter.Y - height / 2;
        const double margin = 24;
        double minLeft = margin;
        double maxLeft = Math.Max(minLeft, InkPage.WorldExtent - width - margin);
        double minTop = margin;
        double maxTop = Math.Max(minTop, InkPage.WorldExtent - height - margin);

        // 候选位置 = 中心 + 当前页每张现有卡片的右侧/下方/左侧/上方。
        var candidates = new List<(double Left, double Top)>
        {
            (centerX, centerY)
        };
        foreach (var child in FloatingLayer.Children)
        {
            if (child is not FrameworkElement element || ReferenceEquals(element, card)) continue;
            if (element.Visibility != Visibility.Visible) continue;
            double otherLeft = Canvas.GetLeft(element);
            double otherTop = Canvas.GetTop(element);
            if (double.IsNaN(otherLeft)) otherLeft = 0;
            if (double.IsNaN(otherTop)) otherTop = 0;
            double otherWidth = element.ActualWidth > 1 ? element.ActualWidth : element.Width;
            double otherHeight = element.ActualHeight > 1 ? element.ActualHeight : element.Height;
            if (otherWidth <= 1 || otherHeight <= 1) continue;

            const double gap = 16;
            double right = otherLeft + otherWidth + gap;
            double below = otherTop + otherHeight + gap;
            double leftSide = otherLeft - width - gap;
            double above = otherTop - height - gap;
            candidates.Add((right, otherTop));
            candidates.Add((otherLeft, below));
            candidates.Add((leftSide, otherTop));
            candidates.Add((otherLeft, above));
            candidates.Add((right, below));
            candidates.Add((leftSide, below));
        }

        double bestLeft = double.NaN, bestTop = double.NaN;
        double bestDistance = double.MaxValue;
        foreach (var candidate in candidates)
        {
            double left = Math.Clamp(candidate.Left, minLeft, maxLeft);
            double top = Math.Clamp(candidate.Top, minTop, maxTop);
            if (IntersectsFloatingCard(card, left, top, width, height)) continue;
            double dx = left - centerX;
            double dy = top - centerY;
            double distance = dx * dx + dy * dy;
            if (distance >= bestDistance) continue;
            bestDistance = distance;
            bestLeft = left;
            bestTop = top;
        }

        if (double.IsNaN(bestLeft))
        {
            // 实在没有空位才退回轻微级联，至少不会完全重叠。
            int index = Math.Max(0, FloatingLayer.Children.Count - 1);
            double offset = (index % 5) * 24;
            bestLeft = Math.Clamp(centerX + offset, minLeft, maxLeft);
            bestTop = Math.Clamp(centerY + offset * 0.7, minTop, maxTop);
        }

        Canvas.SetLeft(card, bestLeft);
        Canvas.SetTop(card, bestTop);
    }

    private bool IntersectsFloatingCard(FrameworkElement card, double left, double top, double width, double height)
    {
        const double padding = 12;
        foreach (var child in FloatingLayer.Children)
        {
            if (child is not FrameworkElement element) continue;
            if (ReferenceEquals(element, card)) continue;
            double otherLeft = Canvas.GetLeft(element);
            double otherTop = Canvas.GetTop(element);
            if (double.IsNaN(otherLeft)) otherLeft = 0;
            if (double.IsNaN(otherTop)) otherTop = 0;
            double otherWidth = element.ActualWidth > 1 ? element.ActualWidth : element.Width;
            double otherHeight = element.ActualHeight > 1 ? element.ActualHeight : element.Height;
            if (otherWidth <= 1 || otherHeight <= 1) continue;

            if (left < otherLeft + otherWidth + padding &&
                left + width + padding > otherLeft &&
                top < otherTop + otherHeight + padding &&
                top + height + padding > otherTop)
            {
                return true;
            }
        }

        return false;
    }

    private void InsertNoteCard()
    {
        var note = new NoteCard(Loc.T("双击这里开始写字…", "Double-click here to write…"), _palette);
        note.CloseRequested += (_, _) => RemoveNoteCard(note);
        AttachNoteContextMenu(note);
        AttachFloatingClickOrder(note.Root);
        _noteCards.Add(note);
        FloatingLayer.Children.Add(note.Root);
        BringFloatingCardToFront(note.Root);
        PositionFloatingCard(note.Root, note.Root.Width, note.Root.Height);
        EnterCardInteractionMode();
        note.FocusEditor();
        ShowInsertToast(Loc.T("便签已插入 · 直接写字 · 右下角调整大小", "Note inserted · type directly · resize from the corner"));
    }

    private void RemoveNoteCard(NoteCard note)
    {
        _noteCards.Remove(note);
        FloatingLayer.Children.Remove(note.Root);
        ShowToast(Loc.T("便签已删除", "Note removed"));
    }

    private void AttachNoteContextMenu(NoteCard note)
    {
        var menu = new MenuFlyout();
        var front = new MenuFlyoutItem
        {
            Text = Loc.T("移到最前", "Bring to front"),
            Icon = new FontIcon { Glyph = GlyphCopy, FontFamily = new FontFamily("Segoe Fluent Icons") }
        };
        front.Click += (_, _) => BringFloatingCardToFront(note.Root);
        var remove = new MenuFlyoutItem
        {
            Text = Loc.T("删除便签", "Remove note"),
            Icon = new FontIcon { Glyph = GlyphDelete, FontFamily = new FontFamily("Segoe Fluent Icons") }
        };
        remove.Click += (_, _) => RemoveNoteCard(note);
        menu.Items.Add(front);
        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(remove);
        note.Root.ContextFlyout = menu;
    }

    private void InsertShapeCard() => InsertShapeCard(ShapeBoard.ShapeKind.Triangle);

    private void InsertShapeCard(ShapeBoard.ShapeKind kind)
    {
        // 几何图形和函数一样直接变成纸面笔迹：没有固定 460×380 的浮动卡片，
        // 尺寸按当前视口计算，小窗口里也不会溢出。
        double viewWidth = _viewport.ActualWidth > 0 ? _viewport.ActualWidth : 1280;
        double viewHeight = _viewport.ActualHeight > 0 ? _viewport.ActualHeight : 800;
        double zoom = Math.Max(0.01, _viewZoom);
        var (topChrome, bottomChrome) = GetInsertChrome();
        double availableHeight = Math.Max(1, viewHeight - topChrome - bottomChrome);
        // 先按屏幕像素决定“看起来多大”，再除以缩放得到世界尺寸。
        // 这样在 400% 或 25% 缩放下插入，图形在屏幕上的视觉大小一致，不会突然变成巨物或小点。
        double screenSize = Math.Max(1, Math.Min(Math.Min(viewWidth * 0.46, availableHeight * 0.55), 560));
        double worldSize = screenSize / zoom;
        double strokeWidth = Math.Clamp(3.4 / zoom, 0.7, 32);
        var center = ScreenToWorld(new Point(viewWidth / 2, topChrome + availableHeight * 0.38));
        bool darkPaper = BoardBackground.IsDark(_document);
        var color = darkPaper ? InkPalette.Chalk : _palette.Accent.Color;
        var strokes = ShapeSketch.Build(kind, center, color, worldSize, strokeWidth);
        if (strokes.Count == 0) return;
        if (_document.CurrentPage.AddStrokes(strokes))
        {
            ShowInsertToast(Loc.T($"{ShapeName(kind)}已插入 · 用选择工具可整体缩放",
                $"{ShapeName(kind)} inserted · use Select to scale it"));
        }
    }

    private static string ShapeName(ShapeBoard.ShapeKind kind) => kind switch
    {
        ShapeBoard.ShapeKind.Circle => Loc.T("圆形", "Circle"),
        ShapeBoard.ShapeKind.Square => Loc.T("正方形", "Square"),
        ShapeBoard.ShapeKind.Rectangle => Loc.T("长方形", "Rectangle"),
        _ => Loc.T("三角形", "Triangle")
    };

    private void RemoveShapeCard(ShapeBoard board)
    {
        _shapeBoards.Remove(board);
        FloatingLayer.Children.Remove(board.Root);
        ShowToast(Loc.T("几何图形已删除", "Geometry card removed"));
    }

    private void AttachShapeContextMenu(ShapeBoard board)
    {
        var menu = new MenuFlyout();
        var next = new MenuFlyoutItem
        {
            Text = Loc.T("切换形状", "Switch shape"),
            Icon = new FontIcon { Glyph = GlyphCopy, FontFamily = new FontFamily("Segoe Fluent Icons") }
        };
        next.Click += (_, _) => board.CycleShape();
        var front = new MenuFlyoutItem
        {
            Text = Loc.T("移到最前", "Bring to front"),
            Icon = new FontIcon { Glyph = GlyphCopy, FontFamily = new FontFamily("Segoe Fluent Icons") }
        };
        front.Click += (_, _) => BringFloatingCardToFront(board.Root);
        var remove = new MenuFlyoutItem
        {
            Text = Loc.T("删除图形卡", "Remove geometry card"),
            Icon = new FontIcon { Glyph = GlyphDelete, FontFamily = new FontFamily("Segoe Fluent Icons") }
        };
        remove.Click += (_, _) => RemoveShapeCard(board);
        menu.Items.Add(next);
        menu.Items.Add(front);
        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(remove);
        board.Root.ContextFlyout = menu;
    }

    private void AttachFloatingClickOrder(FrameworkElement card)
    {
        card.AddHandler(UIElement.PointerPressedEvent,
            new PointerEventHandler((_, _) => BringFloatingCardToFront(card)), true);
    }

    private void BringFloatingCardToFront(FrameworkElement card)
    {
        // 已经在最上层时不要重复改 ZIndex，避免干扰 TextBox 正在处理的焦点/选择。
        if (Canvas.GetZIndex(card) >= _floatingZ) return;
        _floatingZ++;
        Canvas.SetZIndex(card, _floatingZ);
    }
}
