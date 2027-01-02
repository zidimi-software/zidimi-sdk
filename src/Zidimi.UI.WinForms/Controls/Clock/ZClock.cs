using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;
using WinFormsLabel = System.Windows.Forms.Label;
using WinFormsTimer = System.Windows.Forms.Timer;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Clock;

/// <summary>
/// Modern clock control with analog/digital display, timezone support,
/// and theme-aware styling.
/// </summary>
[ToolboxBitmap(typeof(WinFormsLabel))]
[DefaultEvent("TimeChanged")]
[DesignerCategory("Code")]
public class ZClock : ZControl
{
    #region Fields

    private ClockMode _mode = ClockMode.Analog;
    private TimeZoneInfo _timeZone = TimeZoneInfo.Local;
    private bool _showSeconds = true;
    private bool _showDate = false;
    private string _dateFormat = "dddd, MMMM dd, yyyy";
    private ClockStyle _style = ClockStyle.Modern;
    private int _handWidthHour = 6;
    private int _handWidthMinute = 4;
    private int _handWidthSecond = 2;
    private bool _showNumbers = true;
    private bool _showTicks = true;
    private int _numberFontSize = 12;

    // Custom color tracking
    private bool _customColors = false;

    // Colors per state
    private Color _faceColor;
    private Color _borderColor;
    private Color _hourColor, _minuteColor, _secondColor;
    private Color _numberColor, _tickColor;
    private Color _centerColor;
    private Color _digitalTextColor;
    private Color _dateTextColor;

    // Animation
    private WinFormsTimer? _timer;
    private DateTime _currentTime;
    private float _secondSweep = 0f; // For smooth second hand

    // DPI
    private float _dpiScale = 1f;

    #endregion

    #region Events

    [Category("Action")] public event EventHandler<ZClockEventArgs>? TimeChanged;

    #endregion

    #region Constructor

    public ZClock()
    {
        Size = new Size(200, 200);
        MinimumSize = new Size(80, 40);
        TabStop = false;

        Font = new Font("Segoe UI", 14f, FontStyle.Regular, GraphicsUnit.Point);
        Padding = new Padding(10);
        BorderThickness = 2;
        CornerRadius = new CornerRadius(100); // Circular

        _currentTime = GetCurrentTime();

        _timer = new WinFormsTimer { Interval = 1000 };
        _timer.Tick += (_, _) => UpdateTime();
        _timer.Start();

        AnimationManager.Singular = true;
        AnimationManager.Increment = 0.05;
        AnimationManager.AnimationType = AnimationType.Linear;
        AnimationManager.AnimationProgress += (_, _) => Invalidate();

        RefreshPalette();
    }

    #endregion

    #region Properties - Time

    [Category("Behavior"), DefaultValue(ClockMode.Analog)]
    public ClockMode Mode
    {
        get => _mode;
        set { if (_mode == value) return; _mode = value; UpdateTimer(); Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(typeof(TimeZoneInfo), "Local")]
    public TimeZoneInfo TimeZone
    {
        get => _timeZone;
        set { _timeZone = value ?? TimeZoneInfo.Local; UpdateTime(); Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool ShowSeconds
    {
        get => _showSeconds;
        set { if (_showSeconds == value) return; _showSeconds = value; UpdateTimer(); Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool ShowDate
    {
        get => _showDate;
        set { if (_showDate == value) return; _showDate = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue("dddd, MMMM dd, yyyy")]
    public string DateFormat
    {
        get => _dateFormat;
        set { _dateFormat = value ?? "dddd, MMMM dd, yyyy"; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(ClockStyle.Modern)]
    public ClockStyle Style
    {
        get => _style;
        set { if (_style == value) return; _style = value; RefreshPalette(); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(6)]
    public int HandWidthHour
    {
        get => _handWidthHour;
        set { _handWidthHour = Math.Max(1, value); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(4)]
    public int HandWidthMinute
    {
        get => _handWidthMinute;
        set { _handWidthMinute = Math.Max(1, value); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(2)]
    public int HandWidthSecond
    {
        get => _handWidthSecond;
        set { _handWidthSecond = Math.Max(1, value); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowNumbers
    {
        get => _showNumbers;
        set { if (_showNumbers == value) return; _showNumbers = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowTicks
    {
        get => _showTicks;
        set { if (_showTicks == value) return; _showTicks = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(12)]
    public int NumberFontSize
    {
        get => _numberFontSize;
        set { _numberFontSize = Math.Max(8, value); Invalidate(); }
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

    [Category("Colors")] public Color FaceColor { get => _faceColor; set { _faceColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BorderColor { get => _borderColor; set { _borderColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color HourColor { get => _hourColor; set { _hourColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color MinuteColor { get => _minuteColor; set { _minuteColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color SecondColor { get => _secondColor; set { _secondColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color NumberColor { get => _numberColor; set { _numberColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TickColor { get => _tickColor; set { _tickColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color CenterColor { get => _centerColor; set { _centerColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color DigitalTextColor { get => _digitalTextColor; set { _digitalTextColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color DateTextColor { get => _dateTextColor; set { _dateTextColor = value; _customColors = true; Invalidate(); } }

    #endregion

    #region Core Overrides

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try { using var g = CreateGraphics(); _dpiScale = g.DpiX / 96f; } catch { _dpiScale = 1f; }
        RefreshPalette();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        _timer?.Stop();
        _timer?.Dispose();
        _timer = null;
        base.OnHandleDestroyed(e);
    }

    protected override void OnRefreshTheme()
    {
        if (!_customColors) RefreshPalette();
    }

    protected override void OnThemeChanged(ThemeChangedEventArgs e)
    {
        if (!_customColors) RefreshPalette();
    }

    private void UpdateTimer()
    {
        if (_timer == null) return;
        
        if (_mode == ClockMode.Analog && _showSeconds)
            _timer.Interval = 100; // Smooth sweep
        else if (_mode == ClockMode.Digital && _showSeconds)
            _timer.Interval = 1000;
        else
            _timer.Interval = 60000; // Minute precision
    }

    private void UpdateTime()
    {
        _currentTime = GetCurrentTime();
        _secondSweep = _currentTime.Millisecond / 1000f;
        TimeChanged?.Invoke(this, new ZClockEventArgs(_currentTime));
        Invalidate();
    }

    private DateTime GetCurrentTime()
    {
        return TimeZoneInfo.ConvertTime(DateTime.Now, _timeZone);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;

        var (face, border, hour, minute, second, number, tick, center, digital, date) = GetCurrentColors();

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

                if (_mode == ClockMode.Analog)
                    DrawAnalogClock(bg, bounds, face, border, hour, minute, second, number, tick, center);
                else
                    DrawDigitalClock(bg, bounds, face, border, digital, date);
            }

            DrawHelper.ApplyPixelPerfectCopy(g);
            g.DrawImage(bmp, new Rectangle(bmpX, bmpY, bmpW, bmpH), new Rectangle(0, 0, bmpW, bmpH), GraphicsUnit.Pixel);
        }
    }

    #endregion

    #region Drawing - Analog

    private void DrawAnalogClock(Graphics g, RectangleF bounds,
        Color face, Color border, Color hour, Color minute, Color second,
        Color number, Color tick, Color center)
    {
        // Clock face
        float cx = bounds.X + bounds.Width / 2f;
        float cy = bounds.Y + bounds.Height / 2f;
        float radius = Math.Min(bounds.Width, bounds.Height) / 2f - Math.Max(BorderThickness, Padding.Left);

        // Face background
        using (var path = DrawHelper.CreateRoundedPath(new RectangleF(cx - radius, cy - radius, radius * 2, radius * 2), new CornerRadius((int)radius)))
        using (var brush = new SolidBrush(face))
            g.FillPath(brush, path);

        // Border
        if (BorderThickness > 0)
        {
            using var pen = new Pen(border, BorderThickness) { Alignment = PenAlignment.Inset };
            using var path = DrawHelper.CreateRoundedPath(new RectangleF(cx - radius, cy - radius, radius * 2, radius * 2), new CornerRadius((int)radius));
            g.DrawPath(pen, path);
        }

        // Ticks and numbers
        for (int i = 0; i < 60; i++)
        {
            float angle = i * 6f - 90f; // -90 to start at 12 o'clock
            float rad = angle * (float)Math.PI / 180f;

            bool isHour = i % 5 == 0;
            float tickLen = isHour ? radius * 0.15f : radius * 0.08f;
            float tickW = isHour ? 2f : 1f;

            float x1 = cx + (radius - tickLen) * (float)Math.Cos(rad);
            float y1 = cy + (radius - tickLen) * (float)Math.Sin(rad);
            float x2 = cx + radius * (float)Math.Cos(rad);
            float y2 = cy + radius * (float)Math.Sin(rad);

            using var pen = new Pen(isHour ? tick : Color.FromArgb(100, tick), tickW)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawLine(pen, x1, y1, x2, y2);

            // Numbers
            if (_showNumbers && isHour)
            {
                int hourNum = i == 0 ? 12 : i / 5;
                float numRadius = radius * 0.75f;
                float nx = cx + numRadius * (float)Math.Cos(rad);
                float ny = cy + numRadius * (float)Math.Sin(rad);

                string numStr = hourNum.ToString();
                using var font = new Font(Font.FontFamily, _numberFontSize, FontStyle.Regular);
                SizeF textSize = g.MeasureString(numStr, font);
                float tx = nx - textSize.Width / 2;
                float ty = ny - textSize.Height / 2;

                using var brush = new SolidBrush(number);
                g.DrawString(numStr, font, brush, tx, ty);
            }
        }

        // Calculate hand angles
        int hours = _currentTime.Hour % 12;
        int minutes = _currentTime.Minute;
        int seconds = _currentTime.Second;
        int ms = _currentTime.Millisecond;

        float hourAngle = (hours + minutes / 60f + seconds / 3600f) * 30f - 90f;
        float minuteAngle = (minutes + seconds / 60f) * 6f - 90f;
        float secondAngle = (seconds + ms / 1000f) * 6f - 90f;

        // Hour hand
        DrawHand(g, cx, cy, hourAngle, radius * 0.5f, _handWidthHour, hour);
        // Minute hand
        DrawHand(g, cx, cy, minuteAngle, radius * 0.75f, _handWidthMinute, minute);
        // Second hand
        if (_showSeconds)
            DrawHand(g, cx, cy, secondAngle, radius * 0.85f, _handWidthSecond, second);

        // Center cap
        float capRadius = Math.Max(Math.Max(_handWidthHour, _handWidthMinute), _handWidthSecond) + 2;
        using var capPath = DrawHelper.CreateRoundedPath(new RectangleF(cx - capRadius, cy - capRadius, capRadius * 2, capRadius * 2), new CornerRadius((int)capRadius));
        using var capBrush = new SolidBrush(center);
        g.FillPath(capBrush, capPath);
    }

    private void DrawHand(Graphics g, float cx, float cy, float angleDeg, float length, float width, Color color)
    {
        float rad = angleDeg * (float)Math.PI / 180f;
        float x2 = cx + length * (float)Math.Cos(rad);
        float y2 = cy + length * (float)Math.Sin(rad);

        using var pen = new Pen(color, width)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawLine(pen, cx, cy, x2, y2);
    }

    #endregion

    #region Drawing - Digital

    private void DrawDigitalClock(Graphics g, RectangleF bounds,
        Color face, Color border, Color digital, Color date)
    {
        // Background
        using (var path = BuildInnerPath())
        using (var brush = new SolidBrush(face))
            g.FillPath(brush, path);

        // Border
        if (BorderThickness > 0)
        {
            using var pen = new Pen(border, BorderThickness) { Alignment = PenAlignment.Inset };
            using var path = BuildInnerPath();
            g.DrawPath(pen, path);
        }

        // Time text
        string timeFormat = _showSeconds ? "HH:mm:ss" : "HH:mm";
        string timeStr = _currentTime.ToString(timeFormat);

        using var timeFont = new Font(Font.FontFamily, Font.Size * 1.5f, FontStyle.Bold);
        using var timeBrush = new SolidBrush(digital);
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        RectangleF timeRect = bounds;
        timeRect.Height = timeRect.Height * 0.7f;
        g.DrawString(timeStr, timeFont, timeBrush, timeRect, sf);

        // Date
        if (_showDate)
        {
            string dateStr = _currentTime.ToString(_dateFormat, CultureInfo.CurrentCulture);
            using var dateFont = new Font(Font.FontFamily, Font.Size * 0.7f, FontStyle.Regular);
            using var dateBrush = new SolidBrush(date);
            
            RectangleF dateRect = bounds;
            dateRect.Y += timeRect.Height;
            dateRect.Height -= timeRect.Height;
            g.DrawString(dateStr, dateFont, dateBrush, dateRect, sf);
        }
    }

    #endregion

    #region Palette Management

    private (Color face, Color border, Color hour, Color minute, Color second,
        Color number, Color tick, Color center, Color digital, Color date) GetCurrentColors()
    {
        return (_faceColor, _borderColor, _hourColor, _minuteColor, _secondColor,
            _numberColor, _tickColor, _centerColor, _digitalTextColor, _dateTextColor);
    }

    public void RefreshPalette()
    {
        if (_customColors) return;

        switch (_style)
        {
            case ClockStyle.Modern:
                _faceColor = ZidimiStyle.Background;
                _borderColor = ZidimiStyle.Border;
                _hourColor = ZidimiStyle.TextPrimary;
                _minuteColor = ZidimiStyle.TextPrimary;
                _secondColor = ZidimiStyle.Error;
                _numberColor = ZidimiStyle.TextSecondary;
                _tickColor = ZidimiStyle.TextDisabled;
                _centerColor = ZidimiStyle.Primary;
                _digitalTextColor = ZidimiStyle.TextPrimary;
                _dateTextColor = ZidimiStyle.TextSecondary;
                break;

            case ClockStyle.Classic:
                _faceColor = ZidimiStyle.BackgroundSecondary;
                _borderColor = ZidimiStyle.Border;
                _hourColor = ZidimiStyle.TextPrimary;
                _minuteColor = ZidimiStyle.TextSecondary;
                _secondColor = ZidimiStyle.Error;
                _numberColor = ZidimiStyle.TextPrimary;
                _tickColor = ZidimiStyle.TextSecondary;
                _centerColor = ZidimiStyle.TextPrimary;
                _digitalTextColor = ZidimiStyle.TextPrimary;
                _dateTextColor = ZidimiStyle.TextSecondary;
                break;

            case ClockStyle.Minimal:
                _faceColor = Color.Transparent;
                _borderColor = Color.Transparent;
                _hourColor = ZidimiStyle.TextPrimary;
                _minuteColor = ZidimiStyle.TextSecondary;
                _secondColor = ZidimiStyle.Error;
                _numberColor = ZidimiStyle.TextDisabled;
                _tickColor = ZidimiStyle.TextDisabled;
                _centerColor = ZidimiStyle.TextPrimary;
                _digitalTextColor = ZidimiStyle.TextPrimary;
                _dateTextColor = ZidimiStyle.TextSecondary;
                break;

            case ClockStyle.Dark:
                _faceColor = ZidimiStyle.BackgroundSecondary;
                _borderColor = ZidimiStyle.Border;
                _hourColor = ZidimiStyle.TextOnPrimary;
                _minuteColor = ZidimiStyle.TextOnPrimary;
                _secondColor = ZidimiStyle.Error;
                _numberColor = ZidimiStyle.TextOnPrimary;
                _tickColor = ZidimiStyle.TextOnPrimary;
                _centerColor = ZidimiStyle.Primary;
                _digitalTextColor = ZidimiStyle.TextOnPrimary;
                _dateTextColor = ZidimiStyle.TextOnPrimary;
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
            _timer?.Stop();
            _timer?.Dispose();
            AnimationManager.Dispose();
        }
        base.Dispose(disposing);
    }

    #endregion
}

/// <summary>
/// Clock display modes.
/// </summary>
public enum ClockMode
{
    Analog = 0,
    Digital = 1,
}

/// <summary>
/// Clock visual styles.
/// </summary>
public enum ClockStyle
{
    Modern = 0,
    Classic = 1,
    Minimal = 2,
    Dark = 3,
}

/// <summary>
/// Event arguments for time changes.
/// </summary>
public class ZClockEventArgs : EventArgs
{
    public DateTime Time { get; }

    public ZClockEventArgs(DateTime time)
    {
        Time = time;
    }
}
