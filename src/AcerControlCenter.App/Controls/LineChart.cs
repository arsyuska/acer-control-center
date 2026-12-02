using System.Globalization;
using System.Windows;
using System.Windows.Media;
using AcerControlCenter.Core;

namespace AcerControlCenter.App.Controls;

/// <summary>Temperature history drawn directly with StreamGeometry: no visual tree, no per-point objects.</summary>
public sealed class LineChart : FrameworkElement
{
    private const double Minimum = 30;
    private const double Maximum = 100;
    private const double LabelWidth = 34;

    public static readonly DependencyProperty PrimaryProperty = Register<RingBuffer<double?>>(nameof(Primary));
    public static readonly DependencyProperty SecondaryProperty = Register<RingBuffer<double?>>(nameof(Secondary));
    public static readonly DependencyProperty RevisionProperty = Register<int>(nameof(Revision));
    public static readonly DependencyProperty PrimaryBrushProperty = Register<Brush>(nameof(PrimaryBrush));
    public static readonly DependencyProperty SecondaryBrushProperty = Register<Brush>(nameof(SecondaryBrush));
    public static readonly DependencyProperty GridBrushProperty = Register<Brush>(nameof(GridBrush));
    public static readonly DependencyProperty LabelBrushProperty = Register<Brush>(nameof(LabelBrush));

    public RingBuffer<double?>? Primary { get => (RingBuffer<double?>?)GetValue(PrimaryProperty); set => SetValue(PrimaryProperty, value); }
    public RingBuffer<double?>? Secondary { get => (RingBuffer<double?>?)GetValue(SecondaryProperty); set => SetValue(SecondaryProperty, value); }
    public int Revision { get => (int)GetValue(RevisionProperty); set => SetValue(RevisionProperty, value); }
    public Brush? PrimaryBrush { get => (Brush?)GetValue(PrimaryBrushProperty); set => SetValue(PrimaryBrushProperty, value); }
    public Brush? SecondaryBrush { get => (Brush?)GetValue(SecondaryBrushProperty); set => SetValue(SecondaryBrushProperty, value); }
    public Brush? GridBrush { get => (Brush?)GetValue(GridBrushProperty); set => SetValue(GridBrushProperty, value); }
    public Brush? LabelBrush { get => (Brush?)GetValue(LabelBrushProperty); set => SetValue(LabelBrushProperty, value); }

    private static DependencyProperty Register<T>(string name) => DependencyProperty.Register(
        name, typeof(T), typeof(LineChart), new FrameworkPropertyMetadata(default(T), FrameworkPropertyMetadataOptions.AffectsRender));

    protected override void OnRender(DrawingContext context)
    {
        var plot = new Rect(LabelWidth, 8, Math.Max(0, ActualWidth - LabelWidth), Math.Max(0, ActualHeight - 16));
        if (plot.Width <= 0 || plot.Height <= 0) return;

        var gridPen = new Pen(GridBrush, 1);
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        for (var value = 40; value <= Maximum; value += 20)
        {
            var y = Math.Round(Y(value, plot)) + .5;
            context.DrawLine(gridPen, new Point(plot.Left, y), new Point(plot.Right, y));
            var label = new FormattedText($"{value}°", CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface("Segoe UI"), 11, LabelBrush, pixelsPerDip);
            context.DrawText(label, new Point(0, y - label.Height / 2));
        }

        Draw(context, Secondary, SecondaryBrush, plot, 1.5);
        Draw(context, Primary, PrimaryBrush, plot, 2);
    }

    private static double Y(double value, Rect plot) =>
        plot.Bottom - (Math.Clamp(value, Minimum, Maximum) - Minimum) / (Maximum - Minimum) * plot.Height;

    private static void Draw(DrawingContext context, RingBuffer<double?>? data, Brush? brush, Rect plot, double thickness)
    {
        if (data is null || data.Count < 2) return;

        var step = plot.Width / (data.Capacity - 1);
        var geometry = new StreamGeometry();
        using (var figure = geometry.Open())
        {
            var drawing = false;
            for (var i = 0; i < data.Count; i++)
            {
                if (data[i] is not { } value)
                {
                    drawing = false; // leave a gap where there was no reading
                    continue;
                }

                // Newest sample sits on the right edge.
                var point = new Point(plot.Right - (data.Count - 1 - i) * step, Y(value, plot));
                if (drawing) figure.LineTo(point, true, true);
                else figure.BeginFigure(point, false, false);
                drawing = true;
            }
        }

        geometry.Freeze();
        var pen = new Pen(brush, thickness) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        context.DrawGeometry(null, pen, geometry);
    }
}
