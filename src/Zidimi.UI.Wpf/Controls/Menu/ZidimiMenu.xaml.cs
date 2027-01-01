namespace Zidimi.UI.Wpf.Controls.Menu;

/// <summary>
/// Theme-aware application menu for command bars and compact desktop navigation.
/// </summary>
public class ZidimiMenu : System.Windows.Controls.Menu
{
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ZidimiMenu),
            new PropertyMetadata(new CornerRadius(8)));

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    static ZidimiMenu()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ZidimiMenu),
            new FrameworkPropertyMetadata(typeof(ZidimiMenu)));
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new ZidimiMenuItem();
    }

    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is ZidimiMenuItem || item is Separator;
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);

        // Separators placed directly in the horizontal menu bar draw a vertical divider.
        if (element is ZidimiMenuSeparator separator)
        {
            separator.IsVertical = true;
        }
    }
}
