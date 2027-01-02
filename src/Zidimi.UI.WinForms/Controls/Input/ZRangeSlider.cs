using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Input;

/// <summary>
/// Horizontal range slider with two thumbs and an accent fill between them.
/// </summary>
[ToolboxBitmap(typeof(TrackBar))]
[DefaultEvent("RangeChanged")]
public class ZRangeSlider : ZControl
{
    private int _minimum;
    private int _maximum = 100;
    private int _lowerValue = 20;
    private int _upperValue = 80;
    private int _thumbSize = 18;
    private int _trackThickness = 6;
    private bool _dragLower;
    private bool _dragUpper;

    /// <summary>Occurs when <see cref="LowerValue"/> or <see cref="UpperValue"/> changes.</summary>
    [Category("Action"), Description("Occurs when the selected range changes.")]
    public event EventHandler? RangeChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="ZRangeSlider"/> class.
    /// </summary>
    public ZRangeSlider()
    {
        Size = new Size(240, 32);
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
            if (_lowerValue < _minimum) _lowerValue = _minimum;
            if (_upperValue < _minimum) _upperValue = _minimum;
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
            if (_lowerValue > _maximum) _lowerValue = _maximum;
            if (_upperValue > _maximum) _upperValue = _maximum;
            Invalidate();
        }
    }

    /// <summary>Gets or sets the lower thumb value.</summary>
    [Category("Behavior"), DefaultValue(20)]
    public int LowerValue
    {
        get => _lowerValue;
        set
        {
            int clamped = Clamp(value, _minimum, _upperValue);
            if (clamped == _lowerValue) return;
            _lowerValue = clamped;
            RangeChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    /// <summary>Gets or sets the upper thumb value.</summary>
    [Category("Behavior"), DefaultValue(80)]
    public int UpperValue
    {
        get => _upperValue;
        set
        {
            int clamped = Clamp(value, _lowerValue, _maximum);
            if (clamped == _upperValue) return;
            _upperValue = clamped;
            RangeChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    /// <summary>Gets or sets the thumb diameter.</summary>
    [Category("Appearance"), DefaultValue(18)]
    public int ThumbSize
    {
        get => _thumbSize;
        set { _thumbSize = Math.Max(8, value); Invalidate(); }
    }

    /// <summary>Gets or sets the track thickness.</summary>
    [Category("Appearance"), DefaultValue(6)]
    public int TrackThickness
    {
        get => _trackThickness;
        set { _trackThickness = Math.Max(2, value); Invalidate(); }
    }

    private static int Clamp(int value, int min, int max)
    {
        if (value < min) return min;
        if (value > max) return max;
        return value;
    }

    private float LowerRatio => _maximum <= _minimum ? 0f : (float)(_lowerValue - _minimum) / (_maximum - _minimum);

    private float UpperRatio => _maximum <= _minimum ? 0f : (float)(_upperValue - _minimum) / (_maximum - _minimum);

    private RectangleF TrackRect()
    {
        float y = (Height - _trackThickness) / 2f;
        return new RectangleF(ThumbSize / 2f, y, Width - ThumbSize, _trackThickness);
    }

    private int ValueFromX(int x)
    {
        RectangleF track = TrackRect();
        float ratio = track.Width <= 0 ? 0f : (x - track.Left) / track.Width;
        return _minimum + Clamp((int)Math.Round(ratio * (_maximum - _minimum)), _minimum, _maximum);
    }

    private PointF LowerCenter() => new(TrackRect().Left + TrackRect().Width * LowerRatio, Height / 2f);

    private PointF UpperCenter() => new(TrackRect().Left + TrackRect().Width * UpperRatio, Height / 2f);

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;

        PointF lower = LowerCenter();
        PointF upper = UpperCenter();
        float dLower = Math.Abs(e.X - lower.X);
        float dUpper = Math.Abs(e.X - upper.X);

        if (dLower <= dUpper)
        {
            _dragLower = true;
            LowerValue = ValueFromX(e.X);
        }
        else
        {
            _dragUpper = true;
            UpperValue = ValueFromX(e.X);
        }
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragLower) LowerValue = ValueFromX(e.X);
        else if (_dragUpper) UpperValue = ValueFromX(e.X);
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        _dragLower = false;
        _dragUpper = false;
        base.OnMouseUp(e);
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

        using (GraphicsPath path = DrawHelper.CreateRoundedPath(track, new CornerRadius((int)radius)))
        {
            using var baseBrush = new SolidBrush(Enabled ? ZidimiStyle.ProgressBarBase : ZidimiStyle.DisabledBackground);
            g.FillPath(baseBrush, path);

            float left = track.Left + track.Width * LowerRatio;
            float right = track.Left + track.Width * UpperRatio;
            GraphicsState state = g.Save();
            g.SetClip(path, CombineMode.Intersect);
            using var fillBrush = new SolidBrush(accent);
            g.FillRectangle(fillBrush, left, track.Top, Math.Max(0f, right - left), track.Height);
            g.Restore(state);
        }

        DrawThumb(g, LowerCenter(), accent, _dragLower);
        DrawThumb(g, UpperCenter(), accent, _dragUpper);

        using var valueFont = new Font(Font.FontFamily, Math.Max(7f, Font.Size - 1f), FontStyle.Regular, GraphicsUnit.Point);
        using var valueBrush = new SolidBrush(ZidimiStyle.TextSecondary);
        string text = _lowerValue + " - " + _upperValue;
        g.DrawString(text, valueFont, valueBrush, new PointF(0, Math.Max(0, Height / 2f - valueFont.GetHeight() - ThumbSize / 2f - 2)));
    }

    private void DrawThumb(Graphics g, PointF center, Color accent, bool active)
    {
        float r = ThumbSize / 2f;
        var rect = new RectangleF(center.X - r, center.Y - r, ThumbSize, ThumbSize);

        using (var shadow = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
        {
            g.FillEllipse(shadow, rect.X, rect.Y + 1.5f, rect.Width, rect.Height);
        }

        using (var fill = new SolidBrush(Enabled ? ZidimiStyle.BackgroundSecondary : ZidimiStyle.BackgroundTertiary))
        {
            g.FillEllipse(fill, rect);
        }

        using var pen = new Pen(accent, active ? 2.5f : 2f);
        g.DrawEllipse(pen, rect);
    }
}
