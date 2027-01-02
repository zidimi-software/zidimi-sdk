using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Helper;

namespace Zidimi.UI.WinForms.Controls.Visualizer.Effects;

/// <summary>
/// Classic: gradient progress bar with glow at playhead.
/// Ported from SeekEffects ClassicSeekBar.
/// </summary>
public sealed class ZClassicVisualizer : ZAudioVisualizerBase
{
    protected override void DrawVisualizer(Graphics g, RectangleF r)
    {
        float px = PlayheadX(r);
        if (px < 2f) return;
        float h = r.Height;
        Color c = PaletteAt(0);

        // Main gradient
        using (var brush = new LinearGradientBrush(
            new RectangleF(0, 0, px + 1f, h),
            ColorHelper.WithAlpha(c, 0.10f),
            ColorHelper.WithAlpha(c, 0.85f),
            LinearGradientMode.Horizontal))
        {
            g.FillRectangle(brush, 0, 0, px, h);
        }

        // Vertical shine
        using (var brush = new LinearGradientBrush(
            new RectangleF(0, 0, px + 1f, h),
            Color.FromArgb(50, 255, 255, 255),
            Color.FromArgb(0, 255, 255, 255),
            LinearGradientMode.Vertical))
        {
            g.FillRectangle(brush, 0, 0, px, h);
        }

        // Playhead glow
        float glowRadius = 46f + 20f * Level;
        DrawHelper.DrawBlob(g, px, h / 2f, glowRadius, h * 0.9f, ColorHelper.Lerp(c, Color.White, 0.3f), 0.55f);

        // Playhead line
        using (var pen = new Pen(Color.FromArgb(225, 255, 255, 255), 2f))
            g.DrawLine(pen, px, 0, px, h);
    }

    private Color PaletteAt(float u)
    {
        int index = (int)(u * (Palette.Length - 1));
        index = Net48Polyfills.Clamp(index, 0, Palette.Length - 1);
        return Palette[index];
    }
}