using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.ComboBox;

/// <summary>
/// Modern styled ComboBoxItem with hover highlighting, selection checkmark, and theme support.
/// </summary>
public class ZidimiComboBoxItem : System.Windows.Controls.ComboBoxItem
{
    static ZidimiComboBoxItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ZidimiComboBoxItem),
            new FrameworkPropertyMetadata(typeof(ZidimiComboBoxItem)));
    }
}
