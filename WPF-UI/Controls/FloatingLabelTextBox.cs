using System.Windows;
using System.Windows.Controls;

namespace WpfControls.Controls;

/// <summary>
/// 提供可在输入框内和上方切换位置的标签。
/// </summary>
public class FloatingLabelTextBox : TextBox
{
    static FloatingLabelTextBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FloatingLabelTextBox),
            new FrameworkPropertyMetadata(typeof(FloatingLabelTextBox)));
    }

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label),
        typeof(string),
        typeof(FloatingLabelTextBox),
        new FrameworkPropertyMetadata(string.Empty, null, static (_, value) => value ?? string.Empty));

    /// <summary>
    /// 获取或设置输入字段的标签。
    /// </summary>
    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }
}
