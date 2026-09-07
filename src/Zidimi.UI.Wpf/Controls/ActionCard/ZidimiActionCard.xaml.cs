using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Zidimi.UI.Wpf.Controls.ActionCard;

/// <summary>
/// Clickable action card with icon, title, description, and chevron arrow.
/// </summary>
public class ZidimiActionCard : ButtonBase
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(ZidimiActionCard), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(ZidimiActionCard), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IconDataProperty =
        DependencyProperty.Register(nameof(IconData), typeof(Geometry), typeof(ZidimiActionCard), new PropertyMetadata(null));

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(ZidimiActionCard), new PropertyMetadata(new CornerRadius(8)));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public Geometry? IconData
    {
        get => (Geometry?)GetValue(IconDataProperty);
        set => SetValue(IconDataProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    static ZidimiActionCard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ZidimiActionCard),
            new FrameworkPropertyMetadata(typeof(ZidimiActionCard)));
    }
}
