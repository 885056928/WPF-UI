using System.Windows;
using System.Windows.Controls;

namespace WpfControls.Controls;

/// <summary>
/// 支持按下缩小、松手回弹的按钮，沿用原生按钮的输入和命令行为。
/// </summary>
public class SpringButton : Button
{
    static SpringButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(SpringButton), new FrameworkPropertyMetadata(typeof(SpringButton)));
    }
}
