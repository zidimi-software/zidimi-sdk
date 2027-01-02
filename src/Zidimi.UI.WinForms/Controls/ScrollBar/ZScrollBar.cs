using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.ScrollBar;

/// <summary>
/// Modern custom scrollbar with smooth animations and theme support.
/// </summary>
[ToolboxBitmap(typeof(VScrollBar))]
public class ZScrollBar : ZControl
{
    #region Fields

    private int _value = 0;
    private int _minimum = 0;
    private int _maximum = 100;
    private int _smallChange = 1;
    private int _largeChange = 10;
    private ScrollOrientation _orientation = ScrollOrientation.Vertical;
    private int _thumbSize = 40;
    private int _trackMargin = 2;

    // Animation
    private float _thumbAlpha = 0.5f;
    private bool _dragging = false;
    private int _dragOffset = 0;

    #endregion

    #region Constructor

    public ZScrollBar()
    {
        Size = new Size(12, 200);
        MinimumSize = new Size(12, 40);
        TabStop = false;

        AnimationManager.Singular = true;
        AnimationManager.Increment = 0.15;
        AnimationManager.AnimationType = AnimationType.EaseOut;
        AnimationManager.AnimationProgress += (_, _) => Invalidate();
    }

    #endregion

    #region Properties

    [Category("Behavior"), DefaultValue(0)]
    public int Value
    {
        get => _value;
        set
        {
            value = Math.Min(_maximum - _largeChange, Math.Max(_minimum, value));
            if (_value == value) return;
            _value = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(0)]
    public int Minimum
    {
        get => _minimum;
        set { _minimum = value; UpdateValue(); }
    }

    [Category("Behavior"), DefaultValue(100)]
    public int Maximum
    {
        get => _maximum;
        set { _maximum = Math.Max(value, _minimum + 1); UpdateValue(); }
    }

    [Category("Behavior"), DefaultValue(1)]
    public int SmallChange
    {
        get => _smallChange;
        set { _smallChange = Math.Max(1, value); }
    }

    [Category("Behavior"), DefaultValue(10)]
    public int LargeChange
    {
        get => _largeChange;
        set { _largeChange = Math.Max(1, value); }
    }

    [Category("Appearance"), DefaultValue(ScrollOrientation.Vertical)]
    public ScrollOrientation Orientation
    {
        get => _orientation;
        set { _orientation = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(40)]
    public int ThumbSize
    {
        get => _thumbSize;
        set { _thumbSize = Math.Max(20, value); Invalidate(); }
    }

    #endregion

    #region Core Overrides

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && Enabled)
        {
            var thumbRect = GetThumbRect();
            if (thumbRect.Contains(e.Location))
            {
                _dragging = true;
                _dragOffset = _orientation == ScrollOrientation.Vertical ? e.Y - (int)thumbRect.Y : e.X - (int)thumbRect.X;
                Capture = true;
            }
            else
            {
                // Click on track - page up/down
                ClickTrack(e.Location);
            }
            AnimationManager.StartAnimation(AnimationDirection.In);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_dragging)
        {
            int pos = _orientation == ScrollOrientation.Vertical ? e.Y - _dragOffset : e.X - _dragOffset;
            UpdateValueFromPosition(pos);
        }
        else
        {
            var thumbRect = GetThumbRect();
            bool wasHover = thumbRect.Contains(e.Location);
            if (wasHover) AnimationManager.StartAnimation(AnimationDirection.In);
            else AnimationManager.StartAnimation(AnimationDirection.Out);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _dragging = false;
        Capture = false;
        AnimationManager.StartAnimation(AnimationDirection.Out);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Value -= e.Delta / 120 * _smallChange;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        DrawHelper.ApplyQualityGraphics(g);

        var bounds = ClientRectangle;

        // Animate thumb alpha
        if (AnimationManager.IsAnimating)
            _thumbAlpha = (float)AnimationManager.GetProgress();
        else
            _thumbAlpha = IsMouseOverThumb() ? 1f : 0.5f;

        // Track
        var trackRect = GetTrackRect();
        using (var trackPath = DrawHelper.CreateRoundedPath(trackRect, new CornerRadius(4)))
        using (var trackBrush = new SolidBrush(ZidimiStyle.ScrollBarTrack))
            g.FillPath(trackBrush, trackPath);

        // Thumb
        var thumbRect = GetThumbRect();
        if (thumbRect.Width > 0 && thumbRect.Height > 0)
        {
            using var thumbPath = DrawHelper.CreateRoundedPath(thumbRect, new CornerRadius(4));
            Color thumbColor = Color.FromArgb((int)(ZidimiStyle.ScrollBarThumb.A * _thumbAlpha), ZidimiStyle.ScrollBarThumb);
            using var thumbBrush = new SolidBrush(thumbColor);
            g.FillPath(thumbBrush, thumbPath);

            // Hover/pressed highlight
            if (IsMouseOverThumb() || _dragging)
            {
                Color highlightColor = _dragging ? ZidimiStyle.ScrollBarThumbPress : ZidimiStyle.ScrollBarThumbHover;
                highlightColor = Color.FromArgb((int)(highlightColor.A * _thumbAlpha), highlightColor);
                using var hlBrush = new SolidBrush(highlightColor);
                g.FillPath(hlBrush, thumbPath);
            }
        }
    }

    #endregion

    #region Helpers

    private RectangleF GetTrackRect()
    {
        var bounds = ClientRectangle;
        if (_orientation == ScrollOrientation.Vertical)
        {
            return new RectangleF(
                bounds.X + _trackMargin,
                bounds.Y + _trackMargin,
                bounds.Width - _trackMargin * 2,
                bounds.Height - _trackMargin * 2);
        }
        else
        {
            return new RectangleF(
                bounds.X + _trackMargin,
                bounds.Y + _trackMargin,
                bounds.Width - _trackMargin * 2,
                bounds.Height - _trackMargin * 2);
        }
    }

    private RectangleF GetThumbRect()
    {
        var track = GetTrackRect();
        int range = _maximum - _minimum - _largeChange;
        if (range <= 0) return new RectangleF(track.Location, track.Size);

        float ratio = (float)(_value - _minimum) / range;
        int thumbLength = Math.Max(_thumbSize, (int)(track.Height * (float)_largeChange / (_maximum - _minimum)));

        if (_orientation == ScrollOrientation.Vertical)
        {
            float maxY = track.Bottom - thumbLength;
            float y = track.Y + ratio * (track.Height - thumbLength);
            return new RectangleF(track.X, y, track.Width, thumbLength);
        }
        else
        {
            float maxX = track.Right - thumbLength;
            float x = track.X + ratio * (track.Width - thumbLength);
            return new RectangleF(x, track.Y, thumbLength, track.Height);
        }
    }

    private bool IsMouseOverThumb() => GetThumbRect().Contains(PointToClient(MousePosition));

    private void ClickTrack(Point pt)
    {
        var thumbRect = GetThumbRect();
        var track = GetTrackRect();

        if (_orientation == ScrollOrientation.Vertical)
        {
            if (pt.Y < thumbRect.Y) Value -= _largeChange;
            else if (pt.Y > thumbRect.Bottom) Value += _largeChange;
        }
        else
        {
            if (pt.X < thumbRect.X) Value -= _largeChange;
            else if (pt.X > thumbRect.Right) Value += _largeChange;
        }
    }

    private void UpdateValueFromPosition(int pos)
    {
        var track = GetTrackRect();
        int thumbLength = Math.Max(_thumbSize, (int)(track.Height * (float)_largeChange / (_maximum - _minimum)));
        int range = _maximum - _minimum - _largeChange;

        float ratio;
        if (_orientation == ScrollOrientation.Vertical)
        {
            float minPos = track.Y;
            float maxPos = track.Bottom - thumbLength;
            ratio = (pos - minPos) / (maxPos - minPos);
        }
        else
        {
            float minPos = track.X;
            float maxPos = track.Right - thumbLength;
            ratio = (pos - minPos) / (maxPos - minPos);
        }

        ratio = Math.Min(1f, Math.Max(0f, ratio));
        Value = _minimum + (int)(ratio * range);
    }

    private void UpdateValue()
    {
        _value = Math.Min(_maximum - _largeChange, Math.Max(_minimum, _value));
        Invalidate();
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

public enum ScrollOrientation { Vertical, Horizontal }