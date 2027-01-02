using System.Drawing;
using System.Drawing.Text;

namespace Zidimi.UI.WinForms.Helper;

/// <summary>
/// Text rendering helpers.
/// </summary>
public static class TextHelper
{
    /// <summary>
    /// Sets the text rendering hint for high-quality text.
    /// </summary>
    public static TextRenderingHint SetTextRender()
    {
        return TextRenderingHint.ClearTypeGridFit;
    }

    /// <summary>
    /// Applies text alignment to a StringFormat.
    /// </summary>
    public static void SetStringAlign(StringFormat format, ContentAlignment alignment)
    {
        format.Alignment = alignment switch
        {
            ContentAlignment.TopLeft or ContentAlignment.MiddleLeft or ContentAlignment.BottomLeft => StringAlignment.Near,
            ContentAlignment.TopCenter or ContentAlignment.MiddleCenter or ContentAlignment.BottomCenter => StringAlignment.Center,
            _ => StringAlignment.Far
        };

        format.LineAlignment = alignment switch
        {
            ContentAlignment.TopLeft or ContentAlignment.TopCenter or ContentAlignment.TopRight => StringAlignment.Near,
            ContentAlignment.MiddleLeft or ContentAlignment.MiddleCenter or ContentAlignment.MiddleRight => StringAlignment.Center,
            _ => StringAlignment.Far
        };
    }

    /// <summary>
    /// Draws text with ellipsis trimming.
    /// </summary>
    public static void DrawTextEllipsis(Graphics g, string text, Font font, Brush brush, RectangleF rect, ContentAlignment alignment = ContentAlignment.MiddleLeft)
    {
        using var sf = new StringFormat
        {
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        SetStringAlign(sf, alignment);
        g.DrawString(text, font, brush, rect, sf);
    }

    /// <summary>
    /// Draws text with word wrapping.
    /// </summary>
    public static void DrawTextWrapped(Graphics g, string text, Font font, Brush brush, RectangleF rect, ContentAlignment alignment = ContentAlignment.TopLeft)
    {
        using var sf = new StringFormat
        {
            Trimming = StringTrimming.EllipsisWord,
            FormatFlags = StringFormatFlags.LineLimit
        };
        SetStringAlign(sf, alignment);
        g.DrawString(text, font, brush, rect, sf);
    }

    /// <summary>
    /// Measures text size with the specified format.
    /// </summary>
    public static SizeF MeasureText(Graphics g, string text, Font font, SizeF layoutSize, StringFormat format)
    {
        return g.MeasureString(text, font, layoutSize, format);
    }

    /// <summary>
    /// Measures text size with content alignment.
    /// </summary>
    public static SizeF MeasureText(Graphics g, string text, Font font, SizeF layoutSize, ContentAlignment alignment)
    {
        using var sf = new StringFormat();
        SetStringAlign(sf, alignment);
        return g.MeasureString(text, font, layoutSize, sf);
    }

    /// <summary>
    /// Creates a font with the specified size and style based on an existing font.
    /// </summary>
    public static Font CreateFont(Font baseFont, float size, FontStyle style = FontStyle.Regular)
    {
        return new Font(baseFont.FontFamily, size, style, baseFont.Unit, baseFont.GdiCharSet, baseFont.GdiVerticalFont);
    }

    /// <summary>
    /// Creates a scaled font.
    /// </summary>
    public static Font ScaleFont(Font baseFont, float scaleFactor)
    {
        return new Font(baseFont.FontFamily, baseFont.Size * scaleFactor, baseFont.Style, baseFont.Unit, baseFont.GdiCharSet, baseFont.GdiVerticalFont);
    }
}