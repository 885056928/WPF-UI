using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace WpfControls.Controls;

internal sealed class FloatingLabelOutlineClipConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values[0] is not double width
            || values[1] is not double height
            || values[2] is not double notchWidth
            || values[3] is not double notchLeft
            || values[4] is not double topBorderThickness)
        {
            return DependencyProperty.UnsetValue;
        }

        // 只裁掉上描边。输入背景仍单独绘制，缺口可以适应宿主的背景色。
        // 缺口比描边多裁 1 个设备无关单位，覆盖边缘的抗锯齿像素。
        var bounds = new RectangleGeometry(new Rect(0, 0, width, height));
        var notch = new RectangleGeometry(new Rect(notchLeft, 0, notchWidth, topBorderThickness + 1));
        var clip = new CombinedGeometry(GeometryCombineMode.Exclude, bounds, notch);
        clip.Freeze();
        return clip;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
