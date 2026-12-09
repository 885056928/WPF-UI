using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace WpfControls.Controls;

/// <summary>
/// 从鼠标按下位置扩散波纹的按钮，沿用原生按钮的点击与命令行为。
/// </summary>
[TemplatePart(Name = SurfacePartName, Type = typeof(Border))]
[TemplatePart(Name = LayerPartName, Type = typeof(Canvas))]
public class RippleButton : Button
{
    static RippleButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(RippleButton), new FrameworkPropertyMetadata(typeof(RippleButton)));
    }

    private const string SurfacePartName = "PART_RippleSurface";
    private const string LayerPartName = "PART_RippleLayer";
    private static readonly Duration RippleDuration = new(TimeSpan.FromMilliseconds(420));

    private Border? surface;
    private Canvas? rippleLayer;

    public override void OnApplyTemplate()
    {
        if (rippleLayer is not null)
        {
            rippleLayer.SizeChanged -= OnRippleLayerSizeChanged;
        }

        base.OnApplyTemplate();
        surface = GetTemplateChild(SurfacePartName) as Border;
        rippleLayer = GetTemplateChild(LayerPartName) as Canvas;
        if (rippleLayer is not null)
        {
            rippleLayer.SizeChanged += OnRippleLayerSizeChanged;
            UpdateRippleClip(rippleLayer);
        }
    }

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        if (IsEnabled && rippleLayer is { ActualWidth: > 0, ActualHeight: > 0 } layer)
        {
            ShowRipple(layer, e.GetPosition(layer));
        }
    }

    private void OnRippleLayerSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateRippleClip((Canvas)sender);
    }

    private void UpdateRippleClip(Canvas layer)
    {
        double cornerRadius = surface?.CornerRadius.TopLeft ?? 0;
        var clip = new RectangleGeometry(new Rect(layer.RenderSize), cornerRadius, cornerRadius);
        clip.Freeze();
        layer.Clip = clip;
    }

    private void ShowRipple(Canvas layer, Point origin)
    {
        // 半径取落点到最远边角的距离，靠边点击时也能扩散到按钮另一端。
        double dx = Math.Max(origin.X, layer.ActualWidth - origin.X);
        double dy = Math.Max(origin.Y, layer.ActualHeight - origin.Y);
        double radius = Math.Sqrt(dx * dx + dy * dy);
        var scale = new ScaleTransform();
        var ripple = new Ellipse
        {
            Width = 2 * radius,
            Height = 2 * radius,
            Fill = Foreground,
            Opacity = 0,
            RenderTransform = scale,
            RenderTransformOrigin = new Point(0.5, 0.5)
        };
        Canvas.SetLeft(ripple, origin.X - radius);
        Canvas.SetTop(ripple, origin.Y - radius);
        layer.Children.Add(ripple);

        var spread = new DoubleAnimation(0, 1, RippleDuration)
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop
        };
        var fade = new DoubleAnimation(0.28, 0, RippleDuration)
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn },
            FillBehavior = FillBehavior.Stop
        };
        // 每次按下各自播放并清理，连续点击时保留每个波纹的落点。
        fade.Completed += (_, _) => layer.Children.Remove(ripple);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, spread);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, spread);
        ripple.BeginAnimation(OpacityProperty, fade);
    }
}
