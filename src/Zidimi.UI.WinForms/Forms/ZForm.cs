using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;
using Zidimi.Windows.Windowing;
using Timer = System.Windows.Forms.Timer;

namespace Zidimi.UI.WinForms.Forms;

/// <summary>
/// Modern borderless form with DWM integration, Mica/Acrylic backdrop support,
/// per-monitor DPI awareness, snap-to-edge maximize, and smooth caption button animations.
/// </summary>
[ToolboxBitmap(typeof(Form))]
public class ZForm : Form
{
    #region Constants & DPI Scaling

    private const int TITLE_HEIGHT_BASE = 36;
    private const int CAPTION_BUTTON_WIDTH_BASE = 46;
    private const int RESIZE_BORDER_BASE = 6;
    private const int TITLE_ICON_SIZE_BASE = 18;
    private const float TITLE_FONT_SIZE_BASE = 9f;
    private const float GLYPH_PEN_WIDTH_BASE = 1.15f;
    private const int GLYPH_HALF_SIZE_BASE = 5;

    private float _dpiScale = 1f;

    private int ScaledTitleHeight => (int)(TITLE_HEIGHT_BASE * _dpiScale);
    private int ScaledCaptionButtonWidth => (int)(CAPTION_BUTTON_WIDTH_BASE * _dpiScale);
    private int ScaledResizeBorder => Math.Max(4, (int)(RESIZE_BORDER_BASE * _dpiScale));
    private int ScaledTitleIconSize => (int)(TITLE_ICON_SIZE_BASE * _dpiScale);
    private float ScaledGlyphPenWidth => GLYPH_PEN_WIDTH_BASE * _dpiScale;
    private int ScaledGlyphHalfSize => Math.Max(3, (int)(GLYPH_HALF_SIZE_BASE * _dpiScale));
    private float ScaledTitleFontSize => TITLE_FONT_SIZE_BASE * _dpiScale;

    #endregion

    #region Fields

    // Theme colors
    private Color _titleBarColor, _titleTextColor, _borderColor, _accentColor;
    private Icon? _titleIcon;
    private bool _isWindowActive = true;
    private int _radius = 0;
    private bool _resizable = true;

    // Caption button hover animation
    private enum CaptionButton { None, Minimize, Maximize, Close }
    private CaptionButton _hotButton = CaptionButton.None;
    private CaptionButton _downButton = CaptionButton.None;
    private float _closeHover = 0f, _maxHover = 0f, _minHover = 0f;
    private readonly Timer _hoverTimer;

    // Cached GDI resources
    private Font? _cachedTitleFont;
    private SolidBrush? _cachedTitleBarBrush;
    private Pen? _cachedBorderPen;
    private Pen? _cachedAccentPen;

    // Drag-move tracking (snap-to-edge)
    private bool _formMoveMouseDown;
    private Point _formMoveStartLocation;
    private Point _formMoveMouseOffset;

    // Window state tracking (fixes restore drift)
    private FormWindowState _previousWindowState = FormWindowState.Normal;
    private Size _normalSize = Size.Empty;
    private Point _normalLocation = Point.Empty;
    private bool _restoringFromMaximized;

    // DWM / Composition
    private bool _dwmEnabled;
    private int _dwmOldMargin = -1;
    private bool _useNativeFrame;
    private bool _useMica = false;
    private bool _useAcrylic = false;
    private bool _useRoundedCorners = false;
    private WindowAccentState _accentState = WindowAccentState.AcrylicBlurBehind;
    private int _accentFlags = 0;
    private int _accentGradient = 0;

    // Theme subscription
    private bool _themeSubscribed;
    private EventHandler<ThemeChangedEventArgs>? _themeHandler;

    #endregion

    #region Properties

    [Category("Appearance"), DefaultValue(36)]
    public int TitleBarHeight { get; set; } = 36;

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowTitleBar { get; set; } = true;

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowMinimizeButton { get; set; } = true;

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowMaximizeButton { get; set; } = true;

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowCloseButton { get; set; } = true;

    [Category("Behavior"), DefaultValue(true)]
    public bool Resizable { get => _resizable; set { _resizable = value; } }

    [Category("Appearance"), DefaultValue(0)]
    public int Radius { get => _radius; set { _radius = Math.Max(0, value); UpdateRegion(); Invalidate(); } }

    [Category("Appearance"), Description("Title bar background color.")]
    public Color TitleBarColor { get => _titleBarColor; set { _titleBarColor = value; RebuildCachedResources(); InvalidateTitleBar(); } }

    [Category("Appearance"), Description("Title text color.")]
    public Color TitleTextColor { get => _titleTextColor; set { _titleTextColor = value; InvalidateTitleBar(); } }

    [Category("Appearance"), Description("Window border color.")]
    public Color BorderColor { get => _borderColor; set { _borderColor = value; RebuildCachedResources(); Invalidate(); } }

    [Category("Appearance"), Description("Accent color (top line when active).")]
    public Color AccentColor { get => _accentColor; set { _accentColor = value; RebuildCachedResources(); InvalidateTitleBar(); } }

    [Category("Appearance"), Description("Icon in title bar.")]
    public Icon? TitleIcon { get => _titleIcon; set { _titleIcon = value; InvalidateTitleBar(); } }

    [Category("Appearance"), Description("Use native OS frame (enables DWM caption colors).")]
    public bool UseNativeFrame { get => _useNativeFrame; set { _useNativeFrame = value; Invalidate(); } }

    [Category("Appearance"), Description("Enable Mica backdrop (Win11 22H2+).")]
    public bool UseMica { get => _useMica; set { _useMica = value; if (IsHandleCreated && value) WindowCompositionApi.SetBackdrop(Handle, WindowBackdropType.MainWindow); } }

    [Category("Appearance"), Description("Enable Acrylic blur behind window.")]
    public bool UseAcrylic { get => _useAcrylic; set { _useAcrylic = value; if (IsHandleCreated && value) WindowCompositionApi.SetBackdrop(Handle, WindowBackdropType.TabbedWindow); } }

    [Category("Appearance"), Description("Use system rounded corners (Win11).")]
    public bool UseRoundedCorners { get => _useRoundedCorners; set { _useRoundedCorners = value; if (IsHandleCreated && value) WindowCompositionApi.SetCornerPreference(Handle, WindowCornerPreference.Round); } }

    [Category("Appearance"), Description("Acrylic/Blur accent state.")]
    public WindowAccentState AccentState { get => _accentState; set { _accentState = value; if (IsHandleCreated) WindowAccentApi.SetAccent(Handle, _accentState, (uint)_accentFlags, (uint)_accentGradient); } }

    [Category("Appearance"), Description("Acrylic gradient color (ARGB).")]
    public int AccentGradient { get => _accentGradient; set { _accentGradient = value; if (IsHandleCreated) WindowAccentApi.SetAccent(Handle, _accentState, (uint)_accentFlags, (uint)_accentGradient); } }

    /// <summary>Raised when window state changes.</summary>
    public event EventHandler<WindowStateChangedEventArgs>? WindowStateChanged;

    public override Rectangle DisplayRectangle
    {
        get
        {
            var cr = ClientRectangle;
            bool maximized = WindowState == FormWindowState.Maximized;
            int b = maximized ? 0 : 1;
            return new Rectangle(cr.X + b, cr.Y + ScaledTitleHeight, Math.Max(0, cr.Width - b * 2), Math.Max(0, cr.Height - ScaledTitleHeight - b));
        }
    }

    #endregion

    #region Constructor

    public ZForm()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        UpdateStyles();

        ApplyThemeColors();
        BackColor = ZidimiStyle.FormBackground;

        _dwmEnabled = WindowCompositionApi.IsCompositionEnabled();

        _hoverTimer = new Timer { Interval = 16 };
        _hoverTimer.Tick += HoverTimer_Tick;

        _themeHandler = OnGlobalThemeChanged;
        ZidimiStyle.ThemeChanged += _themeHandler;
        _themeSubscribed = true;

        RebuildCachedResources();
    }

    #endregion

    #region Theme Integration

    private void ApplyThemeColors()
    {
        _titleBarColor = ZidimiStyle.FormTitleBar;
        _titleTextColor = ZidimiStyle.FormTitleText;
        _borderColor = ZidimiStyle.FormBorder;
        _accentColor = ZidimiStyle.FormAccent;
    }

    private void OnGlobalThemeChanged(object? sender, ThemeChangedEventArgs e)
    {
        if (InvokeRequired)
        {
            try { BeginInvoke(new Action(() => OnGlobalThemeChanged(sender, e))); }
            catch { }
            return;
        }

        ApplyThemeColors();
        BackColor = ZidimiStyle.FormBackground;
        RebuildCachedResources();
        Invalidate();
    }

    #endregion

    #region Hover Animation

    private void HoverTimer_Tick(object? sender, EventArgs e)
    {
        const float speed = 0.18f;
        bool changed = false;
        changed |= StepValue(ref _closeHover, _hotButton == CaptionButton.Close ? 1f : 0f, speed);
        changed |= StepValue(ref _maxHover, _hotButton == CaptionButton.Maximize ? 1f : 0f, speed);
        changed |= StepValue(ref _minHover, _hotButton == CaptionButton.Minimize ? 1f : 0f, speed);

        if (changed) InvalidateTitleBar();
        else _hoverTimer.Stop();
    }

    private static bool StepValue(ref float current, float target, float speed)
    {
        float diff = target - current;
        if (Math.Abs(diff) < 0.02f) { if (current != target) { current = target; return true; } return false; }
        current += diff * speed;
        current = Net48Polyfills.Clamp(current, 0f, 1f);
        return true;
    }

    private void InvalidateTitleBar()
    {
        int btnWidth = ScaledCaptionButtonWidth;
        Invalidate(new Rectangle(Width - btnWidth * 3 - 2, 0, btnWidth * 3 + 4, ScaledTitleHeight + 2));
    }

    #endregion

    #region CreateParams

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            if (!_dwmEnabled) cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
            cp.Style |= 0x00020000; // WS_MINIMIZEBOX
            return cp;
        }
    }

    #endregion

    #region DPI Awareness

    private void DetectDpi()
    {
        try
        {
            using var g = CreateGraphics();
            _dpiScale = g.DpiX / 96f;
        }
        catch { _dpiScale = 1f; }
    }

    #endregion

    #region Lifecycle

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DetectDpi();
        RebuildCachedResources();

        if (_useMica) WindowCompositionApi.SetBackdrop(Handle, WindowBackdropType.MainWindow);
        if (_useAcrylic) WindowCompositionApi.SetBackdrop(Handle, WindowBackdropType.TabbedWindow);
        if (_useRoundedCorners) WindowCompositionApi.SetCornerPreference(Handle, WindowCornerPreference.Round);
        if (_useNativeFrame) ApplyDwmCaptionColors();
        ApplyDwmShadow();
        UpdateRegion();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_themeSubscribed && _themeHandler != null)
            {
                ZidimiStyle.ThemeChanged -= _themeHandler;
                _themeSubscribed = false;
            }
            _hoverTimer.Stop(); _hoverTimer.Dispose();
            _cachedTitleFont?.Dispose();
            _cachedTitleBarBrush?.Dispose();
            _cachedBorderPen?.Dispose();
            _cachedAccentPen?.Dispose();
        }
        base.Dispose(disposing);
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        if (!_isWindowActive) { _isWindowActive = true; Invalidate(); }
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        if (_isWindowActive) { _isWindowActive = false; Invalidate(); }
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);

        if (WindowState == FormWindowState.Normal)
        {
            if (_previousWindowState == FormWindowState.Maximized)
            {
                if (!_normalSize.IsEmpty && !_restoringFromMaximized)
                {
                    _restoringFromMaximized = true;
                    if (!_normalLocation.IsEmpty) Location = _normalLocation;
                    Size = _normalSize;
                    _restoringFromMaximized = false;
                }
                _previousWindowState = FormWindowState.Normal;
            }
            else if (!_restoringFromMaximized)
            {
                _normalSize = Size;
                _normalLocation = Location;
            }
        }
        else if (WindowState == FormWindowState.Maximized)
        {
            _previousWindowState = FormWindowState.Maximized;
        }

        UpdateRegion();
    }

    #endregion

    #region Cached GDI Resources

    private void RebuildCachedResources()
    {
        _cachedTitleFont?.Dispose();
        _cachedTitleBarBrush?.Dispose();
        _cachedBorderPen?.Dispose();
        _cachedAccentPen?.Dispose();

        _cachedTitleFont = new Font("Segoe UI", ScaledTitleFontSize, FontStyle.Regular, GraphicsUnit.Point);
        _cachedTitleBarBrush = new SolidBrush(_titleBarColor);
        _cachedBorderPen = new Pen(_borderColor);
        _cachedAccentPen = new Pen(_accentColor, 1f);
    }

    #endregion

    #region DWM / Composition

    private void ApplyDwmCaptionColors()
    {
        try
        {
            int caption = _titleBarColor.ToArgb();
            WindowCompositionApi.SetAttribute(Handle, WindowAttribute.CaptionColor, caption);
            int text = _titleTextColor.ToArgb();
            WindowCompositionApi.SetAttribute(Handle, WindowAttribute.TextColor, text);
        }
        catch { }
    }

    private void ApplyDwmShadow()
    {
        if (!_dwmEnabled || !IsHandleCreated) return;
        int margin = (WindowState == FormWindowState.Normal) ? 1 : 0;
        if (_dwmOldMargin == margin) return;
        _dwmOldMargin = margin;

        try
        {
            int v = 2;
            WindowCompositionApi.SetAttribute(Handle, (WindowAttribute)2, v);
            var margins = new WindowMargins { Left = 0, Right = 0, Top = margin, Bottom = 0 };
            WindowCompositionApi.ExtendFrame(Handle, margins);
        }
        catch { }
    }

    private void UpdateRegion()
    {
        if (DesignMode) return;
        if (Region != null) { Region.Dispose(); Region = null; }
        if (WindowState == FormWindowState.Maximized || _radius <= 0) return;

        var rect = ClientRectangle;
        if (rect.Width <= 0 || rect.Height <= 0) return;

        int r = (int)(_radius * _dpiScale);
        using var path = DrawHelper.CreateRoundedPath(rect, new CornerRadius(r));
        Region = new Region(path);
    }

    #endregion

    #region Painting

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        DrawHelper.ApplyQualityGraphics(g);
        g.Clear(BackColor);

        bool maximized = WindowState == FormWindowState.Maximized;
        int inset = maximized ? 0 : 1;

        // Border
        if (!maximized)
        {
            using var borderPen = new Pen(_isWindowActive ? _borderColor : Darken(_borderColor, 0.3f));
            g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
        }

        if (ShowTitleBar && !maximized)
        {
            // Title bar background
            var captionColor = _isWindowActive ? _titleBarColor : Darken(_titleBarColor, 0.25f);
            using (var brush = new SolidBrush(captionColor))
                g.FillRectangle(brush, inset, inset, Width - inset * 2, ScaledTitleHeight - inset);

            // Accent line
            if (_isWindowActive && _cachedAccentPen != null)
                g.DrawLine(_cachedAccentPen, inset, inset, Width - 1 - inset, inset);

            // Separator
            using (var sepPen = new Pen(Color.FromArgb(_isWindowActive ? 40 : 25, 255, 255, 255)))
                g.DrawLine(sepPen, inset, ScaledTitleHeight, Width - 1 - inset, ScaledTitleHeight);

            // Icon
            int contentLeft = (int)(10 * _dpiScale);
            int iconSize = ScaledTitleIconSize;
            if (_titleIcon != null)
            {
                int iconY = (ScaledTitleHeight - iconSize) / 2;
                g.DrawIcon(_titleIcon, new Rectangle(contentLeft, iconY, iconSize, iconSize));
                contentLeft += iconSize + (int)(8 * _dpiScale);
            }

            // Title text
            int btnWidth = ScaledCaptionButtonWidth;
            int btnCount = (ShowCloseButton ? 1 : 0) + (ShowMaximizeButton ? 1 : 0) + (ShowMinimizeButton ? 1 : 0);
            int titleRight = Width - btnWidth * btnCount - (int)(8 * _dpiScale);
            var titleRect = new Rectangle(contentLeft, inset, Math.Max(0, titleRight - contentLeft), ScaledTitleHeight - inset);
            var textColor = _isWindowActive ? _titleTextColor : Color.FromArgb(130, _titleTextColor);
            if (_cachedTitleFont != null)
            {
                TextRenderer.DrawText(g, Text, _cachedTitleFont, titleRect, textColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            }

            // Caption buttons
            DrawCaptionButtons(g);
        }
    }

    private static Color Darken(Color color, float factor)
    {
        int r = (int)(color.R * (1 - factor));
        int g = (int)(color.G * (1 - factor));
        int b = (int)(color.B * (1 - factor));
        return Color.FromArgb(color.A, Math.Max(0, r), Math.Max(0, g), Math.Max(0, b));
    }

    private void DrawCaptionButtons(Graphics g)
    {
        bool maximized = WindowState == FormWindowState.Maximized;
        int topY = maximized ? 0 : 1;
        int rightEdge = maximized ? Width : Width - 1;
        int btnWidth = ScaledCaptionButtonWidth;
        int x = rightEdge;

        // Close
        x -= btnWidth;
        DrawButton(g, new Rectangle(x, topY, btnWidth, ScaledTitleHeight - topY), CaptionButton.Close, _closeHover);

        // Maximize
        if (ShowMaximizeButton)
        {
            x -= btnWidth;
            DrawButton(g, new Rectangle(x, topY, btnWidth, ScaledTitleHeight - topY), CaptionButton.Maximize, _maxHover);
        }

        // Minimize
        if (ShowMinimizeButton)
        {
            x -= btnWidth;
            DrawButton(g, new Rectangle(x, topY, btnWidth, ScaledTitleHeight - topY), CaptionButton.Minimize, _minHover);
        }
    }

    private void DrawButton(Graphics g, Rectangle rect, CaptionButton btn, float hoverProgress)
    {
        bool isDown = _downButton == btn;

        // Background
        if (hoverProgress > 0f || isDown)
        {
            Color bgColor;
            if (btn == CaptionButton.Close)
            {
                int alpha = isDown ? 255 : (int)(hoverProgress * 255);
                bgColor = Color.FromArgb(alpha, isDown ? Color.FromArgb(196, 43, 28) : ZidimiStyle.FormCloseButtonHover);
            }
            else
            {
                int alpha = isDown ? 60 : (int)(hoverProgress * ZidimiStyle.FormCaptionButtonHover.A);
                bgColor = Color.FromArgb(alpha, ZidimiStyle.FormCaptionButtonHover.R, ZidimiStyle.FormCaptionButtonHover.G, ZidimiStyle.FormCaptionButtonHover.B);
            }
            using (var b = new SolidBrush(bgColor)) g.FillRectangle(b, rect);
        }

        // Glyph
        Color glyphColor = (btn == CaptionButton.Close && (hoverProgress > 0.4f || isDown)) ? Color.White
            : (_isWindowActive ? _titleTextColor : Color.FromArgb(130, _titleTextColor));

        int cx = rect.X + rect.Width / 2;
        int cy = rect.Y + rect.Height / 2;
        int gs = ScaledGlyphHalfSize;
        float pw = ScaledGlyphPenWidth;

        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var p = new Pen(glyphColor, pw))
        {
            switch (btn)
            {
                case CaptionButton.Close:
                    p.StartCap = p.EndCap = LineCap.Round;
                    g.DrawLine(p, cx - gs, cy - gs, cx + gs, cy + gs);
                    g.DrawLine(p, cx + gs, cy - gs, cx - gs, cy + gs);
                    break;
                case CaptionButton.Maximize:
                    p.StartCap = p.EndCap = LineCap.Square;
                    if (WindowState == FormWindowState.Maximized)
                    {
                        int s = (int)(4 * _dpiScale), off = (int)(2 * _dpiScale);
                        g.DrawRectangle(p, cx - s, cy - s + off, s * 2 - off, s * 2 - off);
                        g.DrawLine(p, cx - s + off, cy - s, cx + s, cy - s);
                        g.DrawLine(p, cx + s, cy - s, cx + s, cy + s - off);
                        g.DrawLine(p, cx - s + off, cy - s, cx - s + off, cy - s + 1);
                    }
                    else g.DrawRectangle(p, cx - gs, cy - gs, gs * 2, gs * 2);
                    break;
                case CaptionButton.Minimize:
                    p.StartCap = p.EndCap = LineCap.Flat;
                    g.DrawLine(p, cx - gs, cy, cx + gs, cy);
                    break;
            }
        }
        g.SmoothingMode = SmoothingMode.None;
    }

    #endregion

    #region Mouse Handling

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        bool maximized = WindowState == FormWindowState.Maximized;

        // Drag-move
        if (_formMoveMouseDown && !MousePosition.Equals(_formMoveMouseOffset))
        {
            if (WindowState == FormWindowState.Maximized &&
                (Math.Abs(MousePosition.X - _formMoveMouseOffset.X) >= 6 || Math.Abs(MousePosition.Y - _formMoveMouseOffset.Y) >= 6))
            {
                int prevWidth = Width;
                WindowState = FormWindowState.Normal;
                float ratio = 1 - (float)Width / prevWidth;
                _formMoveMouseOffset.X -= (int)((_formMoveMouseOffset.X - _formMoveStartLocation.X) * ratio);
            }

            int offsetX = _formMoveMouseOffset.X - MousePosition.X;
            int offsetY = _formMoveMouseOffset.Y - MousePosition.Y;
            Location = new Point(_formMoveStartLocation.X - offsetX, _formMoveStartLocation.Y - offsetY);
            return;
        }

        // Caption button hover
        if (ShowTitleBar && !maximized)
        {
            var btn = HitTestCaptionButton(e.Location);
            if (btn != _hotButton)
            {
                _hotButton = btn;
                if (!_hoverTimer.Enabled) _hoverTimer.Start();
                InvalidateTitleBar();
            }
        }

        // Resize cursor
        if (!maximized && _resizable)
        {
            var ht = GetResizeHitTest(e.Location);
            Cursor = GetCursorForHitTest(ht);
        }
        else Cursor = Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hotButton != CaptionButton.None)
        {
            _hotButton = CaptionButton.None;
            if (!_hoverTimer.Enabled) _hoverTimer.Start();
            InvalidateTitleBar();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;

        var btn = HitTestCaptionButton(e.Location);
        if (btn != CaptionButton.None)
        {
            _downButton = btn;
            InvalidateTitleBar();
            return;
        }

        // Double-click maximize
        if (e.Clicks == 2 && e.Y <= ScaledTitleHeight && MaximizeBox) { ToggleMaximize(); return; }

        // Drag move
        if (e.Y <= ScaledTitleHeight)
        {
            _formMoveMouseDown = true;
            _formMoveStartLocation = Location;
            _formMoveMouseOffset = MousePosition;
            Capture = true;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        if (_formMoveMouseDown)
        {
            _formMoveMouseDown = false;
            Capture = false;

            var screen = Screen.FromPoint(MousePosition);
            if (MousePosition.Y == screen.WorkingArea.Top && MaximizeBox && WindowState == FormWindowState.Normal) ToggleMaximize();
            if (Top < screen.WorkingArea.Top) Top = screen.WorkingArea.Top;
            if (Top > screen.WorkingArea.Bottom - ScaledTitleHeight) Top = screen.WorkingArea.Bottom - ScaledTitleHeight;
        }

        if (_downButton != CaptionButton.None)
        {
            var clicked = _downButton;
            _downButton = CaptionButton.None;
            _hotButton = HitTestCaptionButton(e.Location);
            InvalidateTitleBar();
            if (clicked == _hotButton) HandleCaptionClick(clicked);
        }
    }

    private void ToggleMaximize()
    {
        var prev = WindowState;
        if (WindowState == FormWindowState.Maximized) WindowState = FormWindowState.Normal;
        else
        {
            var screen = Screen.FromPoint(Location);
            MaximizedBounds = screen.Primary && !IsFullScreen ? screen.WorkingArea : new Rectangle(0, 0, 0, 0);
            WindowState = FormWindowState.Maximized;
        }
        UpdateRegion(); ApplyDwmShadow(); FireWindowStateChanged(prev); Invalidate();
    }

    private void HandleCaptionClick(CaptionButton btn)
    {
        switch (btn)
        {
            case CaptionButton.Close: Close(); break;
            case CaptionButton.Minimize: { var prev = WindowState; WindowState = FormWindowState.Minimized; FireWindowStateChanged(prev); } break;
            case CaptionButton.Maximize: ToggleMaximize(); break;
        }
    }

    private void FireWindowStateChanged(FormWindowState prev)
    {
        if (prev != WindowState)
        {
            _previousWindowState = prev;
            WindowStateChanged?.Invoke(this, new WindowStateChangedEventArgs(prev, WindowState));
        }
    }

    #endregion

    #region Hit Testing

    private CaptionButton HitTestCaptionButton(Point p)
    {
        if (p.Y > ScaledTitleHeight) return CaptionButton.None;
        bool maximized = WindowState == FormWindowState.Maximized;
        int rightEdge = maximized ? Width : Width - 1;
        int btnWidth = ScaledCaptionButtonWidth;
        int x = rightEdge;

        var closeRect = new Rectangle(x - btnWidth, maximized ? 0 : 1, btnWidth, ScaledTitleHeight);
        if (closeRect.Contains(p)) return CaptionButton.Close;

        x -= btnWidth;
        if (ShowMaximizeButton)
        {
            var maxRect = new Rectangle(x - btnWidth, maximized ? 0 : 1, btnWidth, ScaledTitleHeight);
            if (maxRect.Contains(p)) return CaptionButton.Maximize;
            x -= btnWidth;
        }

        if (ShowMinimizeButton)
        {
            var minRect = new Rectangle(x - btnWidth, maximized ? 0 : 1, btnWidth, ScaledTitleHeight);
            if (minRect.Contains(p)) return CaptionButton.Minimize;
        }
        return CaptionButton.None;
    }

    private int GetResizeHitTest(Point p)
    {
        if (WindowState == FormWindowState.Maximized || !_resizable) return 0;
        int rb = ScaledResizeBorder;
        bool left = p.X <= rb, right = p.X >= Width - rb;
        bool top = p.Y <= rb, bottom = p.Y >= Height - rb;

        if (top && left) return 13;      // HTTOPLEFT
        if (top && right) return 14;     // HTTOPRIGHT
        if (bottom && left) return 16;   // HTBOTTOMLEFT
        if (bottom && right) return 17;  // HTBOTTOMRIGHT
        if (top) return 12;              // HTTOP
        if (bottom) return 15;           // HTBOTTOM
        if (left) return 10;             // HTLEFT
        if (right) return 11;            // HTRIGHT
        return 0;
    }

    private static Cursor GetCursorForHitTest(int ht)
    {
        return ht switch
        {
            12 or 15 => Cursors.SizeNS,
            10 or 11 => Cursors.SizeWE,
            13 or 17 => Cursors.SizeNWSE,
            14 or 16 => Cursors.SizeNESW,
            _ => Cursors.Default
        };
    }

    #endregion

    #region WndProc

    protected override void WndProc(ref Message m)
    {
        const int WM_NCHITTEST = 0x0084;
        const int WM_NCCALCSIZE = 0x0083;
        const int WM_GETMINMAXINFO = 0x0024;
        const int WM_NCACTIVATE = 0x0086;
        const int WM_WINDOWPOSCHANGED = 0x0047;
        const int WM_DPICHANGED = 0x02E0;
        const int WM_ERASEBKGND = 0x0014;

        // Suppress background erase
        if (m.Msg == WM_ERASEBKGND) { m.Result = IntPtr.Zero; return; }

        // NCACTIVATE - let DWM handle
        if (m.Msg == WM_NCACTIVATE)
        {
            if (_dwmEnabled) ApplyDwmShadow();
            m.Result = new IntPtr(1);
            return;
        }

        // NCCALCSIZE - client area = full window
        if (m.Msg == WM_NCCALCSIZE && m.WParam != IntPtr.Zero)
        {
            if (WindowState == FormWindowState.Maximized)
            {
                var rect = (NativeRect)Marshal.PtrToStructure(m.LParam, typeof(NativeRect));
                var monitor = User32.MonitorFromWindow(Handle, 2);
                if (monitor != IntPtr.Zero)
                {
                    var mi = NativeMonitorInfo.Create();
                    if (User32.GetMonitorInfo(monitor, ref mi))
                    {
                        rect.Left = mi.WorkArea.Left;
                        rect.Top = mi.WorkArea.Top;
                        rect.Right = mi.WorkArea.Right;
                        rect.Bottom = mi.WorkArea.Bottom;
                    }
                }
                Marshal.StructureToPtr(rect, m.LParam, false);
            }
            m.Result = IntPtr.Zero;
            return;
        }

        // MINMAXINFO
        if (m.Msg == WM_GETMINMAXINFO)
        {
            var minmax = (MINMAXINFO)Marshal.PtrToStructure(m.LParam, typeof(MINMAXINFO));
            var monitor = User32.MonitorFromWindow(Handle, 2);
            if (monitor != IntPtr.Zero)
            {
                var mi = NativeMonitorInfo.Create();
                if (User32.GetMonitorInfo(monitor, ref mi))
                {
                    var work = mi.WorkArea;
                    var mon = mi.Monitor;
                    if (IsFullScreen)
                    {
                        minmax.MaxPosition.X = Math.Abs(mon.Left);
                        minmax.MaxPosition.Y = Math.Abs(mon.Top);
                        minmax.MaxSize.X = Math.Abs(mon.Right - mon.Left);
                        minmax.MaxSize.Y = Math.Abs(mon.Bottom - mon.Top);
                    }
                    else
                    {
                        minmax.MaxPosition.X = Math.Abs(work.Left - mon.Left);
                        minmax.MaxPosition.Y = Math.Abs(work.Top - mon.Top);
                        minmax.MaxSize.X = Math.Abs(work.Right - work.Left);
                        minmax.MaxSize.Y = Math.Abs(work.Bottom - work.Top);
                    }
                }
            }
            if (MinimumSize.Width > 0 || MinimumSize.Height > 0) minmax.MinTrackSize = new NativePoint { X = MinimumSize.Width, Y = MinimumSize.Height };
            if (!MaximumSize.IsEmpty) minmax.MaxTrackSize = new NativePoint { X = MaximumSize.Width, Y = MaximumSize.Height };
            Marshal.StructureToPtr(minmax, m.LParam, false);
            m.Result = IntPtr.Zero;
            return;
        }

        // WINDOWPOSCHANGED
        if (m.Msg == WM_WINDOWPOSCHANGED)
        {
            base.WndProc(ref m);
            UpdateBounds();
            ApplyDwmShadow();
            return;
        }

        // DPICHANGED
        if (m.Msg == WM_DPICHANGED)
        {
            int dpiX = (int)(m.WParam.ToInt64() & 0xFFFF);
            _dpiScale = dpiX / 96f;
            RebuildCachedResources();
            Invalidate();
        }

        // NCHITTEST
        if (m.Msg == WM_NCHITTEST)
        {
            var mouse = PointToClient(new Point((int)m.LParam));

            if (WindowState != FormWindowState.Maximized && _resizable)
            {
                int ht = GetResizeHitTest(mouse);
                if (ht != 0) { m.Result = new IntPtr(ht); return; }
            }

            if (ShowTitleBar && mouse.Y <= ScaledTitleHeight)
            {
                if (HitTestCaptionButton(mouse) == CaptionButton.None) { m.Result = new IntPtr(2); return; } // HTCAPTION
                else { m.Result = new IntPtr(1); return; } // HTCLIENT
            }
        }

        base.WndProc(ref m);
    }

    private bool IsMaximized => IsHandleCreated && ((int)User32.GetWindowLong(Handle, User32.GetWindowLongFlags.GWL_STYLE) & (int)User32.WindowStyles.WS_MAXIMIZE) != 0;
    private bool IsFullScreen => false; // placeholder

    private void UpdateBounds() { }

    #endregion
}

/// <summary>
/// Event args for window state changes.
/// </summary>
public sealed class WindowStateChangedEventArgs(FormWindowState previous, FormWindowState current) : EventArgs
{
    public FormWindowState PreviousState { get; } = previous;
    public FormWindowState CurrentState { get; } = current;
}

// Native structs for WndProc (from Zidimi.Windows.Interop)
[StructLayout(LayoutKind.Sequential)]
internal struct NativeRect
{
    internal int Left;
    internal int Top;
    internal int Right;
    internal int Bottom;
    internal int Width => Right - Left;
    internal int Height => Bottom - Top;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeMonitorInfo
{
    internal uint Size;
    internal NativeRect Monitor;
    internal NativeRect WorkArea;
    internal uint Flags;

    internal static NativeMonitorInfo Create() => new() { Size = (uint)Marshal.SizeOf<NativeMonitorInfo>() };
}

[StructLayout(LayoutKind.Sequential)]
internal struct MINMAXINFO
{
    internal NativePoint Reserved;
    internal NativePoint MaxSize;
    internal NativePoint MaxPosition;
    internal NativePoint MinTrackSize;
    internal NativePoint MaxTrackSize;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativePoint
{
    internal int X;
    internal int Y;
}

internal static class User32
{
    internal const uint MONITOR_DEFAULTTONEAREST = 0x00000002;

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetMonitorInfo(IntPtr hMonitor, ref NativeMonitorInfo lpmi);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern int GetWindowLong(IntPtr hWnd, GetWindowLongFlags nIndex);

    [Flags]
    internal enum GetWindowLongFlags : int
    {
        GWL_STYLE = -16,
        GWL_EXSTYLE = -20,
    }

    [Flags]
    internal enum WindowStyles : uint
    {
        WS_MAXIMIZE = 0x01000000,
    }
}