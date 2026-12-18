using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;

namespace WpfControls.Demo.Localization;

internal sealed class CatalogTextConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        // 目录项以资源键分组，切换语言只更新文本，避免重建菜单或当前演示页。
        return values[0] is string key && values[1] is XmlLanguage language
            ? DemoCatalog.GetText(key, language.GetSpecificCulture())
            : DependencyProperty.UnsetValue;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
