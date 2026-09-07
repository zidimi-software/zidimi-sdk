using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.ProgressBar;

/// <summary>
/// Modern rounded progress bar matching the Zidimi theme token brushes.
/// </summary>
public class ZidimiProgressBar : System.Windows.Controls.ProgressBar
{
    static ZidimiProgressBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiProgressBar), new FrameworkPropertyMetadata(typeof(ZidimiProgressBar)));
    }
}
