using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.RadioButton;

/// <summary>
/// Modern custom RadioButton with animated concentric circle indicator.
/// </summary>
public class ZidimiRadioButton : System.Windows.Controls.RadioButton
{
    static ZidimiRadioButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiRadioButton), new FrameworkPropertyMetadata(typeof(ZidimiRadioButton)));
    }
}
