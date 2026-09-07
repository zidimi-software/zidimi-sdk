using System.Windows;
using System.Windows.Controls.Primitives;

namespace Zidimi.UI.Wpf.Controls.ToggleSwitch;

/// <summary>
/// Modern fluent animated Toggle Switch for setting on/off states.
/// </summary>
public class ZidimiToggleSwitch : ToggleButton
{
    static ZidimiToggleSwitch()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiToggleSwitch), new FrameworkPropertyMetadata(typeof(ZidimiToggleSwitch)));
    }
}
