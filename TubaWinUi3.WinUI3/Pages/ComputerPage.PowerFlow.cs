using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TubaWinUi3.Services;
using Windows.Foundation;
using ShapePath = Microsoft.UI.Xaml.Shapes.Path;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private readonly Dictionary<string, FlowView> _flows = [];
    private FlowView? _detailFlow;

    private Viewbox CreateFlow(string id)
    {
        var view = new FlowView(Ink(id));
        _flows[id] = view;
        return view.Root;
    }

    private sealed class FlowView
    {
        private readonly Canvas _canvas = new() { Width = 460, Height = 300 };
        private readonly Brush _ink;
        private readonly Border _fill;
        private readonly Viewbox _plug;
        private readonly TextBlock _level, _status, _source, _total, _totalLabel;
        private readonly TextBlock[] _summary = new TextBlock[3];
        private readonly TextBlock[] _captions = new TextBlock[3];
        private readonly Dictionary<(bool Left, string Name), BranchView> _branches = [];
        public Viewbox Root { get; }
        public PowerFlow Live { get; private set; } = new(null, null, null, null, null);

        public FlowView(Brush ink)
        {
            _ink = ink;
            Root = new Viewbox { Child = _canvas, Stretch = Stretch.Uniform };
            Box(0, 0, 460, 30, new(15), .10);
            _fill = Box(0, 0, 0, 30, new(15), .55);
            _plug = Place(Plug(), 220, 7, 16, 16);
            _plug.Opacity = .74;
            _level = Label(12, 0, 436, 30, 16, TextAlignment.Left);
            _status = Label(3, 32, 274, 28, 14, TextAlignment.Left);
            _source = Label(278, 32, 179, 28, 13, TextAlignment.Right);
            _source.Opacity = .78;
            Box(198, 83, 64, 132, new(7), .15);
            Icon(198, 108, 64, 32, "\uE7F8", 27);
            _total = Label(198, 140, 64, 24, 15);
            _totalLabel = Label(198, 165, 64, 22, 12);
            Box(0, 244, 460, 56, new(22), .11);
            string[] keys = ["FlowCapacity", "FlowNet", "FlowOther"];
            for (int i = 0; i < 3; i++)
            {
                var caption = Label(5 + i * 150, 249, 150, 20, 13);
                caption.Text = Caption(keys[i]);
                caption.Opacity = .80;
                _captions[i] = caption;
                _summary[i] = Label(5 + i * 150, 269, 150, 25, 17);
            }
            Render(Live);
        }

        private T Place<T>(T element, double x, double y, double w, double h) where T : FrameworkElement
        {
            element.Width = w;
            element.Height = h;
            Canvas.SetLeft(element, x);
            Canvas.SetTop(element, y);
            _canvas.Children.Add(element);
            return element;
        }

        private Border Box(double x, double y, double w, double h, CornerRadius radius, double opacity) =>
            Place(new Border { Background = _ink, Opacity = opacity, CornerRadius = radius }, x, y, w, h);

        private TextBlock Label(double x, double y, double w, double h, double size,
            TextAlignment alignment = TextAlignment.Center) =>
            Place(new TextBlock { Foreground = _ink, TextAlignment = alignment, FontSize = size,
                FontWeight = FontWeights.SemiBold, IsTextScaleFactorEnabled = false,
                TextTrimming = TextTrimming.CharacterEllipsis }, x, y + (h - size * 1.36) / 2, w, h);

        private Viewbox Plug() => new()
        {
            Height = 25, HorizontalAlignment = HorizontalAlignment.Left,
            Child = new Microsoft.UI.Xaml.Shapes.Polygon
            {
                Fill = _ink, Stroke = _ink, StrokeThickness = 1, StrokeLineJoin = PenLineJoin.Round,
                Points = new PointCollection
                {
                    new(4, 1), new(6, 1), new(6, 7), new(12, 7), new(12, 1), new(14, 1),
                    new(14, 7), new(17, 7), new(17, 12), new(14, 16), new(11, 17),
                    new(11, 23), new(7, 23), new(7, 17), new(4, 16), new(1, 12), new(1, 7), new(4, 7)
                }
            }
        };

        private FontIcon Icon(double x, double y, double w, double h, string glyph, double size) =>
            Place(new FontIcon { Glyph = glyph, FontSize = size, Foreground = _ink, IsTextScaleFactorEnabled = false }, x, y, w, h);

        public void Update(PowerFlow reading)
        {
            if (Live == reading) return;
            Live = reading;
            Render(reading);
        }

        private static string Watts(double? value, bool precise = false) =>
            value is not double w ? "—" : precise ? $"{w:0.00} W" : $"{w:0.##} W";

        private void Render(PowerFlow p)
        {
            bool hybrid = p.Online == true && p.BatteryWatts < 0;
            _status.Text = Caption(p.Online switch
            {
                false => "FlowDc", null => "FlowUnknown", _ when hybrid => "FlowBoth",
                _ when p.BatteryWatts > 0 => "Charging", _ => "FlowAc"
            });
            _source.Text = p.Package.HasValue ? "Intel RAPL" : Caption("FlowMissing");
            _level.Text = p.Percent is int n ? $"{n}%" : Caption("FlowNoBattery");
            _fill.Width = 4.6 * (p.Percent ?? 0);
            _plug.Visibility = p.Online == true && p.Percent >= 25 ? Visibility.Visible : Visibility.Collapsed;
            Canvas.SetLeft(_plug, _fill.Width / 2 - 8);
            _fill.Background = (Brush)Application.Current.Resources[hybrid || p.BatteryWatts > 0
                ? "SystemFillColorSuccessBrush" : "AccentFillColorDefaultBrush"];
            var measured = p.Cpu is null && p.Gpu is null ? (double?)null : (p.Cpu ?? 0) + (p.Gpu ?? 0);
            _captions[0].Text = Caption("FlowCapacity");
            _total.Text = (p.Total ?? measured) is double w ? $"{w:0} W" : "—";
            _totalLabel.Text = Caption(p.Total.HasValue ? "FlowTotal" : "FlowSum");
            _summary[0].Text = p.RemainingWh is double wh ? $"{wh:0.00} Wh" : "—";
            _summary[1].Text = Watts(p.BatteryWatts, true);
            _captions[2].Text = Caption(p.Total.HasValue ? "FlowOther" : "FlowSum");
            _summary[2].Text = Watts(p.Total.HasValue ? p.Remaining : measured, true);

            if (p.Total == null && measured == null)
            {
                _total.Text = p.Percent is int charge ? $"{charge}%" : "—";
                _totalLabel.Text = Caption("Battery");
                _captions[2].Text = Caption("FlowFull");
                _summary[2].Text = p.FullWh is double full ? $"{full:0.00} Wh" : "—";
            }

            if (p.Package is double package)
            {
                _total.Text = $"{package:0.0} W";
                _totalLabel.Text = Caption("FlowPackage");
                _captions[0].Text = Caption("FlowCpuPackage");
                _summary[0].Text = Watts(package, true);
                _captions[2].Text = "DRAM";
                _summary[2].Text = Watts(p.Dram, true);
            }

            foreach (var view in _branches.Values) view.Layer.Visibility = Visibility.Collapsed;
            List<Branch> inputs = [], outputs = [];
            if (hybrid || p.Online == false) inputs.Add(new(Caption("Battery"), -p.BatteryWatts, "\uE83F"));
            if (p.Online != false) inputs.Add(new(Caption(p.Online == true ? "FlowInput" : "FlowUnknown"), null, "plug"));
            if (p.Package.HasValue)
            {
                outputs.Add(new(Caption("FlowCores"), p.Cores, null));
                outputs.Add(new("iGPU", p.Graphics, null));
                outputs.Add(new(Caption("FlowPackageOther"), p.PackageOther, "\uE712"));
            }
            else
            {
                outputs.Add(new("CPU", p.Cpu, "\uE950"));
                outputs.Add(new("GPU", p.Gpu, null));
                if (p.BatteryWatts > 0) outputs.Add(new(Caption("Charging"), p.BatteryWatts, "\uE83F"));
                if (p.Total.HasValue) outputs.Add(new(Caption("FlowOther"), p.Remaining, "\uE712"));
            }
            DrawSide(inputs, true);
            DrawSide(outputs, false);
        }

        private record Branch(string Name, double? Power, string? Glyph);

        private sealed record BranchView(Canvas Layer, ShapePath Path, Border Box, FrameworkElement Node, TextBlock Value);

        private BranchView CreateBranch(Branch b, bool left)
        {
            var layer = Place(new Canvas(), 0, 0, 460, 300);
            var path = new ShapePath { Fill = _ink };
            Canvas.SetLeft(path, left ? 61 : 269);
            layer.Children.Add(path);
            var box = new Border { Background = _ink, Opacity = .15, Width = 54 };
            Canvas.SetLeft(box, left ? 0 : 406);
            layer.Children.Add(box);
            FrameworkElement node = b.Glyph == "plug" ? Plug() : b.Glyph is string glyph
                ? new FontIcon { Glyph = glyph, Foreground = _ink, IsTextScaleFactorEnabled = false }
                : new TextBlock { Text = b.Name, Foreground = _ink, TextAlignment = TextAlignment.Center,
                    FontWeight = FontWeights.SemiBold, FontSize = 14, IsTextScaleFactorEnabled = false };
            node.Width = node is Viewbox ? 19 : 54;
            Canvas.SetLeft(node, (left ? 0 : 406) + (54 - node.Width) / 2);
            ToolTipService.SetToolTip(node, b.Name);
            layer.Children.Add(node);
            var label = new TextBlock { Width = 130, Foreground = _ink, FontWeight = FontWeights.SemiBold,
                TextAlignment = TextAlignment.Center, IsTextScaleFactorEnabled = false };
            Canvas.SetLeft(label, left ? 61 : 269);
            layer.Children.Add(label);
            return new(layer, path, box, node, label);
        }

        private void DrawSide(List<Branch> branches, bool left)
        {
            // Reserve space for small loads and unknown readings before distributing the rest by watts.
            int count = branches.Count;
            double sum = branches.Sum(b => b.Power ?? 0);
            double Weight(Branch b) => Math.Max(sum * .13, b.Power ?? 0);
            double weight = branches.Sum(Weight);
            double inner = 83, outer = 83 - 5 * (count - 1);
            foreach (var b in branches)
            {
                double share = weight > 0 ? Weight(b) / weight : 1d / count;
                double h = 16 + (132 - 16 * count) * share;
                if (!_branches.TryGetValue((left, b.Name), out var view))
                    _branches[(left, b.Name)] = view = CreateBranch(b, left);
                view.Layer.Visibility = Visibility.Visible;
                double y1 = left ? outer : inner, y2 = left ? inner : outer;
                var fig = new PathFigure { StartPoint = new(0, y1), IsClosed = true };
                fig.Segments.Add(new BezierSegment { Point1 = new(60, y1), Point2 = new(70, y2), Point3 = new(130, y2) });
                fig.Segments.Add(new LineSegment { Point = new(130, y2 + h) });
                fig.Segments.Add(new BezierSegment { Point1 = new(70, y2 + h), Point2 = new(60, y1 + h), Point3 = new(0, y1 + h) });
                view.Path.Opacity = b.Power.HasValue ? .14 : .075;
                view.Path.Data = new PathGeometry { Figures = { fig } };
                double radius = Math.Min(21, h / 2);
                view.Box.CornerRadius = left ? new(radius, 5, 5, radius) : new(5, radius, radius, 5);
                view.Box.Height = h;
                Canvas.SetTop(view.Box, outer);
                if (view.Node is FontIcon icon)
                {
                    icon.FontSize = Math.Min(25, h * .62);
                    icon.Height = h;
                    Canvas.SetTop(icon, outer);
                }
                else Canvas.SetTop(view.Node, outer + h / 2 - (view.Node is Viewbox ? 12.5 : 10));
                string value = b.Glyph == "plug" ? b.Name : Watts(b.Power, true);
                var label = view.Value;
                label.FontSize = h < 36 ? 14 : 17;
                Canvas.SetTop(label, (inner + outer + h) / 2 - label.FontSize * .68);
                label.Text = value;
                AutomationProperties.SetName(label, $"{b.Name} {value}");
                inner += h;
                outer += h + 10;
            }
        }
    }
}
