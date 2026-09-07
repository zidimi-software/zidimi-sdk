using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.HyperlinkButton;

/// <summary>
/// Modern text hyperlink button with hover underline and optional external link glyph.
/// </summary>
public class ZidimiHyperlinkButton : System.Windows.Controls.Button
{
    public static readonly DependencyProperty ShowExternalGlyphProperty =
        DependencyProperty.Register(nameof(ShowExternalGlyph), typeof(bool), typeof(ZidimiHyperlinkButton), new PropertyMetadata(false));

    public bool ShowExternalGlyph
    {
        get => (bool)GetValue(ShowExternalGlyphProperty);
        set => SetValue(ShowExternalGlyphProperty, value);
    }

    static ZidimiHyperlinkButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiHyperlinkButton), new FrameworkPropertyMetadata(typeof(ZidimiHyperlinkButton)));
    }
}
