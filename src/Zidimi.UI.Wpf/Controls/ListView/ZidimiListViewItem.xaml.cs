using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.ListView;

/// <summary>
/// Modern styled ListViewItem with rounded hover states and smooth selection.
/// </summary>
public class ZidimiListViewItem : System.Windows.Controls.ListViewItem
{
    static ZidimiListViewItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ZidimiListViewItem),
            new FrameworkPropertyMetadata(typeof(ZidimiListViewItem)));
    }
}
