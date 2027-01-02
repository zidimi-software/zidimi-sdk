using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Helper;

namespace Zidimi.UI.WinForms.Controls.Visualizer.Effects;

/// <summary>
/// SoundCloud-style waveform bars with playhead highlighting.
/// Ported from SeekEffects WaveformSeekBar.
/// </summary>
public sealed class ZWaveformVisualizer : ZAudioVisualizerBase
{
    private const int BarWidth = 2, Gap = 1, Pitch = BarWidth + Gap;
    private float[]? _customPeaks;

    /// <summary>
    /// Sets pre-computed waveform peaks (0..1) for the entire track.
    /// </summary>
    public void SetWaveform(float[]? peaks)
    {
        _customPeaks = (peaks != null && peaks.Length > 0) ? peaks : null;
        Invalidate();
    }

    protected override void DrawVisualizer(Graphics g, RectangleF r)
    {
        float px = PlayheadX(r);
        var peaks = GetPeaks();
        int n = (int)(r.Width / Pitch);
        if (n < 2) return;

        float h = r.Height, cy = h / 2f;
        float maxHalf = h / 2f - 2f;

        g.SmoothingMode = SmoothingMode.None;
        using var brush = new SolidBrush(Color.White);

        for (int i = 0; i < n; i++)
        {
            float u = i / (float)(n - 1);
            int lo = (int)(i * (long)peaks.Length / n);
            int hi = Math.Max(lo + 1, (int)((i + 1) * (long)peaks.Length / n));
            float v = 0f;
            for (int k = lo; k < hi && k < peaks.Length; k++) v = Math.Max(v, peaks[k]);

            float x = i * Pitch + (r.Width - n * Pitch + Gap) / 2f;
            bool played = x + BarWidth <= px;
            float near = (float)Math.Exp(-Math.Abs(x - px) / 40f);
            float half = Math.Max(1.5f, v * maxHalf * (1f + 0.35f * Level * near));
            half = Math.Min(half, h / 2f - 1f);

            if (played)
                brush.Color = near > 0.9f ? Color.White : ColorHelper.Lerp(PaletteAt(u), Color.White, near * 0.5f);
            else
                brush.Color = Color.FromArgb(95, 150, 150, 165);

            g.FillRectangle(brush, (int)x, (int)(cy - half), BarWidth, (int)Math.Ceiling(half * 2f));
        }
        g.SmoothingMode = SmoothingMode.AntiAlias;
    }

    private float[] GetPeaks()
    {
        if (_customPeaks != null) return _customPeaks;

        // Procedural waveform for demo
        var p = new float[600];
        for (int i = 0; i < p.Length; i++)
        {
            float env = 0.55f + 0.45f * (float)Math.Sin(i * 0.011f + 1f);
            float v = 0.5f * ColorHelper.Noise1(i * 0.08f) + 0.3f * ColorHelper.Noise1(i * 0.31f + 9f) + 0.2f * ColorHelper.Hash(i);
            p[i] = ColorHelper.Clamp01(0.12f + v * env);
        }
        _customPeaks = p;
        return p;
    }

    private Color PaletteAt(float u)
    {
        int index = (int)(u * (Palette.Length - 1));
        index = Net48Polyfills.Clamp(index, 0, Palette.Length - 1);
        return Palette[index];
    }
}