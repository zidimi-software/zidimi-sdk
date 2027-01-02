using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.CompilerServices;
using Zidimi.UI.WinForms.Compat;

namespace Zidimi.UI.WinForms.Helper;

/// <summary>
/// High-performance rendering utilities optimized for 60+ FPS animations.
/// Uses object pooling, minimized allocations, and optimized GDI+ settings.
/// </summary>
public static class FastRenderer
{
    // Shared pools to reduce allocations
    private static readonly GraphicsPathPool _pathPool = new(50);
    private static readonly ListPool<PointF> _pointListPool = new(20);
    private static readonly BitmapCache _bitmapCache = new(100);

    // Pre-allocated reusable objects
    private static readonly StringFormat _centerFormat = new()
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
        FormatFlags = StringFormatFlags.NoWrap,
        Trimming = StringTrimming.EllipsisCharacter
    };

    private static readonly StringFormat _nearFormat = new()
    {
        Alignment = StringAlignment.Near,
        LineAlignment = StringAlignment.Center,
        FormatFlags = StringFormatFlags.NoWrap,
        Trimming = StringTrimming.EllipsisCharacter
    };

    private static readonly StringFormat _farFormat = new()
    {
        Alignment = StringAlignment.Far,
        LineAlignment = StringAlignment.Center,
        FormatFlags = StringFormatFlags.NoWrap,
        Trimming = StringTrimming.EllipsisCharacter
    };

    /// <summary>
    /// Applies high-quality graphics settings optimized for UI rendering.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void ApplyQualitySettings(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
    }

    /// <summary>
    /// Applies high-performance graphics settings (faster, slightly lower quality).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void ApplyFastSettings(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.InterpolationMode = InterpolationMode.Bilinear;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighSpeed;
    }

    /// <summary>
    /// Draws a rounded rectangle background with a single fill operation.
    /// </summary>
    public static void DrawRoundedRect(Graphics g, RectangleF rect, float radius, Color color)
    {
        if (radius <= 0f || rect.Width <= 0f || rect.Height <= 0f)
        {
            using var brush1 = new SolidBrush(color);
            g.FillRectangle(brush1, rect);
            return;
        }

        var path = _pathPool.Rent();
        try
        {
            float d = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
            if (d < 1f)
            {
                using var brush2 = new SolidBrush(color);
                g.FillRectangle(brush2, rect);
                return;
            }

            path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();

            using var brush3 = new SolidBrush(color);
            g.FillPath(brush3, path);
        }
        finally
        {
            _pathPool.Return(path);
        }
    }

    /// <summary>
    /// Draws a rounded rectangle border with a single draw operation.
    /// </summary>
    public static void DrawRoundedRectBorder(Graphics g, RectangleF rect, float radius, Color color, float width = 1f)
    {
        if (radius <= 0f || rect.Width <= 0f || rect.Height <= 0f)
        {
            using var pen1 = new Pen(color, width);
            g.DrawRectangle(pen1, rect.X, rect.Y, rect.Width, rect.Height);
            return;
        }

        var path = _pathPool.Rent();
        try
        {
            float d = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
            if (d < 1f)
            {
                using var pen2 = new Pen(color, width);
                g.DrawRectangle(pen2, rect.X, rect.Y, rect.Width, rect.Height);
                return;
            }

            // Inset by half pen width for accurate border
            float inset = width / 2f;
            var innerRect = new RectangleF(
                rect.X + inset,
                rect.Y + inset,
                rect.Width - width,
                rect.Height - width);

            float innerD = Math.Min(radius * 2f - width, Math.Min(innerRect.Width, innerRect.Height));

            path.AddArc(innerRect.X, innerRect.Y, innerD, innerD, 180f, 90f);
            path.AddArc(innerRect.Right - innerD, innerRect.Y, innerD, innerD, 270f, 90f);
            path.AddArc(innerRect.Right - innerD, innerRect.Bottom - innerD, innerD, innerD, 0f, 90f);
            path.AddArc(innerRect.X, innerRect.Bottom - innerD, innerD, innerD, 90f, 90f);
            path.CloseFigure();

            using var pen3 = new Pen(color, width)
            {
                Alignment = PenAlignment.Center
            };
            g.DrawPath(pen3, path);
        }
        finally
        {
            _pathPool.Return(path);
        }
    }

    /// <summary>
    /// Draws a gradient-filled rounded rectangle.
    /// </summary>
    public static void DrawGradientRoundedRect(Graphics g, RectangleF rect, float radius, Color color1, Color color2, LinearGradientMode mode = LinearGradientMode.Vertical)
    {
        if (rect.Width <= 0f || rect.Height <= 0f) return;

        var path = _pathPool.Rent();
        try
        {
            if (radius > 0f)
            {
                float d = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
                if (d >= 1f)
                {
                    path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
                    path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
                    path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
                    path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
                    path.CloseFigure();
                }
                else
                {
                    path.AddRectangle(rect);
                }
            }
            else
            {
                path.AddRectangle(rect);
            }

            using var brush = new LinearGradientBrush(rect, color1, color2, mode);
            g.FillPath(brush, path);
        }
        finally
        {
            _pathPool.Return(path);
        }
    }

    /// <summary>
    /// Draws text centered in a rectangle with ellipsis trimming.
    /// </summary>
    public static void DrawTextCentered(Graphics g, string text, Font font, Brush brush, RectangleF rect)
    {
        if (string.IsNullOrEmpty(text)) return;
        g.DrawString(text, font, brush, rect, _centerFormat);
    }

    /// <summary>
    /// Draws text left-aligned in a rectangle with ellipsis trimming.
    /// </summary>
    public static void DrawTextLeft(Graphics g, string text, Font font, Brush brush, RectangleF rect)
    {
        if (string.IsNullOrEmpty(text)) return;
        g.DrawString(text, font, brush, rect, _nearFormat);
    }

    /// <summary>
    /// Draws text right-aligned in a rectangle with ellipsis trimming.
    /// </summary>
    public static void DrawTextRight(Graphics g, string text, Font font, Brush brush, RectangleF rect)
    {
        if (string.IsNullOrEmpty(text)) return;
        g.DrawString(text, font, brush, rect, _farFormat);
    }

    /// <summary>
    /// Measures text with the specified format.
    /// </summary>
    public static SizeF MeasureText(Graphics g, string text, Font font, SizeF layoutArea, StringFormat format)
    {
        return g.MeasureString(text, font, layoutArea, format);
    }

    /// <summary>
    /// Draws a glow effect using a path gradient brush.
    /// </summary>
    public static void DrawGlow(Graphics g, PointF center, float radiusX, float radiusY, Color color, int opacity = 150)
    {
        if (radiusX <= 0f || radiusY <= 0f || opacity <= 0) return;

        var path = _pathPool.Rent();
        try
        {
            path.AddEllipse(
                center.X - radiusX,
                center.Y - radiusY,
                radiusX * 2f,
                radiusY * 2f);

            using var brush = new PathGradientBrush(path)
            {
                CenterPoint = center,
                CenterColor = Color.FromArgb(Net48Polyfills.Clamp(opacity, 0, 255), color),
                SurroundColors = new[] { Color.FromArgb(0, color) },
                FocusScales = new PointF(0.05f, 0.05f)
            };
            g.FillEllipse(brush, center.X - radiusX, center.Y - radiusY, radiusX * 2f, radiusY * 2f);
        }
        finally
        {
            _pathPool.Return(path);
        }
    }

    /// <summary>
    /// Draws a soft blob/gradient ellipse (optimized for particle effects).
    /// </summary>
    public static void DrawBlob(Graphics g, float cx, float cy, float rx, float ry, Color color, float alpha)
    {
        if (rx < 0.5f || ry < 0.5f || alpha <= 0.003f) return;

        var path = _pathPool.Rent();
        try
        {
            path.AddEllipse(cx - rx, cy - ry, rx * 2f, ry * 2f);

            using var brush = new PathGradientBrush(path)
            {
                CenterPoint = new PointF(cx, cy),
                CenterColor = Color.FromArgb((int)(255f * alpha), color),
                SurroundColors = new[] { Color.FromArgb(0, color) }
            };

            var blend = new ColorBlend(3)
            {
                Positions = new[] { 0f, 0.55f, 1f },
                Colors = new[]
                {
                    Color.FromArgb(0, color),
                    Color.FromArgb((int)(255f * alpha * 0.45f), color),
                    Color.FromArgb((int)(255f * alpha), color)
                }
            };
            brush.InterpolationColors = blend;

            g.FillPath(brush, path);
        }
        finally
        {
            _pathPool.Return(path);
        }
    }

    /// <summary>
    /// Draws a glowing line with multiple passes for bloom effect.
    /// </summary>
    public static void DrawGlowLine(Graphics g, PointF[] points, Color color, float coreWidth, float spread, float intensity)
    {
        if (points == null || points.Length < 2) return;

        float[] widths = { coreWidth * spread, coreWidth * spread * 0.55f, coreWidth * spread * 0.25f, coreWidth };
        float[] alphas = { 0.06f, 0.13f, 0.28f, 0.65f };

        for (int i = 0; i < 4; i++)
        {
            using var pen = new Pen(
                Color.FromArgb((int)(255f * alphas[i] * intensity), color),
                widths[i])
            {
                LineJoin = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawLines(pen, points);
        }

        // Bright center line
        using var brightPen = new Pen(
            Color.FromArgb((int)(255f * 0.9f * intensity), Net48Polyfills.Mix(color, Color.White, 0.7f)),
            Math.Max(0.8f, coreWidth * 0.45f))
        {
            LineJoin = LineJoin.Round
        };
        g.DrawLines(brightPen, points);
    }

    /// <summary>
    /// Gets or creates a cached bitmap.
    /// </summary>
    public static Bitmap GetCachedBitmap(string key, Func<Bitmap> factory)
    {
        return _bitmapCache.GetOrCreate(key, factory);
    }

    /// <summary>
    /// Creates a high-quality downsampled bitmap for effects like blur/cover art.
    /// </summary>
    public static Bitmap CreateDownsampled(Image source, int maxWidth, int maxHeight)
    {
        if (source == null) throw new ArgumentNullException(nameof(source));

        float scale = Math.Min(
            maxWidth / (float)source.Width,
            maxHeight / (float)source.Height);

        int w = Math.Max(1, (int)(source.Width * scale));
        int h = Math.Max(1, (int)(source.Height * scale));

        var bmp = new Bitmap(w, h);
        bmp.SetResolution(source.HorizontalResolution, source.VerticalResolution);

        using (var g = Graphics.FromImage(bmp))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(source, 0, 0, w, h);
        }

        return bmp;
    }

    /// <summary>
    /// Draws an image with alpha transparency.
    /// </summary>
    public static void DrawImageAlpha(Graphics g, Image image, RectangleF destRect, float alpha)
    {
        if (alpha <= 0f || image == null) return;
        if (alpha >= 1f)
        {
            g.DrawImage(image, destRect);
            return;
        }

        using var attributes = new ImageAttributes();
        var matrix = new ColorMatrix { Matrix33 = Net48Polyfills.Clamp01(alpha) };
        attributes.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
        g.DrawImage(image, Rectangle.Round(destRect), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
    }

    /// <summary>
    /// Creates a vignette effect (darkened edges).
    /// </summary>
    public static void DrawVignette(Graphics g, RectangleF rect, Color color, float opacity = 0.5f)
    {
        using var brush = new LinearGradientBrush(
            rect,
            Color.FromArgb((int)(255f * opacity), color),
            Color.FromArgb(0, color),
            LinearGradientMode.Vertical);

        var blend = new ColorBlend(3)
        {
            Positions = new[] { 0f, 0.5f, 1f },
            Colors = new[]
            {
                Color.FromArgb((int)(255f * opacity), color),
                Color.FromArgb(0, color),
                Color.FromArgb((int)(255f * opacity), color)
            }
        };
        brush.InterpolationColors = blend;

        g.FillRectangle(brush, rect);
    }

    /// <summary>
    /// Disposes all pooled resources. Call on application shutdown.
    /// </summary>
    public static void DisposePools()
    {
        _pathPool.Dispose();
        _pointListPool.Dispose();
        _bitmapCache.Clear();
    }
}