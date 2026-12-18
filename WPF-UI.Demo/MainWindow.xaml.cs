using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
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
        var languageResources = new WpfUiLanguageDictionary(DemoCatalog.Strings) { Language = settings.Language };
        Resources.MergedDictionaries.Add(themeResources);
        Resources.MergedDictionaries.Add(languageResources);
        DataContext = new MainWindowViewModel(themeResources, languageResources, settingsPath);
        CatalogMenu.SelectedIndex = 0;
        ((INotifyCollectionChanged)CatalogMenu.Items).CollectionChanged += CatalogItems_CollectionChanged;
    }

    private DemoControlEntry? activeEntry;

    private void ControlSearch_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || !CatalogMenu.HasItems)
        {
            return;
        }

        object firstMatch = CatalogMenu.Items[0];
        if (ReferenceEquals(CatalogMenu.SelectedItem, firstMatch))
        {
            LocateSection((DemoControlEntry)firstMatch);
        }
        else
        {
            CatalogMenu.SelectedItem = firstMatch;
        }
        CatalogMenu.ScrollIntoView(firstMatch);
        CatalogMenu.UpdateLayout();
        if (CatalogMenu.ItemContainerGenerator.ContainerFromItem(firstMatch) is ListBoxItem item)
        {
            item.Focus();
        }

        e.Handled = true;
    }

    private void CatalogItem_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // 手动滚动分组页后，再点当前菜单项也能回到对应示例。
        if (sender is ListBoxItem { IsSelected: true, Content: DemoControlEntry entry })
        {
            LocateSection(entry);
        }
    }

    private void CatalogMenu_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // 筛选可能清除列表选中项，保留已经打开的演示和当前交互状态。
        if (e.OriginalSource != CatalogMenu || CatalogMenu.SelectedItem is not DemoControlEntry entry ||
            ReferenceEquals(activeEntry, entry))
        {
            return;
        }

        activeEntry = entry;
        CatalogContent.Content = CatalogContent.FindResource(entry.Page);
        LocateSection(entry);
    }

    private void LocateSection(DemoControlEntry entry)
    {
        if (entry.SectionName is not { } sectionName ||
            CatalogContent.Content is not UserControl { Content: ScrollViewer viewer } page ||
            page.FindName(sectionName) is not FrameworkElement section)
        {
            return;
        }

        // 布局完成后将本组标题对齐到内容区顶部，避免较长的代码块把预览挤出视口。
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (ReferenceEquals(CatalogMenu.SelectedItem, entry) && viewer.Content is FrameworkElement content)
            {
                viewer.ScrollToVerticalOffset(section.TranslatePoint(new Point(), content).Y);
            }
        });
    }

    private void CatalogItems_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // 清空筛选时恢复当前示例的高亮，等列表先处理完自己的选择变更。
        Dispatcher.BeginInvoke(DispatcherPriority.DataBind, () =>
        {
            if (CatalogMenu.SelectedItem is null && activeEntry is { } entry && CatalogMenu.Items.Contains(entry))
            {
                CatalogMenu.SelectedItem = entry;
            }
        });
    }
}
