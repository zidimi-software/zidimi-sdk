using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.TabControl;

/// <summary>
/// Modern Fluent TabControl with sleek tab headers and smooth switching.
/// </summary>
public class ZidimiTabControl : System.Windows.Controls.TabControl
{
    static ZidimiTabControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiTabControl), new FrameworkPropertyMetadata(typeof(ZidimiTabControl)));
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new ZidimiTabItem();
    }

    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is ZidimiTabItem;
    }
}
