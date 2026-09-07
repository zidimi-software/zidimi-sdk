using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.ListView;

/// <summary>
/// Modern styled ListView with rounded hover items and smooth scrolling.
/// </summary>
public class ZidimiListView : System.Windows.Controls.ListView
{
    static ZidimiListView()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiListView), new FrameworkPropertyMetadata(typeof(ZidimiListView)));
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new ZidimiListViewItem();
    }

    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is ListViewItem;
    }
}
