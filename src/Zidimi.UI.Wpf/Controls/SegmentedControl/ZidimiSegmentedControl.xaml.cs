using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.SegmentedControl;

/// <summary>
/// Segmented pill selection bar for switching modes or filter tabs.
/// </summary>
public class ZidimiSegmentedControl : ListBox
{
    static ZidimiSegmentedControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiSegmentedControl), new FrameworkPropertyMetadata(typeof(ZidimiSegmentedControl)));
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new ZidimiSegmentedItem();
    }

    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is ListBoxItem;
    }
}
