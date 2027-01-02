using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Progress;

/// <summary>
/// Modern progress bar with indeterminate mode, segmented display, buffer support,
/// and theme-aware styling with smooth animations.
/// </summary>
[ToolboxBitmap(typeof(ProgressBar))]
[DefaultEvent("ValueChanged")]
[DesignerCategory("Code")]
public class ZProgressBar : ZControl
{
    #region Fields

    private int _minimum = 0;
    private int _maximum = 100;
    private int _value = 0;
    private int _bufferValue = 0;
    private ProgressBarStyle _style = ProgressBarStyle.Standard;
    private bool _showText = false;
    private string _textFormat = "{0}%";
    private ContentAlignment _textAlign = ContentAlignment.MiddleCenter;
    private bool _indeterminate = false;
    private int _segmentCount = 0; // 0 = continuous
    private int _segmentGap = 2;
    private int _borderRadius = 6;
    private int _height = 8;

    // Custom color tracking
    private bool _customColors = false;

    // Colors per state
    private Color _backNormal;
    private Color _borderNormal;
    private Color _progressColor, _progressColor2;
    private Color _bufferColor;
    private Color _textColor;
    private Color _indeterminateColor, _indeterminateColor2;

    // Animation
    private float _animationProgress = 0f;
    private float _valueProgress = 0f;
    private int _previousValue = 0;

    // DPI
    private float _dpiScale = 1f;

    #endregion

    #region Events

    [Category("Action")] public event EventHandler? ValueChanged;

    #endregion

    #region Constructor

    public ZProgressBar()
    {
        Size = new Size(200, 8);
        MinimumSize = new Size(10, 4);
        TabStop = false;

        Font = new Font("Segoe UI", 7f, FontStyle.Regular, GraphicsUnit.Point);
        Padding = new Padding(0);
        BorderThickness = 0;
        CornerRadius = new CornerRadius(4);

        AnimationManager.Singular = false; // Continuous for indeterminate
        AnimationManager.Increment = 0.02;
        AnimationManager.AnimationType = AnimationType.Linear;
        AnimationManager.AnimationProgress += OnAnimationProgress;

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
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(0)]
    public int Value
    {
        get => _value;
        set
        {
            value = Net48Polyfills.Clamp(value, _minimum, _maximum);
            if (_value == value) return;
            _previousValue = _value;
            _value = value;
            _valueProgress = 0f;
            AnimationManager.StartAnimation(AnimationDirection.In);
            ValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(0)]
    public int BufferValue
    {
        get => _bufferValue;
        set
        {
            value = Net48Polyfills.Clamp(value, _minimum, _maximum);
            if (_bufferValue == value) return;
            _bufferValue = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool Indeterminate
    {
        get => _indeterminate;
        set
        {
            if (_indeterminate == value) return;
            _indeterminate = value;
            if (_indeterminate)
                AnimationManager.StartAnimation(AnimationDirection.In);
            else
                AnimationManager.StartAnimation(AnimationDirection.Out);
            Invalidate();
        }
    }

    #endregion

    #region Properties - Style & Layout

    [Category("Appearance"), DefaultValue(ProgressBarStyle.Standard)]
    public ProgressBarStyle Style
    {
        get => _style;
        set { if (_style == value) return; _style = value; RefreshPalette(); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(false)]
    public bool ShowText
    {
        get => _showText;
        set { if (_showText == value) return; _showText = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue("{0}%")]
    public string TextFormat
    {
        get => _textFormat;
        set { _textFormat = value ?? "{0}%"; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(ContentAlignment.MiddleCenter)]
    public ContentAlignment TextAlign
    {
        get => _textAlign;
        set { if (_textAlign == value) return; _textAlign = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(0)]
    public int SegmentCount
    {
        get => _segmentCount;
        set { _segmentCount = Math.Max(0, value); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(2)]
    public int SegmentGap
    {
        get => _segmentGap;
        set { _segmentGap = Math.Max(0, value); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(6)]
    public int BorderRadius
    {
        get => _borderRadius;
        set { _borderRadius = Math.Max(0, value); CornerRadius = new CornerRadius(value); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(8)]
    public int BarHeight
    {
        get => _height;
        set { _height = Math.Max(2, value); Invalidate(); }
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

    [Category("Colors")] public Color BackNormalColor { get => _backNormal; set { _backNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BorderNormalColor { get => _borderNormal; set { _borderNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ProgressColor { get => _progressColor; set { _progressColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ProgressColor2 { get => _progressColor2; set { _progressColor2 = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BufferColor { get => _bufferColor; set { _bufferColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TextColor { get => _textColor; set { _textColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color IndeterminateColor { get => _indeterminateColor; set { _indeterminateColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color IndeterminateColor2 { get => _indeterminateColor2; set { _indeterminateColor2 = value; _customColors = true; Invalidate(); } }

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
    }

    protected override void OnRefreshTheme()
    {
        if (!_customColors) RefreshPalette();
    }

    protected override void OnThemeChanged(ThemeChangedEventArgs e)
    {
        if (!_customColors) RefreshPalette();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;

        var (back, border, progress, progress2, buffer, text, indeterminate, indeterminate2) = GetCurrentColors();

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

                // Background track
                DrawTrack(bg, bounds, back, border);

                // Buffer progress (behind main progress)
                if (_bufferValue > _minimum && _bufferValue > _value)
                    DrawBuffer(bg, bounds, buffer);

                // Main progress
                if (!_indeterminate)
                    DrawProgress(bg, bounds, progress, progress2);
                else
                    DrawIndeterminate(bg, bounds, indeterminate, indeterminate2);

                // Text
                if (_showText)
                    DrawProgressText(bg, bounds, text);
            }

            DrawHelper.ApplyPixelPerfectCopy(g);
            g.DrawImage(bmp, new Rectangle(bmpX, bmpY, bmpW, bmpH), new Rectangle(0, 0, bmpW, bmpH), GraphicsUnit.Pixel);
        }
    }

    #endregion

    #region Animation

    private void OnAnimationProgress(object? sender, EventArgs e)
    {
        if (_indeterminate)
        {
            _animationProgress = (float)AnimationManager.GetProgress();
            if (_animationProgress >= 1f)
                _animationProgress = 0f; // Loop
        }
        else
        {
            _valueProgress = (float)AnimationManager.GetProgress();
        }
        Invalidate();
    }

    #endregion

    #region Drawing Helpers

    private void DrawTrack(Graphics g, RectangleF bounds, Color back, Color border)
    {
        float y = bounds.Y + (bounds.Height - _height) / 2f;
        var trackRect = new RectangleF(bounds.X, y, bounds.Width, _height);

        using var path = DrawHelper.CreateRoundedPath(trackRect, new CornerRadius(_borderRadius));
        using (var brush = new SolidBrush(back))
            g.FillPath(brush, path);

        if (BorderThickness > 0)
        {
            using var pen = new Pen(border, BorderThickness) { Alignment = PenAlignment.Inset };
            g.DrawPath(pen, path);
        }
    }

    private void DrawBuffer(Graphics g, RectangleF bounds, Color bufferColor)
    {
        float progress = (float)(_bufferValue - _minimum) / (_maximum - _minimum);
        float y = bounds.Y + (bounds.Height - _height) / 2f;
        float w = bounds.Width * progress;

        if (w <= 0) return;

        var bufferRect = new RectangleF(bounds.X, y, w, _height);

        using var path = DrawHelper.CreateRoundedPath(bufferRect, new CornerRadius(_borderRadius));
        using var brush = new SolidBrush(bufferColor);
        g.FillPath(brush, path);
    }

    private void DrawProgress(Graphics g, RectangleF bounds, Color color1, Color color2)
    {
        float targetProgress = (float)(_value - _minimum) / (_maximum - _minimum);
        float currentProgress = _previousValue + (targetProgress - _previousValue) * _valueProgress;

        if (_segmentCount > 0)
        {
            DrawSegmentedProgress(g, bounds, currentProgress, color1, color2);
        }
        else
        {
            DrawContinuousProgress(g, bounds, currentProgress, color1, color2);
        }
    }

    private void DrawContinuousProgress(Graphics g, RectangleF bounds, float progress, Color color1, Color color2)
    {
        float y = bounds.Y + (bounds.Height - _height) / 2f;
        float w = bounds.Width * progress;

        if (w <= 0) return;

        var progressRect = new RectangleF(bounds.X, y, w, _height);

        using var path = DrawHelper.CreateRoundedPath(progressRect, new CornerRadius(_borderRadius));

        if (color2 != Color.Empty && color2 != color1)
        {
            using var brush = new LinearGradientBrush(progressRect, color1, color2, LinearGradientMode.Horizontal);
            g.FillPath(brush, path);
        }
        else
        {
            using var brush = new SolidBrush(color1);
            g.FillPath(brush, path);
        }
    }

    private void DrawSegmentedProgress(Graphics g, RectangleF bounds, float progress, Color color1, Color color2)
    {
        float y = bounds.Y + (bounds.Height - _height) / 2f;
        int segments = _segmentCount;
        float segmentWidth = (bounds.Width - _segmentGap * (segments - 1)) / segments;
        int filledSegments = (int)(progress * segments);

        for (int i = 0; i < segments; i++)
        {
            float x = bounds.X + i * (segmentWidth + _segmentGap);
            var segRect = new RectangleF(x, y, segmentWidth, _height);

            if (i < filledSegments)
            {
                // Filled segment
                using var path = DrawHelper.CreateRoundedPath(segRect, new CornerRadius(_borderRadius > 0 ? 2 : 0));
                using var brush = new SolidBrush(color1);
                g.FillPath(brush, path);
            }
            else if (i == filledSegments && progress * segments - filledSegments > 0)
            {
                // Partially filled segment
                float partialProgress = (progress * segments - filledSegments);
                float partialWidth = segmentWidth * partialProgress;
                var partialRect = new RectangleF(x, y, partialWidth, _height);
                using var path = DrawHelper.CreateRoundedPath(partialRect, new CornerRadius(_borderRadius > 0 ? 2 : 0));
                using var brush = new SolidBrush(color1);
                g.FillPath(brush, path);
            }
            else
            {
                // Empty segment (drawn by track background)
            }
        }
    }

    private void DrawIndeterminate(Graphics g, RectangleF bounds, Color color1, Color color2)
    {
        float y = bounds.Y + (bounds.Height - _height) / 2f;
        float barWidth = bounds.Width * 0.3f;
        float x = -barWidth + _animationProgress * (bounds.Width + barWidth * 2);

        var barRect = new RectangleF(x, y, barWidth, _height);

        using var path = DrawHelper.CreateRoundedPath(barRect, new CornerRadius(_borderRadius));

        if (color2 != Color.Empty && color2 != color1)
        {
            using var brush = new LinearGradientBrush(barRect, color1, color2, LinearGradientMode.Horizontal);
            g.FillPath(brush, path);
        }
        else
        {
            using var brush = new SolidBrush(color1);
            g.FillPath(brush, path);
        }
    }

    private void DrawProgressText(Graphics g, RectangleF bounds, Color textColor)
    {
        float progress = _indeterminate ? 0f : (float)(_value - _minimum) / (_maximum - _minimum);
        int percent = (int)(progress * 100);
        string text = string.Format(_textFormat, percent);

        using var brush = new SolidBrush(textColor);
        DrawText(g, text, Font, brush, bounds, _textAlign);
    }

    private (Color back, Color border, Color progress, Color progress2, Color buffer, Color text, Color indeterminate, Color indeterminate2) GetCurrentColors()
    {
        return (_backNormal, _borderNormal, _progressColor, _progressColor2, _bufferColor, _textColor, _indeterminateColor, _indeterminateColor2);
    }

    #endregion

    #region Palette Management

    public void RefreshPalette()
    {
        if (_customColors) return;

        _backNormal = ZidimiStyle.ProgressBarBase;
        _borderNormal = ZidimiStyle.ProgressBarBorder;
        _progressColor = ZidimiStyle.ProgressBar;
        _progressColor2 = ZidimiStyle.PrimaryHover;
        _bufferColor = Color.FromArgb(80, ZidimiStyle.ProgressBar);
        _textColor = ZidimiStyle.TextOnPrimary;
        _indeterminateColor = ZidimiStyle.ProgressBar;
        _indeterminateColor2 = ZidimiStyle.PrimaryHover;

        // Style adjustments
        switch (_style)
        {
            case ProgressBarStyle.Standard:
                break;
            case ProgressBarStyle.Success:
                _progressColor = ZidimiStyle.Success;
                _progressColor2 = ZidimiStyle.SuccessHover;
                _indeterminateColor = ZidimiStyle.Success;
                _indeterminateColor2 = ZidimiStyle.SuccessHover;
                break;
            case ProgressBarStyle.Warning:
                _progressColor = ZidimiStyle.Warning;
                _progressColor2 = ZidimiStyle.WarningHover;
                _indeterminateColor = ZidimiStyle.Warning;
                _indeterminateColor2 = ZidimiStyle.WarningHover;
                break;
            case ProgressBarStyle.Error:
                _progressColor = ZidimiStyle.Error;
                _progressColor2 = ZidimiStyle.ErrorHover;
                _indeterminateColor = ZidimiStyle.Error;
                _indeterminateColor2 = ZidimiStyle.ErrorHover;
                break;
            case ProgressBarStyle.Info:
                _progressColor = ZidimiStyle.Info;
                _progressColor2 = ZidimiStyle.InfoHover;
                _indeterminateColor = ZidimiStyle.Info;
                _indeterminateColor2 = ZidimiStyle.InfoHover;
                break;
            case ProgressBarStyle.Gradient:
                _progressColor2 = ZidimiStyle.PrimaryAlt;
                _indeterminateColor2 = ZidimiStyle.PrimaryAlt;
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

    #region Public Methods

    /// <summary>
    /// Increments the value by the specified amount.
    /// </summary>
    public void Increment(int value = 1)
    {
        Value += value;
    }

    /// <summary>
    /// Performs a step increment (uses Step property concept).
    /// </summary>
    public void PerformStep()
    {
        Value += 10; // Default step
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
/// Progress bar visual styles.
/// </summary>
public enum ProgressBarStyle
{
    /// <summary>Standard primary color.</summary>
    Standard = 0,

    /// <summary>Success green color.</summary>
    Success = 1,

    /// <summary>Warning amber color.</summary>
    Warning = 2,

    /// <summary>Error red color.</summary>
    Error = 3,

    /// <summary>Info blue color.</summary>
    Info = 4,

    /// <summary>Gradient from primary to alt.</summary>
    Gradient = 5,
}
