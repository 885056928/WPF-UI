using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace WpfControls.Controls;

internal sealed class SearchSuggestionTextBlock : TextBlock
{
    static SearchSuggestionTextBlock()
    {
        DataContextProperty.OverrideMetadata(typeof(SearchSuggestionTextBlock),
            new FrameworkPropertyMetadata(OnHighlightInputChanged));
    }

    public static readonly DependencyProperty KeywordProperty = DependencyProperty.Register(
        nameof(Keyword), typeof(string), typeof(SearchSuggestionTextBlock), new PropertyMetadata(string.Empty, OnHighlightInputChanged));

    public static readonly DependencyProperty MatchForegroundProperty = DependencyProperty.Register(
        nameof(MatchForeground), typeof(Brush), typeof(SearchSuggestionTextBlock), new PropertyMetadata(Brushes.DarkGreen, OnHighlightInputChanged));

    public string? Keyword
    {
        get => (string?)GetValue(KeywordProperty);
        set => SetValue(KeywordProperty, value);
    }

    public Brush MatchForeground
    {
        get => (Brush)GetValue(MatchForegroundProperty);
        set => SetValue(MatchForegroundProperty, value);
    }

    private static void OnHighlightInputChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        ((SearchSuggestionTextBlock)sender).UpdateHighlights();
    }

    private void UpdateHighlights()
    {
        Inlines.Clear();
        if (DataContext is not string candidate)
        {
            return;
        }

        string keyword = Keyword?.Trim() ?? string.Empty;
        if (keyword.Length == 0)
        {
            Inlines.Add(new Run(candidate));
            return;
        }

        // 与补全筛选使用相同的文化比较。组合字符的实际命中长度可能与关键词长度不同。
        CompareInfo comparer = CultureInfo.CurrentCulture.CompareInfo;
        int offset = 0;
        while (offset < candidate.Length)
        {
            int index = comparer.IndexOf(candidate.AsSpan(offset), keyword.AsSpan(), CompareOptions.IgnoreCase, out int length);
            if (index < 0 || length == 0)
            {
                break;
            }

            if (index > 0)
            {
                Inlines.Add(new Run(candidate.Substring(offset, index)));
            }

            offset += index;
            Inlines.Add(new Run(candidate.Substring(offset, length))
            {
                Foreground = MatchForeground,
                FontWeight = FontWeights.Bold
            });
            offset += length;
        }

        if (offset < candidate.Length)
        {
            Inlines.Add(new Run(candidate[offset..]));
        }
    }
}
