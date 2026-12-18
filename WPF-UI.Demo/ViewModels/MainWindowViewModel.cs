using System.ComponentModel;
using System.Windows.Data;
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
        Controls = new ListCollectionView(DemoCatalog.CreateEntries());
        Controls.GroupDescriptions.Add(new PropertyGroupDescription(nameof(DemoControlEntry.CategoryKey)));
        Controls.Filter = MatchesSearch;
    }

    private readonly WpfUiThemeDictionary themeResources;
    private readonly WpfUiLanguageDictionary languageResources;
    private readonly string settingsPath;
    private string searchText = string.Empty;

    #region 属性

    public ICollectionView Controls { get; }

    public string SearchText
    {
        get => searchText;
        set
        {
            searchText = value.Trim();
            Controls.Refresh();
        }
    }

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

    private bool MatchesSearch(object item) =>
        searchText.Length == 0 || ((DemoControlEntry)item).Matches(searchText);

    private void SaveSettings()
    {
        new DemoSettings(themeResources.Theme, languageResources.Language).Save(settingsPath);
    }

    #endregion
}
