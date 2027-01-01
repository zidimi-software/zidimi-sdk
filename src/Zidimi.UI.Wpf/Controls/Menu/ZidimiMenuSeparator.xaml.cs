
namespace Zidimi.UI.Wpf.Controls.Menu;

/// <summary>
/// Separator line for menu and context menu items, with optional text label for section grouping.
/// </summary>
public class ZidimiMenuSeparator : System.Windows.Controls.Separator
{
    private static readonly DependencyPropertyKey HasTextPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(HasText),
            typeof(bool),
            typeof(ZidimiMenuSeparator),
            new PropertyMetadata(false));

    public static readonly DependencyProperty HasTextProperty = HasTextPropertyKey.DependencyProperty;

    public static readonly DependencyProperty IsVerticalProperty =
        DependencyProperty.Register(
            nameof(IsVertical),
            typeof(bool),
            typeof(ZidimiMenuSeparator),
            new PropertyMetadata(false));

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(ZidimiMenuSeparator),
            new PropertyMetadata(null, OnTextChanged));

    /// <summary>
    /// True when the separator sits inside a horizontal menu bar (ZidimiMenu) and draws a vertical divider.
    /// </summary>
    public bool IsVertical
    {
        get => (bool)GetValue(IsVerticalProperty);
        set => SetValue(IsVerticalProperty, value);
    }

    /// <summary>
    /// Optional section header label. When set, renders as a labeled section separator.
    /// </summary>
    public string? Text
    {
        get => (string?)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>
    /// Gets whether a non-empty text header is present.
    /// </summary>
    public bool HasText => (bool)GetValue(HasTextProperty);

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var separator = (ZidimiMenuSeparator)d;
        separator.SetValue(HasTextPropertyKey, !string.IsNullOrWhiteSpace(e.NewValue as string));
    }

    static ZidimiMenuSeparator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ZidimiMenuSeparator),
            new FrameworkPropertyMetadata(typeof(ZidimiMenuSeparator)));
    }
}
