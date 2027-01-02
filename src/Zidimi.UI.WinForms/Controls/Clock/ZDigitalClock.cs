using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Clock;

/// <summary>
/// Digital clock showing the time (and optional date) in a custom format.
/// </summary>
[ToolboxBitmap(typeof(System.Windows.Forms.Timer))]
public class ZDigitalClock : ZControl
{
    private readonly System.Windows.Forms.Timer _timer;
    private DateTime _time = DateTime.Now;
    private string _format = "HH:mm:ss";
    private string _dateFormat = "dddd, dd MMMM yyyy";
    private bool _showDate;
    private bool _useSystemTime = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="ZDigitalClock"/> class.
    /// </summary>
    public ZDigitalClock()
    {
        Size = new Size(140, 40);
        Font = new Font("Segoe UI", 18f, FontStyle.Bold, GraphicsUnit.Point);
        _timer = new System.Windows.Forms.Timer { Interval = 1000 };
        _timer.Tick += (_, _) =>
        {
            if (_useSystemTime) _time = DateTime.Now;
            Invalidate();
        };
    }

    /// <summary>Gets or sets the displayed time when <see cref="UseSystemTime"/> is false.</summary>
    [Category("Behavior"), Description("Displayed time.")]
    public DateTime Time
    {
        get => _time;
        set { _time = value; Invalidate(); }
    }

    /// <summary>Gets or sets whether the clock follows the system time.</summary>
    [Category("Behavior"), DefaultValue(true)]
    public bool UseSystemTime
    {
        get => _useSystemTime;
        set
        {
            _useSystemTime = value;
            if (value) _time = DateTime.Now;
            Invalidate();
        }
    }

    /// <summary>Gets or sets the time format string.</summary>
    [Category("Appearance"), DefaultValue("HH:mm:ss")]
    public string TimeFormat
    {
        get => _format;
        set { _format = value ?? "HH:mm:ss"; Invalidate(); }
    }

    /// <summary>Gets or sets the date format string.</summary>
    [Category("Appearance"), DefaultValue("dddd, dd MMMM yyyy")]
    public string DateFormat
    {
        get => _dateFormat;
        set { _dateFormat = value ?? "dddd, dd MMMM yyyy"; Invalidate(); }
    }

    /// <summary>Gets or sets whether the date is shown below the time.</summary>
    [Category("Appearance"), DefaultValue(false)]
    public bool ShowDate
    {
        get => _showDate;
        set { _showDate = value; Invalidate(); }
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!DesignMode) _timer.Start();
    }

    /// <inheritdoc />
    protected override void OnHandleDestroyed(EventArgs e)
    {
        _timer.Stop();
        base.OnHandleDestroyed(e);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Stop();
            _timer.Dispose();
        }
        base.Dispose(disposing);
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        ApplyQualityGraphics(g);

        CultureInfo culture = CultureInfo.CurrentCulture;
        string timeText = _time.ToString(_format, culture);

        if (!_showDate)
        {
            using var brush = new SolidBrush(Enabled ? ForeColor : ZidimiStyle.TextDisabled);
            DrawText(g, timeText, Font, brush, ClientRectangle, ContentAlignment.MiddleCenter);
            return;
        }

        string dateText = _time.ToString(_dateFormat, culture);
        float timeHeight = Height * 0.62f;
        var timeRect = new RectangleF(0, 0, Width, timeHeight);
        var dateRect = new RectangleF(0, timeHeight, Width, Height - timeHeight);

        using (var brush = new SolidBrush(Enabled ? ForeColor : ZidimiStyle.TextDisabled))
        {
            DrawText(g, timeText, Font, brush, timeRect, ContentAlignment.MiddleCenter);
        }

        using var dateFont = new Font(Font.FontFamily, Math.Max(7f, Font.Size * 0.42f), FontStyle.Regular, GraphicsUnit.Point);
        using var dateBrush = new SolidBrush(ZidimiStyle.TextSecondary);
        DrawText(g, dateText, dateFont, dateBrush, dateRect, ContentAlignment.MiddleCenter);
    }
}
