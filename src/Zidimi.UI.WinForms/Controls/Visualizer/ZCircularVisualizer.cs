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
/// Circular/radial audio visualizer.
/// </summary>
[ToolboxBitmap(typeof(Control))]
public sealed class ZCircularVisualizer : ZAudioVisualizerBase
{
    #region Fields

    private int _barCount = 60;
    private float _innerRadius = 0.3f;
    private float _outerRadius = 0.9f;
    private float _barWidth = 2f;
    private bool _rotate = true;
    private float _rotationSpeed = 0.5f;
    private bool _gradient = true;
    private bool _circularProgress;
    private bool _showProgress = true;

    #endregion

    #region Constructor

    public ZCircularVisualizer()
    {
        Style = VisualizerStyle.Circular;
        _circularProgress = true;
        Size = new Size(120, 120);
        MinimumSize = new Size(60, 60);
    }

    #endregion

    #region Properties

    [Category("Appearance"), DefaultValue(60)]
    [Description("Number of radial bars.")]
    public int BarCount
    {
        get => _barCount;
        set { _barCount = Net48Polyfills.Clamp(value, 8, 360); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(0.3f)]
    [Description("Inner radius as fraction (0-1).")]
    public float InnerRadius
    {
        get => _innerRadius;
        set { _innerRadius = Net48Polyfills.Clamp(value, 0f, 0.9f); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(0.9f)]
    [Description("Outer radius as fraction (0-1).")]
    public float OuterRadius
    {
        get => _outerRadius;
        set { _outerRadius = Net48Polyfills.Clamp(value, 0.1f, 1f); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(2f)]
    [Description("Bar width.")]
    public float BarWidth
    {
        get => _barWidth;
        set { _barWidth = Math.Max(0.5f, value); Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(true)]
    [Description("Rotate visualization.")]
    public bool Rotate
    {
        get => _rotate;
        set { _rotate = value; Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(0.5f)]
    [Description("Rotation speed.")]
    public float RotationSpeed
    {
        get => _rotationSpeed;
        set { _rotationSpeed = Math.Max(0f, value); }
    }

    [Category("Appearance"), DefaultValue(true)]
    [Description("Use gradient.")]
    public bool Gradient
    {
        get => _gradient;
        set { _gradient = value; Invalidate(); }
    }

    #endregion

    #region Core Overrides

    protected override void DrawVisualizer(Graphics g, RectangleF bounds)
    {
        float cx = bounds.Left + bounds.Width / 2f;
        float cy = bounds.Top + bounds.Height / 2f;
        float radius = Math.Min(bounds.Width, bounds.Height) / 2f;

        float innerR = radius * _innerRadius;
        float outerR = radius * _outerRadius;

        float angleStep = 360f / _barCount;
        float rotation = _rotate ? Phase * _rotationSpeed * 180f / (float)Math.PI : 0f;

        for (int i = 0; i < _barCount; i++)
        {
            float angle = rotation + i * angleStep - 90f; // Start from top
            float rad = angle * (float)Math.PI / 180f;

            float value = GetCircularBarValue(i);
            float barLength = innerR + (outerR - innerR) * value;

            float x1 = cx + innerR * (float)Math.Cos(rad);
            float y1 = cy + innerR * (float)Math.Sin(rad);
            float x2 = cx + barLength * (float)Math.Cos(rad);
            float y2 = cy + barLength * (float)Math.Sin(rad);

            DrawRadialBar(g, x1, y1, x2, y2, angle);
        }

        // Draw progress ring if enabled
        if (_circularProgress && _showProgress)
        {
            DrawProgressRing(g, cx, cy, outerR + 4);
        }
    }

    private float GetCircularBarValue(int index)
    {
        if (!HasSpectrumData)
        {
            float phase = Phase + index * 0.1f;
            return 0.2f + 0.4f * Math.Abs((float)Math.Sin(phase)) + 0.2f * AudioLevel;
        }

        int spectrumIndex = (int)(index / (float)_barCount * SpectrumCount);
        return GetSpectrumValue(spectrumIndex);
    }

    private void DrawRadialBar(Graphics g, float x1, float y1, float x2, float y2, float angle)
    {
        using var pen = new Pen(_accentColor, _barWidth)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        if (_gradient)
        {
            var brush = new LinearGradientBrush(
                new PointF(x1, y1), new PointF(x2, y2),
                _accentColor, _secondaryColor);
            pen.Brush = brush;
        }

        g.DrawLine(pen, x1, y1, x2, y2);
    }

    private void DrawProgressRing(Graphics g, float cx, float cy, float radius)
    {
        float sweep = _progress * 360f;

        // Background ring
        using var bgPen = new Pen(Color.FromArgb(60, _accentColor), _barWidth + 1)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawEllipse(bgPen, cx - radius, cy - radius, radius * 2, radius * 2);

        // Progress arc
        using var progPen = new Pen(_accentColor, _barWidth + 1)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawArc(progPen, cx - radius, cy - radius, radius * 2, radius * 2, -90, sweep);
    }

    #endregion

    #region Cleanup

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
    }

    #endregion
}