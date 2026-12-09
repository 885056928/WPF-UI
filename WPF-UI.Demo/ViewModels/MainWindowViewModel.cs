using WpfControls.Theming;

namespace WpfControls.Demo.ViewModels;

internal sealed class MainWindowViewModel
{
    public MainWindowViewModel(WpfUiThemeDictionary themeResources)
    {
        this.themeResources = themeResources;
    }

    private readonly WpfUiThemeDictionary themeResources;

    #region 属性

    public WpfUiTheme SelectedTheme
    {
        get => themeResources.Theme;
        set => themeResources.Theme = value;
    }

    #endregion
}
