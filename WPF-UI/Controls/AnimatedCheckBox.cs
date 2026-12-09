using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace WpfControls.Controls;

/// <summary>
/// 沿原笔画绘制和擦除对勾的复选框，沿用原生复选框的选择和绑定行为。
/// </summary>
[TemplatePart(Name = CheckMarkPartName, Type = typeof(Path))]
public class AnimatedCheckBox : CheckBox
{
    static AnimatedCheckBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(AnimatedCheckBox), new FrameworkPropertyMetadata(typeof(AnimatedCheckBox)));
        IsCheckedProperty.OverrideMetadata(typeof(AnimatedCheckBox), new FrameworkPropertyMetadata(
            static (sender, _) => ((AnimatedCheckBox)sender).UpdateCheckMark(animate: true)));
    }

    private const string CheckMarkPartName = "CheckMark";
    private static readonly TimeSpan AnimationDuration = TimeSpan.FromMilliseconds(200);
    private static readonly Point StrokeStart = new(3, 8.5);
    private static readonly Point StrokeElbow = new(6.5, 12);
    private static readonly Point StrokeEnd = new(13.5, 4.5);
    private static readonly double ElbowProgress = (StrokeElbow - StrokeStart).Length /
        ((StrokeElbow - StrokeStart).Length + (StrokeEnd - StrokeElbow).Length);

    private static readonly DependencyProperty StrokeProgressProperty = DependencyProperty.Register(
        "StrokeProgress", typeof(double), typeof(AnimatedCheckBox),
        new PropertyMetadata(0d, static (sender, e) => ((AnimatedCheckBox)sender).RenderCheckMark((double)e.NewValue)));

    private Path? checkMark;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        checkMark = GetTemplateChild(CheckMarkPartName) as Path;
        if (checkMark is not null)
        {
            var figure = new PathFigure(StrokeStart,
                [new LineSegment(StrokeStart, true), new LineSegment(StrokeStart, true)], false);
            checkMark.Data = new PathGeometry([figure]);
        }

        UpdateCheckMark(animate: false);
    }

    private void UpdateCheckMark(bool animate)
    {
        double destination = IsChecked == true ? 1d : 0d;
        double progress = (double)GetValue(StrokeProgressProperty);
        if (animate && IsLoaded && checkMark is not null && IsChecked.HasValue && progress != destination)
        {
            // 以当前笔画为起点，按剩余路径缩短时长，反向时保持相同的绘制速率。
            var duration = new Duration(AnimationDuration * Math.Abs(destination - progress));
            var animation = new DoubleAnimation(progress, destination, duration);
            RenderCheckMark(progress);
            BeginAnimation(StrokeProgressProperty, animation, HandoffBehavior.SnapshotAndReplace);
            return;
        }

        BeginAnimation(StrokeProgressProperty, null);
        SetValue(StrokeProgressProperty, destination);
        RenderCheckMark(destination);
    }

    private void RenderCheckMark(double progress)
    {
        if (checkMark is null)
        {
            return;
        }

        // 两段笔画共用同一进度，擦除时先退到折点，再沿短笔画退回起点。
        var segments = ((PathGeometry)checkMark.Data).Figures[0].Segments;
        Point corner = StrokeStart + (StrokeElbow - StrokeStart) * Math.Min(progress / ElbowProgress, 1d);
        ((LineSegment)segments[0]).Point = corner;
        ((LineSegment)segments[1]).Point = progress <= ElbowProgress
            ? corner
            : StrokeElbow + (StrokeEnd - StrokeElbow) * ((progress - ElbowProgress) / (1d - ElbowProgress));
        checkMark.SetCurrentValue(VisibilityProperty, IsChecked == true || progress > 0d ? Visibility.Visible : Visibility.Hidden);
    }
}
