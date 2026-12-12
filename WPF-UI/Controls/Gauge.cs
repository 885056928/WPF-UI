using System;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace WpfControls.Controls;

/// <summary>
/// 在指定范围内显示当前数值及其指针位置。
/// </summary>
[TemplatePart(Name = NeedlePartName, Type = typeof(FrameworkElement))]
public class Gauge : RangeBase
{
    static Gauge()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Gauge), new FrameworkPropertyMetadata(typeof(Gauge)));
        MaximumProperty.OverrideMetadata(typeof(Gauge), new FrameworkPropertyMetadata(100d));
    }

    private const string NeedlePartName = "PART_Needle";
    private const double SweepAngle = 240;
    private static readonly Duration TransitionDuration = new(TimeSpan.FromMilliseconds(240));

    public static readonly DependencyProperty UnitProperty = DependencyProperty.Register(
        nameof(Unit), typeof(string), typeof(Gauge), new PropertyMetadata(string.Empty));

    private RotateTransform? needleRotation;

    /// <summary>
    /// 在读数旁显示的可选单位。
    /// </summary>
    public string Unit
    {
        get => (string)GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        needleRotation = null;
        if (GetTemplateChild(NeedlePartName) is FrameworkElement needle)
        {
            needleRotation = new RotateTransform();
            needle.RenderTransform = needleRotation;
            UpdateNeedle(animate: false);
        }
    }

    protected override void OnValueChanged(double oldValue, double newValue)
    {
        base.OnValueChanged(oldValue, newValue);
        UpdateNeedle(animate: IsLoaded);
    }

    protected override void OnMinimumChanged(double oldMinimum, double newMinimum)
    {
        base.OnMinimumChanged(oldMinimum, newMinimum);
        UpdateNeedle(animate: false);
    }

    protected override void OnMaximumChanged(double oldMaximum, double newMaximum)
    {
        base.OnMaximumChanged(oldMaximum, newMaximum);
        UpdateNeedle(animate: false);
    }

    private void UpdateNeedle(bool animate)
    {
        if (needleRotation is not { } rotation)
        {
            return;
        }

        double minimum = Minimum;
        double maximum = Maximum;
        double value = Value;
        if (double.IsPositiveInfinity(maximum - minimum))
        {
            // 极端范围的跨度可能溢出，等比例缩放后再计算表盘位置。
            minimum /= 2;
            maximum /= 2;
            value /= 2;
        }

        double fraction = maximum > minimum ? Math.Clamp((value - minimum) / (maximum - minimum), 0, 1) : 0;
        double target = (fraction - 0.5) * SweepAngle;
        double current = rotation.Angle;
        rotation.Angle = target;

        if (animate && current != target)
        {
            // 从正在显示的角度继续，连续修改数值时指针不会跳到上一段的终点。
            var animation = new DoubleAnimation(current, target, TransitionDuration)
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            };
            rotation.BeginAnimation(RotateTransform.AngleProperty, animation, HandoffBehavior.SnapshotAndReplace);
        }
        else
        {
            rotation.BeginAnimation(RotateTransform.AngleProperty, null);
        }
    }
}
