using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace WpfControls.Controls;

/// <summary>
/// 包含起止日的日期范围，构造时按日期顺序排列。
/// </summary>
public readonly record struct DateRange
{
    public DateRange(DateTime startDate, DateTime endDate)
    {
        StartDate = startDate <= endDate ? startDate.Date : endDate.Date;
        EndDate = startDate <= endDate ? endDate.Date : startDate.Date;
    }

    public DateTime StartDate { get; }

    public DateTime EndDate { get; }

    public override string ToString() => FormattableString.Invariant($"{StartDate:yyyy-MM-dd} 至 {EndDate:yyyy-MM-dd}");
}

/// <summary>
/// 在日历上选取两天，得到包含两个端点的日期范围。
/// </summary>
public class DateRangePicker : CalendarPickerBase
{
    static DateRangePicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DateRangePicker), new FrameworkPropertyMetadata(typeof(DateRangePicker)));
    }

    public DateRangePicker()
    {
        UpdateDisplayText();
    }

    public static readonly DependencyProperty SelectedRangeProperty = DependencyProperty.Register(
        nameof(SelectedRange), typeof(DateRange?), typeof(DateRangePicker),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            static (sender, _) => ((DateRangePicker)sender).UpdateDisplayText()));

    private static readonly DependencyPropertyKey PendingStartDatePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(PendingStartDate), typeof(DateTime?), typeof(DateRangePicker), new PropertyMetadata(null));

    public static readonly DependencyProperty PendingStartDateProperty = PendingStartDatePropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey PreviewEndDatePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(PreviewEndDate), typeof(DateTime?), typeof(DateRangePicker), new PropertyMetadata(null));

    public static readonly DependencyProperty PreviewEndDateProperty = PreviewEndDatePropertyKey.DependencyProperty;

    public DateRange? SelectedRange
    {
        get => (DateRange?)GetValue(SelectedRangeProperty);
        set => SetValue(SelectedRangeProperty, value);
    }

    public DateTime? PendingStartDate => (DateTime?)GetValue(PendingStartDateProperty);

    public DateTime? PreviewEndDate => (DateTime?)GetValue(PreviewEndDateProperty);

    public override void OnApplyTemplate()
    {
        if (CalendarPart is not null)
        {
            CalendarPart.PreviewMouseLeftButtonUp -= OnCalendarMouseUp;
            CalendarPart.PreviewMouseMove -= OnCalendarMouseMove;
            CalendarPart.MouseLeave -= OnCalendarMouseLeave;
            CalendarPart.DisplayDateChanged -= OnCalendarViewChanged;
            CalendarPart.DisplayModeChanged -= OnCalendarViewChanged;
            CalendarPart.PreviewKeyDown -= OnCalendarKeyDown;
            CalendarPart.RemoveHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnCalendarClick));
        }

        base.OnApplyTemplate();
        ClearValue(PreviewEndDatePropertyKey);

        if (CalendarPart is not null)
        {
            // 按明确的日期激活处理，方向键移动焦点不会误选范围终点。
            CalendarPart.PreviewMouseLeftButtonUp += OnCalendarMouseUp;
            CalendarPart.PreviewMouseMove += OnCalendarMouseMove;
            CalendarPart.MouseLeave += OnCalendarMouseLeave;
            CalendarPart.DisplayDateChanged += OnCalendarViewChanged;
            CalendarPart.DisplayModeChanged += OnCalendarViewChanged;
            CalendarPart.PreviewKeyDown += OnCalendarKeyDown;
            CalendarPart.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnCalendarClick), true);
        }

        if (IsDropDownOpen)
        {
            OnDropDownOpened();
        }
    }

    protected override void OnDropDownOpened()
    {
        base.OnDropDownOpened();
        if (CalendarPart is not { } calendar)
        {
            return;
        }

        DateTime date = SelectedRange?.StartDate ?? DateTime.Today;
        calendar.SetCurrentValue(Calendar.DisplayDateProperty, date);
        calendar.SetCurrentValue(Calendar.SelectedDateProperty, calendar.BlackoutDates.Contains(date) ? (DateTime?)null : date);
    }

    protected override void OnDropDownClosed()
    {
        base.OnDropDownClosed();
        SetValue(PendingStartDatePropertyKey, null);
        ClearValue(PreviewEndDatePropertyKey);
    }

    private void OnCalendarMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (CalendarPart is { } calendar && GetActiveDay(e.OriginalSource)?.DataContext is DateTime date)
        {
            SelectDay(calendar, date);
            e.Handled = true;
        }
    }

    private void OnCalendarMouseMove(object sender, MouseEventArgs e)
    {
        if (PendingStartDate is null)
        {
            return;
        }

        // 预览只影响日历底色，第二次明确点选时才更新绑定值。
        DateTime? date = GetActiveDay(e.OriginalSource)?.DataContext as DateTime?;
        if (PreviewEndDate != date)
        {
            SetValue(PreviewEndDatePropertyKey, date);
        }
    }

    private void OnCalendarMouseLeave(object sender, MouseEventArgs e)
    {
        ClearValue(PreviewEndDatePropertyKey);
    }

    private void OnCalendarViewChanged(object? sender, RoutedEventArgs e)
    {
        // 翻月或切换年份视图会复用日期单元，丢弃上一个视图的悬停日期。
        ClearValue(PreviewEndDatePropertyKey);
    }

    private void OnCalendarKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Space && CalendarPart is { } calendar &&
            GetActiveDay(e.OriginalSource)?.DataContext is DateTime date)
        {
            if (!e.IsRepeat)
            {
                SelectDay(calendar, date);
            }

            e.Handled = true;
        }
    }

    private void OnCalendarClick(object sender, RoutedEventArgs e)
    {
        // 自动化触发日期按钮时，原生日历可能已切月并复用了该按钮。
        if (IsDropDownOpen && CalendarPart is { DisplayMode: CalendarMode.Month, SelectedDate: DateTime date } calendar &&
            e.OriginalSource is CalendarDayButton)
        {
            SelectDay(calendar, date);
            e.Handled = true;
        }
    }

    private CalendarDayButton? GetActiveDay(object source)
    {
        if (!IsDropDownOpen || CalendarPart is not { DisplayMode: CalendarMode.Month } calendar)
        {
            return null;
        }

        DependencyObject? element = source as DependencyObject;
        while (element is not null && element != calendar && element is not CalendarDayButton)
        {
            element = element is Visual or Visual3D
                ? VisualTreeHelper.GetParent(element)
                : (element as FrameworkContentElement)?.Parent;
        }

        return element is CalendarDayButton { IsEnabled: true, IsBlackedOut: false } day ? day : null;
    }

    private void SelectDay(Calendar calendar, DateTime date)
    {
        if (PendingStartDate is DateTime start)
        {
            SetCurrentValue(SelectedRangeProperty, new DateRange(start, date));
            CloseDropDown();
        }
        else
        {
            SetValue(PendingStartDatePropertyKey, date.Date);
            calendar.SetCurrentValue(Calendar.SelectedDateProperty, date);
            if (date.Month != calendar.DisplayDate.Month || date.Year != calendar.DisplayDate.Year)
            {
                calendar.SetCurrentValue(Calendar.DisplayDateProperty, date);
            }
        }
    }

    private void UpdateDisplayText()
    {
        SetDisplayText(SelectedRange?.ToString() ?? "请选择日期范围");
    }
}
