using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.CheckBox;

/// <summary>
/// Modern custom CheckBox with rounded box and smooth accent state.
/// </summary>
public class ZidimiCheckBox : System.Windows.Controls.CheckBox
{
    static ZidimiCheckBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiCheckBox), new FrameworkPropertyMetadata(typeof(ZidimiCheckBox)));
    }
}
