using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Helper;

namespace Zidimi.UI.WinForms.Controls.Visualizer.Effects;

/// <summary>
/// Liquid: rippling fluid surface at playhead with rising bubbles.
/// Ported from SeekEffects LiquidSeekBar.
/// </summary>
public sealed class ZLiquidVisualizer : ZAudioVisualizerBase
{
    private readonly Bubble[] _bubbles;
    private const int BubbleCount = 22;

    public ZLiquidVisualizer()
    {
        var rnd = new Random(23);
        _bubbles = new Bubble[BubbleCount];
        for (int i = 0; i < BubbleCount; i++)
        {
            _bubbles[i] = new Bubble
            {
                X = (float)rnd.NextDouble(),
                Y = (float)rnd.NextDouble(),
                R = 1.2f + (float)rnd.NextDouble() * 2.6f,
                Speed = 0.12f + (float)rnd.NextDouble() * 0.25f,
                Phase = (float)rnd.NextDouble() * 6.28f
            };
        }
    }

    protected override void DrawVisualizer(Graphics g, RectangleF r)
    {
        float px = PlayheadX(r);
        if (px < 3f) return;

        float h = r.Height;
        float amplitude = h * (0.12f + Level * 0.15f);

        // Background wave layer
        var backEdge = BuildEdge(px, h, amplitude, 1.7f, -9f);
        using (var backBrush = new SolidBrush(ColorHelper.WithAlpha(PaletteAt(1), 0.35f)))
            g.FillPolygon(backBrush, backEdge);

        // Main fluid layer with gradient
        var frontEdge = BuildEdge(px, h, amplitude, 0f, 0f);
        using (var gradBrush = new LinearGradientBrush(
            new RectangleF(0, 0, px + amplitude + 2f, h),
            ColorHelper.WithAlpha(PaletteAt(1), 0.30f),
            ColorHelper.WithAlpha(PaletteAt(0), 0.92f),
            LinearGradientMode.Horizontal))
        {
            g.FillPolygon(gradBrush, frontEdge);
        }

        // Depth shading
        using (var shadeBrush = new LinearGradientBrush(
            new RectangleF(0, 0, px + amplitude, h),
            Color.FromArgb(55, 255, 255, 255),
            Color.FromArgb(60, 0, 0, 0),
            LinearGradientMode.Vertical))
        {
            g.FillPolygon(shadeBrush, frontEdge);
        }

        // Bubbles
        foreach (var b in _bubbles)
        {
            float frac = (FrameTime * b.Speed + b.Y) % 1f;
            float y = h + b.R - frac * (h + 2f * b.R);
            float x = b.X * Math.Max(px - 8f, 1f) + (float)Math.Sin(FrameTime * 1.5f + b.Phase) * 2f;

            using (var bubbleBrush = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
                g.FillEllipse(bubbleBrush, x - b.R, y - b.R, b.R * 2f, b.R * 2f);
            using (var bubblePen = new Pen(Color.FromArgb(120, 255, 255, 255), 1f))
                g.DrawEllipse(bubblePen, x - b.R, y - b.R, b.R * 2f, b.R * 2f);
            using (var highlightBrush = new SolidBrush(Color.FromArgb(190, 255, 255, 255)))
                g.FillEllipse(highlightBrush, x - b.R * 0.4f, y - b.R * 0.5f, b.R * 0.6f, b.R * 0.6f);
        }

        // Surface highlight
        var edgePts = new PointF[frontEdge.Length - 2];
        Array.Copy(frontEdge, 1, edgePts, 0, edgePts.Length);
        using (var edgePen = new Pen(Color.FromArgb(150, 255, 255, 255), 1.5f))
            g.DrawLines(edgePen, edgePts);

        // Central glow at playhead
        DrawHelper.DrawBlob(g, px, h / 2f, 20f, h, PaletteAt(0), 0.5f);
    }

    private PointF[] BuildEdge(float px, float h, float amp, float phase, float yShift)
    {
        int rows = (int)(h / 2f) + 1;
        var pts = new PointF[rows + 3];
        pts[0] = new PointF(0, -1);
        for (int i = 0; i <= rows; i++)
        {
            float y = i * (h / rows);
            float x = px + yShift
                    + (float)Math.Sin(y * 0.42f + FrameTime * 3.2f + phase) * amp
                    + (float)Math.Sin(y * 0.9f - FrameTime * 2.1f + phase) * amp * 0.45f;
            pts[i + 1] = new PointF(x, y);
        }
        pts[^1] = new PointF(0, h + 1);
        return pts;
    }

    private struct Bubble
    {
        public float X, Y, R, Speed, Phase;
    }

    private Color PaletteAt(float u)
    {
        int index = (int)(u * (Palette.Length - 1));
        index = Net48Polyfills.Clamp(index, 0, Palette.Length - 1);
        return Palette[index];
    }
}