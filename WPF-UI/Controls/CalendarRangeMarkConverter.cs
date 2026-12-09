using System;
using System.Globalization;
using System.Windows.Data;

namespace WpfControls.Controls;

internal enum CalendarRangeMark
{
    None,
    Single,
    Start,
    Middle,
    End
}

internal readonly record struct CalendarRangeCell(CalendarRangeMark Mark, bool IsConfirmedEndpoint);

internal sealed class CalendarRangeMarkConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values[0] is not DateTime date || values[3] is not DayOfWeek firstDayOfWeek)
        {
            return default(CalendarRangeCell);
        }

        DateTime? pendingStart = values[1] as DateTime?;
        DateRange? activeRange = pendingStart is DateTime start
            ? new DateRange(start, values[4] as DateTime? ?? start)
            : values[2] as DateRange?;

        date = date.Date;
        if (activeRange is not DateRange range || date < range.StartDate || date > range.EndDate)
        {
            return default(CalendarRangeCell);
        }

        int month = date.Year * 12 + date.Month;
        int? peerMonth = values[5] is DateTime peerDate ? peerDate.Year * 12 + peerDate.Month : null;
        if (month == peerMonth)
        {
            // 相邻日历会在灰色单元重复列出部分日期，仅在对应月份内着色。
            return default(CalendarRangeCell);
        }

        bool isStart = date == range.StartDate;
        bool isEnd = date == range.EndDate;
        // 范围跨越一周时，在每行左右两端收圆角，不逐日创建选中记录。
        DayOfWeek lastDayOfWeek = (DayOfWeek)(((int)firstDayOfWeek + 6) % 7);
        bool startsBand = isStart || date.DayOfWeek == firstDayOfWeek ||
            (peerMonth == month - 1 && date.Day == 1);
        bool endsBand = isEnd || date.DayOfWeek == lastDayOfWeek ||
            (peerMonth == month + 1 && date.Day == DateTime.DaysInMonth(date.Year, date.Month));

        CalendarRangeMark mark = (startsBand, endsBand) switch
        {
            (true, true) => CalendarRangeMark.Single,
            (true, false) => CalendarRangeMark.Start,
            (false, true) => CalendarRangeMark.End,
            _ => CalendarRangeMark.Middle
        };
        // 周末和月末可以是连接带边界，深色标记只用于已确认的起止日。
        return new CalendarRangeCell(mark, pendingStart is null && (isStart || isEnd));
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
