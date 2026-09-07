using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.Button;

/// <summary>
/// Modern Fluent button with smooth hover and click feedback.
/// </summary>
public class ZidimiButton : System.Windows.Controls.Button
{
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(ZidimiButton), new PropertyMetadata(new CornerRadius(6)));

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    static ZidimiButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiButton), new FrameworkPropertyMetadata(typeof(ZidimiButton)));
    }
}
