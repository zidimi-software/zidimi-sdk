using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.Expander;

/// <summary>
/// Modern collapsible Expander panel with animated chevron.
/// </summary>
public class ZidimiExpander : System.Windows.Controls.Expander
{
    static ZidimiExpander()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiExpander), new FrameworkPropertyMetadata(typeof(ZidimiExpander)));
    }
}
