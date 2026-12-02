using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace AcerControlCenter.App.Controls;

/// <summary>Draws a Google Material Symbol from Themes/Icons.xaml. Inherits the text colour.</summary>
public sealed class Icon : FrameworkElement
{
    private const double ViewBox = 960;

    public static readonly DependencyProperty KeyProperty = DependencyProperty.Register(
        nameof(Key), typeof(string), typeof(Icon), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size), typeof(double), typeof(Icon), new FrameworkPropertyMetadata(20d,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
        typeof(Icon), new FrameworkPropertyMetadata(Brushes.Gray,
            FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    public string? Key { get => (string?)GetValue(KeyProperty); set => SetValue(KeyProperty, value); }
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

    protected override Size MeasureOverride(Size availableSize) => new(Size, Size);

    protected override void OnRender(DrawingContext context)
    {
        if (Key is null || TryFindResource(Key) is not Geometry geometry) return;
        context.PushTransform(new ScaleTransform(Size / ViewBox, Size / ViewBox));
        context.PushTransform(new TranslateTransform(0, ViewBox));
        context.DrawGeometry(Foreground, null, geometry);
        context.Pop();
        context.Pop();
    }
}
