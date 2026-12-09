using System.Windows;
using System.Windows.Controls;

namespace WpfControls.Controls;

/// <summary>
/// 选中时沿笔画绘制对勾的复选框，沿用原生复选框的选择和绑定行为。
/// </summary>
public class AnimatedCheckBox : CheckBox
{
    static AnimatedCheckBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(AnimatedCheckBox), new FrameworkPropertyMetadata(typeof(AnimatedCheckBox)));
    }
}
