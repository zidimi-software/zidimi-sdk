using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;
using WinFormsPanel = System.Windows.Forms.Panel;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Card;

/// <summary>
/// Modern card control with header, content, footer, actions,
/// elevation, and theme-aware styling.
/// </summary>
[ToolboxBitmap(typeof(WinFormsPanel))]
[DesignerCategory("Code")]
public class ZCard : ZControl
{
    #region Fields

    private CardStyle _style = CardStyle.Elevated;
    private bool _showHeader = true;
    private bool _showFooter = true;
    private string _headerText = "";
    private string _footerText = "";
    private Image? _headerImage;
    private Image? _footerImage;
    private int _headerHeight = 56;
    private int _footerHeight = 48;
    private int _actionSpacing = 8;
    private int _actionButtonHeight = 32;
    private bool _clickable = false;

    // Custom color tracking
    private bool _customColors = false;

    // Colors per state
    private Color _backNormal;
    private Color _borderNormal, _borderHover;
    private Color _headerBack, _headerBorder;
    private Color _headerTextNormal, _headerTextHover;
    private Color _footerBack, _footerBorder;
    private Color _footerTextNormal, _footerTextHover;
    private Color _shadowColor;

    // Animation
    private float _hoverProgress = 0f;

    // Header/Footer/Action areas
    private Rectangle _headerRect = Rectangle.Empty;
    private Rectangle _contentRect = Rectangle.Empty;
    private Rectangle _footerRect = Rectangle.Empty;
    private Rectangle[] _actionRects = Array.Empty<Rectangle>();
    private int _hoveredActionIndex = -1;

    // DPI
    private float _dpiScale = 1f;

    #endregion

    #region Events

    [Category("Action")] public event EventHandler? Click;
    [Category("Action")] public event EventHandler<ZCardActionEventArgs>? ActionClicked;

    #endregion

    #region Constructor

    public ZCard()
    {
        Size = new Size(300, 200);
        MinimumSize = new Size(150, 100);
        Padding = new Padding(0);

        Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        BorderThickness = 1;
        CornerRadius = new CornerRadius(12);

        AnimationManager.Singular = true;
        AnimationManager.Increment = 0.15;
        AnimationManager.AnimationType = AnimationType.EaseOut;
        AnimationManager.AnimationProgress += (_, _) => Invalidate();

        RefreshPalette();
    }

    #endregion

    #region Properties - Structure

    [Category("Appearance"), DefaultValue(CardStyle.Elevated)]
    public CardStyle Style
    {
        get => _style;
        set { if (_style == value) return; _style = value; RefreshPalette(); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowHeader
    {
        get => _showHeader;
        set { if (_showHeader == value) return; _showHeader = value; UpdateLayout(); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowFooter
    {
        get => _showFooter;
        set { if (_showFooter == value) return; _showFooter = value; UpdateLayout(); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue("")]
    public string HeaderText
    {
        get => _headerText;
        set { _headerText = value ?? ""; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue("")]
    public string FooterText
    {
        get => _footerText;
        set { _footerText = value ?? ""; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(null)]
    public Image? HeaderImage
    {
        get => _headerImage;
        set { _headerImage = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(null)]
    public Image? FooterImage
    {
        get => _footerImage;
        set { _footerImage = value; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(56)]
    public int HeaderHeight
    {
        get => _headerHeight;
        set { _headerHeight = Math.Max(32, value); UpdateLayout(); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(48)]
    public int FooterHeight
    {
        get => _footerHeight;
        set { _footerHeight = Math.Max(32, value); UpdateLayout(); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(8)]
    public int ActionSpacing
    {
        get => _actionSpacing;
        set { _actionSpacing = Math.Max(0, value); UpdateLayout(); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(32)]
    public int ActionButtonHeight
    {
        get => _actionButtonHeight;
        set { _actionButtonHeight = Math.Max(24, value); UpdateLayout(); Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool Clickable
    {
        get => _clickable;
        set { _clickable = value; Cursor = value ? Cursors.Hand : Cursors.Default; Invalidate(); }
    }

    [Category("Appearance")]
    [AllowNull]
    public override Font Font
    {
        get => base.Font;
        set { base.Font = value; UpdateLayout(); Invalidate(); }
    }

    #endregion

    #region Properties - Actions

    private readonly List<ZCardAction> _actions = new();

    [Category("Behavior"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public List<ZCardAction> Actions => _actions;

    public void AddAction(ZCardAction action)
    {
        if (action == null) return;
        _actions.Add(action);
        UpdateLayout();
        Invalidate();
    }

    public void AddAction(string text, EventHandler? click = null, Image? image = null, bool primary = false)
    {
        AddAction(new ZCardAction(text, click, image, primary));
    }

    public void ClearActions()
    {
        _actions.Clear();
        UpdateLayout();
        Invalidate();
    }

    #endregion

    #region Properties - Custom Colors

    [Category("Colors")] public Color BackNormalColor { get => _backNormal; set { _backNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BorderNormalColor { get => _borderNormal; set { _borderNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BorderHoverColor { get => _borderHover; set { _borderHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color HeaderBackColor { get => _headerBack; set { _headerBack = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color HeaderBorderColor { get => _headerBorder; set { _headerBorder = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color HeaderTextNormalColor { get => _headerTextNormal; set { _headerTextNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color HeaderTextHoverColor { get => _headerTextHover; set { _headerTextHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color FooterBackColor { get => _footerBack; set { _footerBack = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color FooterBorderColor { get => _footerBorder; set { _footerBorder = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color FooterTextNormalColor { get => _footerTextNormal; set { _footerTextNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color FooterTextHoverColor { get => _footerTextHover; set { _footerTextHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ShadowColor { get => _shadowColor; set { _shadowColor = value; _customColors = true; Invalidate(); } }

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

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (AnimationMode == AnimationMode.ColorTransition || AnimationMode == AnimationMode.Fade || AnimationMode == AnimationMode.Scale)
            AnimationManager.StartAnimation(AnimationDirection.In);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoveredActionIndex = -1;
        if (AnimationMode == AnimationMode.ColorTransition || AnimationMode == AnimationMode.Fade || AnimationMode == AnimationMode.Scale)
            AnimationManager.StartAnimation(AnimationDirection.Out);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int prevHover = _hoveredActionIndex;
        _hoveredActionIndex = -1;

        for (int i = 0; i < _actionRects.Length; i++)
        {
            if (_actionRects[i].Contains(e.Location))
            {
                _hoveredActionIndex = i;
                break;
            }
        }

        if (prevHover != _hoveredActionIndex)
            Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && Enabled)
        {
            // Check action buttons
            for (int i = 0; i < _actionRects.Length; i++)
            {
                if (_actionRects[i].Contains(e.Location))
                {
                    var action = _actions[i];
                    action.OnClick?.Invoke(this, EventArgs.Empty);
                    ActionClicked?.Invoke(this, new ZCardActionEventArgs(action, i));
                    return;
                }
            }

            // Check header click
            if (_clickable && _headerRect.Contains(e.Location))
            {
                Click?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;

        var (back, border, headerBack, headerBorder, headerText,
             footerBack, footerBorder, footerText, shadow) = GetCurrentColors();

        // Update layout
        UpdateLayout();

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

                // Animate hover/scale
                float scale = 1f;
                if (AnimationMode == AnimationMode.Scale && AnimationManager.IsAnimating)
                {
                    float progress = (float)AnimationManager.GetProgress();
                    scale = 1f + (IsHovered ? 0.01f : 0f) * progress;
                }

                // Apply scale transform
                if (scale != 1f)
                {
                    using var matrix = new System.Drawing.Drawing2D.Matrix();
                    matrix.Scale(scale, scale, MatrixOrder.Append);
                    matrix.Translate((1 - scale) * bounds.Width / 2, (1 - scale) * bounds.Height / 2, MatrixOrder.Append);
                    bg.Transform = matrix;
                }

                // Draw shadow
                if (_style != CardStyle.Flat && _style != CardStyle.Outlined)
                {
                    DrawShadow(bg, bounds, shadow);
                }

                // Card background
                using (var path = BuildInnerPath())
                using (var brush = new SolidBrush(back))
                    bg.FillPath(brush, path);

                // Border
                if (BorderThickness > 0 || _style == CardStyle.Outlined)
                {
                    int thickness = BorderThickness > 0 ? BorderThickness : (_style == CardStyle.Outlined ? 1 : 0);
                    if (thickness > 0)
                    {
                        using var pen = new Pen(border, thickness) { Alignment = PenAlignment.Inset };
                        using var path = BuildInnerPath();
                        bg.DrawPath(pen, path);
                    }
                }

                // Header
                if (_showHeader && _headerRect.Height > 0)
                    DrawHeader(bg, headerBack, headerBorder, headerText);

                // Content area (handled by child controls)
                // Just ensure content area is clean

                // Footer with actions
                if (_showFooter && _footerRect.Height > 0)
                    DrawFooter(bg, footerBack, footerBorder, footerText);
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

    #region Layout & Drawing

    private void UpdateLayout()
    {
        var client = ClientRectangle;
        int y = client.Top;

        // Header
        if (_showHeader)
        {
            _headerRect = new Rectangle(client.Left, y, client.Width, _headerHeight);
            y += _headerHeight;
        }
        else
        {
            _headerRect = Rectangle.Empty;
        }

        // Footer
        if (_showFooter)
        {
            int footerH = _footerHeight;
            if (_actions.Count > 0)
            {
                footerH = Math.Max(_footerHeight, _actionButtonHeight + 16);
            }
            _footerRect = new Rectangle(client.Left, client.Bottom - footerH, client.Width, footerH);
        }
        else
        {
            _footerRect = Rectangle.Empty;
        }

        // Content
        int contentTop = _showHeader ? _headerRect.Bottom : client.Top;
        int contentBottom = _showFooter ? _footerRect.Top : client.Bottom;
        _contentRect = new Rectangle(client.Left, contentTop, client.Width, Math.Max(0, contentBottom - contentTop));

        // Action button rects
        if (_actions.Count > 0 && _showFooter)
        {
            _actionRects = new Rectangle[_actions.Count];
            int totalWidth = _actions.Sum(a => MeasureActionWidth(a)) + _actionSpacing * (_actions.Count - 1);
            int startX = _footerRect.Right - 12 - totalWidth;

            int x = startX;
            for (int i = 0; i < _actions.Count; i++)
            {
                int w = MeasureActionWidth(_actions[i]);
                int h = _actionButtonHeight;
                int btnY = _footerRect.Y + (_footerRect.Height - h) / 2;
                _actionRects[i] = new Rectangle(x, btnY, w, h);
                x += w + _actionSpacing;
            }
        }
        else
        {
            _actionRects = Array.Empty<Rectangle>();
        }
    }

    private int MeasureActionWidth(ZCardAction action)
    {
        if (action.AutoSize)
        {
            Size textSize = TextRenderer.MeasureText(action.Text, Font);
            int padding = 24;
            return textSize.Width + padding + (action.Image != null ? 16 + 6 : 0);
        }
        return action.Width > 0 ? action.Width : 80;
    }

    private void DrawHeader(Graphics g, Color back, Color border, Color textColor)
    {
        // Header background
        using (var path = CreateHeaderPath())
        using (var brush = new SolidBrush(back))
            g.FillPath(brush, path);

        // Header bottom border
        if (_showFooter || _contentRect.Height > 0)
        {
            using var pen = new Pen(border, 1);
            g.DrawLine(pen, _headerRect.Left, _headerRect.Bottom, _headerRect.Right, _headerRect.Bottom);
        }

        // Header content
        RectangleF contentRect = _headerRect;
        contentRect.Inflate(-16, -8);

        float x = contentRect.X;

        // Image
        if (_headerImage != null)
        {
            int imgSize = Math.Min(32, _headerRect.Height - 16);
            float cy = _headerRect.Y + _headerRect.Height / 2f;
            var imgRect = new RectangleF(x, cy - imgSize / 2f, imgSize, imgSize);
            g.DrawImage(_headerImage, Rectangle.Round(imgRect));
            x += imgSize + 12;
        }

        // Text
        if (!string.IsNullOrEmpty(_headerText))
        {
            RectangleF textRect = new RectangleF(x, contentRect.Y, contentRect.Right - x, contentRect.Height);
            using var brush = new SolidBrush(textColor);
            using var font = new Font(Font.FontFamily, Font.Size + 2f, FontStyle.Bold);
            using var sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
            g.DrawString(_headerText, font, brush, textRect, sf);
        }
    }

    private void DrawFooter(Graphics g, Color back, Color border, Color textColor)
    {
        // Footer top border
        using var pen = new Pen(border, 1);
        g.DrawLine(pen, _footerRect.Left, _footerRect.Top, _footerRect.Right, _footerRect.Top);

        // Footer background
        using (var path = CreateFooterPath())
        using (var brush = new SolidBrush(back))
            g.FillPath(brush, path);

        // Footer content
        RectangleF contentRect = _footerRect;
        contentRect.Inflate(-12, -8);

        // Draw text (left side)
        if (!string.IsNullOrEmpty(_footerText))
        {
            float textWidth = contentRect.Width;
            if (_actions.Count > 0)
            {
                int totalActionWidth = _actions.Sum(a => MeasureActionWidth(a)) + _actionSpacing * (_actions.Count - 1);
                textWidth -= totalActionWidth + 24;
            }

            RectangleF textRect = new RectangleF(contentRect.X, contentRect.Y, textWidth, contentRect.Height);
            using var brush = new SolidBrush(textColor);
            using var sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
            g.DrawString(_footerText, Font, brush, textRect, sf);
        }

        // Draw actions
        for (int i = 0; i < _actions.Count; i++)
        {
            var action = _actions[i];
            var rect = _actionRects[i];
            bool hovered = i == _hoveredActionIndex;
            bool primary = action.Primary;

            DrawActionButton(g, rect, action, hovered, primary);
        }
    }

    private void DrawActionButton(Graphics g, Rectangle rect, ZCardAction action, bool hovered, bool primary)
    {
        Color backColor, textColor, borderColor;

        if (primary)
        {
            backColor = hovered ? ZidimiStyle.PrimaryHover : ZidimiStyle.Primary;
            textColor = ZidimiStyle.TextOnPrimary;
            borderColor = Color.Transparent;
        }
        else
        {
            backColor = hovered ? ZidimiStyle.BackgroundHover : Color.Transparent;
            textColor = hovered ? ZidimiStyle.Primary : ZidimiStyle.TextSecondary;
            borderColor = hovered ? ZidimiStyle.Primary : Color.Transparent;
        }

        if (!Enabled || !action.Enabled)
        {
            backColor = ZidimiStyle.DisabledBackground;
            textColor = ZidimiStyle.DisabledText;
            borderColor = ZidimiStyle.DisabledBorder;
        }

        // Background
        float radius = 6f;
        using var path = DrawHelper.CreateRoundedPath(rect, new CornerRadius((int)radius));
        
        if (backColor.A > 0)
        {
            using var brush = new SolidBrush(backColor);
            g.FillPath(brush, path);
        }

        // Border
        if (borderColor != Color.Transparent)
        {
            using var borderPen = new Pen(borderColor, 1.5f);
            g.DrawPath(borderPen, path);
        }

        // Content
        RectangleF contentRect = rect;
        contentRect.Inflate(-12, -4);

        float x = contentRect.X;

        // Image
        if (action.Image != null)
        {
            int imgSize = 16;
            float cy = rect.Y + rect.Height / 2f;
            var imgRect = new RectangleF(x, cy - imgSize / 2f, imgSize, imgSize);
            g.DrawImage(action.Image, Rectangle.Round(imgRect));
            x += imgSize + 6;
        }

        // Text
        if (!string.IsNullOrEmpty(action.Text))
        {
            RectangleF textRect = new RectangleF(x, contentRect.Y, contentRect.Right - x, contentRect.Height);
            using var brush = new SolidBrush(textColor);
            using var sf = new StringFormat { LineAlignment = StringAlignment.Center, Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
            g.DrawString(action.Text, Font, brush, textRect, sf);
        }
    }

    private void DrawShadow(Graphics g, RectangleF bounds, Color shadowColor)
    {
        DrawHelper.DrawMaterialShadow(g, bounds, _radius, 2);
    }

    private GraphicsPath CreateHeaderPath()
    {
        var path = new GraphicsPath();
        float r = _radius.TopLeft;
        var rect = _headerRect;

        path.AddArc(rect.X, rect.Y, r * 2, r * 2, 180, 90);
        path.AddArc(rect.Right - r * 2, rect.Y, r * 2, r * 2, 270, 90);
        path.AddLine(rect.Right, rect.Bottom, rect.Left, rect.Bottom);
        path.CloseFigure();
        return path;
    }

    private GraphicsPath CreateFooterPath()
    {
        var path = new GraphicsPath();
        float r = _radius.BottomLeft;
        var rect = _footerRect;

        path.AddLine(rect.Left, rect.Top, rect.Right, rect.Top);
        path.AddArc(rect.Right - r * 2, rect.Bottom - r * 2, r * 2, r * 2, 0, 90);
        path.AddArc(rect.X, rect.Bottom - r * 2, r * 2, r * 2, 90, 90);
        path.CloseFigure();
        return path;
    }

    private (Color back, Color border, Color headerBack, Color headerBorder, Color headerText,
        Color footerBack, Color footerBorder, Color footerText, Color shadow) GetCurrentColors()
    {
        var state = GetVisualState();
        Color borderColor = state switch
        {
            ControlVisualState.Hover => _borderHover,
            ControlVisualState.Disabled => ZidimiStyle.DisabledBorder,
            _ => _borderNormal
        };

        return (_backNormal, borderColor, _headerBack, _headerBorder, _headerTextNormal,
            _footerBack, _footerBorder, _footerTextNormal, _shadowColor);
    }

    #endregion

    #region Palette Management

    public void RefreshPalette()
    {
        if (_customColors) return;

        switch (_style)
        {
            case CardStyle.Elevated:
                _backNormal = ZidimiStyle.CardBackground;
                _borderNormal = ZidimiStyle.CardBorder;
                _borderHover = ZidimiStyle.Primary;
                _headerBack = ZidimiStyle.CardBackground;
                _headerBorder = ZidimiStyle.CardBorder;
                _headerTextNormal = ZidimiStyle.TextPrimary;
                _headerTextHover = ZidimiStyle.Primary;
                _footerBack = ZidimiStyle.CardBackground;
                _footerBorder = ZidimiStyle.CardBorder;
                _footerTextNormal = ZidimiStyle.TextSecondary;
                _footerTextHover = ZidimiStyle.Primary;
                _shadowColor = ZidimiStyle.CardShadow;
                break;

            case CardStyle.Outlined:
                _backNormal = ZidimiStyle.Background;
                _borderNormal = ZidimiStyle.Border;
                _borderHover = ZidimiStyle.Primary;
                _headerBack = Color.Transparent;
                _headerBorder = ZidimiStyle.Border;
                _headerTextNormal = ZidimiStyle.TextPrimary;
                _headerTextHover = ZidimiStyle.Primary;
                _footerBack = Color.Transparent;
                _footerBorder = ZidimiStyle.Border;
                _footerTextNormal = ZidimiStyle.TextSecondary;
                _footerTextHover = ZidimiStyle.Primary;
                _shadowColor = Color.Transparent;
                break;

            case CardStyle.Filled:
                _backNormal = ZidimiStyle.BackgroundSecondary;
                _borderNormal = Color.Transparent;
                _borderHover = Color.Transparent;
                _headerBack = ZidimiStyle.BackgroundSecondary;
                _headerBorder = Color.Transparent;
                _headerTextNormal = ZidimiStyle.TextPrimary;
                _headerTextHover = ZidimiStyle.Primary;
                _footerBack = ZidimiStyle.BackgroundSecondary;
                _footerBorder = Color.Transparent;
                _footerTextNormal = ZidimiStyle.TextSecondary;
                _footerTextHover = ZidimiStyle.Primary;
                _shadowColor = Color.Transparent;
                break;

            case CardStyle.Flat:
                _backNormal = ZidimiStyle.Background;
                _borderNormal = ZidimiStyle.Border;
                _borderHover = ZidimiStyle.Primary;
                _headerBack = ZidimiStyle.Background;
                _headerBorder = ZidimiStyle.Border;
                _headerTextNormal = ZidimiStyle.TextPrimary;
                _headerTextHover = ZidimiStyle.Primary;
                _footerBack = ZidimiStyle.Background;
                _footerBorder = ZidimiStyle.Border;
                _footerTextNormal = ZidimiStyle.TextSecondary;
                _footerTextHover = ZidimiStyle.Primary;
                _shadowColor = Color.Transparent;
                break;

            case CardStyle.Glass:
                _backNormal = Color.FromArgb(200, ZidimiStyle.Background);
                _borderNormal = Color.FromArgb(50, ZidimiStyle.Border);
                _borderHover = Color.FromArgb(100, ZidimiStyle.Primary);
                _headerBack = Color.FromArgb(200, ZidimiStyle.Background);
                _headerBorder = Color.FromArgb(50, ZidimiStyle.Border);
                _headerTextNormal = ZidimiStyle.TextPrimary;
                _headerTextHover = ZidimiStyle.Primary;
                _footerBack = Color.FromArgb(200, ZidimiStyle.Background);
                _footerBorder = Color.FromArgb(50, ZidimiStyle.Border);
                _footerTextNormal = ZidimiStyle.TextSecondary;
                _footerTextHover = ZidimiStyle.Primary;
                _shadowColor = Color.FromArgb(30, 0, 0, 0);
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
/// Card visual styles.
/// </summary>
public enum CardStyle
{
    /// <summary>Elevated card with shadow.</summary>
    Elevated = 0,

    /// <summary>Outlined card with border.</summary>
    Outlined = 1,

    /// <summary>Filled card with background color.</summary>
    Filled = 2,

    /// <summary>Flat card (no shadow).</summary>
    Flat = 3,

    /// <summary>Glass/frosted glass effect.</summary>
    Glass = 4,
}

/// <summary>
/// Represents an action button in a ZCard footer.
/// </summary>
public class ZCardAction
{
    public string Text { get; set; } = "";
    public Image? Image { get; set; }
    public bool Primary { get; set; } = false;
    public bool Enabled { get; set; } = true;
    public bool AutoSize { get; set; } = true;
    public int Width { get; set; } = 0;
    public object? Tag { get; set; }
    public EventHandler? OnClick { get; set; }

    public ZCardAction() { }
    public ZCardAction(string text) => Text = text;
    public ZCardAction(string text, EventHandler? click) { Text = text; OnClick = click; }
    public ZCardAction(string text, EventHandler? click, Image? image, bool primary)
    {
        Text = text;
        OnClick = click;
        Image = image;
        Primary = primary;
    }
}

/// <summary>
/// Event arguments for card action clicks.
/// </summary>
public class ZCardActionEventArgs : EventArgs
{
    public ZCardAction Action { get; }
    public int Index { get; }

    public ZCardActionEventArgs(ZCardAction action, int index)
    {
        Action = action;
        Index = index;
    }
}
