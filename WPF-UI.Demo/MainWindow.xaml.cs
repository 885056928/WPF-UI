using System.Resources;
using System.Windows;
using WpfControls.Demo.ViewModels;
using WpfControls.Localization;
using WpfControls.Theming;

namespace WpfControls.Demo;

public partial class MainWindow : Window
{
    public MainWindow() : this(DemoSettings.FilePath)
    {
    }

    internal MainWindow(string settingsPath)
    {
        DemoSettings settings = DemoSettings.Load(settingsPath);
        InitializeComponent();
        var themeResources = new WpfUiThemeDictionary { Theme = settings.Theme };
        var languageResources = new WpfUiLanguageDictionary(new ResourceManager(
            "WpfControls.Demo.Localization.DemoStrings", typeof(MainWindow).Assembly)) { Language = settings.Language };
        Resources.MergedDictionaries.Add(themeResources);
        Resources.MergedDictionaries.Add(languageResources);
        DataContext = new MainWindowViewModel(themeResources, languageResources, settingsPath);
    }
}
