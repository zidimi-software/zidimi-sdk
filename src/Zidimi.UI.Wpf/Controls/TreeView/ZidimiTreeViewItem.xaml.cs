using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.TreeView;

/// <summary>
/// Modern Fluent TreeView item with chevron toggle and smooth hover.
/// </summary>
public class ZidimiTreeViewItem : System.Windows.Controls.TreeViewItem
{
    static ZidimiTreeViewItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ZidimiTreeViewItem),
            new FrameworkPropertyMetadata(typeof(ZidimiTreeViewItem)));
        
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new ZidimiTreeViewItem();
    }

    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is TreeViewItem;
    }
}
