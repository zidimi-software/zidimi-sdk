using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;
using WinFormsTimer = System.Windows.Forms.Timer;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Toast;

/// <summary>
/// Toast notification manager and individual toast control with queue,
/// animations, actions, and theme-aware styling.
/// </summary>
[ToolboxItem(false)]
[DesignerCategory("Code")]
public class ZToast : ZControl
{
    #region Static Manager

    private static readonly Queue<ZToast> _toastQueue = new();
    private static readonly List<ZToast> _activeToasts = new();
    private static readonly object _queueLock = new();
    private static ToastPosition _defaultPosition = ToastPosition.TopRight;
    private static int _maxVisibleToasts = 5;
    private static int _defaultDuration = 5000;

    /// <summary>
    /// Shows a toast notification.
    /// </summary>
    public static ZToast Show(string message, ToastType type = ToastType.Info, 
        int duration = -1, Action? action = null, string actionText = "")
    {
        var toast = new ZToast
        {
            Message = message,
            Type = type,
            Duration = duration > 0 ? duration : _defaultDuration,
            ActionCallback = action,
            ActionText = actionText
        };
        toast.Show();
        return toast;
    }

    /// <summary>
    /// Shows a toast with custom options.
    /// </summary>
    public static ZToast Show(ToastOptions options)
    {
        var toast = new ZToast
        {
            Message = options.Message,
            Type = options.Type,
            Title = options.Title,
            Duration = options.Duration > 0 ? options.Duration : _defaultDuration,
            ActionCallback = options.Action,
            ActionText = options.ActionText ?? "",
            ShowIcon = options.ShowIcon,
            ShowCloseButton = options.ShowCloseButton,
            Position = options.Position
        };
        toast.Show();
        return toast;
    }

    /// <summary>
    /// Gets or sets the default position for toasts.
    /// </summary>
    public static ToastPosition DefaultPosition
    {
        get => _defaultPosition;
        set => _defaultPosition = value;
    }

    /// <summary>
    /// Gets or sets the maximum number of visible toasts.
    /// </summary>
    public static int MaxVisibleToasts
    {
        get => _maxVisibleToasts;
        set => _maxVisibleToasts = Math.Max(1, value);
    }

    /// <summary>
    /// Gets or sets the default duration in milliseconds.
    /// </summary>
    public static int DefaultDuration
    {
        get => _defaultDuration;
        set => _defaultDuration = Math.Max(1000, value);
    }

    /// <summary>
    /// Closes all active toasts.
    /// </summary>
    public static void CloseAll()
    {
        lock (_queueLock)
        {
            foreach (var toast in _activeToasts)
                toast.Close();
            _toastQueue.Clear();
        }
    }

    #endregion

    #region Fields

    private string _title = "";
    private string _message = "";
    private ToastType _type = ToastType.Info;
    private int _duration = 5000;
    private bool _showIcon = true;
    private bool _showCloseButton = true;
    private ToastPosition _position = ToastPosition.TopRight;
    private Action? _actionCallback = null;
    private string _actionText = "";
    private int _maxWidth = 350;
    private int _padding = 16;
    private int _spacing = 12;

    // Custom color tracking
    private bool _customColors = false;

    // Colors per state
    private Color _backNormal;
    private Color _borderColor;
    private Color _titleColor, _messageColor;
    private Color _iconColor;
    private Color _actionColor, _actionHoverColor;
    private Color _closeColor, _closeHoverColor;

    // Animation
    private float _showProgress = 0f;
    private float _hideProgress = 0f;
    private bool _isClosing = false;
    private WinFormsTimer? _durationTimer;
    private Form? _hostForm;

    // DPI
    private float _dpiScale = 1f;

    #endregion

    #region Events

    [Category("Action")] public event EventHandler? Closed;
    [Category("Action")] public event EventHandler? ActionClicked;

    #endregion

    #region Properties

    [Category("Appearance"), DefaultValue("")]
    public string Title
    {
        get => _title;
        set { _title = value ?? ""; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue("")]
    public string Message
    {
        get => _message;
        set { _message = value ?? ""; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(ToastType.Info)]
    public ToastType Type
    {
        get => _type;
        set { if (_type == value) return; _type = value; RefreshPalette(); Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(5000)]
    public int Duration
    {
        get => _duration;
        set { _duration = Math.Max(1000, value); }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowIcon
    {
        get => _showIcon;
        set { _showIcon = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowCloseButton
    {
        get => _showCloseButton;
        set { _showCloseButton = value; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(ToastPosition.TopRight)]
    public ToastPosition Position
    {
        get => _position;
        set { _position = value; }
    }

    [Category("Behavior"), DefaultValue(null)]
    [Description("Callback invoked when the action button is clicked.")]
    public Action? ActionCallback
    {
        get => _actionCallback;
        set { _actionCallback = value; Invalidate(); }
    }

    [Category("Behavior"), DefaultValue("")]
    [Description("Text displayed on the action button.")]
    public string ActionText
    {
        get => _actionText;
        set { _actionText = value ?? ""; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(350)]
    public int MaxWidth
    {
        get => _maxWidth;
        set { _maxWidth = Math.Max(200, value); }
    }

    [Category("Layout"), DefaultValue(16)]
    public int Padding
    {
        get => _padding;
        set { _padding = Math.Max(8, value); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(12)]
    public int Spacing
    {
        get => _spacing;
        set { _spacing = Math.Max(0, value); Invalidate(); }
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
    [Category("Colors")] public Color BorderColor { get => _borderColor; set { _borderColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TitleColor { get => _titleColor; set { _titleColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color MessageColor { get => _messageColor; set { _messageColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color IconColor { get => _iconColor; set { _iconColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ActionColor { get => _actionColor; set { _actionColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ActionHoverColor { get => _actionHoverColor; set { _actionHoverColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color CloseColor { get => _closeColor; set { _closeColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color CloseHoverColor { get => _closeHoverColor; set { _closeHoverColor = value; _customColors = true; Invalidate(); } }

    #endregion

    #region Private Constructor

    private ZToast()
    {
        TabStop = false;
        Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        base.Padding = new Padding(0);
        BorderThickness = 1;
        CornerRadius = new CornerRadius(8);

        AnimationManager.Singular = true;
        AnimationManager.Increment = 0.15;
        AnimationManager.AnimationType = AnimationType.EaseOut;
        AnimationManager.AnimationProgress += OnAnimationProgress;

        RefreshPalette();
    }

    #endregion

    #region Public Methods

    public void Show()
    {
        lock (_queueLock)
        {
            // Find or create host form
            _hostForm = FindHostForm();
            if (_hostForm == null) return;

            // Add to queue
            _toastQueue.Enqueue(this);
            ProcessQueue();
        }
    }

    public void Close()
    {
        if (_isClosing) return;
        _isClosing = true;
        _durationTimer?.Stop();
        _durationTimer?.Dispose();
        _durationTimer = null;

        AnimationManager.StartAnimation(AnimationDirection.Out);
    }

    #endregion

    #region Queue Processing

    private static void ProcessQueue()
    {
        lock (_queueLock)
        {
            while (_toastQueue.Count > 0 && _activeToasts.Count < _maxVisibleToasts)
            {
                var toast = _toastQueue.Dequeue();
                _activeToasts.Add(toast);
                toast.ShowInternal();
            }
        }
    }

    private static void OnToastClosed(ZToast toast)
    {
        lock (_queueLock)
        {
            _activeToasts.Remove(toast);
            ProcessQueue();
        }
    }

    private Form? FindHostForm()
    {
        // Try to find the active form
        Form? activeForm = Form.ActiveForm;
        if (activeForm != null) return activeForm;

        // Fallback to any open form
        foreach (Form f in Application.OpenForms)
        {
            if (f.Visible && f.WindowState != FormWindowState.Minimized)
                return f;
        }

        return null;
    }

    private void ShowInternal()
    {
        if (_hostForm == null) return;

        // Calculate size
        CalculateSize();

        // Position toast
        PositionToast();

        // Create overlay form
        var overlay = new Form
        {
            FormBorderStyle = FormBorderStyle.None,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            BackColor = Color.Transparent,
            TopMost = true,
            Size = Size,
            Location = _hostForm.PointToScreen(new Point(Left, Top)),
            TransparencyKey = Color.Transparent
        };

        overlay.Paint += (_, e) =>
        {
            // Don't paint on overlay - we paint on ourselves
        };

        // Add ourselves to overlay
        overlay.Controls.Add(this);
        Dock = DockStyle.Fill;

        // Store reference
        Tag = overlay;

        overlay.Show(_hostForm);
        overlay.BringToFront();

        // Start show animation
        _showProgress = 0f;
        AnimationManager.StartAnimation(AnimationDirection.In);

        // Start duration timer
        if (_duration > 0)
        {
            _durationTimer = new WinFormsTimer { Interval = _duration };
            _durationTimer.Tick += (_, _) =>
            {
                _durationTimer.Stop();
                _durationTimer.Dispose();
                _durationTimer = null;
                Close();
            };
            _durationTimer.Start();
        }
    }

    private void CalculateSize()
    {
        using var g = CreateGraphics();
        int maxContentWidth = _maxWidth - _padding * 2;

        // Measure title
        int titleHeight = 0;
        if (!string.IsNullOrEmpty(_title))
        {
            using var titleFont = new Font(Font.FontFamily, Font.Size, FontStyle.Bold);
            SizeF titleSize = g.MeasureString(_title, titleFont, maxContentWidth);
            titleHeight = (int)Math.Ceiling(titleSize.Height);
        }

        // Measure message
        SizeF msgSize = g.MeasureString(_message, Font, maxContentWidth);
        int msgHeight = (int)Math.Ceiling(msgSize.Height);

        // Action button height
        int actionHeight = 0;
        if (!string.IsNullOrEmpty(_actionText) && _actionCallback != null)
        {
            actionHeight = 32;
        }

        int contentHeight = titleHeight + msgHeight + actionHeight + _spacing * 2;
        int iconWidth = _showIcon ? 24 + _spacing : 0;

        Width = Math.Min(_maxWidth, (int)(iconWidth + maxContentWidth + _padding * 2));
        Height = contentHeight + _padding * 2;
    }

    private void PositionToast()
    {
        if (_hostForm == null) return;

        var screen = Screen.FromControl(_hostForm);
        var workArea = screen.WorkingArea;
        int margin = 20;

        int x, y;

        switch (_position)
        {
            case ToastPosition.TopLeft:
                x = workArea.Left + margin;
                y = workArea.Top + margin + _activeToasts.IndexOf(this) * (Height + 10);
                break;
            case ToastPosition.TopRight:
                x = workArea.Right - Width - margin;
                y = workArea.Top + margin + _activeToasts.IndexOf(this) * (Height + 10);
                break;
            case ToastPosition.BottomLeft:
                x = workArea.Left + margin;
                y = workArea.Bottom - Height - margin - _activeToasts.IndexOf(this) * (Height + 10);
                break;
            case ToastPosition.BottomRight:
                x = workArea.Right - Width - margin;
                y = workArea.Bottom - Height - margin - _activeToasts.IndexOf(this) * (Height + 10);
                break;
            case ToastPosition.TopCenter:
                x = workArea.Left + (workArea.Width - Width) / 2;
                y = workArea.Top + margin + _activeToasts.IndexOf(this) * (Height + 10);
                break;
            case ToastPosition.BottomCenter:
                x = workArea.Left + (workArea.Width - Width) / 2;
                y = workArea.Bottom - Height - margin - _activeToasts.IndexOf(this) * (Height + 10);
                break;
            case ToastPosition.Center:
                x = workArea.Left + (workArea.Width - Width) / 2;
                y = workArea.Top + (workArea.Height - Height) / 2;
                break;
            default:
                x = workArea.Right - Width - margin;
                y = workArea.Top + margin;
                break;
        }

        Left = x;
        Top = y;
    }

    #endregion

    #region Animation

    private void OnAnimationProgress(object? sender, EventArgs e)
    {
        if (!_isClosing)
        {
            _showProgress = (float)AnimationManager.GetProgress();
        }
        else
        {
            _hideProgress = (float)AnimationManager.GetProgress();
            if (_hideProgress >= 1f)
            {
                OnHideComplete();
            }
        }
        Invalidate();
    }

    private void OnHideComplete()
    {
        // Remove from overlay
        if (Tag is Form overlay)
        {
            overlay.Controls.Remove(this);
            overlay.Close();
            overlay.Dispose();
        }

        OnToastClosed(this);
        Closed?.Invoke(this, EventArgs.Empty);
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

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        // Pause timer on hover
        _durationTimer?.Stop();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        // Resume timer
        if (!_isClosing && _duration > 0)
            _durationTimer?.Start();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            // Check action button
            var actionRect = GetActionRect();
            if (actionRect.Contains(e.Location) && _actionCallback != null)
            {
                _actionCallback.Invoke();
                ActionClicked?.Invoke(this, EventArgs.Empty);
                Close();
                return;
            }

            // Check close button
            if (_showCloseButton)
            {
                var closeRect = GetCloseRect();
                if (closeRect.Contains(e.Location))
                {
                    Close();
                    return;
                }
            }
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;

        var (back, border, title, message, icon, action, actionHover, close, closeHover) = GetCurrentColors();

        RectangleF bounds = new RectangleF(0, 0, Width, Height);

        // Apply animation transforms
        float progress = _isClosing ? _hideProgress : _showProgress;
        float slideOffset = (1f - progress) * 50f;
        float alpha = progress;

        // ===== Off-screen bitmap for pixel-perfect rendering =====
        int bmpW = Math.Max(1, (int)Math.Ceiling(bounds.Width));
        int bmpH = Math.Max(1, (int)Math.Ceiling(bounds.Height));
        int bmpX = 0, bmpY = 0;

        using (Bitmap bmp = new Bitmap(bmpW, bmpH, PixelFormat.Format32bppArgb))
        {
            using (Graphics bg = Graphics.FromImage(bmp))
            {
                bg.SmoothingMode = SmoothingMode.AntiAlias;
                bg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                bg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                bg.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                bg.CompositingQuality = CompositingQuality.HighQuality;

                // Apply slide animation
                float slideX = 0, slideY = 0;
                if (_position == ToastPosition.TopLeft || _position == ToastPosition.BottomLeft || _position == ToastPosition.TopCenter || _position == ToastPosition.BottomCenter)
                    slideX = slideOffset;
                else
                    slideX = -slideOffset;

                bg.TranslateTransform(slideX, slideY);

                // Background
                using (var path = DrawHelper.CreateRoundedPath(bounds, _radius))
                {
                    using var brush = new SolidBrush(Color.FromArgb((int)(back.A * alpha), back));
                    bg.FillPath(brush, path);

                    // Border
                    if (BorderThickness > 0)
                    {
                        using var pen = new Pen(Color.FromArgb((int)(border.A * alpha), border), BorderThickness) { Alignment = PenAlignment.Inset };
                        bg.DrawPath(pen, path);
                    }

                    // Shadow
                    DrawHelper.DrawMaterialShadow(bg, bounds, _radius, 3);

                    // Content
                    DrawContent(bg, bounds, title, message, icon, action, actionHover, close, closeHover, alpha);
                }
            }

            DrawHelper.ApplyPixelPerfectCopy(g);
            g.DrawImage(bmp, new Rectangle(bmpX, bmpY, bmpW, bmpH), new Rectangle(0, 0, bmpW, bmpH), GraphicsUnit.Pixel);
        }
    }

    #endregion

    #region Drawing Content

    private void DrawContent(Graphics g, RectangleF bounds,
        Color titleColor, Color messageColor, Color iconColor,
        Color actionColor, Color actionHover, Color closeColor, Color closeHover,
        float alpha)
    {
        RectangleF contentRect = bounds;
        contentRect.Inflate(-_padding, -_padding);

        float x = contentRect.X;
        float y = contentRect.Y;

        // Icon
        if (_showIcon)
        {
            DrawToastIcon(g, new RectangleF(x, y, 24, 24), iconColor);
            x += 24 + _spacing;
        }

        // Text area
        float textWidth = contentRect.Width - (x - contentRect.X) - (_showCloseButton ? 24 + _spacing : 0);

        // Title
        if (!string.IsNullOrEmpty(_title))
        {
            using var titleFont = new Font(Font.FontFamily, Font.Size, FontStyle.Bold);
            using var brush = new SolidBrush(Color.FromArgb((int)(titleColor.A * alpha), titleColor));
            SizeF titleSize = g.MeasureString(_title, titleFont, (int)textWidth);
            g.DrawString(_title, titleFont, brush, new RectangleF(x, y, textWidth, titleSize.Height));
            y += titleSize.Height + 4;
        }

        // Message
        using var msgBrush = new SolidBrush(Color.FromArgb((int)(messageColor.A * alpha), messageColor));
        SizeF msgSize = g.MeasureString(_message, Font, (int)textWidth);
        g.DrawString(_message, Font, msgBrush, new RectangleF(x, y, textWidth, msgSize.Height));
        y += msgSize.Height + _spacing;

        // Action button
        if (!string.IsNullOrEmpty(_actionText) && _actionCallback != null)
        {
            DrawActionButton(g, new RectangleF(x, y, textWidth, 32), actionColor, actionHover, alpha);
            y += 32 + _spacing;
        }

        // Close button
        if (_showCloseButton)
        {
            DrawCloseButton(g, GetCloseRect(), closeColor, closeHover, alpha);
        }
    }

    private void DrawToastIcon(Graphics g, RectangleF rect, Color color)
    {
        using var pen = new Pen(color, 2.5f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        float cx = rect.X + rect.Width / 2f;
        float cy = rect.Y + rect.Height / 2f;
        float r = rect.Width * 0.35f;

        switch (_type)
        {
            case ToastType.Info:
                // Circle with i
                g.DrawEllipse(pen, cx - r, cy - r, r * 2, r * 2);
                g.DrawLine(pen, cx, cy - r * 0.5f, cx, cy + r * 0.2f);
                g.FillEllipse(new SolidBrush(color), cx - 1.5f, cy + r * 0.4f, 3, 3);
                break;
            case ToastType.Success:
                // Check circle
                g.DrawEllipse(pen, cx - r, cy - r, r * 2, r * 2);
                g.DrawLine(pen, cx - r * 0.5f, cy, cx - r * 0.1f, cy + r * 0.4f);
                g.DrawLine(pen, cx - r * 0.1f, cy + r * 0.4f, cx + r * 0.6f, cy - r * 0.5f);
                break;
            case ToastType.Warning:
                // Triangle with !
                PointF[] triangle = {
                    new PointF(cx, cy - r),
                    new PointF(cx - r * 0.86f, cy + r * 0.5f),
                    new PointF(cx + r * 0.86f, cy + r * 0.5f)
                };
                g.DrawPolygon(pen, triangle);
                g.DrawLine(pen, cx, cy - r * 0.3f, cx, cy + r * 0.1f);
                g.FillEllipse(new SolidBrush(color), cx - 1.5f, cy + r * 0.3f, 3, 3);
                break;
            case ToastType.Error:
                // X circle
                g.DrawEllipse(pen, cx - r, cy - r, r * 2, r * 2);
                g.DrawLine(pen, cx - r * 0.5f, cy - r * 0.5f, cx + r * 0.5f, cy + r * 0.5f);
                g.DrawLine(pen, cx + r * 0.5f, cy - r * 0.5f, cx - r * 0.5f, cy + r * 0.5f);
                break;
        }
    }

    private void DrawActionButton(Graphics g, RectangleF rect, Color color, Color hover, float alpha)
    {
        bool isHover = GetActionRect().Contains(PointToClient(MousePosition));

        Color backColor = isHover ? hover : color;
        Color textColor = ZidimiStyle.TextOnPrimary;

        using var path = DrawHelper.CreateRoundedPath(rect, new CornerRadius(6));
        using var brush = new SolidBrush(Color.FromArgb((int)(backColor.A * alpha), backColor));
        g.FillPath(brush, path);

        using var textBrush = new SolidBrush(Color.FromArgb((int)(textColor.A * alpha), textColor));
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(_actionText, Font, textBrush, rect, sf);
    }

    private void DrawCloseButton(Graphics g, Rectangle rect, Color color, Color hover, float alpha)
    {
        bool isHover = rect.Contains(PointToClient(MousePosition));
        Color c = isHover ? hover : color;

        using var pen = new Pen(Color.FromArgb((int)(c.A * alpha), c), 2f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        float cx = rect.X + rect.Width / 2f;
        float cy = rect.Y + rect.Height / 2f;
        float s = rect.Width * 0.35f;

        g.DrawLine(pen, cx - s, cy - s, cx + s, cy + s);
        g.DrawLine(pen, cx + s, cy - s, cx - s, cy + s);
    }

    private Rectangle GetActionRect()
    {
        // Calculate based on layout
        float x = _padding + (_showIcon ? 24 + _spacing : 0);
        float y = _padding;
        
        if (!string.IsNullOrEmpty(_title))
        {
            using var g = CreateGraphics();
            using var titleFont = new Font(Font.FontFamily, Font.Size, FontStyle.Bold);
            SizeF titleSize = g.MeasureString(_title, titleFont, _maxWidth - _padding * 2 - (_showIcon ? 24 + _spacing : 0));
            y += titleSize.Height + 4;
        }

        using var g2 = CreateGraphics();
        SizeF msgSize = g2.MeasureString(_message, Font, _maxWidth - _padding * 2 - (_showIcon ? 24 + _spacing : 0));
        y += msgSize.Height + _spacing;

        return new Rectangle((int)x, (int)y, (int)(Width - _padding * 2 - (_showIcon ? 24 + _spacing : 0)), 32);
    }

    private Rectangle GetCloseRect()
    {
        return new Rectangle(Width - _padding - 24, _padding, 24, 24);
    }

    private (Color back, Color border, Color title, Color message, Color icon,
        Color action, Color actionHover, Color close, Color closeHover) GetCurrentColors()
    {
        return (_backNormal, _borderColor, _titleColor, _messageColor, _iconColor,
            _actionColor, _actionHoverColor, _closeColor, _closeHoverColor);
    }

    #endregion

    #region Palette Management

    public void RefreshPalette()
    {
        if (_customColors) return;

        switch (_type)
        {
            case ToastType.Info:
                _backNormal = ZidimiStyle.Background;
                _borderColor = ZidimiStyle.Info;
                _titleColor = ZidimiStyle.TextPrimary;
                _messageColor = ZidimiStyle.TextSecondary;
                _iconColor = ZidimiStyle.Info;
                _actionColor = ZidimiStyle.Info;
                _actionHoverColor = ZidimiStyle.InfoHover;
                _closeColor = ZidimiStyle.TextDisabled;
                _closeHoverColor = ZidimiStyle.Info;
                break;

            case ToastType.Success:
                _backNormal = ZidimiStyle.Background;
                _borderColor = ZidimiStyle.Success;
                _titleColor = ZidimiStyle.TextPrimary;
                _messageColor = ZidimiStyle.TextSecondary;
                _iconColor = ZidimiStyle.Success;
                _actionColor = ZidimiStyle.Success;
                _actionHoverColor = ZidimiStyle.SuccessHover;
                _closeColor = ZidimiStyle.TextDisabled;
                _closeHoverColor = ZidimiStyle.Success;
                break;

            case ToastType.Warning:
                _backNormal = ZidimiStyle.Background;
                _borderColor = ZidimiStyle.Warning;
                _titleColor = ZidimiStyle.TextPrimary;
                _messageColor = ZidimiStyle.TextSecondary;
                _iconColor = ZidimiStyle.Warning;
                _actionColor = ZidimiStyle.Warning;
                _actionHoverColor = ZidimiStyle.WarningHover;
                _closeColor = ZidimiStyle.TextDisabled;
                _closeHoverColor = ZidimiStyle.Warning;
                break;

            case ToastType.Error:
                _backNormal = ZidimiStyle.Background;
                _borderColor = ZidimiStyle.Error;
                _titleColor = ZidimiStyle.TextPrimary;
                _messageColor = ZidimiStyle.TextSecondary;
                _iconColor = ZidimiStyle.Error;
                _actionColor = ZidimiStyle.Error;
                _actionHoverColor = ZidimiStyle.ErrorHover;
                _closeColor = ZidimiStyle.TextDisabled;
                _closeHoverColor = ZidimiStyle.Error;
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
            _durationTimer?.Stop();
            _durationTimer?.Dispose();
            AnimationManager.Dispose();
        }
        base.Dispose(disposing);
    }

    #endregion
}

/// <summary>
/// Toast notification options.
/// </summary>
public class ToastOptions
{
    public string Message { get; set; } = "";
    public string? Title { get; set; }
    public ToastType Type { get; set; } = ToastType.Info;
    public int Duration { get; set; } = -1;
    public Action? Action { get; set; }
    public string? ActionText { get; set; }
    public bool ShowIcon { get; set; } = true;
    public bool ShowCloseButton { get; set; } = true;
    public ToastPosition Position { get; set; } = ToastPosition.TopRight;
}

/// <summary>
/// Toast notification types.
/// </summary>
public enum ToastType
{
    Info = 0,
    Success = 1,
    Warning = 2,
    Error = 3,
}

/// <summary>
/// Toast position on screen.
/// </summary>
public enum ToastPosition
{
    TopLeft = 0,
    TopRight = 1,
    BottomLeft = 2,
    BottomRight = 3,
    TopCenter = 4,
    BottomCenter = 5,
    Center = 6,
}
