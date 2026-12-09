using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace WpfControls.Controls;

/// <summary>
/// 提供日历选择器共用的弹出、收起和键盘焦点行为。
/// </summary>
[TemplatePart(Name = CalendarPartName, Type = typeof(Calendar))]
[TemplatePart(Name = PopupPartName, Type = typeof(Popup))]
[TemplatePart(Name = TriggerPartName, Type = typeof(ButtonBase))]
public abstract class CalendarPickerBase : Control
{
    protected CalendarPickerBase()
    {
        Unloaded += OnPickerUnloaded;
    }

    private const string CalendarPartName = "PART_Calendar";
    private const string PopupPartName = "PART_Popup";
    private const string TriggerPartName = "PART_Trigger";

    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
        nameof(IsDropDownOpen), typeof(bool), typeof(CalendarPickerBase),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnDropDownOpenChanged));

    private static readonly DependencyPropertyKey DisplayTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayText), typeof(string), typeof(CalendarPickerBase), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DisplayTextProperty = DisplayTextPropertyKey.DependencyProperty;

    private Popup? popup;
    private ButtonBase? trigger;
    private bool suppressTriggerReopen;

    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    public string DisplayText => (string)GetValue(DisplayTextProperty);

    protected Calendar? CalendarPart { get; private set; }

    public override void OnApplyTemplate()
    {
        CalendarPart?.RemoveHandler(Mouse.PreviewMouseUpEvent, new MouseButtonEventHandler(OnCalendarPreviewMouseUp));
        if (trigger is not null)
        {
            trigger.Click -= OnTriggerClick;
            trigger.MouseLeave -= OnTriggerMouseLeave;
        }

        if (popup is not null)
        {
            popup.Opened -= OnPopupOpened;
            popup.PreviewMouseLeftButtonDown -= OnPopupPreviewMouseDown;
            if (popup.Child is UIElement panel)
            {
                panel.KeyDown -= OnPopupKeyDown;
            }
        }

        base.OnApplyTemplate();

        CalendarPart = GetTemplateChild(CalendarPartName) as Calendar;
        CalendarPart?.AddHandler(Mouse.PreviewMouseUpEvent, new MouseButtonEventHandler(OnCalendarPreviewMouseUp), true);
        popup = GetTemplateChild(PopupPartName) as Popup;
        trigger = GetTemplateChild(TriggerPartName) as ButtonBase;
        suppressTriggerReopen = false;
        if (trigger is not null)
        {
            trigger.Click += OnTriggerClick;
            trigger.MouseLeave += OnTriggerMouseLeave;
        }

        if (popup is not null)
        {
            popup.Opened += OnPopupOpened;
            popup.PreviewMouseLeftButtonDown += OnPopupPreviewMouseDown;
            if (popup.Child is UIElement panel)
            {
                panel.KeyDown += OnPopupKeyDown;
            }
        }
    }

    protected void SetDisplayText(string text)
    {
        SetValue(DisplayTextPropertyKey, text);
    }

    protected void CloseDropDown()
    {
        SetCurrentValue(IsDropDownOpenProperty, false);
        trigger?.Focus();
    }

    protected virtual void OnDropDownOpened()
    {
        CalendarPart?.SetCurrentValue(Calendar.DisplayModeProperty, CalendarMode.Month);
    }

    protected virtual void OnDropDownClosed()
    {
    }

    private static void OnDropDownOpenChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var picker = (CalendarPickerBase)sender;
        if ((bool)e.NewValue)
        {
            picker.OnDropDownOpened();
        }
        else
        {
            picker.OnDropDownClosed();
        }
    }

    private void OnPopupOpened(object? sender, EventArgs e)
    {
        CalendarPart?.Focus();
    }

    private void OnPopupPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        // 弹层会在外部按下鼠标时关闭。若按在触发按钮上，松开时跳过随后的重新打开动作。
        if (popup is { StaysOpen: false } && trigger?.InputHitTest(e.GetPosition(trigger)) is not null)
        {
            suppressTriggerReopen = true;
        }
    }

    private void OnTriggerClick(object sender, RoutedEventArgs e)
    {
        if (suppressTriggerReopen)
        {
            suppressTriggerReopen = false;
            return;
        }

        SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
    }

    private void OnTriggerMouseLeave(object sender, MouseEventArgs e)
    {
        suppressTriggerReopen = false;
    }

    private protected void OnCalendarPreviewMouseUp(object sender, MouseButtonEventArgs e)
    {
        // 等日期按钮处理完鼠标事件再释放剩余捕获，让弹层继续响应其他控件和外部点击。
        if (e.ChangedButton == MouseButton.Left && Mouse.Captured is CalendarItem item &&
            sender is Calendar calendar && calendar.IsAncestorOf(item))
        {
            Dispatcher.InvokeAsync(() =>
            {
                if (Mouse.Captured == item)
                {
                    item.ReleaseMouseCapture();
                }
            }, DispatcherPriority.Input);
        }
    }

    private void OnPopupKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            CloseDropDown();
        }
    }

    private void OnPickerUnloaded(object sender, RoutedEventArgs e)
    {
        SetCurrentValue(IsDropDownOpenProperty, false);
    }
}
