using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace WpfControls.Controls;

internal sealed class AnimatedSliderTrack : Track
{
    static AnimatedSliderTrack()
    {
        IsDirectionReversedProperty.OverrideMetadata(typeof(AnimatedSliderTrack),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsArrange));
    }

    private double arrangedValue;

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        Size size = base.ArrangeOverride(arrangeSize);
        arrangedValue = Value;
        return size;
    }

    public override double ValueFromDistance(double horizontal, double vertical)
    {
        double change = base.ValueFromDistance(horizontal, vertical);
        if (Thumb?.IsDragging == true && TemplatedParent is AnimatedSlider slider)
        {
            // Thumb 按已排布的位置报告拖动距离，而 Slider 会把距离加到逻辑值上。
            // 补偿两者的差值，避免显示值在追赶时，连续鼠标事件把逻辑值推得过远。
            return change + (arrangedValue - slider.Value);
        }

        return change;
    }

    public override double ValueFromPoint(Point point)
    {
        if (Thumb is not { } thumb)
        {
            return base.ValueFromPoint(point);
        }

        // 点击按轨道当前布局换算，避免在动画还未完成时以尚未排布的数值为基准。
        Point center = thumb.TranslatePoint(new Point(thumb.ActualWidth / 2, thumb.ActualHeight / 2), this);
        double distance = base.ValueFromDistance(point.X - center.X, point.Y - center.Y);
        return Math.Clamp(arrangedValue + distance, Minimum, Maximum);
    }
}
