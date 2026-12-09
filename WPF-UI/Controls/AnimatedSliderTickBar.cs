using System;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace WpfControls.Controls;

internal sealed class AnimatedSliderTickBar : TickBar
{
    public static readonly DependencyProperty DisplayValueProperty = DependencyProperty.Register(
        nameof(DisplayValue), typeof(double), typeof(AnimatedSliderTickBar),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty HighlightBrushProperty = DependencyProperty.Register(
        nameof(HighlightBrush), typeof(Brush), typeof(AnimatedSliderTickBar),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public double DisplayValue
    {
        get => (double)GetValue(DisplayValueProperty);
        set => SetValue(DisplayValueProperty, value);
    }

    public Brush? HighlightBrush
    {
        get => (Brush?)GetValue(HighlightBrushProperty);
        set => SetValue(HighlightBrushProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (HighlightBrush is not { } highlight || !double.IsFinite(DisplayValue))
        {
            base.OnRender(drawingContext);
            return;
        }

        // 在原生实际绘出的刻度中选高亮，让自定义刻度和轨道很短时的刻度都能对齐。
        var scale = new DrawingGroup();
        using (DrawingContext scaleContext = scale.Open())
        {
            base.OnRender(scaleContext);
        }

        drawingContext.DrawDrawing(scale);
        if (FindNearestTick(scale) is { } tick)
        {
            drawingContext.DrawLine(new Pen(highlight, 2), tick.StartPoint, tick.EndPoint);
        }
    }

    private LineGeometry? FindNearestTick(DrawingGroup scale)
    {
        bool horizontal = Placement is TickBarPlacement.Top or TickBarPlacement.Bottom;
        double length = horizontal ? ActualWidth : ActualHeight;
        double range = Maximum - Minimum;
        double fraction = range > 0 ? Math.Clamp((DisplayValue - Minimum) / range, 0, 1) : 0;
        if (IsDirectionReversed == horizontal)
        {
            fraction = 1 - fraction;
        }

        double thumbPosition = ReservedSpace / 2 + fraction * (length - ReservedSpace);
        LineGeometry? nearestTick = null;
        double nearestDistance = double.PositiveInfinity;
        foreach (Drawing drawing in scale.Children)
        {
            if (drawing is not GeometryDrawing { Geometry: LineGeometry tick })
            {
                continue;
            }

            double position = horizontal ? tick.StartPoint.X : tick.StartPoint.Y;
            double distance = Math.Abs(position - thumbPosition);
            if (distance < nearestDistance)
            {
                nearestTick = tick;
                nearestDistance = distance;
            }
        }

        return nearestTick;
    }
}
