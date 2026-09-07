using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.Slider;

/// <summary>
/// Modern custom Slider with smooth accent track and circular thumb.
/// </summary>
public class ZidimiSlider : System.Windows.Controls.Slider
{
    static ZidimiSlider()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiSlider), new FrameworkPropertyMetadata(typeof(ZidimiSlider)));
    }
}
