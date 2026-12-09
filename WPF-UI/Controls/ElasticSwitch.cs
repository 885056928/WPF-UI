using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;

namespace WpfControls.Controls;

[TemplatePart(Name = TrackPartName, Type = typeof(Canvas))]
[TemplatePart(Name = ThumbPartName, Type = typeof(Border))]
public class ElasticSwitch : ToggleButton
{
    static ElasticSwitch()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElasticSwitch), new FrameworkPropertyMetadata(typeof(ElasticSwitch)));
        IsCheckedProperty.OverrideMetadata(typeof(ElasticSwitch), new FrameworkPropertyMetadata(
            static (sender, _) => ((ElasticSwitch)sender).UpdateThumb(animate: true)));
    }

    public ElasticSwitch()
    {
        Unloaded += OnUnloaded;
    }

    private const string TrackPartName = "PART_ThumbTrack";
    private const string ThumbPartName = "PART_Thumb";

    private Canvas? track;
    private Border? thumb;

    public override void OnApplyTemplate()
    {
        if (track is not null)
        {
            track.SizeChanged -= OnTrackSizeChanged;
        }

        base.OnApplyTemplate();
        track = GetTemplateChild(TrackPartName) as Canvas;
        thumb = GetTemplateChild(ThumbPartName) as Border;
        if (track is not null)
        {
            track.SizeChanged += OnTrackSizeChanged;
        }

        UpdateThumb(animate: false);
    }

    private void OnTrackSizeChanged(object sender, SizeChangedEventArgs e) => UpdateThumb(animate: false);

    private void OnUnloaded(object sender, RoutedEventArgs e) => UpdateThumb(animate: false);

    private void UpdateThumb(bool animate)
    {
        if (track is null || thumb is null)
        {
            return;
        }

        // 用实际滑轨尺寸计算圆点直径和行程，避免改变宽高后动画停在旧位置。
        double diameter = Math.Min(track.ActualWidth, track.ActualHeight);
        double travel = track.ActualWidth - diameter;
        double destination = IsChecked == true ? travel : 0;

        // 先读取当前帧，快速反向时从正在显示的位置和宽度继续。
        double startLeft = Canvas.GetLeft(thumb);
        double startWidth = thumb.Width;

        // 终点写入模板部件的本地值，动画结束后仍停在对应端点。
        Canvas.SetLeft(thumb, destination);
        Canvas.SetTop(thumb, (track.ActualHeight - diameter) / 2);
        thumb.Width = diameter;
        thumb.Height = diameter;
        thumb.CornerRadius = new CornerRadius(diameter / 2);

        if (animate && IsLoaded && diameter > 0 && travel > 0 && double.IsFinite(startLeft) &&
            double.IsFinite(startWidth) && startWidth > 0 && (startLeft != destination || startWidth != diameter))
        {
            AnimateThumb(thumb, startLeft, startWidth, destination, diameter, travel);
            return;
        }

        thumb.BeginAnimation(Canvas.LeftProperty, null);
        thumb.BeginAnimation(WidthProperty, null);
    }

    private void AnimateThumb(Border movingThumb, double startLeft, double startWidth, double destination, double diameter, double travel)
    {
        // 两条动画共享关键帧。横向拉伸以圆点中心为基准，圆角半径保持不变。
        var slide = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
        var stretch = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
        var easing = new QuadraticEase { EasingMode = EasingMode.EaseInOut };
        double startCenter = startLeft + startWidth / 2;
        double endCenter = destination + diameter / 2;
        double distance = endCenter - startCenter;
        double stretchAmount = Math.Min(diameter * 0.34, Math.Abs(distance) * 0.42);
        double rebound = Math.Min(1.4, travel * 0.06) * (IsChecked == true ? 1 : -1);

        AddFrame(0, startCenter, startWidth);
        AddFrame(75, startCenter + distance * 0.30, diameter + stretchAmount);
        AddFrame(150, startCenter + distance * 0.86, diameter + stretchAmount * 0.32);
        AddFrame(210, endCenter + rebound, diameter);
        AddFrame(290, endCenter, diameter);

        movingThumb.BeginAnimation(Canvas.LeftProperty, slide, HandoffBehavior.SnapshotAndReplace);
        movingThumb.BeginAnimation(WidthProperty, stretch, HandoffBehavior.SnapshotAndReplace);

        void AddFrame(int milliseconds, double center, double width)
        {
            KeyTime time = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(milliseconds));
            slide.KeyFrames.Add(new EasingDoubleKeyFrame(center - width / 2, time, easing));
            stretch.KeyFrames.Add(new EasingDoubleKeyFrame(width, time, easing));
        }
    }
}
