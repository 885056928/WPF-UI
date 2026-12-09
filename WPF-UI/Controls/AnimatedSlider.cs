using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;

namespace WpfControls.Controls;

/// <summary>
/// 轨道填充、滑钮和数值气泡共用显示值动画的滑块。
/// </summary>
public class AnimatedSlider : Slider
{
    static AnimatedSlider()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(AnimatedSlider), new FrameworkPropertyMetadata(typeof(AnimatedSlider)));
    }

    private static readonly Duration TransitionDuration = new(TimeSpan.FromMilliseconds(120));
    private static readonly DependencyProperty DisplayValueProperty = DependencyProperty.Register(
        nameof(DisplayValue), typeof(double), typeof(AnimatedSlider), new FrameworkPropertyMetadata(0d));

    private Thumb? draggedThumb;

    /// <summary>
    /// 当前动画帧的显示值，供模板同步轨道、滑钮和数值气泡。
    /// </summary>
    public double DisplayValue => (double)GetValue(DisplayValueProperty);

    public override void OnApplyTemplate()
    {
        draggedThumb = null;
        base.OnApplyTemplate();
        UpdateDisplayValue(animate: false);
    }

    protected override void OnThumbDragDelta(DragDeltaEventArgs e)
    {
        if (GetTemplateChild("PART_Track") is not Track track ||
            track.Thumb is not { IsDragging: true } thumb || !ReferenceEquals(e.OriginalSource, thumb))
        {
            base.OnThumbDragDelta(e);
            return;
        }

        // 按住滑钮时保留连续值，避免鼠标停在两格之间时被提前吸附。
        draggedThumb = thumb;
        double value = Value + track.ValueFromDistance(e.HorizontalChange, e.VerticalChange);
        if (double.IsFinite(value))
        {
            SetCurrentValue(ValueProperty, Math.Clamp(value, Minimum, Maximum));
        }

        if (AutoToolTipPlacement != AutoToolTipPlacement.None && thumb.ToolTip is ToolTip toolTip)
        {
            toolTip.Content = Value.ToString($"N{AutoToolTipPrecision}", CultureInfo.CurrentCulture);
        }
    }

    protected override void OnThumbDragCompleted(DragCompletedEventArgs e)
    {
        if (draggedThumb is { } thumb && ReferenceEquals(e.OriginalSource, thumb))
        {
            draggedThumb = null;
            if (!e.Canceled && IsSnapToTickEnabled)
            {
                // 松手时用零位移调用原生吸附，沿用自定义刻度和范围限制。
                base.OnThumbDragDelta(new DragDeltaEventArgs(0, 0) { Source = thumb });
            }
        }

        base.OnThumbDragCompleted(e);
    }

    protected override void OnValueChanged(double oldValue, double newValue)
    {
        base.OnValueChanged(oldValue, newValue);
        UpdateDisplayValue(animate: IsLoaded);
    }

    protected override void OnMinimumChanged(double oldMinimum, double newMinimum)
    {
        base.OnMinimumChanged(oldMinimum, newMinimum);
        UpdateDisplayValue(animate: false);
    }

    protected override void OnMaximumChanged(double oldMaximum, double newMaximum)
    {
        base.OnMaximumChanged(oldMaximum, newMaximum);
        UpdateDisplayValue(animate: false);
    }

    private void UpdateDisplayValue(bool animate)
    {
        double current = DisplayValue;
        double target = Value;
        if (animate && current != target)
        {
            // 一个显示值驱动整条轨道和气泡，拖动更新时从当前帧重新开始。
            var transition = new DoubleAnimation(current, target, TransitionDuration)
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            BeginAnimation(DisplayValueProperty, transition, HandoffBehavior.SnapshotAndReplace);
            return;
        }

        BeginAnimation(DisplayValueProperty, null);
        SetValue(DisplayValueProperty, target);
    }
}
