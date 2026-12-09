using System;
using System.Collections;
using System.Globalization;
using System.Resources;
using System.Windows;
using System.Windows.Markup;

namespace WpfControls.Localization;

public enum WpfUiLanguage
{
    SimplifiedChinese,
    English
}

/// <summary>
/// 为所在的窗口或应用提供可即时切换的本地化文案。
/// </summary>
public sealed class WpfUiLanguageDictionary : ResourceDictionary
{
    public WpfUiLanguageDictionary() : this(null)
    {
    }

    public WpfUiLanguageDictionary(ResourceManager? applicationStrings)
    {
        this.applicationStrings = applicationStrings;
        Language = WpfUiLanguage.SimplifiedChinese;
    }

    public static ComponentResourceKey LanguageKey { get; } = CreateKey(nameof(LanguageKey));

    internal static readonly CultureInfo DefaultCulture = CultureInfo.GetCultureInfo("zh-CN");
    internal static readonly XmlLanguage DefaultLanguage = XmlLanguage.GetLanguage(DefaultCulture.Name);

    private static readonly ResourceManager ControlStrings = new(
        "WpfControls.Localization.ControlStrings", typeof(WpfUiLanguageDictionary).Assembly);

    private readonly ResourceManager? applicationStrings;
    private ResourceDictionary? activeResources;
    private WpfUiLanguage language;

    public WpfUiLanguage Language
    {
        get => language;
        set
        {
            if (activeResources is not null && language == value)
            {
                return;
            }

            CultureInfo culture = value switch
            {
                WpfUiLanguage.SimplifiedChinese => DefaultCulture,
                WpfUiLanguage.English => CultureInfo.GetCultureInfo("en-US"),
                _ => throw new ArgumentOutOfRangeException(nameof(value))
            };

            var resources = new ResourceDictionary();
            AddStrings(resources, ControlStrings, culture);
            if (applicationStrings is not null)
            {
                AddStrings(resources, applicationStrings, culture);
            }

            resources[LanguageKey] = XmlLanguage.GetLanguage(culture.Name);
            if (activeResources is null)
            {
                MergedDictionaries.Add(resources);
            }
            else
            {
                MergedDictionaries[MergedDictionaries.IndexOf(activeResources)] = resources;
            }

            activeResources = resources;
            language = value;
        }
    }

    internal static ComponentResourceKey CreateKey(string key) => new(typeof(WpfUiLanguageDictionary), key);

    internal static string GetText(string key, CultureInfo culture) =>
        ControlStrings.GetString(key, culture) ?? throw new InvalidOperationException($"Missing localization resource: {key}");

    internal static string FormatText(string key, CultureInfo culture, params object[] values) =>
        string.Format(culture, GetText(key, culture), values);

    private static void AddStrings(ResourceDictionary destination, ResourceManager manager, CultureInfo culture)
    {
        // 逐条读取支持 ResourceManager 的缺项回退，补翻译时无需同步复制完整资源文件。
        ResourceSet? entries = manager.GetResourceSet(CultureInfo.InvariantCulture, true, true);
        if (entries is null)
        {
            return;
        }

        foreach (DictionaryEntry entry in entries)
        {
            if (entry.Key is string key && entry.Value is string fallback)
            {
                destination[CreateKey(key)] = manager.GetString(key, culture) ?? fallback;
            }
        }
    }
}
