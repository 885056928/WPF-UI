using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace WpfControls.Controls;

/// <summary>
/// 数值改变时让数字沿纵向滚动的标签。
/// </summary>
[TemplatePart(Name = DigitsPartName, Type = typeof(StackPanel))]
public class RollingNumberLabel : Control
{
    static RollingNumberLabel()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(RollingNumberLabel), new FrameworkPropertyMetadata(typeof(RollingNumberLabel)));
    }

    private const string DigitsPartName = "PART_Digits";
    private static readonly Duration RollDuration = new(TimeSpan.FromMilliseconds(500));

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(long), typeof(RollingNumberLabel), new FrameworkPropertyMetadata(
            0L, static (sender, _) => ((RollingNumberLabel)sender).UpdateValue(animate: true)));

    public static readonly DependencyProperty DecimalValueProperty = DependencyProperty.Register(
        nameof(DecimalValue), typeof(decimal?), typeof(RollingNumberLabel), new FrameworkPropertyMetadata(
            null, static (sender, _) => ((RollingNumberLabel)sender).UpdateValue(animate: true)));

    public static readonly DependencyProperty DecimalPlacesProperty = DependencyProperty.Register(
        nameof(DecimalPlaces), typeof(int), typeof(RollingNumberLabel), new FrameworkPropertyMetadata(
            0, static (sender, _) => ((RollingNumberLabel)sender).UpdateValue(animate: false)),
        static value => (int)value is >= 0 and <= 28);

    private static readonly DependencyProperty RollProgressProperty = DependencyProperty.Register(
        "RollProgress", typeof(double), typeof(RollingNumberLabel), new PropertyMetadata(
            1d, static (sender, e) => ((RollingNumberLabel)sender).RenderColumns((double)e.NewValue)));

    private readonly List<DigitColumn> columns = [];
    private StackPanel? digitsHost;
    private TextBlock? sign;
    private TextBlock? decimalSeparator;
    private decimal targetValue;
    private string? targetText;
    private int targetDigitCount;

    /// <summary>
    /// 未设置 DecimalValue 时使用的目标整数。
    /// </summary>
    public long Value
    {
        get => (long)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>
    /// 可选的目标小数，清空后使用 Value。
    /// </summary>
    public decimal? DecimalValue
    {
        get => (decimal?)GetValue(DecimalValueProperty);
        set => SetValue(DecimalValueProperty, value);
    }

    /// <summary>
    /// 保留的小数位数，范围为 0 至 28，默认为 0。
    /// </summary>
    public int DecimalPlaces
    {
        get => (int)GetValue(DecimalPlacesProperty);
        set => SetValue(DecimalPlacesProperty, value);
    }

    public override void OnApplyTemplate()
    {
        digitsHost?.Children.Clear();
        base.OnApplyTemplate();
        digitsHost = GetTemplateChild(DigitsPartName) as StackPanel;
        columns.Clear();
        sign = null;
        decimalSeparator = null;
        if (digitsHost is not null)
        {
            sign = new TextBlock();
            decimalSeparator = new TextBlock();
            digitsHost.Children.Add(sign);
            digitsHost.Children.Add(decimalSeparator);
        }

        UpdateValue(animate: false);
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == LanguageProperty)
        {
            UpdateSeparators();
        }
    }

    private void UpdateSeparators()
    {
        if (sign is null || decimalSeparator is null)
        {
            return;
        }

        NumberFormatInfo format = Language.GetSpecificCulture().NumberFormat;
        sign.Text = format.NegativeSign;
        sign.Visibility = targetText is ['-', ..] ? Visibility.Visible : Visibility.Collapsed;
        decimalSeparator.Text = format.NumberDecimalSeparator;
        decimalSeparator.Visibility = DecimalPlaces > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateValue(bool animate)
    {
        if (digitsHost is null || decimalSeparator is null)
        {
            return;
        }

        decimal previousValue = targetValue;
        targetValue = DecimalValue ?? Value;
        int decimalPlaces = DecimalPlaces;
        string number = targetValue.ToString($"F{decimalPlaces}", CultureInfo.InvariantCulture);
        if (animate && number == targetText)
        {
            return;
        }

        targetText = number;
        bool shouldRoll = animate && IsLoaded;
        double currentProgress = (double)GetValue(RollProgressProperty);
        bool hasDecimalPoint = decimalPlaces > 0;
        targetDigitCount = number.Length - (number[0] == '-' ? 1 : 0) - (hasDecimalPoint ? 1 : 0);
        int previousDigitCount = columns.Count;
        UpdateSeparators();

        // 从最低位向左维护数字列，增减整数位时保留原有小数列。
        while (columns.Count < targetDigitCount)
        {
            var column = new DigitColumn();
            columns.Add(column);
            digitsHost.Children.Insert(1, column);
        }

        // 分隔符占独立位置，只在位数配置改变时重新布置，不参与数字滚动。
        int separatorIndex = 1 + columns.Count - decimalPlaces;
        if (digitsHost.Children.IndexOf(decimalSeparator) != separatorIndex)
        {
            digitsHost.Children.Remove(decimalSeparator);
            digitsHost.Children.Insert(separatorIndex, decimalSeparator);
        }

        for (int index = 0; index < columns.Count; index++)
        {
            int offset = hasDecimalPoint && index >= decimalPlaces ? index + 2 : index + 1;
            int digit = index < targetDigitCount ? number[^offset] - '0' : 0;
            bool blankLeadingZero = index >= Math.Min(previousDigitCount, targetDigitCount);
            columns[index].SetTarget(digit, currentProgress, targetValue > previousValue, blankLeadingZero);
        }

        if (shouldRoll)
        {
            var transition = new DoubleAnimation(0, 1, RollDuration)
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            RenderColumns(0);
            BeginAnimation(RollProgressProperty, transition, HandoffBehavior.SnapshotAndReplace);
            return;
        }

        BeginAnimation(RollProgressProperty, null);
        RenderColumns(1);
    }

    private void RenderColumns(double progress)
    {
        if (digitsHost is null)
        {
            return;
        }

        foreach (DigitColumn column in columns)
        {
            column.RenderPosition(progress);
        }

        if (progress == 1d && columns.Count > targetDigitCount)
        {
            // 缩短位数时保留原有列宽，等最高位滚出视口再收起。
            int extraColumns = columns.Count - targetDigitCount;
            digitsHost.Children.RemoveRange(1, extraColumns);
            columns.RemoveRange(targetDigitCount, extraColumns);
        }
    }

    private sealed class DigitColumn : Grid
    {
        private readonly TranslateTransform upperOffset = new();
        private readonly TranslateTransform lowerOffset = new();
        private readonly TextBlock upper;
        private readonly TextBlock lower;
        private double start;
        private double destination;
        private double fraction;
        private bool blankLeadingZero;

        public DigitColumn()
        {
            ClipToBounds = true;
            upper = CreateDigit(upperOffset);
            lower = CreateDigit(lowerOffset);
            Children.Add(upper);
            Children.Add(lower);
            SizeChanged += (_, _) => UpdateOffsets();
        }

        public void SetTarget(int digit, double progress, bool increasing, bool hideLeadingZero)
        {
            start = (GetPosition(progress) % 10 + 10) % 10;
            destination = digit;
            blankLeadingZero = hideLeadingZero;
            if (increasing && destination < start)
            {
                destination += 10;
            }
            else if (!increasing && destination > start)
            {
                destination -= 10;
            }
        }

        public void RenderPosition(double progress)
        {
            // 空白只用于位数过渡，停稳时目标值中的 0 必须正常显示。
            if (progress == 1d)
            {
                blankLeadingZero = false;
            }

            double position = GetPosition(progress);
            int digit = (int)Math.Floor(position);
            fraction = position - digit;
            upper.Text = FormatDigit(digit);
            lower.Text = FormatDigit(digit + 1);
            UpdateOffsets();
        }

        private double GetPosition(double progress) => progress == 1d ? destination : start + (destination - start) * progress;

        private string FormatDigit(int value)
        {
            int digit = (value % 10 + 10) % 10;
            return blankLeadingZero && digit == 0 ? " " : digit.ToString(CultureInfo.InvariantCulture);
        }

        private void UpdateOffsets()
        {
            upperOffset.Y = -fraction * ActualHeight;
            lowerOffset.Y = (1 - fraction) * ActualHeight;
        }

        private static TextBlock CreateDigit(TranslateTransform offset)
        {
            var text = new TextBlock { TextAlignment = TextAlignment.Center, RenderTransform = offset };
            Typography.SetNumeralAlignment(text, FontNumeralAlignment.Tabular);
            return text;
        }
    }
}
