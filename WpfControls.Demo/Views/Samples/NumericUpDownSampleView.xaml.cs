using System.Globalization;
using System.Windows.Controls;
using System.Windows.Markup;

namespace WpfControls.Demo.Views.Samples;

public partial class NumericUpDownSampleView : UserControl
{
    public NumericUpDownSampleView()
    {
        InitializeComponent();
        Language = XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag);
    }
}
