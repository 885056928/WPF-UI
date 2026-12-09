using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace WpfControls.Controls;

/// <summary>
/// 提供可在输入框内和上方平滑切换位置的标签。
/// </summary>
[TemplatePart(Name = LabelMotionPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = InputBorderPartName, Type = typeof(FrameworkElement))]
public class FloatingLabelTextBox : TextBox
{
    static FloatingLabelTextBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FloatingLabelTextBox),
            new FrameworkPropertyMetadata(typeof(FloatingLabelTextBox)));
    }

    private const string LabelMotionPartName = "PART_LabelMotion";
    private const string InputBorderPartName = "InputBorder";
    private const double FloatingScale = 0.7 / 0.9;
    private static readonly TimeSpan TransitionDuration = TimeSpan.FromMilliseconds(180);

    private static readonly DependencyProperty LabelProgressProperty = DependencyProperty.Register(
        "LabelProgress",
        typeof(double),
        typeof(FloatingLabelTextBox),
        new PropertyMetadata(0d, static (sender, _) => ((FloatingLabelTextBox)sender).UpdateLabelTransform()));

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label),
        typeof(string),
        typeof(FloatingLabelTextBox),
        new FrameworkPropertyMetadata(string.Empty, null, static (_, value) => value ?? string.Empty));

    private FrameworkElement? labelMotion;
    private FrameworkElement? inputBorder;
    private ScaleTransform? labelScale;
    private TranslateTransform? labelOffset;
    private bool labelIsFloating;

    /// <summary>
    /// 获取或设置输入字段的标签。
    /// </summary>
    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public override void OnApplyTemplate()
    {
        if (labelMotion is not null)
        {
            labelMotion.SizeChanged -= OnLabelLayoutChanged;
        }

        if (inputBorder is not null)
        {
            inputBorder.SizeChanged -= OnLabelLayoutChanged;
        }

        base.OnApplyTemplate();

        labelMotion = GetTemplateChild(LabelMotionPartName) as FrameworkElement;
        inputBorder = GetTemplateChild(InputBorderPartName) as FrameworkElement;
        if (labelMotion is null || inputBorder is null)
        {
            return;
        }

        labelScale = new ScaleTransform();
        labelOffset = new TranslateTransform();
        labelMotion.RenderTransform = new TransformGroup { Children = { labelScale, labelOffset } };
        labelMotion.SizeChanged += OnLabelLayoutChanged;
        inputBorder.SizeChanged += OnLabelLayoutChanged;

        UpdateLabelState(animate: false);
        UpdateLabelTransform();
    }

    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);
        UpdateLabelState(animate: true);
    }

    protected override void OnTextChanged(TextChangedEventArgs e)
    {
        base.OnTextChanged(e);
        UpdateLabelState(animate: true);
    }

    private void OnLabelLayoutChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateLabelTransform();
    }

    private void UpdateLabelState(bool animate)
    {
        if (labelMotion is null || inputBorder is null)
        {
            return;
        }

        bool shouldFloat = IsKeyboardFocusWithin || Text.Length != 0;
        if (animate && shouldFloat == labelIsFloating)
        {
            return;
        }

        labelIsFloating = shouldFloat;
        double target = shouldFloat ? 1d : 0d;
        double progress = (double)GetValue(LabelProgressProperty);

        if (animate && IsLoaded && Label.Length != 0 && progress != target)
        {
            // 读取当前动画位置作起点，连续切换焦点时标签不会跳到上一段的终点。
            var animation = new DoubleAnimation(progress, target, new Duration(TransitionDuration))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };
            BeginAnimation(LabelProgressProperty, animation, HandoffBehavior.SnapshotAndReplace);
            return;
        }

        BeginAnimation(LabelProgressProperty, null);
        SetValue(LabelProgressProperty, target);
    }

    private void UpdateLabelTransform()
    {
        if (labelMotion is null || inputBorder is null || labelScale is null || labelOffset is null)
        {
            return;
        }

        double progress = (double)GetValue(LabelProgressProperty);
        double scale = 1d + (FloatingScale - 1d) * progress;
        labelScale.ScaleX = scale;
        labelScale.ScaleY = scale;

        // 从实际输入区位置计算内嵌标签的中心，字体及控件尺寸变化不需要固定移动距离。
        double labelAnchor = labelMotion.TranslatePoint(new Point(), inputBorder).Y - labelOffset.Y;
        double inlineOffset = (inputBorder.ActualHeight - labelMotion.ActualHeight) / 2 - labelAnchor;
        labelOffset.Y = inlineOffset * (1d - progress);
    }
}
