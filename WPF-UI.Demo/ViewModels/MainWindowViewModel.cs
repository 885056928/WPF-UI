using WpfControls.Localization;
using WpfControls.Theming;

namespace WpfControls.Demo.ViewModels;

internal sealed class MainWindowViewModel
{
    public MainWindowViewModel(WpfUiThemeDictionary themeResources, WpfUiLanguageDictionary languageResources)
    {
        this.themeResources = themeResources;
        this.languageResources = languageResources;
    }

    private readonly WpfUiThemeDictionary themeResources;
    private readonly WpfUiLanguageDictionary languageResources;

    #region 属性

    public WpfUiTheme SelectedTheme
    {
        get => themeResources.Theme;
        set => themeResources.Theme = value;
    }

    public WpfUiLanguage SelectedLanguage
    {
        get => languageResources.Language;
        set => languageResources.Language = value;
    }

    #endregion
}
