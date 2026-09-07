using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.Badge;

/// <summary>
/// Modern status tag / pill badge for indicators and counts.
/// </summary>
public class ZidimiBadge : ContentControl
{
    static ZidimiBadge()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiBadge), new FrameworkPropertyMetadata(typeof(ZidimiBadge)));
    }
}
