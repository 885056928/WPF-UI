using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using WpfControls.Localization;

namespace WpfControls.Demo.Views.Samples;

public partial class SampleSection : UserControl
{
    public SampleSection()
    {
        InitializeComponent();
    }

    private DemoControlEntry? entry;

    public Type ControlType
    {
        get => entry!.ControlType;
        set
        {
            // 标题、示例和 Wiki 路径共用目录中的控件标识。
            entry = DemoCatalog.Entries.Single(item => item.ControlType == value);
            SetLocalizedText(SectionTitle, entry.TitleKey);
            TypeName.Text = entry.TypeName;
            UpdateExample();
        }
    }

    public DataTemplate Preview
    {
        get => PreviewHost.ContentTemplate;
        set => PreviewHost.ContentTemplate = value;
    }

    public string HintKey
    {
        set
        {
            SetLocalizedText(BindingHint, value);
            BindingHint.Visibility = Visibility.Visible;
        }
    }

    internal string WikiUrl => $"https://github.com/885056928/WPF-UI/wiki/{ControlType.Name}";

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == LanguageProperty && entry is not null)
        {
            UpdateExample();
        }
    }

    private void UpdateExample()
    {
        // 使用固定示例，避免把预览中输入的密码、文件路径等写入剪贴板。
        XamlCode.Text = SampleXaml.Create(ControlType.Name, Language.GetSpecificCulture());
        ActionStatus.Visibility = Visibility.Collapsed;
    }

    private void CopyXamlButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(XamlCode.Text);
            ShowStatus("DemoXamlCopied");
        }
        catch (ExternalException exception)
        {
            Trace.TraceWarning("无法复制 {0} 的 XAML。{1}", ControlType.Name, exception.Message);
            ShowStatus("DemoCopyFailed");
        }
    }

    private void WikiButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            using Process? browser = Process.Start(new ProcessStartInfo(WikiUrl) { UseShellExecute = true });
            ActionStatus.Visibility = Visibility.Collapsed;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            Trace.TraceWarning("无法打开 {0} 的 Wiki。{1}", ControlType.Name, exception.Message);
            ShowStatus("DemoWikiFailed");
        }
    }

    private static void SetLocalizedText(TextBlock target, string resourceId)
    {
        var key = new ComponentResourceKey(typeof(WpfUiLanguageDictionary), resourceId);
        target.SetResourceReference(TextBlock.TextProperty, key);
    }

    private void ShowStatus(string resourceId)
    {
        SetLocalizedText(ActionStatus, resourceId);
        ActionStatus.Visibility = Visibility.Visible;
        // 文本状态原地更新，主动通知辅助技术操作结果。
        UIElementAutomationPeer.FromElement(ActionStatus)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }
}
