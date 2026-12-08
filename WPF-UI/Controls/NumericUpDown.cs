using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace WpfControls.Controls;

[TemplatePart(Name = TextBoxPartName, Type = typeof(TextBox))]
[TemplatePart(Name = IncreaseButtonPartName, Type = typeof(ButtonBase))]
[TemplatePart(Name = DecreaseButtonPartName, Type = typeof(ButtonBase))]
public class NumericUpDown : RangeBase
{
    static NumericUpDown()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(NumericUpDown), new FrameworkPropertyMetadata(typeof(NumericUpDown)));
        MaximumProperty.OverrideMetadata(typeof(NumericUpDown), new FrameworkPropertyMetadata(100d));
        SmallChangeProperty.OverrideMetadata(typeof(NumericUpDown), new FrameworkPropertyMetadata(1d));
    }

    private const string TextBoxPartName = "PART_TextBox";
    private const string IncreaseButtonPartName = "PART_IncreaseButton";
    private const string DecreaseButtonPartName = "PART_DecreaseButton";

    private TextBox? editor;
    private ButtonBase? increaseButton;
    private ButtonBase? decreaseButton;

    public override void OnApplyTemplate()
    {
        // 模板可在运行时替换，先解除旧部件的事件订阅。
        if (editor is not null)
        {
            editor.PreviewKeyDown -= OnEditorPreviewKeyDown;
            editor.LostKeyboardFocus -= OnEditorLostKeyboardFocus;
        }

        if (increaseButton is not null)
        {
            increaseButton.Click -= OnIncreaseClick;
        }

        if (decreaseButton is not null)
        {
            decreaseButton.Click -= OnDecreaseClick;
        }

        base.OnApplyTemplate();

        editor = GetTemplateChild(TextBoxPartName) as TextBox;
        increaseButton = GetTemplateChild(IncreaseButtonPartName) as ButtonBase;
        decreaseButton = GetTemplateChild(DecreaseButtonPartName) as ButtonBase;

        if (editor is not null)
        {
            editor.PreviewKeyDown += OnEditorPreviewKeyDown;
            editor.LostKeyboardFocus += OnEditorLostKeyboardFocus;
        }

        if (increaseButton is not null)
        {
            increaseButton.Click += OnIncreaseClick;
        }

        if (decreaseButton is not null)
        {
            decreaseButton.Click += OnDecreaseClick;
        }

        UpdateEditorText();
    }

    protected override void OnValueChanged(double oldValue, double newValue)
    {
        base.OnValueChanged(oldValue, newValue);
        UpdateEditorText();
    }

    private void OnEditorPreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
                ApplyValue(ReadEditorValue());
                break;
            case Key.Escape:
                UpdateEditorText();
                break;
            case Key.Up:
                ChangeValueBy(SmallChange);
                break;
            case Key.Down:
                ChangeValueBy(-SmallChange);
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void OnEditorLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        ApplyValue(ReadEditorValue());
    }

    private void OnIncreaseClick(object sender, RoutedEventArgs e)
    {
        ChangeValueBy(SmallChange);
    }

    private void OnDecreaseClick(object sender, RoutedEventArgs e)
    {
        ChangeValueBy(-SmallChange);
    }

    private void ChangeValueBy(double amount)
    {
        // 先读取未提交的输入，再步进，只把最终值写回绑定源。
        ApplyValue(AddStep(ReadEditorValue(), amount));
    }

    private static double AddStep(double value, double amount)
    {
        // 可准确往返的十进制数用 decimal 累加，避免 0.1 等常用步长积累浮点误差。
        try
        {
            decimal decimalValue = (decimal)value;
            decimal decimalAmount = (decimal)amount;
            if ((double)decimalValue == value && (double)decimalAmount == amount)
            {
                return (double)(decimalValue + decimalAmount);
            }
        }
        catch (OverflowException)
        {
            // 数值或结果超出 decimal 范围时，继续支持 double 的取值范围。
            return value + amount;
        }

        return value + amount;
    }

    private double ReadEditorValue()
    {
        if (editor is not null
            && double.TryParse(editor.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double parsedValue)
            && double.IsFinite(parsedValue))
        {
            return Math.Clamp(parsedValue, Minimum, Maximum);
        }

        return Value;
    }

    private void ApplyValue(double candidate)
    {
        double constrainedValue = Math.Clamp(candidate, Minimum, Maximum);
        if (constrainedValue != Value)
        {
            // 控件内部更新当前值时保留调用方的绑定和样式值来源。
            SetCurrentValue(ValueProperty, constrainedValue);
        }

        // 无效输入或变化被边界限制时，Value 可能不变，也需要恢复显示。
        UpdateEditorText();
    }

    private void UpdateEditorText()
    {
        if (editor is not null)
        {
            string formattedValue = Value.ToString(CultureInfo.CurrentCulture);
            if (editor.Text != formattedValue)
            {
                editor.Text = formattedValue;
            }
        }
    }
}
