using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.Menu;

/// <summary>
/// Theme-aware context menu with Zidimi menu item states, icons, and shortcuts.
/// </summary>
public class ZidimiContextMenu : System.Windows.Controls.ContextMenu
{
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ZidimiContextMenu),
            new PropertyMetadata(new CornerRadius(8)));

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    static ZidimiContextMenu()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ZidimiContextMenu),
            new FrameworkPropertyMetadata(typeof(ZidimiContextMenu)));
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new ZidimiMenuItem();
    }

    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is ZidimiMenuItem || item is Separator;
    }
}
