using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using WpfControls.Localization;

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
[TemplatePart(Name = NextCalendarPartName, Type = typeof(Calendar))]
public class DateRangePicker : CalendarPickerBase
{
    static DateRangePicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DateRangePicker), new FrameworkPropertyMetadata(typeof(DateRangePicker)));
        LanguageProperty.OverrideMetadata(typeof(DateRangePicker), new FrameworkPropertyMetadata(
            WpfUiLanguageDictionary.DefaultLanguage, static (sender, _) => ((DateRangePicker)sender).UpdateDisplayText()));
    }

    public DateRangePicker()
    {
        UpdateDisplayText();
    }

    private const string NextCalendarPartName = "PART_NextCalendar";
    private static readonly DateTime LastPairedStartMonth = new(9999, 11, 1);

    private Calendar? nextCalendar;
    private bool updatingMonths;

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
            DetachCalendar(CalendarPart);
        }

        if (nextCalendar is not null)
        {
            DetachCalendar(nextCalendar);
            nextCalendar.RemoveHandler(Mouse.PreviewMouseUpEvent, new MouseButtonEventHandler(OnCalendarPreviewMouseUp));
        }

        base.OnApplyTemplate();
        nextCalendar = GetTemplateChild(NextCalendarPartName) as Calendar;
        ClearValue(PreviewEndDatePropertyKey);

        if (CalendarPart is not null)
        {
            AttachCalendar(CalendarPart);
        }

        if (nextCalendar is not null)
        {
            AttachCalendar(nextCalendar);
            nextCalendar.AddHandler(Mouse.PreviewMouseUpEvent, new MouseButtonEventHandler(OnCalendarPreviewMouseUp), true);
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
        if (nextCalendar is null)
        {
            calendar.SetCurrentValue(Calendar.DisplayDateProperty, date);
            SetCalendarSelection(calendar, date);
            return;
        }

        nextCalendar.SetCurrentValue(Calendar.DisplayModeProperty, CalendarMode.Month);
        UpdateMonthNavigation(calendar);
        UpdateMonthNavigation(nextCalendar);
        ShowMonthPair(date);
        SetCalendarSelection(nextCalendar, ShowsMonth(nextCalendar, date) ? date : nextCalendar.DisplayDate);
        SetCalendarSelection(calendar, ShowsMonth(calendar, date) ? date : calendar.DisplayDate);
    }

    protected override void OnDropDownClosed()
    {
        base.OnDropDownClosed();
        SetValue(PendingStartDatePropertyKey, null);
        ClearValue(PreviewEndDatePropertyKey);
    }

    private void AttachCalendar(Calendar calendar)
    {
        // 按明确的日期激活处理，方向键移动焦点不会误选范围终点。
        calendar.PreviewMouseLeftButtonUp += OnCalendarMouseUp;
        calendar.PreviewMouseMove += OnCalendarMouseMove;
        calendar.MouseLeave += OnCalendarMouseLeave;
        calendar.DisplayDateChanged += OnCalendarDisplayDateChanged;
        calendar.DisplayModeChanged += OnCalendarDisplayModeChanged;
        calendar.PreviewKeyDown += OnCalendarKeyDown;
        calendar.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnCalendarClick), true);
    }

    private void DetachCalendar(Calendar calendar)
    {
        calendar.PreviewMouseLeftButtonUp -= OnCalendarMouseUp;
        calendar.PreviewMouseMove -= OnCalendarMouseMove;
        calendar.MouseLeave -= OnCalendarMouseLeave;
        calendar.DisplayDateChanged -= OnCalendarDisplayDateChanged;
        calendar.DisplayModeChanged -= OnCalendarDisplayModeChanged;
        calendar.PreviewKeyDown -= OnCalendarKeyDown;
        calendar.RemoveHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnCalendarClick));
    }

    private void OnCalendarMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is Calendar calendar && GetActiveDay(calendar, e.OriginalSource)?.DataContext is DateTime date)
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
        DateTime? date = GetActiveDay((Calendar)sender, e.OriginalSource)?.DataContext as DateTime?;
        if (PreviewEndDate != date)
        {
            SetValue(PreviewEndDatePropertyKey, date);
        }
    }

    private void OnCalendarMouseLeave(object sender, MouseEventArgs e)
    {
        ClearValue(PreviewEndDatePropertyKey);
    }

    private void OnCalendarDisplayDateChanged(object? sender, CalendarDateChangedEventArgs e)
    {
        ClearValue(PreviewEndDatePropertyKey);
        if (!IsDropDownOpen || updatingMonths || e.AddedDate is not DateTime date)
        {
            return;
        }

        DateTime month = FirstDayOfMonth(date);
        DateTime leftMonth = sender == nextCalendar && month > DateTime.MinValue ? month.AddMonths(-1) : month;
        ShowMonthPair(leftMonth);
    }

    private void OnCalendarDisplayModeChanged(object? sender, CalendarModeChangedEventArgs e)
    {
        // 年月视图切换会复用日期单元，丢弃上一个视图的悬停日期。
        ClearValue(PreviewEndDatePropertyKey);
        if (sender is Calendar calendar)
        {
            UpdateMonthNavigation(calendar);
        }
    }

    private void UpdateMonthNavigation(Calendar calendar)
    {
        if (nextCalendar is null || CalendarPart is null)
        {
            return;
        }

        calendar.ApplyTemplate();
        if (calendar.Template?.FindName("PART_CalendarItem", calendar) is not CalendarItem calendarItem)
        {
            return;
        }

        calendarItem.ApplyTemplate();
        string innerButtonName = calendar == CalendarPart ? "PART_NextButton" : "PART_PreviousButton";
        if (calendarItem.Template?.FindName(innerButtonName, calendarItem) is ButtonBase button)
        {
            // 保留内侧按钮的占位，让月份标题居中。年份和年代视图仍使用原生双向导航。
            Visibility visibility = calendar.DisplayMode == CalendarMode.Month ? Visibility.Hidden : Visibility.Visible;
            button.SetCurrentValue(VisibilityProperty, visibility);
        }
    }

    private void ShowMonthPair(DateTime date)
    {
        if (CalendarPart is not { } left || nextCalendar is not { } right)
        {
            return;
        }

        // 到达日期上限时把最后一个月留在右边，保证左右两个月都能显示。
        DateTime leftMonth = FirstDayOfMonth(date);
        if (leftMonth > LastPairedStartMonth)
        {
            leftMonth = LastPairedStartMonth;
        }

        DateTime rightMonth = leftMonth.AddMonths(1);
        updatingMonths = true;
        try
        {
            if (!ShowsMonth(left, leftMonth))
            {
                left.SetCurrentValue(Calendar.DisplayDateProperty, leftMonth);
            }

            if (!ShowsMonth(right, rightMonth))
            {
                right.SetCurrentValue(Calendar.DisplayDateProperty, rightMonth);
            }
        }
        finally
        {
            updatingMonths = false;
        }
    }

    private void OnCalendarKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Space && sender is Calendar calendar &&
            GetActiveDay(calendar, e.OriginalSource)?.DataContext is DateTime date)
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
        if (IsDropDownOpen && sender is Calendar { DisplayMode: CalendarMode.Month, SelectedDate: DateTime date } calendar &&
            e.OriginalSource is CalendarDayButton)
        {
            SelectDay(calendar, date);
            e.Handled = true;
        }
    }

    private CalendarDayButton? GetActiveDay(Calendar calendar, object source)
    {
        if (!IsDropDownOpen || calendar.DisplayMode != CalendarMode.Month)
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
            return;
        }

        SetValue(PendingStartDatePropertyKey, date.Date);
        // 若点的是另一侧已经显示的日期，保留这对月份的位置。
        if (CalendarPart is { } left && ShowsMonth(left, date))
        {
            calendar = left;
        }
        else if (nextCalendar is { } right && ShowsMonth(right, date))
        {
            calendar = right;
        }
        else if (nextCalendar is not null)
        {
            ShowMonthPair(date);
            calendar = ShowsMonth(nextCalendar, date) ? nextCalendar : CalendarPart ?? calendar;
        }
        else if (!ShowsMonth(calendar, date))
        {
            calendar.SetCurrentValue(Calendar.DisplayDateProperty, date);
        }

        SetCalendarSelection(calendar, date);
    }

    private static DateTime FirstDayOfMonth(DateTime date) => new(date.Year, date.Month, 1);

    private static bool ShowsMonth(Calendar calendar, DateTime date) =>
        calendar.DisplayDate.Year == date.Year && calendar.DisplayDate.Month == date.Month;

    private static void SetCalendarSelection(Calendar calendar, DateTime date)
    {
        calendar.SetCurrentValue(Calendar.SelectedDateProperty, calendar.BlackoutDates.Contains(date) ? (DateTime?)null : date);
    }

    private void UpdateDisplayText()
    {
        var culture = Language.GetEquivalentCulture();
        SetDisplayText(SelectedRange is DateRange range
            ? WpfUiLanguageDictionary.FormatText("DateRangeFormat", culture, range.StartDate, range.EndDate)
            : WpfUiLanguageDictionary.GetText("DateRangePrompt", culture));
    }
}
