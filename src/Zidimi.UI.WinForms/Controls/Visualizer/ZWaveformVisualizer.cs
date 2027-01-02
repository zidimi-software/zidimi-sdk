using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Visualizer;

/// <summary>
/// Waveform line visualizer (oscilloscope style).
/// </summary>
[ToolboxBitmap(typeof(Control))]
public sealed class ZWaveformVisualizer : ZAudioVisualizerBase
{
    #region Fields

    private int _sampleCount = 512;
    private float _lineWidth = 1.5f;
    private bool _fillArea = true;
    private float _amplitude = 1f;
    private bool _centered = true;
    private Color _fillColor = ZidimiStyle.Primary;
    private int _fillOpacity = 60;

    #endregion

    #region Constructor

    public ZWaveformVisualizer()
    {
        Style = VisualizerStyle.Waveform;
        Size = new Size(400, 80);
    }

    #endregion

    #region Properties

    [Category("Appearance"), DefaultValue(512)]
    [Description("Number of waveform samples to display.")]
    public int SampleCount
    {
        get => _sampleCount;
        set { _sampleCount = Net48Polyfills.Clamp(value, 64, 4096); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(1.5f)]
    [Description("Line width.")]
    public float LineWidth
    {
        get => _lineWidth;
        set { _lineWidth = Math.Max(0.5f, value); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(true)]
    [Description("Fill area under waveform.")]
    public bool FillArea
    {
        get => _fillArea;
        set { _fillArea = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(1f)]
    [Description("Waveform amplitude multiplier.")]
    public float Amplitude
    {
        get => _amplitude;
        set { _amplitude = Math.Max(0.1f, value); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(true)]
    [Description("Center waveform vertically.")]
    public bool Centered
    {
        get => _centered;
        set { _centered = value; Invalidate(); }
    }

    [Category("Colors")]
    [Description("Fill color.")]
    public Color FillColor
    {
        get => _fillColor;
        set { _fillColor = value; Invalidate(); }
    }

    [Category("Colors"), DefaultValue(60)]
    [Description("Fill opacity (0-255).")]
    public int FillOpacity
    {
        get => _fillOpacity;
        set { _fillOpacity = Net48Polyfills.Clamp(value, 0, 255); Invalidate(); }
    }

    #endregion

    #region Core Overrides

    protected override void DrawVisualizer(Graphics g, RectangleF bounds)
    {
        if (!HasWaveformData && WaveformCount == 0) return;

        int samples = Math.Min(_sampleCount, WaveformCount > 0 ? WaveformCount : 512);
        float centerY = bounds.Top + bounds.Height / 2f;
        float maxAmplitude = bounds.Height / 2f * _amplitude;

        var points = new PointF[samples];
        var fillPoints = new PointF[samples + 2];

        for (int i = 0; i < samples; i++)
        {
            float x = bounds.Left + (i / (float)(samples - 1)) * bounds.Width;
            float value = GetWaveformValue(i) * maxAmplitude;

            float y = _centered ? centerY - value : bounds.Bottom - value;
            points[i] = new PointF(x, y);
            fillPoints[i] = new PointF(x, y);
        }

        // Close fill path
        if (_fillArea)
        {
            fillPoints[samples] = new PointF(bounds.Right, _centered ? centerY : bounds.Bottom);
            fillPoints[samples + 1] = new PointF(bounds.Left, _centered ? centerY : bounds.Bottom);
        }

        // Draw fill
        if (_fillArea && samples > 2)
        {
            using var fillPath = new GraphicsPath();
            fillPath.AddCurve(fillPoints, 0.5f);
            fillPath.CloseFigure();

            using var brush = new SolidBrush(Color.FromArgb(_fillOpacity, _fillColor));
            g.FillPath(brush, fillPath);
        }

        // Draw line
        if (samples > 1)
        {
            using var pen = new Pen(_accentColor, _lineWidth)
            {
                LineJoin = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };

            // Smooth curve
            g.DrawCurve(pen, points, 0.5f);

            // Mirror line if centered
            if (_centered)
            {
                var mirroredPoints = new PointF[samples];
                for (int i = 0; i < samples; i++)
                {
                    mirroredPoints[i] = new PointF(points[i].X, centerY + (centerY - points[i].Y));
                }
                g.DrawCurve(pen, mirroredPoints, 0.5f);
            }
        }
    }

    #endregion

    #region Cleanup

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
    }

    #endregion
}