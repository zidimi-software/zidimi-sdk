using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Zidimi.UI.WinForms.Helper;

/// <summary>
/// Color manipulation helpers: blending, HSV conversion, palette operations, easing.
/// </summary>
public static class ColorHelper
{
    /// <summary>
    /// Linear interpolation between two colors.
    /// </summary>
    public static Color Lerp(Color a, Color b, float t)
    {
        t = Clamp01(t);
        return Color.FromArgb(
            (int)Lerp(a.A, b.A, t),
            (int)Lerp(a.R, b.R, t),
            (int)Lerp(a.G, b.G, t),
            (int)Lerp(a.B, b.B, t));
    }

    /// <summary>
    /// Linear interpolation for float.
    /// </summary>
    public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);

    /// <summary>
    /// Clamps value to [0, 1].
    /// </summary>
    public static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);

    /// <summary>
    /// Smoothstep (cubic Hermite) interpolation: 3t² - 2t³.
    /// </summary>
    public static float SmoothStep(float t)
    {
        t = Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    /// <summary>
    /// Smootherstep (quintic): 6t⁵ - 15t⁴ + 10t³.
    /// </summary>
    public static float SmootherStep(float t)
    {
        t = Clamp01(t);
        return t * t * t * (t * (t * 6f - 15f) + 10f);
    }

    /// <summary>
    /// Adjusts color alpha.
    /// </summary>
    public static Color WithAlpha(Color c, float alpha) => Color.FromArgb((int)(255f * Clamp01(alpha)), c.R, c.G, c.B);

    /// <summary>
    /// Darkens a color by multiplying RGB by (1 - amount).
    /// </summary>
    public static Color Darken(Color c, float amount)
    {
        amount = Clamp01(amount);
        return Color.FromArgb(c.A,
            (int)(c.R * (1f - amount)),
            (int)(c.G * (1f - amount)),
            (int)(c.B * (1f - amount)));
    }

    /// <summary>
    /// Lightens a color by blending with white.
    /// </summary>
    public static Color Lighten(Color c, float amount)
    {
        amount = Clamp01(amount);
        return Color.FromArgb(c.A,
            (int)(c.R + (255 - c.R) * amount),
            (int)(c.G + (255 - c.G) * amount),
            (int)(c.B + (255 - c.B) * amount));
    }

    /// <summary>
    /// Converts RGB to HSV.
    /// </summary>
    public static void ToHsv(Color c, out float h, out float s, out float v)
    {
        float r = c.R / 255f, g = c.G / 255f, b = c.B / 255f;
        float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
        float d = max - min;
        v = max;
        s = max <= 0f ? 0f : d / max;
        if (d < 1e-6f) h = 0f;
        else if (max == r) h = 60f * (((g - b) / d) % 6f);
        else if (max == g) h = 60f * ((b - r) / d + 2f);
        else h = 60f * ((r - g) / d + 4f);
        if (h < 0f) h += 360f;
    }

    /// <summary>
    /// Creates color from HSV.
    /// </summary>
    public static Color FromHsv(float h, float s, float v, float a = 1f)
    {
        h = h % 360f; if (h < 0f) h += 360f;
        s = Clamp01(s); v = Clamp01(v); a = Clamp01(a);
        float c = v * s;
        float x = c * (1f - Math.Abs((h / 60f) % 2f - 1f));
        float m = v - c;
        float r, g, b;
        if (h < 60f) { r = c; g = x; b = 0; }
        else if (h < 120f) { r = x; g = c; b = 0; }
        else if (h < 180f) { r = 0; g = c; b = x; }
        else if (h < 240f) { r = 0; g = x; b = c; }
        else if (h < 300f) { r = x; g = 0; b = c; }
        else { r = c; g = 0; b = x; }
        return Color.FromArgb((int)(a * 255f), (int)((r + m) * 255f), (int)((g + m) * 255f), (int)((b + m) * 255f));
    }

    /// <summary>
    /// Simple 1D hash for procedural noise.
    /// </summary>
    public static float Hash(int n)
    {
        unchecked
        {
            n = (n << 13) ^ n;
            int t = (n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff;
            return t / 2147483647f;
        }
    }

    /// <summary>
    /// Smooth 1D noise (value noise with smoothstep interpolation).
    /// </summary>
    public static float Noise1(float x)
    {
        int i = (int)Math.Floor(x);
        float f = x - i;
        f = SmoothStep(f);
        return Lerp(Hash(i), Hash(i + 1), f);
    }

    /// <summary>
    /// Fractal Brownian Motion (fBm) noise.
    /// </summary>
    public static float Fbm(float x, int octaves = 4, float persistence = 0.5f, float lacunarity = 2f)
    {
        float sum = 0f, amp = 1f, freq = 1f, max = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += Noise1(x * freq) * amp;
            max += amp;
            amp *= persistence;
            freq *= lacunarity;
        }
        return sum / max;
    }

    /// <summary>
    /// Generates a color palette from an image using HSV-based k-means clustering.
    /// Returns 5 dominant colors with good saturation/value.
    /// </summary>
    public static Color[] ExtractPalette(Image image, int colorCount = 5, int sampleSize = 24)
    {
        const int MAX_BINS = 512;
        int[] count = new int[MAX_BINS];
        long[] sumR = new long[MAX_BINS], sumG = new long[MAX_BINS], sumB = new long[MAX_BINS];

        try
        {
            using var bmp = new Bitmap(sampleSize, sampleSize);
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(image, new Rectangle(0, 0, sampleSize, sampleSize));
            }

            for (int y = 0; y < sampleSize; y++)
            {
                for (int x = 0; x < sampleSize; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    int bin = ((c.R >> 5) << 6) | ((c.G >> 5) << 3) | (c.B >> 5);
                    count[bin]++;
                    sumR[bin] += c.R;
                    sumG[bin] += c.G;
                    sumB[bin] += c.B;
                }
            }
        }
        catch
        {
            return DefaultPalette;
        }

        var picked = new List<Color>();
        bool[] used = new bool[MAX_BINS];

        for (int n = 0; n < colorCount; n++)
        {
            int bestBin = -1;
            double bestScore = 0;

            for (int k = 0; k < MAX_BINS; k++)
            {
                if (count[k] == 0 || used[k]) continue;

                Color c = Color.FromArgb((int)(sumR[k] / count[k]), (int)(sumG[k] / count[k]), (int)(sumB[k] / count[k]));

                // Check similarity to already picked colors
                bool similar = false;
                foreach (var p in picked)
                {
                    int dr = p.R - c.R, dg = p.G - c.G, db = p.B - c.B;
                    if (Math.Sqrt(dr * dr + dg * dg + db * db) < 70) { similar = true; break; }
                }
                if (similar) continue;

                ToHsv(c, out float h, out float s, out float v);
                double score = count[k] * (0.25 + s) * (0.4 + v);
                if (score > bestScore) { bestScore = score; bestBin = k; }
            }

            if (bestBin < 0) break;
            used[bestBin] = true;
            Color cc = Color.FromArgb((int)(sumR[bestBin] / count[bestBin]), (int)(sumG[bestBin] / count[bestBin]), (int)(sumB[bestBin] / count[bestBin]));
            ToHsv(cc, out float hh, out float ss, out float vv);
            // Ensure minimum saturation and value for vibrant UI colors
            picked.Add(FromHsv(hh, Math.Max(ss, 0.25f), Math.Max(vv, 0.55f), 1f));
        }

        // Fill remaining with hue-shifted variants
        while (picked.Count < colorCount)
        {
            Color baseColor = picked.Count > 0 ? picked[0] : DefaultPalette[0];
            ToHsv(baseColor, out float h, out float s, out float v);
            picked.Add(FromHsv(h + 40f * picked.Count, Math.Max(s, 0.5f), Math.Max(v, 0.8f), 1f));
        }

        return picked.ToArray();
    }

    /// <summary>
    /// Gets color from palette by index with wrapping.
    /// </summary>
    public static Color PaletteColor(Color[] palette, int index)
    {
        if (palette == null || palette.Length == 0) return DefaultPalette[0];
        return palette[((index % palette.Length) + palette.Length) % palette.Length];
    }

    /// <summary>
    /// Interpolates between palette colors by normalized position (0..1).
    /// </summary>
    public static Color PaletteAt(Color[] palette, float u)
    {
        if (palette == null || palette.Length == 0) return DefaultPalette[0];
        int n = palette.Length;
        float f = Clamp01(u) * (n - 1);
        int i = (int)f;
        if (i >= n - 1) return palette[n - 1];
        return Lerp(palette[i], palette[i + 1], f - i);
    }

    /// <summary>
    /// Default fallback palette (purple, amber, pink, cyan, emerald).
    /// </summary>
    public static readonly Color[] DefaultPalette = new[]
    {
        Color.FromArgb(139, 92, 246),   // Violet
        Color.FromArgb(245, 158, 11),   // Amber
        Color.FromArgb(236, 72, 153),   // Pink
        Color.FromArgb(56, 189, 248),   // Cyan
        Color.FromArgb(52, 211, 153)    // Emerald
    };

    /// <summary>
    /// Creates a gradient brush from a color array.
    /// </summary>
    public static LinearGradientBrush CreateGradientBrush(RectangleF bounds, Color[] colors, LinearGradientMode mode = LinearGradientMode.Horizontal)
    {
        if (colors == null || colors.Length == 0) colors = DefaultPalette;
        var brush = new LinearGradientBrush(bounds, colors[0], colors[^1], mode);
        if (colors.Length > 2)
        {
            var blend = new ColorBlend(colors.Length);
            for (int i = 0; i < colors.Length; i++)
            {
                blend.Positions[i] = i / (float)(colors.Length - 1);
                blend.Colors[i] = colors[i];
            }
            brush.InterpolationColors = blend;
        }
        return brush;
    }

    /// <summary>
    /// Returns black or white depending on which provides better contrast against the background.
    /// </summary>
    public static Color GetContrastColor(Color background)
    {
        return background.GetBrightness() > 0.5f ? Color.Black : Color.White;
    }
}