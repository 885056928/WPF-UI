using System.Windows;
using System.Windows.Controls;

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

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label),
        typeof(string),
        typeof(FloatingLabelTextBox),
        CreateLabelMetadata());

    private FloatingLabelAnimation? templateAnimation;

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
        // 先建立共享边框的可视树，TextBox 才能按原生方式初始化内容宿主。
        (GetTemplateChild("FieldFrame") as FloatingLabelFrame)?.ApplyTemplate();
        base.OnApplyTemplate();

        // 旧的自定义模板可继续使用原有的两个动画部件。
        var motion = GetTemplateChild(LabelMotionPartName) as FrameworkElement;
        var border = GetTemplateChild(InputBorderPartName) as FrameworkElement;
        if (motion is not null && border is not null)
        {
            templateAnimation ??= new FloatingLabelAnimation();
        }

        templateAnimation?.Attach(motion, border, IsKeyboardFocusWithin || Text.Length != 0);
    }

    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);
        UpdateCustomTemplateLabel();
    }

    protected override void OnTextChanged(TextChangedEventArgs e)
    {
        base.OnTextChanged(e);
        UpdateCustomTemplateLabel();
    }

    internal static FrameworkPropertyMetadata CreateLabelMetadata()
    {
        return new FrameworkPropertyMetadata(string.Empty, null, static (_, value) => value ?? string.Empty);
    }

    private void UpdateCustomTemplateLabel()
    {
        templateAnimation?.Update(IsKeyboardFocusWithin || Text.Length != 0, animate: Label.Length != 0);
    }
}
