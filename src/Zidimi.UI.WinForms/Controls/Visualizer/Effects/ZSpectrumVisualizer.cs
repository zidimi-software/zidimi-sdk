using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Helper;

namespace Zidimi.UI.WinForms.Controls.Visualizer.Effects;

/// <summary>
/// Frequency spectrum bars (equalizer style).
/// Ported from SeekEffects SpectrumSeekBar.
/// </summary>
public sealed class ZSpectrumVisualizer : ZAudioVisualizerBase
{
    private const int BarCount = 48;
    private const int MinBarWidth = 2;
    private readonly float[] _barHeights = new float[BarCount];
    private readonly float[] _barDecay = new float[BarCount];

    public ZSpectrumVisualizer()
    {
        for (int i = 0; i < BarCount; i++) _barDecay[i] = 1f;
    }

    protected override void DrawVisualizer(Graphics g, RectangleF r)
    {
        float px = PlayheadX(r);
        float barWidth = Math.Max(MinBarWidth, (r.Width - (BarCount - 1)) / (float)BarCount);
        float gap = 1f;
        float pitch = barWidth + gap;
        float baseX = (r.Width - (BarCount * pitch - gap)) / 2f;

        // Update bar heights based on spectrum
        for (int i = 0; i < BarCount; i++)
        {
            float u = (i + 0.5f) / BarCount;
            float target = Band(u) * r.Height * 0.9f;

            // Attack/decay
            if (target > _barHeights[i])
                _barHeights[i] = Math.Min(target, _barHeights[i] + Level * 30f);
            else
                _barHeights[i] = Math.Max(target, _barHeights[i] * 0.92f);

            _barHeights[i] = Math.Max(1f, _barHeights[i]);
        }

        // Draw bars
        for (int i = 0; i < BarCount; i++)
        {
            float x = baseX + i * pitch;
            float h = _barHeights[i];
            float y = r.Bottom - h;
            float u = (i + 0.5f) / BarCount;

            bool played = x + barWidth <= px;
            float near = (float)Math.Exp(-Math.Abs(x + barWidth / 2 - px) / 50f);

            using var brush = new SolidBrush(played
                ? ColorHelper.Lerp(PaletteAt(u), Color.White, near * 0.6f)
                : Color.FromArgb(100, PaletteAt(u)));

            g.FillRectangle(brush, x, y, barWidth, h);

            // Top cap highlight
            if (played && near > 0.5f)
            {
                using var capBrush = new SolidBrush(Color.FromArgb((int)(180 * near), 255, 255, 255));
                g.FillRectangle(capBrush, x, y, barWidth, 2f);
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