using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Tubatools.Whiteboard.Board;

/// <summary>可拖动、可缩放的便签卡。正文直接内联编辑，不走弹出对话框。</summary>
internal sealed class NoteCard
{
    private readonly TextBox _editor;

    public NoteCard(string text, BoardPalette palette)
    {
        Card = new FloatingCard(
            width: 360,
            height: 260,
            glyph: "\uE70B",
            fontFamily: "Segoe Fluent Icons",
            title: Loc.T("便签", "Note"),
            subtitle: Loc.T("双击文字直接编辑 · 右下角调整大小", "Double-click to edit · resize from the corner"),
            palette: palette);
        Card.CloseRequested += (_, _) => CloseRequested?.Invoke(this, EventArgs.Empty);

        _editor = new TextBox
        {
            Text = text,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 18,
            FontWeight = FontWeights.Normal,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(16, 12, 16, 12),
            Background = new SolidColorBrush(Colors.Transparent),
            VerticalContentAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        // TextBox 模板用 TextControlBackground 系列资源，单设 Background 仍会露出白底。
        foreach (string key in new[]
                 {
                     "TextControlBackground", "TextControlBackgroundPointerOver",
                     "TextControlBackgroundFocused", "TextControlBackgroundDisabled"
                 })
        {
            _editor.Resources[key] = new SolidColorBrush(Colors.Transparent);
        }
        foreach (string key in new[]
                 {
                     "TextControlBorderBrush", "TextControlBorderBrushPointerOver",
                     "TextControlBorderBrushFocused", "TextControlBorderBrushDisabled"
                 })
        {
            _editor.Resources[key] = new SolidColorBrush(Colors.Transparent);
        }
        Card.Body.Children.Add(_editor);
        ApplyPalette(palette);
    }

    public event EventHandler? CloseRequested;

    public FloatingCard Card { get; }

    public Border Root => Card.Root;

    public string Text
    {
        get => _editor.Text ?? "";
        set => _editor.Text = value;
    }

    public void FocusEditor() => _editor.Focus(FocusState.Programmatic);

    public void ApplyPalette(BoardPalette palette)
    {
        Card.ApplyPalette(palette, false);
        // 便签保留一点暖纸色，和普通白卡区分开；文字仍用深墨色保证对比度。
        Root.Background = new SolidColorBrush(ColorUtil.FromHex("#FFF6D8"));
        _editor.Foreground = new SolidColorBrush(ColorUtil.FromHex("#3A3325"));
        _editor.SelectionHighlightColor = new SolidColorBrush(ColorUtil.FromHex("#F2C94C"));
    }
}
