using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.SegmentedControl;

/// <summary>
/// Modern styled segment pill item with accent selection and smooth hover states.
/// </summary>
public class ZidimiSegmentedItem : System.Windows.Controls.ListBoxItem
{
    static ZidimiSegmentedItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ZidimiSegmentedItem),
            new FrameworkPropertyMetadata(typeof(ZidimiSegmentedItem)));
    }
}
