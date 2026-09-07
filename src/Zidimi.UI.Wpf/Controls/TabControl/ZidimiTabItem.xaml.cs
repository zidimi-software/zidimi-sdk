using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.TabControl;

/// <summary>
/// Modern Fluent TabItem header control.
/// </summary>
public class ZidimiTabItem : System.Windows.Controls.TabItem
{
    static ZidimiTabItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ZidimiTabItem),
            new FrameworkPropertyMetadata(typeof(ZidimiTabItem)));
    }
}
