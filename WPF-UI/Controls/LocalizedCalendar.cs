using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace WpfControls.Controls;

internal sealed class LocalizedCalendar : Calendar
{
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        // 原生日历刷新标题和日期时会读取 CalendarItem 的语言，须在继承值传播前先同步它。
        if (e.Property == LanguageProperty && GetTemplateChild("PART_CalendarItem") is CalendarItem item)
        {
            item.SetCurrentValue(LanguageProperty, e.NewValue);
        }

        base.OnPropertyChanged(e);
    }
}
