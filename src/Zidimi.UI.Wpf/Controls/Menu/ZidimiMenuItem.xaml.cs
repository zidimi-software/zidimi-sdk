using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.Menu;

/// <summary>
/// Modern Fluent MenuItem with icons, shortcut keys, and submenu popups.
/// </summary>
public class ZidimiMenuItem : System.Windows.Controls.MenuItem
{
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register("CornerRadius", typeof(CornerRadius), typeof(ZidimiMenuItem), new PropertyMetadata(new CornerRadius(0)));

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set
        {
            SetValue(CornerRadiusProperty, value);
        }
    }

    static ZidimiMenuItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ZidimiMenuItem),
            new FrameworkPropertyMetadata(typeof(ZidimiMenuItem)));
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new ZidimiMenuItem();
    }

    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is ZidimiMenuItem;
    }
}
