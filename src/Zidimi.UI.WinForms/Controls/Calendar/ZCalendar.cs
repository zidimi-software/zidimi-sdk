using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;
using SysCalendar = System.Globalization.Calendar;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Calendar;

/// <summary>
/// Modern calendar control with range selection, multiple calendar systems
/// (Gregorian, Persian), and theme-aware styling.
/// </summary>
[ToolboxBitmap(typeof(MonthCalendar))]
[DefaultEvent("DateSelected")]
[DesignerCategory("Code")]
public class ZCalendar : ZControl
{
    #region Fields

    private DateTime _selectedDate = DateTime.Today;
    private DateTime _displayDate = DateTime.Today;
    private DateTime? _rangeStart = null;
    private DateTime? _rangeEnd = null;
    private CalendarSystem _calendarSystem = CalendarSystem.Gregorian;
    private CalendarStyle _style = CalendarStyle.Modern;
    private bool _showWeekNumbers = false;
    private bool _showTodayButton = true;
    private bool _multiSelect = false;
    private bool _allowRangeSelection = true;
    private DayOfWeek _firstDayOfWeek = DayOfWeek.Monday;
    private int _cellSize = 36;
    private int _headerHeight = 40;

    // Custom color tracking
    private bool _customColors = false;

    // Colors per state
    private Color _backNormal;
    private Color _headerBack, _headerBorder;
    private Color _headerText, _weekdayText;
    private Color _dayNormal, _dayHover, _daySelected, _dayToday, _dayOtherMonth, _dayDisabled;
    private Color _dayRangeStart, _dayRangeEnd, _dayRangeMiddle;
    private Color _weekNumberText;
    private Color _todayButtonText, _todayButtonHover;
    private Color _borderNormal;

    // Animation
    private float _monthTransitionProgress = 1f;
    private int _animatingDirection = 0; // -1 = prev, 1 = next

    // Interaction
    private DateTime? _hoveredDate = null;
    private bool _draggingRange = false;
    private bool _dragStartIsStart = true;

    // DPI
    private float _dpiScale = 1f;

    // Calendar instance
    private SysCalendar _calendar;

    #endregion

    #region Events

    [Category("Action")] public event EventHandler<ZCalendarEventArgs>? DateSelected;
    [Category("Action")] public event EventHandler<ZCalendarRangeEventArgs>? RangeSelected;
    [Category("Action")] public event EventHandler? MonthChanged;
    [Category("Action")] public event EventHandler? YearChanged;

    #endregion

    #region Constructor

    public ZCalendar()
    {
        Size = new Size(320, 320);
        MinimumSize = new Size(260, 260);
        TabStop = true;

        Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        Padding = new Padding(8);
        BorderThickness = 1;
        CornerRadius = new CornerRadius(12);

        _calendar = new System.Globalization.GregorianCalendar();
        UpdateCalendarSystem();

        AnimationManager.Singular = true;
        AnimationManager.Increment = 0.15;
        AnimationManager.AnimationType = AnimationType.EaseOut;
        AnimationManager.AnimationProgress += (_, _) => Invalidate();

        RefreshPalette();
    }

    #endregion

    #region Properties - Date

    [Category("Behavior"), DefaultValue(typeof(DateTime), "Today")]
    public DateTime SelectedDate
    {
        get => _selectedDate;
        set
        {
            value = value.Date;
            if (_selectedDate == value) return;
            _selectedDate = value;
            _displayDate = value;
            DateSelected?.Invoke(this, new ZCalendarEventArgs(value));
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(typeof(DateTime), "Today")]
    public DateTime DisplayDate
    {
        get => _displayDate;
        set
        {
            value = new DateTime(value.Year, value.Month, 1, _calendar);
            if (_displayDate == value) return;
            _displayDate = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(null)]
    public DateTime? RangeStart
    {
        get => _rangeStart;
        set
        {
            if (_rangeStart == value) return;
            _rangeStart = value?.Date;
            UpdateRangeEnd();
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(null)]
    public DateTime? RangeEnd
    {
        get => _rangeEnd;
        set
        {
            if (_rangeEnd == value) return;
            _rangeEnd = value?.Date;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool MultiSelect
    {
        get => _multiSelect;
        set { _multiSelect = value; Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AllowRangeSelection
    {
        get => _allowRangeSelection;
        set { _allowRangeSelection = value; Invalidate(); }
    }

    #endregion

    #region Properties - Style & Layout

    [Category("Appearance"), DefaultValue(CalendarSystem.Gregorian)]
    public CalendarSystem CalendarSystem
    {
        get => _calendarSystem;
        set
        {
            if (_calendarSystem == value) return;
            _calendarSystem = value;
            UpdateCalendarSystem();
            _displayDate = new DateTime(_displayDate.Year, _displayDate.Month, 1, _calendar);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(CalendarStyle.Modern)]
    public CalendarStyle Style
    {
        get => _style;
        set { if (_style == value) return; _style = value; RefreshPalette(); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(false)]
    public bool ShowWeekNumbers
    {
        get => _showWeekNumbers;
        set { if (_showWeekNumbers == value) return; _showWeekNumbers = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowTodayButton
    {
        get => _showTodayButton;
        set { if (_showTodayButton == value) return; _showTodayButton = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(DayOfWeek.Monday)]
    public DayOfWeek FirstDayOfWeek
    {
        get => _firstDayOfWeek;
        set { if (_firstDayOfWeek == value) return; _firstDayOfWeek = value; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(36)]
    public int CellSize
    {
        get => _cellSize;
        set { _cellSize = Math.Max(28, value); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(40)]
    public int HeaderHeight
    {
        get => _headerHeight;
        set { _headerHeight = Math.Max(32, value); Invalidate(); }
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
    [Category("Colors")] public Color HeaderBackColor { get => _headerBack; set { _headerBack = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color HeaderBorderColor { get => _headerBorder; set { _headerBorder = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color HeaderTextColor { get => _headerText; set { _headerText = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color WeekdayTextColor { get => _weekdayText; set { _weekdayText = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color DayNormalColor { get => _dayNormal; set { _dayNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color DayHoverColor { get => _dayHover; set { _dayHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color DaySelectedColor { get => _daySelected; set { _daySelected = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color DayTodayColor { get => _dayToday; set { _dayToday = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color DayOtherMonthColor { get => _dayOtherMonth; set { _dayOtherMonth = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color DayDisabledColor { get => _dayDisabled; set { _dayDisabled = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color DayRangeStartColor { get => _dayRangeStart; set { _dayRangeStart = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color DayRangeEndColor { get => _dayRangeEnd; set { _dayRangeEnd = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color DayRangeMiddleColor { get => _dayRangeMiddle; set { _dayRangeMiddle = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color WeekNumberTextColor { get => _weekNumberText; set { _weekNumberText = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TodayButtonTextColor { get => _todayButtonText; set { _todayButtonText = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TodayButtonHoverColor { get => _todayButtonHover; set { _todayButtonHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BorderNormalColor { get => _borderNormal; set { _borderNormal = value; _customColors = true; Invalidate(); } }

    #endregion

    #region Properties - Animation

    [Category("Behavior"), DefaultValue(AnimationMode.Slide)]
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

    private void UpdateCalendarSystem()
    {
        _calendar = _calendarSystem switch
        {
            CalendarSystem.Gregorian => new GregorianCalendar(),
            CalendarSystem.Persian => new PersianCalendar(),
            CalendarSystem.Hebrew => new HebrewCalendar(),
            CalendarSystem.Hijri => new HijriCalendar(),
            CalendarSystem.Japanese => new JapaneseCalendar(),
            CalendarSystem.Korean => new KoreanCalendar(),
            CalendarSystem.Taiwan => new TaiwanCalendar(),
            CalendarSystem.ThaiBuddhist => new ThaiBuddhistCalendar(),
            CalendarSystem.UmAlQura => new UmAlQuraCalendar(),
            _ => new GregorianCalendar()
        };
    }

    private void UpdateRangeEnd()
    {
        if (_rangeStart.HasValue && !_rangeEnd.HasValue)
        {
            _rangeEnd = _rangeStart.Value.AddDays(6); // Default to week
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && Enabled)
        {
            Focus();
            var date = HitTestDate(e.Location);
            if (date.HasValue)
            {
                if (_allowRangeSelection && (Control.ModifierKeys & Keys.Shift) != 0)
                {
                    // Extend range
                    if (!_rangeStart.HasValue)
                        _rangeStart = date.Value;
                    else if (date.Value < _rangeStart.Value)
                        _rangeEnd = _rangeStart.Value;
                    else
                        _rangeEnd = date.Value;
                    
                    RangeSelected?.Invoke(this, new ZCalendarRangeEventArgs(_rangeStart.Value, _rangeEnd.Value));
                }
                else if (_allowRangeSelection && (Control.ModifierKeys & Keys.Control) != 0)
                {
                    // Toggle range start
                    if (_rangeStart.HasValue && _rangeEnd.HasValue)
                    {
                        _rangeStart = date.Value;
                        _rangeEnd = null;
                    }
                    else if (!_rangeStart.HasValue)
                    {
                        _rangeStart = date.Value;
                    }
                    else
                    {
                        _rangeEnd = date.Value;
                    }
                }
                else
                {
                    // Single select or range start
                    if (_allowRangeSelection && !_rangeStart.HasValue)
                    {
                        _rangeStart = date.Value;
                        _draggingRange = true;
                        _dragStartIsStart = true;
                    }
                    else
                    {
                        _selectedDate = date.Value;
                        _rangeStart = date.Value;
                        _rangeEnd = null;
                        DateSelected?.Invoke(this, new ZCalendarEventArgs(date.Value));
                    }
                }
                Invalidate();
            }
            else if (_showTodayButton && HitTestTodayButton(e.Location))
            {
                _selectedDate = DateTime.Today;
                _displayDate = DateTime.Today;
                DateSelected?.Invoke(this, new ZCalendarEventArgs(DateTime.Today));
                Invalidate();
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var date = HitTestDate(e.Location);
        if (date != _hoveredDate)
        {
            _hoveredDate = date;
            Invalidate();
        }

        if (_draggingRange && date.HasValue)
        {
            if (_dragStartIsStart)
            {
                if (date.Value <= (_rangeEnd ?? DateTime.MaxValue))
                    _rangeStart = date.Value;
            }
            else
            {
                if (date.Value >= (_rangeStart ?? DateTime.MinValue))
                    _rangeEnd = date.Value;
            }
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_draggingRange)
        {
            _draggingRange = false;
            if (_rangeStart.HasValue && _rangeEnd.HasValue)
            {
                if (_rangeStart.Value > _rangeEnd.Value)
                    (_rangeStart, _rangeEnd) = (_rangeEnd, _rangeStart);
                RangeSelected?.Invoke(this, new ZCalendarRangeEventArgs(_rangeStart.Value, _rangeEnd.Value));
            }
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoveredDate = null;
        _draggingRange = false;
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled) return;

        bool handled = true;
        DateTime newDate = _selectedDate;

        switch (e.KeyCode)
        {
            case Keys.Left:
                newDate = _calendar.AddDays(_selectedDate, -1);
                break;
            case Keys.Right:
                newDate = _calendar.AddDays(_selectedDate, 1);
                break;
            case Keys.Up:
                newDate = _calendar.AddWeeks(_selectedDate, -1);
                break;
            case Keys.Down:
                newDate = _calendar.AddWeeks(_selectedDate, 1);
                break;
            case Keys.Home:
                newDate = new DateTime(_calendar.GetYear(_selectedDate), _calendar.GetMonth(_selectedDate), 1, _calendar);
                break;
            case Keys.End:
                int daysInMonth = _calendar.GetDaysInMonth(_calendar.GetYear(_selectedDate), _calendar.GetMonth(_selectedDate));
                newDate = new DateTime(_calendar.GetYear(_selectedDate), _calendar.GetMonth(_selectedDate), daysInMonth, _calendar);
                break;
            case Keys.PageUp:
                if (e.Control)
                    newDate = _calendar.AddYears(_selectedDate, -1);
                else
                    newDate = _calendar.AddMonths(_selectedDate, -1);
                break;
            case Keys.PageDown:
                if (e.Control)
                    newDate = _calendar.AddYears(_selectedDate, 1);
                else
                    newDate = _calendar.AddMonths(_selectedDate, 1);
                break;
            case Keys.Enter:
            case Keys.Space:
                DateSelected?.Invoke(this, new ZCalendarEventArgs(_selectedDate));
                break;
            default:
                handled = false;
                break;
        }

        if (handled)
        {
            e.Handled = true;
            if (_calendar.GetYear(newDate) != _calendar.GetYear(_displayDate) || _calendar.GetMonth(newDate) != _calendar.GetMonth(_displayDate))
            {
                _animatingDirection = newDate > _displayDate ? 1 : -1;
                _monthTransitionProgress = 0f;
                AnimationManager.StartAnimation(AnimationDirection.In);
            }
            _selectedDate = newDate;
            _displayDate = new DateTime(_calendar.GetYear(newDate), _calendar.GetMonth(newDate), 1, _calendar);
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;

        var (back, headerBack, headerBorder, headerText, weekdayText,
             dayNormal, dayHover, daySelected, dayToday, dayOtherMonth, dayDisabled,
             dayRangeStart, dayRangeEnd, dayRangeMiddle, weekNumberText,
             todayText, todayHover, border) = GetCurrentColors();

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

                // Background
                using (var path = BuildInnerPath())
                using (var brush = new SolidBrush(back))
                    bg.FillPath(brush, path);

                // Border
                if (BorderThickness > 0)
                {
                    using var pen = new Pen(border, BorderThickness) { Alignment = PenAlignment.Inset };
                    using var path = BuildInnerPath();
                    bg.DrawPath(pen, path);
                }

                // Header
                DrawHeader(bg, headerBack, headerBorder, headerText);

                // Weekday row
                DrawWeekdays(bg, weekdayText);

                // Calendar grid
                DrawDays(bg, dayNormal, dayHover, daySelected, dayToday, dayOtherMonth, dayDisabled,
                    dayRangeStart, dayRangeEnd, dayRangeMiddle, weekNumberText);

                // Today button
                if (_showTodayButton)
                    DrawTodayButton(bg, todayText, todayHover);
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

    private void DrawHeader(Graphics g, Color back, Color border, Color textColor)
    {
        var headerRect = new RectangleF(ClientRectangle.X + Padding.Left, ClientRectangle.Y + Padding.Top,
            ClientRectangle.Width - Padding.Horizontal, _headerHeight);

        // Header background
        using (var path = DrawHelper.CreateRoundedPath(headerRect, new CornerRadius(_radius.TopLeft, _radius.TopRight, 0, 0)))
        using (var headerBrush = new SolidBrush(back))
            g.FillPath(headerBrush, path);

        // Bottom border
        using var pen = new Pen(border, 1);
        g.DrawLine(pen, headerRect.Left, headerRect.Bottom, headerRect.Right, headerRect.Bottom);

        // Month/Year text
        string monthName = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(_calendar.GetMonth(_displayDate));
        string yearStr = _calendar.GetYear(_displayDate).ToString();
        string headerTextStr = $"{monthName} {yearStr}";

        // Prev/Next buttons
        int btnSize = _headerHeight - 8;
        int btnY = (int)(headerRect.Y + 4);
        int prevBtnX = (int)(headerRect.X + 4);
        int nextBtnX = (int)(headerRect.Right - btnSize - 4);

        // Prev button
        DrawHeaderButton(g, new Rectangle(prevBtnX, btnY, btnSize, btnSize), "‹", textColor);
        // Next button
        DrawHeaderButton(g, new Rectangle(nextBtnX, btnY, btnSize, btnSize), "›", textColor);

        // Center text
        RectangleF textRect = new RectangleF(prevBtnX + btnSize + 8, headerRect.Y, headerRect.Width - (btnSize + 8) * 2, headerRect.Height);
        using var brush = new SolidBrush(textColor);
        using var font = new Font(Font.FontFamily, Font.Size + 2f, FontStyle.Bold);
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(headerTextStr, font, brush, textRect, sf);
    }

    private void DrawHeaderButton(Graphics g, Rectangle rect, string text, Color color)
    {
        bool hover = false; // Could track hover state
        Color backColor = hover ? Color.FromArgb(30, color) : Color.Transparent;

        using var path = DrawHelper.CreateRoundedPath(rect, new CornerRadius(6));
        using (var brush = new SolidBrush(backColor))
            g.FillPath(brush, path);

        using var brush2 = new SolidBrush(color);
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(text, Font, brush2, rect, sf);
    }

    private void DrawWeekdays(Graphics g, Color textColor)
    {
        var headerRect = new RectangleF(ClientRectangle.X + Padding.Left, ClientRectangle.Y + Padding.Top + _headerHeight,
            ClientRectangle.Width - Padding.Horizontal, 28);

        int colStart = _showWeekNumbers ? 1 : 0;
        int cols = 7;
        float cellW = headerRect.Width / (cols + colStart);

        for (int i = 0; i < 7; i++)
        {
            DayOfWeek dow = (DayOfWeek)(((int)_firstDayOfWeek + i) % 7);
            string dayName = CultureInfo.CurrentCulture.DateTimeFormat.GetShortestDayName(dow);

            float x = headerRect.X + (colStart + i) * cellW;
            var dayRect = new RectangleF(x, headerRect.Y, cellW, headerRect.Height);

            using var brush = new SolidBrush(textColor);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var font = new Font(Font.FontFamily, Font.Size - 1f, FontStyle.Regular);
            g.DrawString(dayName, font, brush, dayRect, sf);
        }

        // Week number header
        if (_showWeekNumbers)
        {
            var weekRect = new RectangleF(headerRect.X, headerRect.Y, cellW, headerRect.Height);
            using var brush = new SolidBrush(_weekNumberText);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var font = new Font(Font.FontFamily, Font.Size - 1f, FontStyle.Regular);
            g.DrawString("Wk", font, brush, weekRect, sf);
        }
    }

    private void DrawDays(Graphics g, Color normal, Color hover, Color selected, Color today, Color otherMonth, Color disabled,
        Color rangeStart, Color rangeEnd, Color rangeMiddle, Color weekNumColor)
    {
        int year = _calendar.GetYear(_displayDate);
        int month = _calendar.GetMonth(_displayDate);
        int daysInMonth = _calendar.GetDaysInMonth(year, month);

        DateTime firstDay = new DateTime(year, month, 1, _calendar);
        DayOfWeek firstDow = _calendar.GetDayOfWeek(firstDay);
        int firstDayOffset = ((int)firstDow - (int)_firstDayOfWeek + 7) % 7;

        int prevMonth = month == 1 ? (_calendar.GetMonthsInYear(year) == 12 ? 12 : _calendar.GetMonthsInYear(year)) : month - 1;
        int prevYear = month == 1 ? year - 1 : year;
        int daysInPrevMonth = _calendar.GetDaysInMonth(prevYear, prevMonth);

        int nextMonth = month == _calendar.GetMonthsInYear(year) ? 1 : month + 1;
        int nextYear = month == _calendar.GetMonthsInYear(year) ? year + 1 : year;

        var gridStartY = ClientRectangle.Y + Padding.Top + _headerHeight + 28;
        int colStart = _showWeekNumbers ? 1 : 0;
        int cols = 7;
        float cellW = (ClientRectangle.Width - Padding.Horizontal) / (cols + colStart);

        int day = 1 - firstDayOffset;
        int row = 0;

        while (day <= daysInMonth || row < 6)
        {
            for (int col = 0; col < cols; col++)
            {
                float x = ClientRectangle.X + Padding.Left + (colStart + col) * cellW;
                float y = gridStartY + row * _cellSize;
                var cellRect = new RectangleF(x, y, cellW, _cellSize);

                DateTime cellDate;
                bool isCurrentMonth = true;

                if (day < 1)
                {
                    cellDate = new DateTime(prevYear, prevMonth, daysInPrevMonth + day, _calendar);
                    isCurrentMonth = false;
                }
                else if (day > daysInMonth)
                {
                    cellDate = new DateTime(nextYear, nextMonth, day - daysInMonth, _calendar);
                    isCurrentMonth = false;
                }
                else
                {
                    cellDate = new DateTime(year, month, day, _calendar);
                }

                DrawDayCell(g, cellRect, cellDate, isCurrentMonth,
                    normal, hover, selected, today, otherMonth, disabled,
                    rangeStart, rangeEnd, rangeMiddle);

                // Week number
                if (_showWeekNumbers && col == 0)
                {
                    int weekOfYear = _calendar.GetWeekOfYear(cellDate, CalendarWeekRule.FirstFourDayWeek, _firstDayOfWeek);
                    var weekRect = new RectangleF(ClientRectangle.X + Padding.Left, y, cellW * colStart, _cellSize);
                    using var brush = new SolidBrush(weekNumColor);
                    using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    using var font = new Font(Font.FontFamily, Font.Size - 1f, FontStyle.Regular);
                    g.DrawString(weekOfYear.ToString(), font, brush, weekRect, sf);
                }

                day++;
            }
            row++;
            if (day > daysInMonth && row >= 6) break;
        }
    }

    private void DrawDayCell(Graphics g, RectangleF rect, DateTime date, bool isCurrentMonth,
        Color normal, Color hover, Color selected, Color today, Color otherMonth, Color disabled,
        Color rangeStart, Color rangeEnd, Color rangeMiddle)
    {
        bool isSelected = date.Date == _selectedDate.Date;
        bool isToday = date.Date == DateTime.Today;
        bool isHovered = _hoveredDate.HasValue && _hoveredDate.Value.Date == date.Date;
        bool isInRange = _rangeStart.HasValue && _rangeEnd.HasValue && date.Date >= _rangeStart.Value.Date && date.Date <= _rangeEnd.Value.Date;
        bool isRangeStart = _rangeStart.HasValue && date.Date == _rangeStart.Value.Date;
        bool isRangeEnd = _rangeEnd.HasValue && date.Date == _rangeEnd.Value.Date;

        // Determine colors
        Color textColor;
        Color backColor = Color.Transparent;

        if (!Enabled)
        {
            textColor = disabled;
        }
        else if (isSelected)
        {
            textColor = ZidimiStyle.TextOnPrimary;
            backColor = selected;
        }
        else if (isRangeStart)
        {
            textColor = ZidimiStyle.TextOnPrimary;
            backColor = rangeStart;
        }
        else if (isRangeEnd)
        {
            textColor = ZidimiStyle.TextOnPrimary;
            backColor = rangeEnd;
        }
        else if (isInRange)
        {
            textColor = ZidimiStyle.Primary;
            backColor = rangeMiddle;
        }
        else if (isToday)
        {
            textColor = today;
        }
        else if (isHovered)
        {
            textColor = hover;
            backColor = Color.FromArgb(30, hover);
        }
        else if (!isCurrentMonth)
        {
            textColor = otherMonth;
        }
        else
        {
            textColor = normal;
        }

        // Draw background
        if (backColor != Color.Transparent)
        {
            int radius = 4;
            var backRect = new RectangleF(rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height - 4);
            if (isRangeStart && !isRangeEnd)
            {
                // Rounded start
                using var path = DrawHelper.CreateRoundedPath(backRect, new CornerRadius(radius, 0, 0, radius));
                using var brush = new SolidBrush(backColor);
                g.FillPath(brush, path);
            }
            else if (isRangeEnd && !isRangeStart)
            {
                // Rounded end
                using var path = DrawHelper.CreateRoundedPath(backRect, new CornerRadius(0, radius, radius, 0));
                using var brush = new SolidBrush(backColor);
                g.FillPath(brush, path);
            }
            else if (isRangeStart && isRangeEnd)
            {
                // Single day range
                using var path = DrawHelper.CreateRoundedPath(backRect, new CornerRadius(radius));
                using var brush = new SolidBrush(backColor);
                g.FillPath(brush, path);
            }
            else if (isInRange)
            {
                // Middle - full rect
                using var brush = new SolidBrush(backColor);
                g.FillRectangle(brush, backRect);
            }
            else
            {
                // Normal
                using var path = DrawHelper.CreateRoundedPath(backRect, new CornerRadius(radius));
                using var brush = new SolidBrush(backColor);
                g.FillPath(brush, path);
            }
        }

        // Draw day number
        string dayStr = _calendar.GetDayOfMonth(date).ToString();
        using var textBrush = new SolidBrush(textColor);
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(dayStr, Font, textBrush, rect, sf);
    }

    private void DrawTodayButton(Graphics g, Color textColor, Color hoverColor)
    {
        var btnRect = new RectangleF(ClientRectangle.X + Padding.Left, ClientRectangle.Bottom - Padding.Bottom - 32,
            ClientRectangle.Width - Padding.Horizontal, 32);

        bool hover = HitTestTodayButton(PointToClient(MousePosition));
        Color color = hover ? hoverColor : textColor;

        using var path = DrawHelper.CreateRoundedPath(btnRect, new CornerRadius(6));
        using var brush = new SolidBrush(hover ? Color.FromArgb(30, color) : Color.Transparent);
        g.FillPath(brush, path);

        using var pen = new Pen(color, 1);
        g.DrawPath(pen, path);

        using var textBrush = new SolidBrush(color);
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString("Today", Font, textBrush, btnRect, sf);
    }

    private DateTime? HitTestDate(Point pt)
    {
        var gridStartY = ClientRectangle.Y + Padding.Top + _headerHeight + 28;
        int colStart = _showWeekNumbers ? 1 : 0;
        int cols = 7;
        float cellW = (ClientRectangle.Width - Padding.Horizontal) / (cols + colStart);

        if (pt.Y < gridStartY) return null;

        int row = (pt.Y - (int)gridStartY) / _cellSize;
        if (row < 0 || row >= 6) return null;

        int col = (int)((pt.X - ClientRectangle.X - Padding.Left) / cellW) - colStart;
        if (col < 0 || col >= 7) return null;

        int year = _calendar.GetYear(_displayDate);
        int month = _calendar.GetMonth(_displayDate);
        int daysInMonth = _calendar.GetDaysInMonth(year, month);

        DateTime firstDay = new DateTime(year, month, 1, _calendar);
        DayOfWeek firstDow = _calendar.GetDayOfWeek(firstDay);
        int firstDayOffset = ((int)firstDow - (int)_firstDayOfWeek + 7) % 7;

        int day = 1 - firstDayOffset + row * 7 + col;

        if (day < 1)
        {
            int prevMonth = month == 1 ? 12 : month - 1;
            int prevYear = month == 1 ? year - 1 : year;
            int daysInPrevMonth = _calendar.GetDaysInMonth(prevYear, prevMonth);
            return new DateTime(prevYear, prevMonth, daysInPrevMonth + day, _calendar);
        }
        else if (day > daysInMonth)
        {
            int nextMonth = month == 12 ? 1 : month + 1;
            int nextYear = month == 12 ? year + 1 : year;
            return new DateTime(nextYear, nextMonth, day - daysInMonth, _calendar);
        }
        else
        {
            return new DateTime(year, month, day, _calendar);
        }
    }

    private bool HitTestTodayButton(Point pt)
    {
        var btnRect = new Rectangle(ClientRectangle.X + Padding.Left, ClientRectangle.Bottom - Padding.Bottom - 32,
            ClientRectangle.Width - Padding.Horizontal, 32);
        return btnRect.Contains(pt);
    }

    private (Color back, Color headerBack, Color headerBorder, Color headerText, Color weekdayText,
        Color dayNormal, Color dayHover, Color daySelected, Color dayToday, Color dayOtherMonth, Color dayDisabled,
        Color dayRangeStart, Color dayRangeEnd, Color dayRangeMiddle, Color weekNumberText,
        Color todayText, Color todayHover, Color border) GetCurrentColors()
    {
        return (_backNormal, _headerBack, _headerBorder, _headerText, _weekdayText,
            _dayNormal, _dayHover, _daySelected, _dayToday, _dayOtherMonth, _dayDisabled,
            _dayRangeStart, _dayRangeEnd, _dayRangeMiddle, _weekNumberText,
            _todayButtonText, _todayButtonHover, _borderNormal);
    }

    #endregion

    #region Public Methods

    public void NextMonth()
    {
        _animatingDirection = 1;
        _monthTransitionProgress = 0f;
        AnimationManager.StartAnimation(AnimationDirection.In);
        _displayDate = _calendar.AddMonths(_displayDate, 1);
        MonthChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    public void PreviousMonth()
    {
        _animatingDirection = -1;
        _monthTransitionProgress = 0f;
        AnimationManager.StartAnimation(AnimationDirection.In);
        _displayDate = _calendar.AddMonths(_displayDate, -1);
        MonthChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    public void NextYear()
    {
        _animatingDirection = 1;
        _monthTransitionProgress = 0f;
        AnimationManager.StartAnimation(AnimationDirection.In);
        _displayDate = _calendar.AddYears(_displayDate, 1);
        YearChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    public void PreviousYear()
    {
        _animatingDirection = -1;
        _monthTransitionProgress = 0f;
        AnimationManager.StartAnimation(AnimationDirection.In);
        _displayDate = _calendar.AddYears(_displayDate, -1);
        YearChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    public void ClearSelection()
    {
        _selectedDate = DateTime.MinValue;
        _rangeStart = null;
        _rangeEnd = null;
        Invalidate();
    }

    #endregion

    #region Palette Management

    public void RefreshPalette()
    {
        if (_customColors) return;

        _backNormal = ZidimiStyle.Background;
        _headerBack = ZidimiStyle.BackgroundSecondary;
        _headerBorder = ZidimiStyle.Border;
        _headerText = ZidimiStyle.TextPrimary;
        _weekdayText = ZidimiStyle.TextSecondary;
        _dayNormal = ZidimiStyle.TextPrimary;
        _dayHover = ZidimiStyle.Primary;
        _daySelected = ZidimiStyle.Primary;
        _dayToday = ZidimiStyle.Primary;
        _dayOtherMonth = ZidimiStyle.TextDisabled;
        _dayDisabled = ZidimiStyle.DisabledText;
        _dayRangeStart = ZidimiStyle.Primary;
        _dayRangeEnd = ZidimiStyle.Primary;
        _dayRangeMiddle = Color.FromArgb(40, ZidimiStyle.Primary);
        _weekNumberText = ZidimiStyle.TextDisabled;
        _todayButtonText = ZidimiStyle.Primary;
        _todayButtonHover = ZidimiStyle.PrimaryHover;
        _borderNormal = ZidimiStyle.Border;

        switch (_style)
        {
            case CalendarStyle.Modern:
                break;
            case CalendarStyle.Classic:
                _headerBack = ZidimiStyle.Background;
                _headerBorder = ZidimiStyle.Border;
                break;
            case CalendarStyle.Minimal:
                _headerBack = Color.Transparent;
                _headerBorder = Color.Transparent;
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
/// Calendar system types.
/// </summary>
public enum CalendarSystem
{
    Gregorian = 0,
    Persian = 1,
    Hebrew = 2,
    Hijri = 3,
    Japanese = 4,
    Korean = 5,
    Taiwan = 6,
    ThaiBuddhist = 7,
    UmAlQura = 8,
}

/// <summary>
/// Calendar visual styles.
/// </summary>
public enum CalendarStyle
{
    Modern = 0,
    Classic = 1,
    Minimal = 2,
}

/// <summary>
/// Event arguments for date selection.
/// </summary>
public class ZCalendarEventArgs : EventArgs
{
    public DateTime Date { get; }

    public ZCalendarEventArgs(DateTime date)
    {
        Date = date;
    }
}

/// <summary>
/// Event arguments for range selection.
/// </summary>
public class ZCalendarRangeEventArgs : EventArgs
{
    public DateTime StartDate { get; }
    public DateTime EndDate { get; }

    public ZCalendarRangeEventArgs(DateTime startDate, DateTime endDate)
    {
        StartDate = startDate;
        EndDate = endDate;
    }
}
