using System;
using System.Windows;
using System.Windows.Controls;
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

    /// <summary>
    /// 当前动画帧的显示值，供模板同步轨道、滑钮和数值气泡。
    /// </summary>
    public double DisplayValue => (double)GetValue(DisplayValueProperty);

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateDisplayValue(animate: false);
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
