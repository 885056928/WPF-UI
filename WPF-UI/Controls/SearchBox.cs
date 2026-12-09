using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace WpfControls.Controls;

/// <summary>
/// 带浮动标签和可选补全建议的搜索输入框。
/// </summary>
[TemplatePart(Name = PopupPartName, Type = typeof(Popup))]
[TemplatePart(Name = ListPartName, Type = typeof(ListBox))]
[TemplatePart(Name = ClearButtonPartName, Type = typeof(ButtonBase))]
public class SearchBox : FloatingLabelTextBox
{
    static SearchBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(SearchBox), new FrameworkPropertyMetadata(typeof(SearchBox)));
    }

    public SearchBox()
    {
        Unloaded += OnUnloaded;
    }

    private const string PopupPartName = "PART_SuggestionsPopup";
    private const string ListPartName = "PART_SuggestionsList";
    private const string ClearButtonPartName = "PART_ClearButton";

    public static readonly DependencyProperty SuggestionsSourceProperty = DependencyProperty.Register(
        nameof(SuggestionsSource), typeof(IEnumerable<string>), typeof(SearchBox),
        new PropertyMetadata(null, OnSuggestionsSourceChanged));

    private Popup? popup;
    private ListBox? suggestionList;
    private ButtonBase? clearButton;

    /// <summary>
    /// 获取或设置用于匹配输入内容的本地候选词。
    /// </summary>
    public IEnumerable<string>? SuggestionsSource
    {
        get => (IEnumerable<string>?)GetValue(SuggestionsSourceProperty);
        set => SetValue(SuggestionsSourceProperty, value);
    }

    public override void OnApplyTemplate()
    {
        CloseSuggestions();
        if (suggestionList is not null)
        {
            suggestionList.PreviewMouseLeftButtonUp -= OnSuggestionMouseUp;
        }

        if (clearButton is not null)
        {
            clearButton.Click -= OnClearButtonClick;
        }

        base.OnApplyTemplate();
        popup = GetTemplateChild(PopupPartName) as Popup;
        suggestionList = GetTemplateChild(ListPartName) as ListBox;
        clearButton = GetTemplateChild(ClearButtonPartName) as ButtonBase;
        if (suggestionList is not null)
        {
            suggestionList.PreviewMouseLeftButtonUp += OnSuggestionMouseUp;
        }

        if (clearButton is not null)
        {
            clearButton.Click += OnClearButtonClick;
        }

        RefreshSuggestions();
    }

    protected override void OnTextChanged(TextChangedEventArgs e)
    {
        base.OnTextChanged(e);
        RefreshSuggestions();
    }

    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);
        RefreshSuggestions();
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == IsReadOnlyProperty || e.Property == IsEnabledProperty)
        {
            RefreshSuggestions();
        }
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled || Keyboard.Modifiers != ModifierKeys.None || suggestionList is not { } list)
        {
            return;
        }

        if (e.Key is Key.Down or Key.Up)
        {
            if (popup?.IsOpen != true)
            {
                RefreshSuggestions();
            }

            if (popup?.IsOpen == true && list.Items.Count > 0)
            {
                MoveSelection(list, e.Key);
                e.Handled = true;
            }

            return;
        }

        if (popup?.IsOpen != true)
        {
            return;
        }

        if (e.Key == Key.Enter && list.SelectedItem is string suggestion)
        {
            AcceptSuggestion(suggestion);
            e.Handled = true;
        }
        else if (e.Key is Key.Escape or Key.Enter)
        {
            CloseSuggestions();
            e.Handled = e.Key == Key.Escape;
        }
    }

    private static void OnSuggestionsSourceChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var searchBox = (SearchBox)sender;
        if (e.OldValue is INotifyCollectionChanged oldSource)
        {
            CollectionChangedEventManager.RemoveHandler(oldSource, searchBox.OnCandidatesChanged);
        }

        if (e.NewValue is INotifyCollectionChanged newSource)
        {
            CollectionChangedEventManager.AddHandler(newSource, searchBox.OnCandidatesChanged);
        }

        searchBox.RefreshSuggestions();
    }

    private void OnCandidatesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RefreshSuggestions();
    }

    private void RefreshSuggestions()
    {
        if (popup is null || suggestionList is null)
        {
            return;
        }

        string query = Text.Trim();
        if (!IsLoaded || !IsKeyboardFocusWithin || !IsEnabled || IsReadOnly || query.Length == 0 ||
            SuggestionsSource is not { } source)
        {
            CloseSuggestions();
            return;
        }

        var matches = source.Where(candidate => !string.IsNullOrWhiteSpace(candidate) &&
                candidate.Contains(query, StringComparison.CurrentCultureIgnoreCase))
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        suggestionList.SetCurrentValue(ItemsControl.ItemsSourceProperty, matches);
        suggestionList.SetCurrentValue(Selector.SelectedIndexProperty, -1);
        popup.SetCurrentValue(Popup.IsOpenProperty, matches.Count > 0);
    }

    private static void MoveSelection(ListBox list, Key key)
    {
        // 列表只更新高亮和滚动位置，键盘焦点始终留在输入框。
        int index = list.SelectedIndex;
        if (key == Key.Down)
        {
            index = (index + 1) % list.Items.Count;
        }
        else
        {
            index = index <= 0 ? list.Items.Count - 1 : index - 1;
        }

        list.SetCurrentValue(Selector.SelectedIndexProperty, index);
        list.ScrollIntoView(list.Items[index]);
    }

    private void OnSuggestionMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (popup?.IsOpen == true && !IsReadOnly && e.OriginalSource is DependencyObject source &&
            ItemsControl.ContainerFromElement(suggestionList, source) is ListBoxItem { Content: string suggestion })
        {
            AcceptSuggestion(suggestion);
            e.Handled = true;
        }
    }

    private void AcceptSuggestion(string suggestion)
    {
        // 使用当前值写入补全文本，保留调用方原有的 Text 绑定。
        SetCurrentValue(TextProperty, suggestion);
        Select(Text.Length, 0);
        CloseSuggestions();
    }

    private void OnClearButtonClick(object sender, RoutedEventArgs e)
    {
        if (!IsEnabled || IsReadOnly)
        {
            return;
        }

        // 清空后保留 Text 绑定，将焦点留给下一次输入。
        SetCurrentValue(TextProperty, string.Empty);
        CloseSuggestions();
        Focus();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        CloseSuggestions();
    }

    private void CloseSuggestions()
    {
        popup?.SetCurrentValue(Popup.IsOpenProperty, false);
    }
}
