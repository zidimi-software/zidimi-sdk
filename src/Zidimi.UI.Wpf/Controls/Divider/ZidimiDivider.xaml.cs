using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.Divider;

/// <summary>
/// Separator line with optional centered text label.
/// </summary>
public class ZidimiDivider : Control
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(ZidimiDivider), new PropertyMetadata(string.Empty));

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    static ZidimiDivider()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiDivider), new FrameworkPropertyMetadata(typeof(ZidimiDivider)));
    }
}
