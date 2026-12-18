using System;
using System.Globalization;
using System.Security;
using WpfControls.Controls;

namespace WpfControls.Demo.Views.Samples;

internal static class SampleXaml
{
    internal static string Create(string typeName, CultureInfo culture)
    {
        string Text(string key) => SecurityElement.Escape(DemoCatalog.GetText(key, culture))!;

        const string uiNamespace = "clr-namespace:WpfControls.Controls;assembly=WPF-UI";
        string start = $"<UI:{typeName} xmlns:UI=\"{uiNamespace}\"";
        return typeName switch
        {
            nameof(FloatingLabelTextBox) => $"""
                {start}
                    Label="{Text("DemoPhone")}" Text="138 0013 8000" />
                """,
            nameof(FloatingLabelPasswordBox) => $"""
                {start}
                    Label="{Text("DemoPassword")}" />
                """,
            nameof(SearchBox) => $$"""
                {{start}}
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:sys="clr-namespace:System;assembly=mscorlib"
                    Label="{{Text("DemoSearchLabel")}}">
                    <UI:SearchBox.SuggestionsSource>
                        <x:Array Type="{x:Type sys:String}">
                            <sys:String>北京 Beijing</sys:String>
                            <sys:String>南京 Nanjing</sys:String>
                            <sys:String>上海 Shanghai</sys:String>
                        </x:Array>
                    </UI:SearchBox.SuggestionsSource>
                </UI:SearchBox>
                """,
            nameof(AnimatedSlider) => $"""
                {start}
                    Minimum="0" Maximum="100" Value="60"
                    TickFrequency="10" SmallChange="10" LargeChange="10" />
                """,
            nameof(ElasticSwitch) => $"""
                {start}
                    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    IsChecked="False" AutomationProperties.Name="{Text("DemoElasticSwitchGroup")}" />
                """,
            nameof(SpringButton) => $"""
                {start}
                    Content="{Text("DemoSpringGroup")}" MinWidth="132" />
                """,
            nameof(RippleButton) => $"""
                {start}
                    Content="{Text("DemoRippleGroup")}" Width="200" Height="48" />
                """,
            nameof(AnimatedCheckBox) => $"""
                {start}
                    Content="{Text("DemoCheckBoxLabel")}" IsChecked="False" />
                """,
            nameof(DateRangePicker) or nameof(DateTimePicker) => $"{start} />",
            nameof(FileUpload) => $$"""
                {{start}}
                    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    AllowedExtensions=".jpg;.jpeg;.png" MaxFileSizeBytes="10485760"
                    UploadFileAsync="{Binding UploadFileAsync}" />
                """,
            nameof(RollingNumberLabel) => $"""
                {start}
                    DecimalValue="128.50" DecimalPlaces="2" FontSize="42" Width="220" />
                """,
            nameof(Gauge) => $"""
                {start}
                    Minimum="0" Maximum="100" Value="68" Unit="%" />
                """,
            _ => throw new ArgumentOutOfRangeException(nameof(typeName), typeName, "缺少控件示例")
        };
    }
}
