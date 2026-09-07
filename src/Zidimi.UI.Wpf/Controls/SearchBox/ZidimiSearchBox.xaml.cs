using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.SearchBox;

/// <summary>
/// Modern search box with embedded icon and placeholder watermark.
/// </summary>
public class ZidimiSearchBox : System.Windows.Controls.TextBox
{
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(nameof(Placeholder), typeof(string), typeof(ZidimiSearchBox), new PropertyMetadata("Search..."));

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    static ZidimiSearchBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiSearchBox), new FrameworkPropertyMetadata(typeof(ZidimiSearchBox)));
    }
}
