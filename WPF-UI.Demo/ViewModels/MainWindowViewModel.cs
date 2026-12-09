using WpfControls.Localization;
using WpfControls.Theming;

namespace WpfControls.Demo.ViewModels;

internal sealed class MainWindowViewModel
{
    public MainWindowViewModel(
        WpfUiThemeDictionary themeResources,
        WpfUiLanguageDictionary languageResources,
        string settingsPath)
    {
        this.themeResources = themeResources;
        this.languageResources = languageResources;
        this.settingsPath = settingsPath;
    }

    private readonly WpfUiThemeDictionary themeResources;
    private readonly WpfUiLanguageDictionary languageResources;
    private readonly string settingsPath;

    #region 属性

    public WpfUiTheme SelectedTheme
    {
        get => themeResources.Theme;
        set
        {
            if (themeResources.Theme != value)
            {
                themeResources.Theme = value;
                SaveSettings();
            }
        }
    }

    public WpfUiLanguage SelectedLanguage
    {
        get => languageResources.Language;
        set
        {
            if (languageResources.Language != value)
            {
                languageResources.Language = value;
                SaveSettings();
            }
        }
    }

    #endregion

    #region 方法

    private void SaveSettings()
    {
        new DemoSettings(themeResources.Theme, languageResources.Language).Save(settingsPath);
    }

    #endregion
}
