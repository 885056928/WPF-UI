using System;
using System.Globalization;
using System.Resources;
using WpfControls.Controls;

namespace WpfControls.Demo;

internal enum DemoPage
{
    Input,
    Buttons,
    Dates,
    Upload,
    RollingNumber,
    Gauge
}

internal sealed record DemoControlEntry(
    string CategoryKey, string TitleKey, Type ControlType, DemoPage Page, string? SectionName = null)
{
    public string TypeName => ControlType.Name;

    public bool Matches(string query)
    {
        return TypeName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
               MatchesLanguage(query, CultureInfo.GetCultureInfo("zh-CN")) ||
               MatchesLanguage(query, CultureInfo.GetCultureInfo("en-US"));
    }

    private bool MatchesLanguage(string query, CultureInfo culture)
    {
        return DemoCatalog.GetText(TitleKey, culture).Contains(query, StringComparison.OrdinalIgnoreCase) ||
               DemoCatalog.GetText(CategoryKey, culture).Contains(query, StringComparison.OrdinalIgnoreCase);
    }
}

internal static class DemoCatalog
{
    internal static readonly ResourceManager Strings = new(
        "WpfControls.Demo.Localization.DemoStrings", typeof(DemoCatalog).Assembly);

    internal static DemoControlEntry[] Entries { get; } =
    [
        new("DemoInputPage", "DemoFloatingGroup", typeof(FloatingLabelTextBox), DemoPage.Input, "FloatingSection"),
        new("DemoInputPage", "DemoPasswordGroup", typeof(FloatingLabelPasswordBox), DemoPage.Input, "PasswordSection"),
        new("DemoInputPage", "DemoSearchGroup", typeof(SearchBox), DemoPage.Input, "SearchSection"),
        new("DemoInputPage", "DemoSliderGroup", typeof(AnimatedSlider), DemoPage.Input, "SliderSection"),
        new("DemoButtonsPage", "DemoElasticSwitchGroup", typeof(ElasticSwitch), DemoPage.Buttons, "SwitchSection"),
        new("DemoButtonsPage", "DemoSpringGroup", typeof(SpringButton), DemoPage.Buttons, "SpringSection"),
        new("DemoButtonsPage", "DemoRippleGroup", typeof(RippleButton), DemoPage.Buttons, "RippleSection"),
        new("DemoButtonsPage", "DemoCheckBoxGroup", typeof(AnimatedCheckBox), DemoPage.Buttons, "CheckBoxSection"),
        new("DemoDatePage", "DemoDateRange", typeof(DateRangePicker), DemoPage.Dates, "RangeSection"),
        new("DemoDatePage", "DemoDateTime", typeof(DateTimePicker), DemoPage.Dates, "DateTimeSection"),
        new("DemoUploadCategory", "DemoUploadPage", typeof(FileUpload), DemoPage.Upload),
        new("DemoDisplayCategory", "DemoRollingNumberPage", typeof(RollingNumberLabel), DemoPage.RollingNumber),
        new("DemoDisplayCategory", "DemoGaugePage", typeof(Gauge), DemoPage.Gauge)
    ];

    internal static string GetText(string key, CultureInfo culture) => Strings.GetString(key, culture) ?? key;
}
