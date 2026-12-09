using System.Windows;

namespace WpfControls.Localization;

/// <summary>
/// 在 XAML 中将文本属性绑定到当前语言字典中的资源。
/// </summary>
public sealed class LocalizedTextExtension : DynamicResourceExtension
{
    public LocalizedTextExtension(string key) : base(WpfUiLanguageDictionary.CreateKey(key))
    {
    }
}
