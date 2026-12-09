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
/// 数值改变时让数字沿纵向滚动的整数标签。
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
            0L, static (sender, e) => ((RollingNumberLabel)sender).UpdateValue((long)e.OldValue, animate: true)));

    private static readonly DependencyProperty RollProgressProperty = DependencyProperty.Register(
        "RollProgress", typeof(double), typeof(RollingNumberLabel), new PropertyMetadata(
            1d, static (sender, e) => ((RollingNumberLabel)sender).RenderColumns((double)e.NewValue)));

    private readonly List<DigitColumn> columns = [];
    private StackPanel? digitsHost;
    private TextBlock? sign;
    private int targetDigitCount;

    /// <summary>
    /// 标签滚动到的目标整数。
    /// </summary>
    public long Value
    {
        get => (long)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public override void OnApplyTemplate()
    {
        digitsHost?.Children.Clear();
        base.OnApplyTemplate();
        digitsHost = GetTemplateChild(DigitsPartName) as StackPanel;
        columns.Clear();
        sign = null;
        if (digitsHost is not null)
        {
            sign = new TextBlock();
            digitsHost.Children.Add(sign);
        }

        UpdateValue(Value, animate: false);
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == LanguageProperty)
        {
            UpdateSign();
        }
    }

    private void UpdateSign()
    {
        if (sign is not null)
        {
            sign.Text = Language.GetSpecificCulture().NumberFormat.NegativeSign;
            sign.Visibility = Value < 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void UpdateValue(long previousValue, bool animate)
    {
        if (digitsHost is null)
        {
            return;
        }

        bool shouldRoll = animate && IsLoaded;
        double currentProgress = (double)GetValue(RollProgressProperty);
        string number = Value.ToString(CultureInfo.InvariantCulture);
        targetDigitCount = number.Length - (Value < 0 ? 1 : 0);
        int previousDigitCount = columns.Count;
        UpdateSign();

        // 列按个、十、百位保存，位数变化时仍能从右侧各列的当前画面继续。
        while (columns.Count < targetDigitCount)
        {
            var column = new DigitColumn();
            columns.Add(column);
            digitsHost.Children.Insert(1, column);
        }

        for (int index = 0; index < columns.Count; index++)
        {
            int digit = index < targetDigitCount ? number[^(index + 1)] - '0' : 0;
            bool blankLeadingZero = index >= Math.Min(previousDigitCount, targetDigitCount);
            columns[index].SetTarget(digit, currentProgress, Value > previousValue, blankLeadingZero);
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
