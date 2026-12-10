using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Services;

namespace TubaWinUi3.Controls;

internal enum SkeletonLeading
{
    SquareIcon,
    Avatar
}

/// <summary>
/// 任务管理器式骨架屏。只画占位条，不参与命中测试，数据到位后由调用方整块撤掉。
/// 表格骨架的列宽与真实 ListView 保持一致，所以加载完成时不会横向跳一下。
/// </summary>
internal static class SkeletonFactory
{
    public static Border Bar(double width, double height = 8, double opacity = .72)
    {
        return new Border
        {
            Width = width,
            Height = height,
            CornerRadius = new CornerRadius(height / 2),
            Background = new SolidColorBrush(ThemeColors.PrimaryText),
            Opacity = opacity,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
    }

    /// <summary>表头下方的行骨架，列宽与对应页面完全一致。</summary>
    public static FrameworkElement Table(double[] columnWidths, int rowCount, SkeletonLeading leading)
    {
        var rows = new StackPanel();
        for (int row = 0; row < rowCount; row++)
            rows.Children.Add(BuildRow(columnWidths, row, leading));

        var scroll = new ScrollViewer
        {
            Content = rows,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            IsHitTestVisible = false,
            Opacity = .62
        };
        FluentMotion.PulseOpacity(scroll);
        return scroll;
    }

    private static Grid BuildRow(double[] columnWidths, int rowIndex, SkeletonLeading leading)
    {
        var row = new Grid { Height = 38, Padding = new Thickness(10, 0, 4, 0) };
        foreach (double width in columnWidths)
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width) });

        var leadingCell = new Grid { ColumnSpacing = 8, Margin = new Thickness(0, 0, 10, 0) };
        if (leading == SkeletonLeading.Avatar)
        {
            leadingCell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
            leadingCell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
            leadingCell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var avatar = new Border
            {
                Width = 26,
                Height = 26,
                CornerRadius = new CornerRadius(13),
                Background = new SolidColorBrush(ThemeColors.PrimaryText),
                Opacity = .20,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            Grid.SetColumn(avatar, 1);
            leadingCell.Children.Add(avatar);

            var name = Bar(96 + (rowIndex % 3) * 26, 9);
            Grid.SetColumn(name, 2);
            leadingCell.Children.Add(name);
        }
        else
        {
            leadingCell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
            leadingCell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var icon = new Border
            {
                Width = 18,
                Height = 18,
                CornerRadius = new CornerRadius(4),
                Background = new SolidColorBrush(ThemeColors.PrimaryText),
                Opacity = .22,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            leadingCell.Children.Add(icon);

            var name = Bar(108 + (rowIndex % 4) * 28, 9);
            Grid.SetColumn(name, 1);
            leadingCell.Children.Add(name);
        }
        row.Children.Add(leadingCell);

        for (int column = 1; column < columnWidths.Length; column++)
        {
            var bar = Bar(WidthFor(columnWidths[column], rowIndex, column), columnWidths[column] <= 80 ? 7 : 8);
            Grid.SetColumn(bar, column);
            row.Children.Add(bar);
        }

        var line = new Border
        {
            Height = 1,
            VerticalAlignment = VerticalAlignment.Bottom,
            Background = new SolidColorBrush(ThemeColors.Separator),
            Opacity = .35,
            IsHitTestVisible = false
        };
        Grid.SetColumnSpan(line, columnWidths.Length);
        row.Children.Add(line);
        return row;
    }

    private static double WidthFor(double columnWidth, int rowIndex, int column)
    {
        double preferred = columnWidth switch
        {
            <= 80 => 26 + (rowIndex % 2) * 8,
            <= 150 => 52 + (rowIndex % 3) * 12,
            <= 260 => column == 1 ? 38 : 96 + (rowIndex % 3) * 24,
            _ => 140 + (rowIndex % 4) * 30
        };
        return Math.Min(columnWidth - 18, preferred);
    }
}
