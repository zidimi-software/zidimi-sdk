using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;
using WinFormsTrackBar = System.Windows.Forms.TrackBar;

namespace Zidimi.UI.WinForms.Controls.Input;

/// <summary>
/// Modern slider: horizontal or vertical, with an accent filled track, thumb and optional ticks.
/// </summary>
[ToolboxBitmap(typeof(WinFormsTrackBar))]
[DefaultEvent("ValueChanged")]
public class ZTrackBar : ZControl
{
    private int _minimum;
    private int _maximum = 100;
    private int _value;
    private int _smallChange = 1;
    private int _largeChange = 10;
    private int _thumbSize = 18;
    private int _trackThickness = 6;
    private bool _showTicks;
    private int _tickFrequency = 10;
    private Orientation _orientation = Orientation.Horizontal;
    private bool _dragging;

    /// <summary>Occurs when <see cref="Value"/> changes.</summary>
    [Category("Action"), Description("Occurs when the slider value changes.")]
    public event EventHandler? ValueChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="ZTrackBar"/> class.
    /// </summary>
    public ZTrackBar()
    {
        Size = new Size(220, 32);
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    /// <summary>Gets or sets the minimum value.</summary>
    [Category("Behavior"), DefaultValue(0)]
    public int Minimum
    {
        get => _minimum;
        set
        {
            if (value >= _maximum) value = _maximum - 1;
            _minimum = value;
            if (_value < _minimum) Value = _minimum;
            Invalidate();
        }
    }

    /// <summary>Gets or sets the maximum value.</summary>
    [Category("Behavior"), DefaultValue(100)]
    public int Maximum
    {
        get => _maximum;
        set
        {
            if (value <= _minimum) value = _minimum + 1;
            _maximum = value;
            if (_value > _maximum) Value = _maximum;
            Invalidate();
        }
    }

    /// <summary>Gets or sets the current value.</summary>
    [Category("Behavior"), DefaultValue(0)]
    public int Value
    {
        get => _value;
        set
        {
            int clamped = Net48PolyfillsClamp(value, _minimum, _maximum);
            if (clamped == _value) return;
            _value = clamped;
            ValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    /// <summary>Gets or sets the step for arrow keys.</summary>
    [Category("Behavior"), DefaultValue(1)]
    public int SmallChange
    {
        get => _smallChange;
        set => _smallChange = Math.Max(1, value);
    }

    /// <summary>Gets or sets the step for page keys and track clicks.</summary>
    [Category("Behavior"), DefaultValue(10)]
    public int LargeChange
    {
        get => _largeChange;
        set => _largeChange = Math.Max(1, value);
    }

    /// <summary>Gets or sets the thumb diameter in pixels.</summary>
    [Category("Appearance"), DefaultValue(18)]
    public int ThumbSize
    {
        get => _thumbSize;
        set { _thumbSize = Math.Max(8, value); Invalidate(); }
    }

    /// <summary>Gets or sets the track thickness in pixels.</summary>
    [Category("Appearance"), DefaultValue(6)]
    public int TrackThickness
    {
        get => _trackThickness;
        set { _trackThickness = Math.Max(2, value); Invalidate(); }
    }

    /// <summary>Gets or sets whether tick marks are drawn.</summary>
    [Category("Appearance"), DefaultValue(false)]
    public bool ShowTicks
    {
        get => _showTicks;
        set { _showTicks = value; Invalidate(); }
    }

    /// <summary>Gets or sets the tick spacing in value units.</summary>
    [Category("Appearance"), DefaultValue(10)]
    public int TickFrequency
    {
        get => _tickFrequency;
        set { _tickFrequency = Math.Max(1, value); Invalidate(); }
    }

    /// <summary>Gets or sets the slider orientation.</summary>
    [Category("Appearance"), DefaultValue(Orientation.Horizontal)]
    public Orientation Orientation
    {
        get => _orientation;
        set { _orientation = value; Invalidate(); }
    }

    private static int Net48PolyfillsClamp(int value, int min, int max)
    {
        if (value < min) return min;
        if (value > max) return max;
        return value;
    }

    private float Ratio => _maximum <= _minimum ? 0f : (float)(_value - _minimum) / (_maximum - _minimum);

    private RectangleF TrackRect()
    {
        if (_orientation == Orientation.Horizontal)
        {
            float y = (Height - _trackThickness) / 2f;
            return new RectangleF(ThumbSize / 2f, y, Width - ThumbSize, _trackThickness);
        }

        float x = (Width - _trackThickness) / 2f;
        return new RectangleF(x, ThumbSize / 2f, _trackThickness, Height - ThumbSize);
    }

    private PointF ThumbCenter()
    {
        RectangleF track = TrackRect();
        if (_orientation == Orientation.Horizontal)
        {
            return new PointF(track.Left + track.Width * Ratio, track.Top + track.Height / 2f);
        }
        return new PointF(track.Left + track.Width / 2f, track.Bottom - track.Height * Ratio);
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        _dragging = true;
        UpdateFromPoint(e.Location);
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragging) UpdateFromPoint(e.Location);
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        _dragging = false;
        base.OnMouseUp(e);
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Value += e.Delta > 0 ? _smallChange : -_smallChange;
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) Value -= _smallChange;
        else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) Value += _smallChange;
        else if (e.KeyCode == Keys.PageDown) Value -= _largeChange;
        else if (e.KeyCode == Keys.PageUp) Value += _largeChange;
        else if (e.KeyCode == Keys.Home) Value = _minimum;
        else if (e.KeyCode == Keys.End) Value = _maximum;
        else return;
        e.Handled = true;
    }

    private void UpdateFromPoint(Point p)
    {
        RectangleF track = TrackRect();
        float ratio;
        if (_orientation == Orientation.Horizontal)
        {
            ratio = track.Width <= 0 ? 0f : (p.X - track.Left) / track.Width;
        }
        else
        {
            ratio = track.Height <= 0 ? 0f : (track.Bottom - p.Y) / track.Height;
        }

        ratio = ratio < 0f ? 0f : (ratio > 1f ? 1f : ratio);
        Value = _minimum + (int)Math.Round(ratio * (_maximum - _minimum));
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        ApplyQualityGraphics(g);

        RectangleF track = TrackRect();
        float radius = _trackThickness / 2f;
        Color accent = Enabled ? ZidimiStyle.Primary : ZidimiStyle.DisabledBorder;
        Color baseColor = Enabled ? ZidimiStyle.ProgressBarBase : ZidimiStyle.DisabledBackground;

        using (GraphicsPath trackPath = DrawHelper.CreateRoundedPath(track, new CornerRadius((int)radius)))
        {
            using var baseBrush = new SolidBrush(baseColor);
            g.FillPath(baseBrush, trackPath);

            float ratio = Ratio;
            if (ratio > 0f)
            {
                RectangleF fillRect = _orientation == Orientation.Horizontal
                    ? new RectangleF(track.Left, track.Top, Math.Max(track.Height, track.Width * ratio), track.Height)
                    : new RectangleF(track.Left, track.Bottom - Math.Max(track.Height, track.Height * ratio), track.Width,
                        Math.Max(track.Height, track.Height * ratio));

                GraphicsState state = g.Save();
                g.SetClip(trackPath, CombineMode.Intersect);
                using var fillBrush = new SolidBrush(accent);
                g.FillRectangle(fillBrush, fillRect);
                g.Restore(state);
            }
        }

        if (_showTicks)
        {
            using var tickPen = new Pen(ZidimiStyle.Border, 1f);
            for (int v = _minimum; v <= _maximum; v += _tickFrequency)
            {
                float t = _maximum <= _minimum ? 0f : (float)(v - _minimum) / (_maximum - _minimum);
                if (_orientation == Orientation.Horizontal)
                {
                    float x = track.Left + track.Width * t;
                    g.DrawLine(tickPen, x, track.Bottom + 3, x, track.Bottom + 6);
                }
                else
                {
                    float y = track.Bottom - track.Height * t;
                    g.DrawLine(tickPen, track.Right + 3, y, track.Right + 6, y);
                }
            }
        }

        PointF center = ThumbCenter();
        float thumbRadius = ThumbSize / 2f;
        var thumbRect = new RectangleF(center.X - thumbRadius, center.Y - thumbRadius, ThumbSize, ThumbSize);

        using (var shadow = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
        {
            g.FillEllipse(shadow, thumbRect.X, thumbRect.Y + 1.5f, thumbRect.Width, thumbRect.Height);
        }

        using (var thumbBrush = new SolidBrush(Enabled ? ZidimiStyle.BackgroundSecondary : ZidimiStyle.BackgroundTertiary))
        {
            g.FillEllipse(thumbBrush, thumbRect);
        }

        using (var thumbPen = new Pen(accent, _dragging || IsHovered ? 2.5f : 2f))
        {
            g.DrawEllipse(thumbPen, thumbRect);
        }

        if (Focused)
        {
            using var focusPen = new Pen(ZidimiStyle.FocusRing, 1f) { DashStyle = DashStyle.Dot };
            g.DrawEllipse(focusPen, thumbRect.X - 3, thumbRect.Y - 3, thumbRect.Width + 6, thumbRect.Height + 6);
        }
    }
}
