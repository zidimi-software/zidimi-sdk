using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.ScrollViewer;

/// <summary>
/// Modern custom ScrollViewer control integrating fluent ZidimiScrollBar controls for smooth scrolling and clean aesthetics.
/// </summary>
public class ZidimiScrollViewer : System.Windows.Controls.ScrollViewer
{
    static ZidimiScrollViewer()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiScrollViewer), new FrameworkPropertyMetadata(typeof(ZidimiScrollViewer)));
    }
}
