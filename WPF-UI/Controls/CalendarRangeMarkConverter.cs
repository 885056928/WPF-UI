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

internal sealed class CalendarRangeMarkConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values[0] is not DateTime date || values[3] is not DayOfWeek firstDayOfWeek)
        {
            return CalendarRangeMark.None;
        }

        DateRange? activeRange = values[1] is DateTime start
            ? new DateRange(start, values[4] as DateTime? ?? start)
            : values[2] as DateRange?;

        if (activeRange is not DateRange range || date.Date < range.StartDate || date.Date > range.EndDate)
        {
            return CalendarRangeMark.None;
        }

        // 范围跨越一周时，在每行左右两端收圆角，不逐日创建选中记录。
        DayOfWeek lastDayOfWeek = (DayOfWeek)(((int)firstDayOfWeek + 6) % 7);
        bool startsBand = date.Date == range.StartDate || date.DayOfWeek == firstDayOfWeek;
        bool endsBand = date.Date == range.EndDate || date.DayOfWeek == lastDayOfWeek;

        if (startsBand)
        {
            return endsBand ? CalendarRangeMark.Single : CalendarRangeMark.Start;
        }

        return endsBand ? CalendarRangeMark.End : CalendarRangeMark.Middle;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
