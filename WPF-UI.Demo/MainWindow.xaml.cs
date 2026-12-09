using System.Windows;
using WpfControls.Demo.ViewModels;
using WpfControls.Theming;

namespace WpfControls.Demo;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var themeResources = new WpfUiThemeDictionary();
        Resources.MergedDictionaries.Add(themeResources);
        DataContext = new MainWindowViewModel(themeResources);
    }
}
