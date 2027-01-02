using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;

namespace Zidimi.UI.WinForms.Controls.Visualizer.Effects;

/// <summary>
/// Smooth animated bars - modern equalizer visualization.
/// Based on MusicVisualizerControls ZBarsVisualizer.
/// </summary>
public sealed class ZBarsVisualizer : ZAudioVisualizerBase
{
    private const int BarCount = 64;
    private readonly float[] _heights = new float[BarCount];
    private readonly float[] _velocities = new float[BarCount];

    protected override void DrawVisualizer(Graphics g, RectangleF r)
    {
        float px = PlayheadX(r);
        float barWidth = Math.Max(2f, (r.Width - (BarCount - 1) * 1.5f) / BarCount);
        float gap = 1.5f;
        float pitch = barWidth + gap;
        float startX = (r.Width - (BarCount * pitch - gap)) / 2f;

        for (int i = 0; i < BarCount; i++)
        {
            float u = (i + 0.5f) / BarCount;
            float spectrumVal = Band(u);
            float targetHeight = spectrumVal * r.Height * 0.85f + 4f;

            // Spring physics
            _velocities[i] += (targetHeight - _heights[i]) * 0.3f - _velocities[i] * 0.15f;
            _heights[i] += _velocities[i];
            _heights[i] = Math.Max(2f, Math.Min(r.Height * 0.9f, _heights[i]));

            float x = startX + i * pitch;
            float y = r.Bottom - _heights[i];
            float centerY = r.Top + r.Height / 2f;

            bool played = x + barWidth <= px;
            float near = (float)Math.Exp(-Math.Abs(x + barWidth / 2 - px) / 40f);

            Color barColor = played
                ? ColorHelper.Lerp(PaletteAt(u), Color.White, near * 0.5f)
                : Color.FromArgb(80, PaletteAt(u));

            // Rounded bar
            using var path = DrawHelper.CreateRoundedPath(
                new RectangleF(x, y, barWidth, _heights[i]),
                new CornerRadius((int)(barWidth / 2f)));
            using var brush = new SolidBrush(barColor);
            g.FillPath(brush, path);

            // Glow on played bars near playhead
            if (played && near > 0.7f)
            {
                DrawHelper.DrawBlob(g, x + barWidth / 2f, centerY, barWidth * 2f, _heights[i] * 0.5f, PaletteAt(u), near * 0.3f);
            }
        }
    }

    private Color PaletteAt(float u)
    {
        int index = (int)(u * (Palette.Length - 1));
        index = Net48Polyfills.Clamp(index, 0, Palette.Length - 1);
        return Palette[index];
    }
}