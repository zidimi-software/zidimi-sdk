using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Gauge;

/// <summary>
/// Circular gauge / progress indicator with modern styling.
/// </summary>
[ToolboxBitmap(typeof(Control))]
[DefaultEvent("ValueChanged")]
public class ZGauge : ZControl
{
    #region Fields

    private float _value = 0f;
    private float _minValue = 0f;
    private float _maxValue = 100f;
    private GaugeStyle _style = GaugeStyle.Circular;
    private int _thickness = 8;
    private bool _showText = true;
    private string _format = "F0";
    private string _suffix = "";
    private GaugeCapStyle _capStyle = GaugeCapStyle.Round;

    // Animation
    private float _animatedValue = 0f;
    private float _targetValue = 0f;

    #endregion

    #region Events

    public event EventHandler<GaugeValueChangedEventArgs>? ValueChanged;

    #endregion

    #region Constructor

    public ZGauge()
    {
        Size = new Size(100, 100);
        MinimumSize = new Size(40, 40);

        AnimationManager.Singular = true;
        AnimationManager.Increment = 0.08;
        AnimationManager.AnimationType = AnimationType.EaseOut;
        AnimationManager.AnimationProgress += (_, _) => Invalidate();
    }

    #endregion

    #region Properties

    [Category("Behavior"), DefaultValue(0f)]
    public float Value
    {
        get => _value;
        set
        {
            value = Net48Polyfills.Clamp(value, _minValue, _maxValue);
            if (Math.Abs(_value - value) < 0.001f) return;
            _value = value;
            _targetValue = GetNormalizedValue();
            AnimationManager.StartAnimation(AnimationDirection.In);
            ValueChanged?.Invoke(this, new GaugeValueChangedEventArgs(_value));
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(0f)]
    public float MinValue
    {
        get => _minValue;
        set { _minValue = value; Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(100f)]
    public float MaxValue
    {
        get => _maxValue;
        set { _maxValue = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(GaugeStyle.Circular)]
    public GaugeStyle Style
    {
        get => _style;
        set { _style = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(8)]
    public int Thickness
    {
        get => _thickness;
        set { _thickness = Math.Max(1, value); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowText
    {
        get => _showText;
        set { _showText = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue("F0")]
    public string Format
    {
        get => _format;
        set { _format = value ?? "F0"; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue("")]
    public string Suffix
    {
        get => _suffix;
        set { _suffix = value ?? ""; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(GaugeCapStyle.Round)]
    public GaugeCapStyle CapStyle
    {
        get => _capStyle;
        set { _capStyle = value; Invalidate(); }
    }

    #endregion

    #region Core Overrides

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        DrawHelper.ApplyQualityGraphics(g);

        // Animate value
        if (AnimationManager.IsAnimating)
        {
            _animatedValue = (float)AnimationManager.GetProgress() * _targetValue;
        }
        else
        {
            _animatedValue = _targetValue;
        }

        var bounds = ClientRectangle;
        int padding = _thickness + 4;
        var gaugeRect = new RectangleF(
            bounds.X + padding,
            bounds.Y + padding,
            bounds.Width - padding * 2,
            bounds.Height - padding * 2);

        float radius = Math.Min(gaugeRect.Width, gaugeRect.Height) / 2f;
        PointF center = new PointF(gaugeRect.Left + radius, gaugeRect.Top + radius);

        // Colors
        Color trackColor = ZidimiStyle.GaugeBase;
        Color barColor = ZidimiStyle.GaugeBar;
        Color textColor = ZidimiStyle.TextPrimary;

        if (!Enabled)
        {
            trackColor = ZidimiStyle.DisabledBorder;
            barColor = ZidimiStyle.DisabledText;
            textColor = ZidimiStyle.DisabledText;
        }

        // Draw based on style
        switch (_style)
        {
            case GaugeStyle.Circular:
                DrawCircularGauge(g, center, radius, trackColor, barColor, textColor);
                break;
            case GaugeStyle.SemiCircle:
                DrawSemiCircularGauge(g, center, radius, gaugeRect, trackColor, barColor, textColor);
                break;
            case GaugeStyle.Arc:
                DrawArcGauge(g, center, radius, trackColor, barColor, textColor);
                break;
        }
    }

    private void DrawCircularGauge(Graphics g, PointF center, float radius, Color trackColor, Color barColor, Color textColor)
    {
        float outerRadius = radius;
        float innerRadius = radius - _thickness;

        // Track
        using (var trackPath = new GraphicsPath())
        {
            trackPath.AddEllipse(center.X - outerRadius, center.Y - outerRadius, outerRadius * 2, outerRadius * 2);
            trackPath.AddEllipse(center.X - innerRadius, center.Y - innerRadius, innerRadius * 2, innerRadius * 2);
            using var trackBrush = new SolidBrush(trackColor);
            g.FillPath(trackBrush, trackPath);
        }

        // Progress arc
        float sweep = _animatedValue * 360f;
        if (sweep > 0)
        {
            using var path = new GraphicsPath();
            path.AddArc(center.X - outerRadius, center.Y - outerRadius, outerRadius * 2, outerRadius * 2, -90, sweep);
            var pts = path.PathPoints;
            // Create thick arc path
            using var thickPath = CreateThickArcPath(center, innerRadius, outerRadius, -90, sweep);
            using var brush = new SolidBrush(barColor);
            g.FillPath(brush, thickPath);
        }

        // Center text
        if (_showText)
        {
            string text = _animatedValue.ToString(_format) + _suffix;
            using var font = new Font("Segoe UI", radius * 0.35f, FontStyle.Bold);
            using var brush = new SolidBrush(textColor);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(text, font, brush, new RectangleF(center.X - innerRadius, center.Y - innerRadius, innerRadius * 2, innerRadius * 2), sf);
        }
    }

    private void DrawSemiCircularGauge(Graphics g, PointF center, float radius, RectangleF gaugeRect, Color trackColor, Color barColor, Color textColor)
    {
        float outerRadius = radius;
        float innerRadius = radius - _thickness;
        float cx = gaugeRect.Left + gaugeRect.Width / 2f;
        float cy = gaugeRect.Bottom; // Bottom-aligned semi-circle

        // Track (semi-circle)
        using (var trackPath = new GraphicsPath())
        {
            trackPath.AddArc(cx - outerRadius, cy - outerRadius, outerRadius * 2, outerRadius * 2, 180, 180);
            trackPath.AddArc(cx - innerRadius, cy - innerRadius, innerRadius * 2, innerRadius * 2, 360, -180);
            trackPath.CloseFigure();
            using var trackBrush = new SolidBrush(trackColor);
            g.FillPath(trackBrush, trackPath);
        }

        // Progress
        float sweep = _animatedValue * 180f;
        if (sweep > 0)
        {
            using var thickPath = CreateThickArcPath(new PointF(cx, cy), innerRadius, outerRadius, 180, sweep);
            using var brush = new SolidBrush(barColor);
            g.FillPath(brush, thickPath);
        }

        // Text
        if (_showText)
        {
            string text = _animatedValue.ToString(_format) + _suffix;
            using var font = new Font("Segoe UI", radius * 0.3f, FontStyle.Bold);
            using var brush = new SolidBrush(textColor);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            var textRect = new RectangleF(gaugeRect.Left, gaugeRect.Top, gaugeRect.Width, gaugeRect.Height * 0.7f);
            g.DrawString(text, font, brush, textRect, sf);
        }
    }

    private void DrawArcGauge(Graphics g, PointF center, float radius, Color trackColor, Color barColor, Color textColor)
    {
        float outerRadius = radius;
        float innerRadius = radius - _thickness;
        float startAngle = 135;
        float sweepAngle = 270;

        // Track
        using (var trackPath = new GraphicsPath())
        {
            trackPath.AddArc(center.X - outerRadius, center.Y - outerRadius, outerRadius * 2, outerRadius * 2, startAngle, sweepAngle);
            trackPath.AddArc(center.X - innerRadius, center.Y - innerRadius, innerRadius * 2, innerRadius * 2, startAngle + sweepAngle, -sweepAngle);
            trackPath.CloseFigure();
            using var trackBrush = new SolidBrush(trackColor);
            g.FillPath(trackBrush, trackPath);
        }

        // Progress
        float sweep = _animatedValue * sweepAngle;
        if (sweep > 0)
        {
            using var thickPath = CreateThickArcPath(center, innerRadius, outerRadius, startAngle, sweep);
            using var brush = new SolidBrush(barColor);
            g.FillPath(brush, thickPath);
        }

        // Text
        if (_showText)
        {
            string text = _animatedValue.ToString(_format) + _suffix;
            using var font = new Font("Segoe UI", radius * 0.35f, FontStyle.Bold);
            using var brush = new SolidBrush(textColor);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(text, font, brush, new RectangleF(center.X - innerRadius, center.Y - innerRadius, innerRadius * 2, innerRadius * 2), sf);
        }
    }

    private GraphicsPath CreateThickArcPath(PointF center, float innerR, float outerR, float startAngle, float sweep)
    {
        var path = new GraphicsPath();
        path.AddArc(center.X - outerR, center.Y - outerR, outerR * 2, outerR * 2, startAngle, sweep);
        path.AddArc(center.X - innerR, center.Y - innerR, innerR * 2, innerR * 2, startAngle + sweep, -sweep);
        path.CloseFigure();
        return path;
    }

    private float GetNormalizedValue()
    {
        if (_maxValue <= _minValue) return 0f;
        return (_value - _minValue) / (_maxValue - _minValue);
    }

    #endregion

    #region Cleanup

    protected override void Dispose(bool disposing)
    {
        if (disposing) AnimationManager.Dispose();
        base.Dispose(disposing);
    }

    #endregion
}

public enum GaugeStyle { Circular, SemiCircle, Arc }
public enum GaugeCapStyle { Round, Flat, Triangle }

public class GaugeValueChangedEventArgs(float value) : EventArgs
{
    public float Value { get; } = value;
}