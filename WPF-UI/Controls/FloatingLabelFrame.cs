using System.Windows;
using System.Windows.Controls;

namespace WpfControls.Controls;

internal sealed class FloatingLabelFrame : ContentControl
{
    static FloatingLabelFrame()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FloatingLabelFrame),
            new FrameworkPropertyMetadata(typeof(FloatingLabelFrame)));
    }

    public static readonly DependencyProperty LabelProperty =
        FloatingLabelTextBox.LabelProperty.AddOwner(typeof(FloatingLabelFrame), FloatingLabelTextBox.CreateLabelMetadata());

    public static readonly DependencyProperty LabelMarginProperty = DependencyProperty.Register(
        nameof(LabelMargin), typeof(Thickness), typeof(FloatingLabelFrame), new PropertyMetadata(new Thickness(12, 0, 12, 0)));

    public static readonly DependencyProperty IsLabelFloatingProperty = DependencyProperty.Register(
        nameof(IsLabelFloating),
        typeof(bool),
        typeof(FloatingLabelFrame),
        new PropertyMetadata(false, static (sender, _) => ((FloatingLabelFrame)sender).UpdateLabel()));

    private readonly FloatingLabelAnimation animation = new();

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public Thickness LabelMargin
    {
        get => (Thickness)GetValue(LabelMarginProperty);
        set => SetValue(LabelMarginProperty, value);
    }

    public bool IsLabelFloating
    {
        get => (bool)GetValue(IsLabelFloatingProperty);
        set => SetValue(IsLabelFloatingProperty, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        animation.Attach(
            GetTemplateChild("PART_LabelMotion") as FrameworkElement,
            GetTemplateChild("InputBorder") as FrameworkElement,
            IsLabelFloating);
    }

    private void UpdateLabel()
    {
        animation.Update(IsLabelFloating, animate: Label.Length != 0);
    }
}
