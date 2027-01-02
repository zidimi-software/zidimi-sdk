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
/// Vertical bars audio visualizer (classic spectrum analyzer style).
/// </summary>
[ToolboxBitmap(typeof(Control))]
public sealed class ZBarsVisualizer : ZAudioVisualizerBase
{
    #region Fields

    private int _barCount = 64;
    private int _barWidth = 3;
    private int _barSpacing = 2;
    private float _barMaxHeight = 0.9f;
    private float _fallSpeed = 0.85f;
    private float[] _peakValues = [];
    private float[] _fallValues = [];
    private bool _mirrored = false;
    private bool _gradient = true;
    private Color _peakColor = ZidimiStyle.Primary;
    private int _peakHoldTime = 500;
    private DateTime[] _peakTimes = [];

    #endregion

    #region Constructor

    public ZBarsVisualizer()
    {
        Style = VisualizerStyle.Bars;
        Size = new Size(300, 60);
        InitializePeaks();
    }

    private void InitializePeaks()
    {
        _peakValues = new float[_barCount];
        _fallValues = new float[_barCount];
        _peakTimes = new DateTime[_barCount];
    }

    #endregion

    #region Properties

    [Category("Appearance"), DefaultValue(64)]
    [Description("Number of bars.")]
    public int BarCount
    {
        get => _barCount;
        set { _barCount = Net48Polyfills.Clamp(value, 1, 256); InitializePeaks(); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(3)]
    [Description("Bar width in pixels.")]
    public int BarWidth
    {
        get => _barWidth;
        set { _barWidth = Math.Max(1, value); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(2)]
    [Description("Spacing between bars.")]
    public int BarSpacing
    {
        get => _barSpacing;
        set { _barSpacing = Math.Max(0, value); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(0.9f)]
    [Description("Maximum bar height as fraction of control height.")]
    public float BarMaxHeight
    {
        get => _barMaxHeight;
        set { _barMaxHeight = Net48Polyfills.Clamp(value, 0.1f, 1f); Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(0.85f)]
    [Description("Peak fall speed (0-1).")]
    public float FallSpeed
    {
        get => _fallSpeed;
        set { _fallSpeed = Net48Polyfills.Clamp(value, 0f, 1f); }
    }

    [Category("Appearance"), DefaultValue(false)]
    [Description("Mirror bars vertically.")]
    public bool Mirrored
    {
        get => _mirrored;
        set { _mirrored = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(true)]
    [Description("Use gradient fill.")]
    public bool Gradient
    {
        get => _gradient;
        set { _gradient = value; Invalidate(); }
    }

    [Category("Colors")]
    [Description("Peak indicator color.")]
    public Color PeakColor
    {
        get => _peakColor;
        set { _peakColor = value; Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(500)]
    [Description("Peak hold time in milliseconds.")]
    public int PeakHoldTime
    {
        get => _peakHoldTime;
        set { _peakHoldTime = Math.Max(50, value); }
    }

    #endregion

    #region Core Overrides

    protected override void DrawVisualizer(Graphics g, RectangleF bounds)
    {
        if (_barCount <= 0) return;

        // Calculate layout
        int totalWidth = _barCount * _barWidth + (_barCount - 1) * _barSpacing;
        float startX = bounds.Left + (bounds.Width - totalWidth) / 2f;
        float maxHeight = bounds.Height * _barMaxHeight;
        float centerY = bounds.Top + bounds.Height / 2f;

        // Update peaks
        UpdatePeaks();

        for (int i = 0; i < _barCount; i++)
        {
            float x = startX + i * (_barWidth + _barSpacing);
            float value = GetBarValue(i);
            float barHeight = value * maxHeight;
            float peakHeight = _peakValues[i] * maxHeight;

            // Draw bar
            DrawBar(g, x, centerY, barHeight, peakHeight, bounds.Height);
        }
    }

    private float GetBarValue(int index)
    {
        if (!HasSpectrumData)
        {
            // Generate pseudo-random visualization based on phase
            float phase = Phase + index * 0.1f;
            return 0.15f + 0.35f * Math.Abs((float)Math.Sin(phase)) + 0.2f * AudioLevel;
        }

        // Map spectrum data to bars
        int spectrumIndex = (int)(index / (float)_barCount * SpectrumCount);
        return GetSpectrumValue(spectrumIndex);
    }

    private void UpdatePeaks()
    {
        var now = DateTime.Now;
        for (int i = 0; i < _barCount; i++)
        {
            float value = GetBarValue(i);

            if (value > _peakValues[i])
            {
                _peakValues[i] = value;
                _fallValues[i] = value;
                _peakTimes[i] = now;
            }
            else
            {
                // Check peak hold
                if ((now - _peakTimes[i]).TotalMilliseconds > _peakHoldTime)
                {
                    _fallValues[i] *= _fallSpeed;
                    _peakValues[i] = Math.Max(_peakValues[i], _fallValues[i]);
                }
            }
        }
    }

    private void DrawBar(Graphics g, float x, float centerY, float height, float peakHeight, float controlHeight)
    {
        var rect = new RectangleF(x, centerY - height / 2f, _barWidth, height);
        var peakRect = new RectangleF(x, centerY - peakHeight / 2f, _barWidth, 2f);

        if (_mirrored)
        {
            // Draw mirrored (top and bottom)
            DrawSingleBar(g, rect);
            var mirroredRect = new RectangleF(x, centerY - height / 2f, _barWidth, -height);
            DrawSingleBar(g, mirroredRect);
        }
        else
        {
            DrawSingleBar(g, rect);
        }

        // Draw peak indicator
        if (peakHeight > height + 2)
        {
            using var peakBrush = new SolidBrush(_peakColor);
            g.FillRectangle(peakBrush, peakRect);
        }
    }

    private void DrawSingleBar(Graphics g, RectangleF rect)
    {
        if (rect.Height < 1) return;

        int radius = Math.Min(_barWidth / 2, 2);
        using var path = DrawHelper.CreateRoundedPath(rect, radius);

        if (_gradient)
        {
            using var brush = new LinearGradientBrush(
                rect,
                _accentColor,
                _secondaryColor,
                LinearGradientMode.Vertical);
            g.FillPath(brush, path);
        }
        else
        {
            using var brush = new SolidBrush(_accentColor);
            g.FillPath(brush, path);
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