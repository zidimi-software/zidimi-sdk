using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Progress;

/// <summary>
/// Modern slider/trackbar control with range selection, ticks, labels,
/// and theme-aware styling with smooth animations.
/// </summary>
[ToolboxBitmap(typeof(TrackBar))]
[DefaultEvent("ValueChanged")]
[DesignerCategory("Code")]
public class ZSlider : ZControl
{
    #region Fields

    private int _minimum = 0;
    private int _maximum = 100;
    private int _value = 0;
    private int _value2 = 0; // For range selection
    private SliderOrientation _orientation = SliderOrientation.Horizontal;
    private SliderStyle _style = SliderStyle.Standard;
    private bool _rangeSelect = false;
    private bool _showTicks = false;
    private int _tickFrequency = 10;
    private bool _showLabels = false;
    private int _labelFrequency = 20;
    private int _thumbSize = 20;
    private int _trackHeight = 6;
    private bool _snapToTicks = false;

    // Custom color tracking
    private bool _customColors = false;

    // Colors per state
    private Color _trackBackNormal, _trackBackHover;
    private Color _trackFillNormal, _trackFillHover;
    private Color _thumbNormal, _thumbHover, _thumbPress, _thumbDisabled;
    private Color _thumbBorderNormal, _thumbBorderHover;
    private Color _tickColor, _labelColor;

    // Animation
    private float _thumbProgress = 1f;
    private float _thumb2Progress = 1f;

    // Interaction
    private bool _draggingThumb = false;
    private bool _draggingThumb2 = false;
    private int _dragOffset = 0;

    // DPI
    private float _dpiScale = 1f;

    #endregion

    #region Events

    [Category("Action")] public event EventHandler? ValueChanged;
    [Category("Action")] public event EventHandler<ZSliderValueEventArgs>? ValueChanging;
    [Category("Action")] public event EventHandler? RangeChanged;

    #endregion

    #region Constructor

    public ZSlider()
    {
        Size = new Size(200, 32);
        MinimumSize = new Size(50, 24);
        TabStop = true;

        Font = new Font("Segoe UI", 8f, FontStyle.Regular, GraphicsUnit.Point);
        Padding = new Padding(12, 0, 12, 0);
        BorderThickness = 0;

        AnimationManager.Singular = true;
        AnimationManager.Increment = 0.2;
        AnimationManager.AnimationType = AnimationType.EaseOut;
        AnimationManager.AnimationProgress += (_, _) => Invalidate();

        RefreshPalette();
    }

    #endregion

    #region Properties - Value

    [Category("Behavior"), DefaultValue(0)]
    public int Minimum
    {
        get => _minimum;
        set
        {
            if (_minimum == value) return;
            _minimum = value;
            if (_maximum < _minimum) _maximum = _minimum;
            if (_value < _minimum) Value = _minimum;
            if (_value2 < _minimum) Value2 = _minimum;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(100)]
    public int Maximum
    {
        get => _maximum;
        set
        {
            if (_maximum == value) return;
            _maximum = Math.Max(_minimum, value);
            if (_value > _maximum) Value = _maximum;
            if (_value2 > _maximum) Value2 = _maximum;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(0)]
    public int Value
    {
        get => _value;
        set
        {
            value = Math.Min(_rangeSelect ? _value2 : _maximum, Math.Max(_minimum, value));
            if (_value == value) return;

            var e = new ZSliderValueEventArgs(_value, value);
            ValueChanging?.Invoke(this, e);
            if (e.Cancel) return;

            _value = value;
            _thumbProgress = 0f;
            AnimationManager.StartAnimation(AnimationDirection.In);
            ValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(0)]
    public int Value2
    {
        get => _value2;
        set
        {
            if (!_rangeSelect) return;
            value = Math.Min(_maximum, Math.Max(_value, value));
            if (_value2 == value) return;

            var e = new ZSliderValueEventArgs(_value2, value);
            ValueChanging?.Invoke(this, e);
            if (e.Cancel) return;

            _value2 = value;
            _thumb2Progress = 0f;
            AnimationManager.StartAnimation(AnimationDirection.In);
            RangeChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool RangeSelect
    {
        get => _rangeSelect;
        set
        {
            if (_rangeSelect == value) return;
            _rangeSelect = value;
            if (_rangeSelect && _value2 < _value)
                _value2 = _value;
            Invalidate();
        }
    }

    #endregion

    #region Properties - Style & Layout

    [Category("Appearance"), DefaultValue(SliderOrientation.Horizontal)]
    public SliderOrientation Orientation
    {
        get => _orientation;
        set { if (_orientation == value) return; _orientation = value; UpdateLayout(); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(SliderStyle.Standard)]
    public SliderStyle Style
    {
        get => _style;
        set { if (_style == value) return; _style = value; RefreshPalette(); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(false)]
    public bool ShowTicks
    {
        get => _showTicks;
        set { if (_showTicks == value) return; _showTicks = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(10)]
    public int TickFrequency
    {
        get => _tickFrequency;
        set { _tickFrequency = Math.Max(1, value); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(false)]
    public bool ShowLabels
    {
        get => _showLabels;
        set { if (_showLabels == value) return; _showLabels = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(20)]
    public int LabelFrequency
    {
        get => _labelFrequency;
        set { _labelFrequency = Math.Max(1, value); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(20)]
    public int ThumbSize
    {
        get => _thumbSize;
        set { _thumbSize = Math.Max(12, value); UpdateLayout(); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(6)]
    public int TrackHeight
    {
        get => _trackHeight;
        set { _trackHeight = Math.Max(2, value); UpdateLayout(); Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool SnapToTicks
    {
        get => _snapToTicks;
        set { _snapToTicks = value; }
    }

    [Category("Appearance")]
    [AllowNull]
    public override Font Font
    {
        get => base.Font;
        set { base.Font = value; Invalidate(); }
    }

    #endregion

    #region Properties - Custom Colors

    [Category("Colors")] public Color TrackBackNormalColor { get => _trackBackNormal; set { _trackBackNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TrackBackHoverColor { get => _trackBackHover; set { _trackBackHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TrackFillNormalColor { get => _trackFillNormal; set { _trackFillNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TrackFillHoverColor { get => _trackFillHover; set { _trackFillHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ThumbNormalColor { get => _thumbNormal; set { _thumbNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ThumbHoverColor { get => _thumbHover; set { _thumbHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ThumbPressColor { get => _thumbPress; set { _thumbPress = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ThumbDisabledColor { get => _thumbDisabled; set { _thumbDisabled = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ThumbBorderNormalColor { get => _thumbBorderNormal; set { _thumbBorderNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ThumbBorderHoverColor { get => _thumbBorderHover; set { _thumbBorderHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TickColor { get => _tickColor; set { _tickColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color LabelColor { get => _labelColor; set { _labelColor = value; _customColors = true; Invalidate(); } }

    #endregion

    #region Properties - Animation

    [Category("Behavior"), DefaultValue(AnimationMode.ColorTransition)]
    public new AnimationMode AnimationMode
    {
        get => base.AnimationMode;
        set => base.AnimationMode = value;
    }

    #endregion

    #region Core Overrides

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try { using var g = CreateGraphics(); _dpiScale = g.DpiX / 96f; } catch { _dpiScale = 1f; }
        RefreshPalette();
        UpdateLayout();
    }

    protected override void OnRefreshTheme()
    {
        if (!_customColors) RefreshPalette();
    }

    protected override void OnThemeChanged(ThemeChangedEventArgs e)
    {
        if (!_customColors) RefreshPalette();
    }

    private void UpdateLayout()
    {
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && Enabled)
        {
            Focus();
            Point pt = e.Location;

            if (_orientation == SliderOrientation.Horizontal)
            {
                int thumb1X = GetThumbX(_value);
                int thumb2X = GetThumbX(_value2);
                int yCenter = ClientRectangle.Y + ClientRectangle.Height / 2;

                Rectangle thumb1Rect = new Rectangle(thumb1X - _thumbSize / 2, yCenter - _thumbSize / 2, _thumbSize, _thumbSize);
                Rectangle thumb2Rect = new Rectangle(thumb2X - _thumbSize / 2, yCenter - _thumbSize / 2, _thumbSize, _thumbSize);

                if (thumb1Rect.Contains(pt))
                {
                    _draggingThumb = true;
                    _dragOffset = pt.X - thumb1X;
                }
                else if (_rangeSelect && thumb2Rect.Contains(pt))
                {
                    _draggingThumb2 = true;
                    _dragOffset = pt.X - thumb2X;
                }
                else
                {
                    // Click on track - move nearest thumb
                    double val = ValueFromPoint(pt);
                    if (Math.Abs(val - _value) <= Math.Abs(val - _value2) || !_rangeSelect)
                        Value = SnapValue((int)val);
                    else
                        Value2 = SnapValue((int)val);
                }
            }
            else // Vertical
            {
                int thumb1Y = GetThumbY(_value);
                int thumb2Y = GetThumbY(_value2);
                int xCenter = ClientRectangle.X + ClientRectangle.Width / 2;

                Rectangle thumb1Rect = new Rectangle(xCenter - _thumbSize / 2, thumb1Y - _thumbSize / 2, _thumbSize, _thumbSize);
                Rectangle thumb2Rect = new Rectangle(xCenter - _thumbSize / 2, thumb2Y - _thumbSize / 2, _thumbSize, _thumbSize);

                if (thumb1Rect.Contains(pt))
                {
                    _draggingThumb = true;
                    _dragOffset = pt.Y - thumb1Y;
                }
                else if (_rangeSelect && thumb2Rect.Contains(pt))
                {
                    _draggingThumb2 = true;
                    _dragOffset = pt.Y - thumb2Y;
                }
                else
                {
                    double val = ValueFromPoint(pt);
                    if (Math.Abs(val - _value) <= Math.Abs(val - _value2) || !_rangeSelect)
                        Value = SnapValue((int)val);
                    else
                        Value2 = SnapValue((int)val);
                }
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (e.Button == MouseButtons.Left && Enabled)
        {
            if (_draggingThumb)
            {
                double val = ValueFromPoint(e.Location);
                int newValue = SnapValue((int)val);
                if (_rangeSelect) newValue = Math.Min(newValue, _value2);
                Value = newValue;
            }
            else if (_draggingThumb2)
            {
                double val = ValueFromPoint(e.Location);
                int newValue = SnapValue((int)val);
                newValue = Math.Max(newValue, _value);
                Value2 = newValue;
            }
        }
        else
        {
            Invalidate(); // For hover effects
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _draggingThumb = false;
        _draggingThumb2 = false;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled) return;

        int step = 1;
        int largeStep = (_maximum - _minimum) / 10;

        bool handled = true;
        switch (e.KeyCode)
        {
            case Keys.Left:
            case Keys.Down:
                if (_rangeSelect && _draggingThumb2)
                    Value2 = Math.Max(_value, _value2 - step);
                else
                    Value = Math.Max(_minimum, _value - step);
                break;
            case Keys.Right:
            case Keys.Up:
                if (_rangeSelect && _draggingThumb2)
                    Value2 = Math.Min(_maximum, _value2 + step);
                else
                    Value = Math.Min(_rangeSelect ? _value2 : _maximum, _value + step);
                break;
            case Keys.Home:
                if (_rangeSelect && _draggingThumb2)
                    Value2 = _value;
                else
                    Value = _minimum;
                break;
            case Keys.End:
                if (_rangeSelect && _draggingThumb2)
                    Value2 = _maximum;
                else
                    Value = _rangeSelect ? _value2 : _maximum;
                break;
            case Keys.PageUp:
                if (_rangeSelect && _draggingThumb2)
                    Value2 = Math.Min(_maximum, _value2 + largeStep);
                else
                    Value = Math.Min(_rangeSelect ? _value2 : _maximum, _value + largeStep);
                break;
            case Keys.PageDown:
                if (_rangeSelect && _draggingThumb2)
                    Value2 = Math.Max(_value, _value2 - largeStep);
                else
                    Value = Math.Max(_minimum, _value - largeStep);
                break;
            case Keys.Tab:
                if (_rangeSelect && e.Shift)
                    _draggingThumb2 = false; // Switch focus
                else if (_rangeSelect)
                    _draggingThumb2 = true; // Switch to thumb2
                handled = false;
                break;
            default:
                handled = false;
                break;
        }
        if (handled) e.Handled = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;

        var (trackBack, trackFill, thumbNorm, thumbHover, thumbPress, thumbBorder, tickClr, labelClr) = GetCurrentColors();

        // Animate thumb progress
        if (AnimationManager.IsAnimating)
        {
            float progress = (float)AnimationManager.GetProgress();
            if (_draggingThumb || _thumbProgress < 1f)
                _thumbProgress = progress;
            if (_draggingThumb2 || _thumb2Progress < 1f)
                _thumb2Progress = progress;
        }
        else
        {
            _thumbProgress = 1f;
            _thumb2Progress = 1f;
        }

        RectangleF bounds = new RectangleF(ClientRectangle.X, ClientRectangle.Y, ClientRectangle.Width, ClientRectangle.Height);

        // ===== Off-screen bitmap for pixel-perfect rendering =====
        int bmpW = Math.Max(1, (int)Math.Ceiling(bounds.Width));
        int bmpH = Math.Max(1, (int)Math.Ceiling(bounds.Height));
        int bmpX = (int)bounds.X, bmpY = (int)bounds.Y;

        using (Bitmap bmp = new Bitmap(bmpW, bmpH, PixelFormat.Format32bppArgb))
        {
            using (Graphics bg = Graphics.FromImage(bmp))
            {
                bg.SmoothingMode = SmoothingMode.AntiAlias;
                bg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                bg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                bg.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                bg.CompositingQuality = CompositingQuality.HighQuality;

                bg.TranslateTransform(-bmpX, -bmpY);

                if (_orientation == SliderOrientation.Horizontal)
                    DrawHorizontalSlider(bg, bounds, trackBack, trackFill, thumbNorm, thumbHover, thumbPress, thumbBorder, tickClr, labelClr);
                else
                    DrawVerticalSlider(bg, bounds, trackBack, trackFill, thumbNorm, thumbHover, thumbPress, thumbBorder, tickClr, labelClr);
            }

            DrawHelper.ApplyPixelPerfectCopy(g);
            g.DrawImage(bmp, new Rectangle(bmpX, bmpY, bmpW, bmpH), new Rectangle(0, 0, bmpW, bmpH), GraphicsUnit.Pixel);
        }

        // Focus ring
        if (Focused)
        {
            using var focusPath = BuildInnerPath();
            DrawFocusRing(g, focusPath, ZidimiStyle.FocusRing, 2, 3, DashStyle.Dot);
        }
    }

    #endregion

    #region Drawing Helpers

    private void DrawHorizontalSlider(Graphics g, RectangleF bounds,
        Color trackBack, Color trackFill, Color thumbNorm, Color thumbHover, Color thumbPress, Color thumbBorder,
        Color tickClr, Color labelClr)
    {
        int yCenter = (int)(bounds.Y + bounds.Height / 2);
        int trackY = yCenter - _trackHeight / 2;
        int trackX = (int)(bounds.X + Padding.Left);
        int trackW = (int)(bounds.Width - Padding.Horizontal);

        var trackRect = new Rectangle(trackX, trackY, trackW, _trackHeight);

        // Draw track background
        using (var path = DrawHelper.CreateRoundedPath(trackRect, new CornerRadius((int)(_trackHeight / 2f))))
        using (var brush = new SolidBrush(trackBack))
            g.FillPath(brush, path);

        // Draw fill (range between thumbs)
        if (_rangeSelect)
        {
            int fillX = GetThumbX(_value);
            int fillW = GetThumbX(_value2) - fillX;
            if (fillW > 0)
            {
                var fillRect = new Rectangle(fillX - _thumbSize / 2, trackY, fillW + _thumbSize, _trackHeight);
                using var path = DrawHelper.CreateRoundedPath(fillRect, new CornerRadius((int)(_trackHeight / 2f)));
                using var brush = new SolidBrush(trackFill);
                g.FillPath(brush, path);
            }
        }
        else
        {
            int fillX = trackX;
            int fillW = GetThumbX(_value) - trackX + _thumbSize / 2;
            if (fillW > 0)
            {
                var fillRect = new Rectangle(fillX, trackY, fillW, _trackHeight);
                using var path = DrawHelper.CreateRoundedPath(fillRect, new CornerRadius((int)(_trackHeight / 2f)));
                using var brush = new SolidBrush(trackFill);
                g.FillPath(brush, path);
            }
        }

        // Draw ticks
        if (_showTicks)
            DrawHorizontalTicks(g, trackRect, tickClr);

        // Draw labels
        if (_showLabels)
            DrawHorizontalLabels(g, trackRect, labelClr);

        // Draw thumbs
        DrawThumb(g, GetThumbX(_value), yCenter, _thumbProgress, _draggingThumb, thumbNorm, thumbHover, thumbPress, thumbBorder);
        
        if (_rangeSelect)
            DrawThumb(g, GetThumbX(_value2), yCenter, _thumb2Progress, _draggingThumb2, thumbNorm, thumbHover, thumbPress, thumbBorder);
    }

    private void DrawVerticalSlider(Graphics g, RectangleF bounds,
        Color trackBack, Color trackFill, Color thumbNorm, Color thumbHover, Color thumbPress, Color thumbBorder,
        Color tickClr, Color labelClr)
    {
        int xCenter = (int)(bounds.X + bounds.Width / 2);
        int trackX = xCenter - _trackHeight / 2;
        int trackY = (int)(bounds.Y + Padding.Top);
        int trackH = (int)(bounds.Height - Padding.Vertical);

        var trackRect = new Rectangle(trackX, trackY, _trackHeight, trackH);

        // Draw track background
        using (var path = DrawHelper.CreateRoundedPath(trackRect, new CornerRadius((int)(_trackHeight / 2f))))
        using (var brush = new SolidBrush(trackBack))
            g.FillPath(brush, path);

        // Draw fill
        if (_rangeSelect)
        {
            int fillY = GetThumbY(_value2); // Lower value = higher position
            int fillH = GetThumbY(_value) - fillY;
            if (fillH > 0)
            {
                var fillRect = new Rectangle(trackX, fillY - _thumbSize / 2, _trackHeight, fillH + _thumbSize);
                using var path = DrawHelper.CreateRoundedPath(fillRect, new CornerRadius((int)(_trackHeight / 2f)));
                using var brush = new SolidBrush(trackFill);
                g.FillPath(brush, path);
            }
        }
        else
        {
            int fillY = GetThumbY(_value);
            int fillH = trackY + trackH - fillY + _thumbSize / 2;
            if (fillH > 0)
            {
                var fillRect = new Rectangle(trackX, fillY - _thumbSize / 2, _trackHeight, fillH);
                using var path = DrawHelper.CreateRoundedPath(fillRect, new CornerRadius((int)(_trackHeight / 2f)));
                using var brush = new SolidBrush(trackFill);
                g.FillPath(brush, path);
            }
        }

        // Draw ticks
        if (_showTicks)
            DrawVerticalTicks(g, trackRect, tickClr);

        // Draw labels
        if (_showLabels)
            DrawVerticalLabels(g, trackRect, labelClr);

        // Draw thumbs
        DrawThumb(g, xCenter, GetThumbY(_value), _thumbProgress, _draggingThumb, thumbNorm, thumbHover, thumbPress, thumbBorder);
        
        if (_rangeSelect)
            DrawThumb(g, xCenter, GetThumbY(_value2), _thumb2Progress, _draggingThumb2, thumbNorm, thumbHover, thumbPress, thumbBorder);
    }

    private void DrawThumb(Graphics g, int cx, int cy, float progress, bool dragging,
        Color norm, Color hover, Color press, Color border)
    {
        // Animate scale
        float scale = 0.7f + 0.3f * progress;
        if (dragging) scale = 1.1f;

        int size = (int)(_thumbSize * scale);
        var thumbRect = new RectangleF(cx - size / 2f, cy - size / 2f, size, size);

        // Shadow
        if (Enabled && (dragging || progress > 0.5f))
        {
            DrawHelper.DrawMaterialShadow(g, thumbRect, new CornerRadius((int)(size / 2f)), dragging ? 3 : 1);
        }

        // Thumb color
        Color thumbColor;
        Color thumbBorderColor;

        if (!Enabled)
        {
            thumbColor = _thumbDisabled;
            thumbBorderColor = ZidimiStyle.DisabledBorder;
        }
        else if (dragging)
        {
            thumbColor = press;
            thumbBorderColor = border;
        }
        else if (IsHovered)
        {
            thumbColor = hover;
            thumbBorderColor = _thumbBorderHover;
        }
        else
        {
            thumbColor = norm;
            thumbBorderColor = _thumbBorderNormal;
        }

        // Draw thumb circle
        using var path = DrawHelper.CreateRoundedPath(thumbRect, new CornerRadius((int)(size / 2f)));
        using (var brush = new SolidBrush(thumbColor))
            g.FillPath(brush, path);

        // Border ring
        using var pen = new Pen(thumbBorderColor, 2);
        g.DrawPath(pen, path);

        // Inner dot for range thumb2
        if (_rangeSelect && (cx == GetThumbX(_value2) || cy == GetThumbY(_value2)))
        {
            float innerSize = size * 0.4f;
            var innerRect = new RectangleF(cx - innerSize / 2f, cy - innerSize / 2f, innerSize, innerSize);
            using var innerPath = DrawHelper.CreateRoundedPath(innerRect, new CornerRadius((int)(innerSize / 2f)));
            using var innerBrush = new SolidBrush(ZidimiStyle.Background);
            g.FillPath(innerBrush, innerPath);
        }
    }

    private void DrawHorizontalTicks(Graphics g, Rectangle trackRect, Color color)
    {
        int range = _maximum - _minimum;
        if (range <= 0) return;

        int y = trackRect.Bottom + 4;
        int tickHeight = 4;

        for (int val = _minimum; val <= _maximum; val += _tickFrequency)
        {
            int x = GetThumbX(val);
            using var pen = new Pen(color, 1);
            g.DrawLine(pen, x, y, x, y + tickHeight);
        }
    }

    private void DrawVerticalTicks(Graphics g, Rectangle trackRect, Color color)
    {
        int range = _maximum - _minimum;
        if (range <= 0) return;

        int x = trackRect.Right + 4;
        int tickWidth = 4;

        for (int val = _minimum; val <= _maximum; val += _tickFrequency)
        {
            int y = GetThumbY(val);
            using var pen = new Pen(color, 1);
            g.DrawLine(pen, x, y, x + tickWidth, y);
        }
    }

    private void DrawHorizontalLabels(Graphics g, Rectangle trackRect, Color color)
    {
        int range = _maximum - _minimum;
        if (range <= 0) return;

        int y = trackRect.Bottom + 10;

        for (int val = _minimum; val <= _maximum; val += _labelFrequency)
        {
            int x = GetThumbX(val);
            string text = val.ToString();
            SizeF textSize = g.MeasureString(text, Font);
            float tx = x - textSize.Width / 2;

            using var brush = new SolidBrush(color);
            g.DrawString(text, Font, brush, tx, y);
        }
    }

    private void DrawVerticalLabels(Graphics g, Rectangle trackRect, Color color)
    {
        int range = _maximum - _minimum;
        if (range <= 0) return;

        int x = trackRect.Right + 10;

        for (int val = _minimum; val <= _maximum; val += _labelFrequency)
        {
            int y = GetThumbY(val);
            string text = val.ToString();
            SizeF textSize = g.MeasureString(text, Font);
            float ty = y - textSize.Height / 2;

            using var brush = new SolidBrush(color);
            g.DrawString(text, Font, brush, x, ty);
        }
    }

    private int GetThumbX(int value)
    {
        int trackX = ClientRectangle.X + Padding.Left;
        int trackW = ClientRectangle.Width - Padding.Horizontal;
        float ratio = (float)(value - _minimum) / (_maximum - _minimum);
        return trackX + (int)(ratio * trackW);
    }

    private int GetThumbY(int value)
    {
        int trackY = ClientRectangle.Y + Padding.Top;
        int trackH = ClientRectangle.Height - Padding.Vertical;
        float ratio = (float)(value - _minimum) / (_maximum - _minimum);
        return trackY + trackH - (int)(ratio * trackH);
    }

    private double ValueFromPoint(Point pt)
    {
        if (_orientation == SliderOrientation.Horizontal)
        {
            int trackX = ClientRectangle.X + Padding.Left;
            int trackW = ClientRectangle.Width - Padding.Horizontal;
            float ratio = (float)(pt.X - trackX) / trackW;
            return _minimum + ratio * (_maximum - _minimum);
        }
        else
        {
            int trackY = ClientRectangle.Y + Padding.Top;
            int trackH = ClientRectangle.Height - Padding.Vertical;
            float ratio = 1f - (float)(pt.Y - trackY) / trackH;
            return _minimum + ratio * (_maximum - _minimum);
        }
    }

    private int SnapValue(int value)
    {
        if (!_snapToTicks || _tickFrequency <= 0) return value;
        int tick = _minimum + (int)Math.Round((value - _minimum) / (float)_tickFrequency) * _tickFrequency;
        return Math.Min(_maximum, Math.Max(_minimum, tick));
    }

    private (Color trackBack, Color trackFill, Color thumbNorm, Color thumbHover, Color thumbPress, Color thumbBorder, Color tick, Color label) GetCurrentColors()
    {
        return (_trackBackNormal, _trackFillNormal, _thumbNormal, _thumbHover, _thumbPress, _thumbBorderNormal, _tickColor, _labelColor);
    }

    #endregion

    #region Palette Management

    public void RefreshPalette()
    {
        if (_customColors) return;

        _trackBackNormal = ZidimiStyle.BackgroundSecondary;
        _trackBackHover = ZidimiStyle.BackgroundHover;
        _trackFillNormal = ZidimiStyle.Primary;
        _trackFillHover = ZidimiStyle.PrimaryHover;
        _thumbNormal = ZidimiStyle.Primary;
        _thumbHover = ZidimiStyle.PrimaryHover;
        _thumbPress = ZidimiStyle.PrimaryPress;
        _thumbDisabled = ZidimiStyle.DisabledText;
        _thumbBorderNormal = Color.Transparent;
        _thumbBorderHover = ZidimiStyle.TextOnPrimary;
        _tickColor = ZidimiStyle.TextDisabled;
        _labelColor = ZidimiStyle.TextSecondary;

        switch (_style)
        {
            case SliderStyle.Standard:
                break;
            case SliderStyle.Success:
                _trackFillNormal = ZidimiStyle.Success;
                _trackFillHover = ZidimiStyle.SuccessHover;
                _thumbNormal = ZidimiStyle.Success;
                _thumbHover = ZidimiStyle.SuccessHover;
                _thumbPress = ZidimiStyle.SuccessPress;
                break;
            case SliderStyle.Warning:
                _trackFillNormal = ZidimiStyle.Warning;
                _trackFillHover = ZidimiStyle.WarningHover;
                _thumbNormal = ZidimiStyle.Warning;
                _thumbHover = ZidimiStyle.WarningHover;
                _thumbPress = ZidimiStyle.WarningPress;
                break;
            case SliderStyle.Error:
                _trackFillNormal = ZidimiStyle.Error;
                _trackFillHover = ZidimiStyle.ErrorHover;
                _thumbNormal = ZidimiStyle.Error;
                _thumbHover = ZidimiStyle.ErrorHover;
                _thumbPress = ZidimiStyle.ErrorPress;
                break;
            case SliderStyle.Info:
                _trackFillNormal = ZidimiStyle.Info;
                _trackFillHover = ZidimiStyle.InfoHover;
                _thumbNormal = ZidimiStyle.Info;
                _thumbHover = ZidimiStyle.InfoHover;
                _thumbPress = ZidimiStyle.InfoPress;
                break;
            case SliderStyle.Gradient:
                // Handled in drawing with gradient
                break;
        }
    }

    public void ResetColors()
    {
        _customColors = false;
        RefreshPalette();
        Invalidate();
    }

    #endregion

    #region Cleanup

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            AnimationManager.Dispose();
        }
        base.Dispose(disposing);
    }

    #endregion
}

/// <summary>
/// Slider orientation.
/// </summary>
public enum SliderOrientation
{
    Horizontal = 0,
    Vertical = 1,
}

/// <summary>
/// Slider visual styles.
/// </summary>
public enum SliderStyle
{
    Standard = 0,
    Success = 1,
    Warning = 2,
    Error = 3,
    Info = 4,
    Gradient = 5,
}

/// <summary>
/// Event arguments for slider value changes.
/// </summary>
public class ZSliderValueEventArgs : EventArgs
{
    public int OldValue { get; }
    public int NewValue { get; }
    public bool Cancel { get; set; }

    public ZSliderValueEventArgs(int oldValue, int newValue)
    {
        OldValue = oldValue;
        NewValue = newValue;
    }
}
