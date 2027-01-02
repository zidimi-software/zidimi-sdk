using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Structs;

namespace Zidimi.UI.WinForms.Helper;

/// <summary>
/// Centralized drawing helpers for high-quality GDI+ rendering.
/// Includes DPI-aware rounded paths, gradients, shadows, and pixel-perfect off-screen rendering.
/// </summary>
public static class DrawHelper
{
    /// <summary>
    /// Applies high-quality GDI+ settings suitable for crisp UI rendering.
    /// </summary>
    public static void ApplyQualityGraphics(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
    }

    /// <summary>
    /// Applies settings for 1:1 pixel copy (no blur) when blitting off-screen bitmaps.
    /// </summary>
    public static void ApplyPixelPerfectCopy(Graphics g)
    {
        g.PixelOffsetMode = PixelOffsetMode.None;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
    }

    /// <summary>
    /// Creates a rounded rectangle path with per-corner radius support.
    /// </summary>
    public static GraphicsPath CreateRoundedPath(RectangleF rect, CornerRadius radius, float borderInset = 0)
    {
        var path = new GraphicsPath();
        float rTL = Math.Max(0, radius.TopLeft - borderInset);
        float rTR = Math.Max(0, radius.TopRight - borderInset);
        float rBR = Math.Max(0, radius.BottomRight - borderInset);
        float rBL = Math.Max(0, radius.BottomLeft - borderInset);

        if (rTL <= 0 && rTR <= 0 && rBR <= 0 && rBL <= 0)
        {
            path.AddRectangle(rect);
            return path;
        }

        float x = rect.X, y = rect.Y, w = rect.Width, h = rect.Height;

        // Top-left
        if (rTL > 0)
            path.AddArc(x, y, rTL * 2, rTL * 2, 180, 90);
        else
            path.AddLine(x, y + rBL, x, y);

        // Top-right
        if (rTR > 0)
            path.AddArc(x + w - rTR * 2, y, rTR * 2, rTR * 2, 270, 90);
        else
            path.AddLine(x + w - rTR * 2, y, x + w, y);

        // Bottom-right
        if (rBR > 0)
            path.AddArc(x + w - rBR * 2, y + h - rBR * 2, rBR * 2, rBR * 2, 0, 90);
        else
            path.AddLine(x + w, y + h - rBL, x + w, y + h);

        // Bottom-left
        if (rBL > 0)
            path.AddArc(x, y + h - rBL * 2, rBL * 2, rBL * 2, 90, 90);
        else
            path.AddLine(x, y + h, x, y + rTL);

        path.CloseFigure();
        return path;
    }

    /// <summary>
    /// Creates a pill/capsule shaped path (fully rounded ends).
    /// </summary>
    public static GraphicsPath CreatePillPath(RectangleF rect, bool vertical)
    {
        var path = new GraphicsPath();
        float r = vertical ? rect.Width / 2f : rect.Height / 2f;
        if (vertical)
        {
            path.AddArc(rect.X, rect.Y, rect.Width, rect.Width, 180, 180);
            path.AddArc(rect.X, rect.Bottom - rect.Width, rect.Width, rect.Width, 0, 180);
        }
        else
        {
            path.AddArc(rect.X, rect.Y, rect.Height, rect.Height, 90, 180);
            path.AddArc(rect.Right - rect.Height, rect.Y, rect.Height, rect.Height, 270, 180);
        }
        path.CloseFigure();
        return path;
    }

    /// <summary>
    /// Linear blend between two colors. ratio=0 -> c1, ratio=1 -> c2.
    /// </summary>
    public static Color Blend(Color c1, Color c2, float ratio)
    {
        if (ratio <= 0f) return c1;
        if (ratio >= 1f) return c2;
        int a = (int)(c1.A + (c2.A - c1.A) * ratio);
        int r = (int)(c1.R + (c2.R - c1.R) * ratio);
        int g = (int)(c1.G + (c2.G - c1.G) * ratio);
        int b = (int)(c1.B + (c2.B - c1.B) * ratio);
        return Color.FromArgb(a, r, g, b);
    }

    /// <summary>
    /// Draws a rounded drop shadow using PathGradientBrush.
    /// </summary>
    public static void DrawRoundedShadow(Graphics g, RectangleF bounds, CornerRadius radius, Color shadowColor, float blurRadius = 8f, float offsetY = 2f)
    {
        if (shadowColor.A == 0) return;

        using var path = CreateRoundedPath(bounds, radius);
        using var brush = new PathGradientBrush(path)
        {
            CenterColor = Color.FromArgb(0, shadowColor),
            SurroundColors = new[] { shadowColor },
            FocusScales = new PointF(0.85f, 0.85f)
        };

        // Shift shadow down
        var shadowBounds = bounds;
        shadowBounds.Y += offsetY;
        using var shiftedPath = CreateRoundedPath(shadowBounds, radius);
        g.FillPath(brush, shiftedPath);
    }

    /// <summary>
    /// Draws a modern layered shadow (ambient + direct) for material-like elevation.
    /// </summary>
    public static void DrawMaterialShadow(Graphics g, RectangleF bounds, CornerRadius radius, int elevation = 1)
    {
        // Elevation levels based on Material Design
        (float offsetY, float blur, int ambientAlpha, int directAlpha) = elevation switch
        {
            1 => (1f, 3f, 12, 24),
            2 => (3f, 6f, 16, 32),
            3 => (6f, 12f, 19, 38),
            4 => (10f, 16f, 22, 44),
            5 => (14f, 24f, 25, 50),
            _ => (1f, 3f, 12, 24)
        };

        Color shadow = Color.FromArgb(0, 0, 0);

        // Ambient shadow (soft, wide)
        using (var ambientPath = CreateRoundedPath(new RectangleF(bounds.X, bounds.Y + offsetY * 0.5f, bounds.Width, bounds.Height), radius))
        using (var ambientBrush = new PathGradientBrush(ambientPath)
        {
            CenterColor = Color.FromArgb(ambientAlpha, shadow),
            SurroundColors = new[] { Color.FromArgb(0, shadow) },
            FocusScales = new PointF(0.7f, 0.7f)
        })
        {
            g.FillPath(ambientBrush, ambientPath);
        }

        // Direct shadow (sharper, offset)
        using (var directPath = CreateRoundedPath(new RectangleF(bounds.X, bounds.Y + offsetY, bounds.Width, bounds.Height), radius))
        using (var directBrush = new PathGradientBrush(directPath)
        {
            CenterColor = Color.FromArgb(directAlpha, shadow),
            SurroundColors = new[] { Color.FromArgb(0, shadow) },
            FocusScales = new PointF(0.85f, 0.85f)
        })
        {
            g.FillPath(directBrush, directPath);
        }
    }

    /// <summary>
    /// Draws a radial glow/blob at the specified position.
    /// </summary>
    public static void DrawBlob(Graphics g, float cx, float cy, float rx, float ry, Color color, float alpha = 1f)
    {
        if (rx < 0.5f || ry < 0.5f || alpha <= 0.003f) return;
        using var path = new GraphicsPath();
        path.AddEllipse(cx - rx, cy - ry, rx * 2f, ry * 2f);
        using var brush = new PathGradientBrush(path)
        {
            CenterPoint = new PointF(cx, cy),
            CenterColor = Color.FromArgb((int)(255f * Net48Polyfills.Clamp(alpha, 0f, 1f)), color),
            SurroundColors = new[] { Color.FromArgb(0, color) },
            FocusScales = new PointF(0.05f, 0.05f)
        };
        g.FillEllipse(brush, cx - rx, cy - ry, rx * 2f, ry * 2f);
    }

    /// <summary>
    /// Draws a multi-layer neon glow line.
    /// </summary>
    public static void DrawGlowLine(Graphics g, PointF[] points, Color color, float coreWidth, float spread = 5f, float intensity = 1f)
    {
        if (points == null || points.Length < 2) return;
        float[] widths = { coreWidth * spread, coreWidth * spread * 0.55f, coreWidth * spread * 0.25f, coreWidth };
        float[] alphas = { 0.06f, 0.13f, 0.28f, 0.65f };
        for (int i = 0; i < 4; i++)
        {
            using var pen = new Pen(Color.FromArgb((int)(255 * alphas[i] * intensity), color), widths[i])
            {
                LineJoin = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawLines(pen, points);
        }
        using var corePen = new Pen(Color.FromArgb((int)(255 * 0.9f * intensity), Blend(color, Color.White, 0.7f)), Math.Max(0.8f, coreWidth * 0.45f))
        {
            LineJoin = LineJoin.Round
        };
        g.DrawLines(corePen, points);
    }

    /// <summary>
    /// Draws an image with alpha transparency.
    /// </summary>
    public static void DrawImageAlpha(Graphics g, Image image, RectangleF destRect, float alpha)
    {
        using var attributes = new System.Drawing.Imaging.ImageAttributes();
        var matrix = new System.Drawing.Imaging.ColorMatrix { Matrix33 = Net48Polyfills.Clamp(alpha, 0f, 1f) };
        attributes.SetColorMatrix(matrix, System.Drawing.Imaging.ColorMatrixFlag.Default, System.Drawing.Imaging.ColorAdjustType.Bitmap);
        g.DrawImage(image, Rectangle.Round(destRect), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
    }
}