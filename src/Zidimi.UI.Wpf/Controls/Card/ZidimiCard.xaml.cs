namespace Zidimi.UI.Wpf.Controls.Card;

/// <summary>
/// Modern rounded surface card with hover effects.
/// </summary>
public class ZidimiCard : ContentControl
{
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(ZidimiCard), new PropertyMetadata(new CornerRadius(8)));

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    static ZidimiCard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiCard), new FrameworkPropertyMetadata(typeof(ZidimiCard)));
    }
}
