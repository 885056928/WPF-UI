using System;
using System.Windows;

namespace WpfControls.Theming;

public enum WpfUiTheme
{
    Light,
    IndustrialDark,
    Night
}

/// <summary>
/// 为所在的应用或窗口提供可切换的控件配色及原生 WPF 控件样式。
/// </summary>
public sealed class WpfUiThemeDictionary : ResourceDictionary
{
    public WpfUiThemeDictionary()
    {
        Theme = WpfUiTheme.Light;
    }

    private ResourceDictionary? activeResources;
    private WpfUiTheme theme;

    public WpfUiTheme Theme
    {
        get => theme;
        set
        {
            if (activeResources is not null && theme == value)
            {
                return;
            }

            (string fluentFile, string paletteFile) = value switch
            {
                WpfUiTheme.Light => ("Fluent.Light.xaml", "Light.xaml"),
                WpfUiTheme.IndustrialDark => ("Fluent.Dark.xaml", "IndustrialDark.xaml"),
                WpfUiTheme.Night => ("Fluent.Dark.xaml", "Night.xaml"),
                _ => throw new ArgumentOutOfRangeException(nameof(value))
            };

            // 先读完本次主题的资源，再整组替换，界面不会用到只加载了一半的配色。
            var replacement = new ResourceDictionary
            {
                MergedDictionaries =
                {
                    new ResourceDictionary
                    {
                        Source = new Uri($"/PresentationFramework.Fluent;component/Themes/{fluentFile}", UriKind.Relative)
                    },
                    new ResourceDictionary
                    {
                        Source = new Uri($"/WPF-UI;component/Themes/Palettes/{paletteFile}", UriKind.Relative)
                    }
                }
            };

            if (activeResources is null)
            {
                MergedDictionaries.Add(replacement);
            }
            else
            {
                MergedDictionaries[MergedDictionaries.IndexOf(activeResources)] = replacement;
            }

            activeResources = replacement;
            theme = value;
        }
    }
}
