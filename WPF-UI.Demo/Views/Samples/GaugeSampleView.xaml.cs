using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using WpfControls.Localization;

namespace WpfControls.Demo.Views.Samples;

public partial class GaugeSampleView : UserControl
{
    public GaugeSampleView()
    {
        InitializeComponent();
        XamlCode.Text = XamlExample;
    }

    private const string WikiUrl = "https://github.com/885056928/WPF-UI/wiki/Gauge";
    private const string XamlExample = """
        <UI:Gauge xmlns:UI="clr-namespace:WpfControls.Controls;assembly=WPF-UI"
                  Minimum="0" Maximum="100" Value="68" Unit="%" />
        """;

    private void CopyXamlButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(XamlExample);
            ShowStatus("DemoXamlCopied");
        }
        catch (ExternalException exception)
        {
            Trace.TraceWarning("无法复制仪表盘 XAML。{0}", exception.Message);
            ShowStatus("DemoCopyFailed");
        }
    }

    private void WikiButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            using Process? browser = Process.Start(new ProcessStartInfo(WikiUrl) { UseShellExecute = true });
            ActionStatus.ClearValue(TextBlock.TextProperty);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            Trace.TraceWarning("无法打开仪表盘 Wiki。{0}", exception.Message);
            ShowStatus("DemoWikiFailed");
        }
    }

    private void ShowStatus(string resourceId)
    {
        var key = new ComponentResourceKey(typeof(WpfUiLanguageDictionary), resourceId);
        ActionStatus.SetResourceReference(TextBlock.TextProperty, key);
        // 文本状态原地更新，主动通知辅助技术操作结果。
        UIElementAutomationPeer.FromElement(ActionStatus)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }
}
