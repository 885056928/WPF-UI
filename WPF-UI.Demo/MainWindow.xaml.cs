using System.Resources;
using System.Windows;
using WpfControls.Demo.ViewModels;
using WpfControls.Localization;
using WpfControls.Theming;

namespace WpfControls.Demo;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var themeResources = new WpfUiThemeDictionary();
        var languageResources = new WpfUiLanguageDictionary(new ResourceManager(
            "WpfControls.Demo.Localization.DemoStrings", typeof(MainWindow).Assembly));
        Resources.MergedDictionaries.Add(themeResources);
        Resources.MergedDictionaries.Add(languageResources);
        DataContext = new MainWindowViewModel(themeResources, languageResources);
    }
}
