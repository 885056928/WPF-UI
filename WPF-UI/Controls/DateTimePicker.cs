using System;
using CultureInfo = System.Globalization.CultureInfo;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using WpfControls.Localization;

namespace WpfControls.Controls;

/// <summary>
/// 通过日历与时、分、秒的选项确认本地日期时间。
/// </summary>
[TemplatePart(Name = HourPartName, Type = typeof(ComboBox))]
[TemplatePart(Name = MinutePartName, Type = typeof(ComboBox))]
[TemplatePart(Name = SecondPartName, Type = typeof(ComboBox))]
[TemplatePart(Name = ConfirmPartName, Type = typeof(Button))]
[TemplatePart(Name = CancelPartName, Type = typeof(Button))]
public class DateTimePicker : CalendarPickerBase
{
    static DateTimePicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DateTimePicker), new FrameworkPropertyMetadata(typeof(DateTimePicker)));
        LanguageProperty.OverrideMetadata(typeof(DateTimePicker), new FrameworkPropertyMetadata(
            WpfUiLanguageDictionary.DefaultLanguage, static (sender, _) => ((DateTimePicker)sender).UpdateDisplayText()));
    }

    public DateTimePicker()
    {
        UpdateDisplayText();
    }

    private const string HourPartName = "PART_Hour";
    private const string MinutePartName = "PART_Minute";
    private const string SecondPartName = "PART_Second";
    private const string ConfirmPartName = "PART_Confirm";
    private const string CancelPartName = "PART_Cancel";

    private static readonly string[] HourOptions = CreateTimeOptions(24);
    private static readonly string[] MinuteSecondOptions = CreateTimeOptions(60);

    public static readonly DependencyProperty SelectedDateTimeProperty = DependencyProperty.Register(
        nameof(SelectedDateTime), typeof(DateTime?), typeof(DateTimePicker),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            static (sender, _) => ((DateTimePicker)sender).UpdateDisplayText()));

    private ComboBox? hour;
    private ComboBox? minute;
    private ComboBox? second;
    private Button? confirm;
    private Button? cancel;

    public DateTime? SelectedDateTime
    {
        get => (DateTime?)GetValue(SelectedDateTimeProperty);
        set => SetValue(SelectedDateTimeProperty, value);
    }

    public override void OnApplyTemplate()
    {
        if (confirm is not null)
        {
            confirm.Click -= OnConfirmClick;
        }

        if (cancel is not null)
        {
            cancel.Click -= OnCancelClick;
        }

        base.OnApplyTemplate();

        hour = GetTemplateChild(HourPartName) as ComboBox;
        minute = GetTemplateChild(MinutePartName) as ComboBox;
        second = GetTemplateChild(SecondPartName) as ComboBox;
        confirm = GetTemplateChild(ConfirmPartName) as Button;
        cancel = GetTemplateChild(CancelPartName) as Button;

        hour?.SetCurrentValue(ItemsControl.ItemsSourceProperty, HourOptions);
        minute?.SetCurrentValue(ItemsControl.ItemsSourceProperty, MinuteSecondOptions);
        second?.SetCurrentValue(ItemsControl.ItemsSourceProperty, MinuteSecondOptions);
        if (confirm is not null)
        {
            confirm.Click += OnConfirmClick;
        }

        if (cancel is not null)
        {
            cancel.Click += OnCancelClick;
        }

        if (IsDropDownOpen)
        {
            OnDropDownOpened();
        }
    }

    protected override void OnDropDownOpened()
    {
        base.OnDropDownOpened();

        // 每次打开都从已确认值开始，关闭弹层会丢弃未确认的修改。
        DateTime initial = SelectedDateTime ?? DateTime.Now;
        CalendarPart?.SetCurrentValue(Calendar.DisplayDateProperty, initial.Date);
        CalendarPart?.SetCurrentValue(Calendar.SelectedDateProperty, (DateTime?)initial.Date);
        hour?.SetCurrentValue(Selector.SelectedIndexProperty, initial.Hour);
        minute?.SetCurrentValue(Selector.SelectedIndexProperty, initial.Minute);
        second?.SetCurrentValue(Selector.SelectedIndexProperty, initial.Second);
    }

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        if (CalendarPart?.SelectedDate is not DateTime date
            || hour is not { SelectedIndex: >= 0 and < 24 }
            || minute is not { SelectedIndex: >= 0 and < 60 }
            || second is not { SelectedIndex: >= 0 and < 60 })
        {
            return;
        }

        var selected = new DateTime(date.Year, date.Month, date.Day, hour.SelectedIndex, minute.SelectedIndex, second.SelectedIndex);
        SetCurrentValue(SelectedDateTimeProperty, (DateTime?)selected);
        CloseDropDown();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        CloseDropDown();
    }

    private void UpdateDisplayText()
    {
        SetDisplayText(SelectedDateTime?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) ??
            WpfUiLanguageDictionary.GetText("DateTimePrompt", Language.GetEquivalentCulture()));
    }

    private static string[] CreateTimeOptions(int count)
    {
        return Enumerable.Range(0, count).Select(value => value.ToString("D2", CultureInfo.InvariantCulture)).ToArray();
    }
}
