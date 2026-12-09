using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace WpfControls.Controls;

internal sealed class FloatingLabelAnimation : Animatable
{
    private const double FloatingScale = 0.7 / 0.9;
    private static readonly TimeSpan TransitionDuration = TimeSpan.FromMilliseconds(180);

    private static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        "Progress",
        typeof(double),
        typeof(FloatingLabelAnimation),
        new PropertyMetadata(0d, static (sender, _) => ((FloatingLabelAnimation)sender).UpdateTransform()));

    private FrameworkElement? labelMotion;
    private FrameworkElement? inputBorder;
    private ScaleTransform? labelScale;
    private TranslateTransform? labelOffset;
    private bool labelIsFloating;

    public void Attach(FrameworkElement? motion, FrameworkElement? border, bool shouldFloat)
    {
        if (labelMotion is not null)
        {
            labelMotion.SizeChanged -= OnLayoutChanged;
        }

        if (inputBorder is not null)
        {
            inputBorder.SizeChanged -= OnLayoutChanged;
        }

        labelMotion = motion;
        inputBorder = border;
        if (labelMotion is null || inputBorder is null)
        {
            BeginAnimation(ProgressProperty, null);
            return;
        }

        labelScale = new ScaleTransform();
        labelOffset = new TranslateTransform();
        labelMotion.RenderTransform = new TransformGroup { Children = { labelScale, labelOffset } };
        labelMotion.SizeChanged += OnLayoutChanged;
        inputBorder.SizeChanged += OnLayoutChanged;

        Update(shouldFloat, animate: false);
        UpdateTransform();
    }

    public void Update(bool shouldFloat, bool animate)
    {
        if (labelMotion is null || inputBorder is null || (animate && shouldFloat == labelIsFloating))
        {
            return;
        }

        labelIsFloating = shouldFloat;
        double target = shouldFloat ? 1d : 0d;
        double progress = (double)GetValue(ProgressProperty);

        if (animate && labelMotion.IsLoaded && progress != target)
        {
            // 从当前帧开始，焦点快速反向切换时不会跳到上一段的终点。
            var animation = new DoubleAnimation(progress, target, new Duration(TransitionDuration))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };
            BeginAnimation(ProgressProperty, animation, HandoffBehavior.SnapshotAndReplace);
            return;
        }

        BeginAnimation(ProgressProperty, null);
        SetValue(ProgressProperty, target);
    }

    protected override Freezable CreateInstanceCore() => new FloatingLabelAnimation();

    private void OnLayoutChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateTransform();
    }

    private void UpdateTransform()
    {
        if (labelMotion is null || inputBorder is null || labelScale is null || labelOffset is null)
        {
            return;
        }

        double progress = (double)GetValue(ProgressProperty);
        double scale = 1d + (FloatingScale - 1d) * progress;
        labelScale.ScaleX = scale;
        labelScale.ScaleY = scale;

        // 用实际输入区域计算落点，字体或尺寸变化时无需改动画距离。
        double labelAnchor = labelMotion.TranslatePoint(new Point(), inputBorder).Y - labelOffset.Y;
        double inlineOffset = (inputBorder.ActualHeight - labelMotion.ActualHeight) / 2 - labelAnchor;
        labelOffset.Y = inlineOffset * (1d - progress);
    }
}
