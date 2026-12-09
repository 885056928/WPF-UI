using System;
using System.Security;
using System.Windows;
using System.Windows.Controls;

namespace WpfControls.Controls;

/// <summary>
/// 带浮动标签和显示切换按钮的密码输入框。
/// </summary>
[TemplatePart(Name = PasswordHostPartName, Type = typeof(Panel))]
[TemplatePart(Name = RevealedInputPartName, Type = typeof(TextBox))]
[TemplatePart(Name = VisibilityButtonPartName, Type = typeof(Button))]
public class FloatingLabelPasswordBox : Control
{
    static FloatingLabelPasswordBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FloatingLabelPasswordBox),
            new FrameworkPropertyMetadata(typeof(FloatingLabelPasswordBox)));
    }

    public FloatingLabelPasswordBox()
    {
        passwordInput.PasswordChanged += OnPasswordInputChanged;
        Unloaded += OnControlUnloaded;
    }

    private const string PasswordHostPartName = "PART_PasswordHost";
    private const string RevealedInputPartName = "PART_RevealedInput";
    private const string VisibilityButtonPartName = "PART_VisibilityButton";

    public static readonly DependencyProperty LabelProperty =
        FloatingLabelTextBox.LabelProperty.AddOwner(typeof(FloatingLabelPasswordBox), FloatingLabelTextBox.CreateLabelMetadata());

    private static readonly DependencyPropertyKey HasPasswordPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasPassword), typeof(bool), typeof(FloatingLabelPasswordBox), new PropertyMetadata(false));

    public static readonly DependencyProperty HasPasswordProperty = HasPasswordPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey IsPasswordVisiblePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsPasswordVisible), typeof(bool), typeof(FloatingLabelPasswordBox), new PropertyMetadata(false));

    public static readonly DependencyProperty IsPasswordVisibleProperty = IsPasswordVisiblePropertyKey.DependencyProperty;

    // 保留同一个原生输入框，替换模板时无需读取明文来迁移密码。
    private readonly PasswordBox passwordInput = new();
    private Panel? passwordHost;
    private TextBox? revealedInput;
    private Button? visibilityButton;

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public bool HasPassword => (bool)GetValue(HasPasswordProperty);

    public bool IsPasswordVisible => (bool)GetValue(IsPasswordVisibleProperty);

    /// <summary>
    /// 获取或设置当前密码。读取此属性会产生明文字符串。
    /// </summary>
    public string Password
    {
        get => passwordInput.Password;
        set => passwordInput.Password = value;
    }

    /// <summary>
    /// 获取当前密码的副本，由调用方负责释放。
    /// </summary>
    public SecureString SecurePassword => passwordInput.SecurePassword;

    public event EventHandler? PasswordChanged;

    public override void OnApplyTemplate()
    {
        DetachTemplateParts();
        base.OnApplyTemplate();

        passwordHost = GetTemplateChild(PasswordHostPartName) as Panel;
        revealedInput = GetTemplateChild(RevealedInputPartName) as TextBox;
        visibilityButton = GetTemplateChild(VisibilityButtonPartName) as Button;
        passwordHost?.Children.Add(passwordInput);

        if (revealedInput is not null)
        {
            // 明文输入禁用撤销历史，隐藏后不能经撤销恢复先前文本。
            revealedInput.IsUndoEnabled = false;
            revealedInput.TextChanged += OnRevealedInputChanged;
        }

        if (visibilityButton is not null)
        {
            visibilityButton.Click += OnVisibilityClick;
        }
    }

    protected override void OnTemplateChanged(ControlTemplate oldTemplate, ControlTemplate newTemplate)
    {
        // 模板可被清空，这种情况下 WPF 不会再次调用 OnApplyTemplate。
        DetachTemplateParts();
        base.OnTemplateChanged(oldTemplate, newTemplate);
    }

    private void DetachTemplateParts()
    {
        if (visibilityButton is not null)
        {
            visibilityButton.Click -= OnVisibilityClick;
        }

        if (revealedInput is not null)
        {
            revealedInput.TextChanged -= OnRevealedInputChanged;
        }

        HidePassword();
        passwordHost?.Children.Remove(passwordInput);
        passwordHost = null;
        revealedInput = null;
        visibilityButton = null;
    }

    private void OnVisibilityClick(object sender, RoutedEventArgs e)
    {
        if (revealedInput is null)
        {
            return;
        }

        if (IsPasswordVisible)
        {
            HidePassword();
            passwordInput.Focus();
            return;
        }

        revealedInput.Text = passwordInput.Password;
        SetValue(IsPasswordVisiblePropertyKey, true);
        revealedInput.Focus();
        revealedInput.CaretIndex = revealedInput.Text.Length;
    }

    private void OnPasswordInputChanged(object sender, RoutedEventArgs e)
    {
        using var secret = passwordInput.SecurePassword;
        SetValue(HasPasswordPropertyKey, secret.Length != 0);

        if (IsPasswordVisible && revealedInput is not null)
        {
            string password = passwordInput.Password;
            if (revealedInput.Text != password)
            {
                revealedInput.Text = password;
            }
        }

        PasswordChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnRevealedInputChanged(object sender, TextChangedEventArgs e)
    {
        if (IsPasswordVisible && revealedInput is not null && revealedInput.Text != passwordInput.Password)
        {
            passwordInput.Password = revealedInput.Text;
        }
    }

    private void OnControlUnloaded(object sender, RoutedEventArgs e)
    {
        HidePassword();
    }

    private void HidePassword()
    {
        // 先关闭明文状态，再清空明文编辑器，以免把清空动作写回密码。
        SetValue(IsPasswordVisiblePropertyKey, false);
        revealedInput?.Clear();
    }
}
