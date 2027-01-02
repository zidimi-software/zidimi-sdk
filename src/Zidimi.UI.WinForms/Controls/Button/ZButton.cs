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
using WinFormsButton = System.Windows.Forms.Button;

namespace Zidimi.UI.WinForms.Controls.Button;

/// <summary>
/// Modern button control with multiple styles, layouts, and animations.
/// Features: theme-aware colors, off-screen bitmap rendering for crisp edges,
/// ripple/color-transition/scale animations, icon support, multiple layouts.
/// </summary>
[ToolboxBitmap(typeof(WinFormsButton))]
[DefaultEvent("Click")]
public class ZButton : ZControl
{
    #region Fields

    private ButtonStyle _style = ButtonStyle.Primary;
    private ButtonLayoutMode _layout = ButtonLayoutMode.Standard;
    private ContentAlignment _textAlign = ContentAlignment.MiddleCenter;
    private ContentAlignment _imageAlign = ContentAlignment.MiddleLeft;
    private TextImageRelation _imageRelation = TextImageRelation.ImageBeforeText;

    private Image? _image;
    private Size _imageSize = new(20, 20);
    private Size _imageHoverSize = Size.Empty;
    private int _imageTextSpacing = 8;

    private string _text = "";
    private Font? _font;
    private Color _textColor = ZidimiStyle.TextOnPrimary;

    // Custom color override tracking
    private bool _customColors = false;
    private bool _rippleColorOverridden = false;

    // Colors per state
    private Color _backNormal1, _backNormal2;
    private Color _backHover1, _backHover2;
    private Color _backPress1, _backPress2;
    private Color _borderNormal, _borderHover, _borderPress;
    private Color _textNormal, _textHover, _textPress;

    // Ripple
    private Color _rippleColor = ZidimiStyle.Primary;

    // Focus
    private Color _focusColor = ZidimiStyle.FocusRing;

    // Tooltip
    private bool _showTooltip = false;
    private string _tooltipText = "";
    private ToolTip? _toolTip;

    // Animation state
    private float _scaleFactor = 1f;
    private Point _rippleOrigin = Point.Empty;

    // DPI
    private float _dpiScale = 1f;

    #endregion

    #region Constructor

    public ZButton()
    {
        Size = new Size(120, 40);
        MinimumSize = new Size(24, 24);
        Cursor = Cursors.Hand;
        TabStop = true;

        _font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        _toolTip = new ToolTip { AutomaticDelay = 500, ShowAlways = true };

        RefreshPalette();
    }

    #endregion

    #region Properties - Style & Layout

    [Category("Appearance"), DefaultValue(ButtonStyle.Primary)]
    public ButtonStyle Style
    {
        get => _style;
        set { if (_style == value) return; _style = value; RefreshPalette(); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(ButtonLayoutMode.Standard)]
    public ButtonLayoutMode LayoutMode
    {
        get => _layout;
        set { if (_layout == value) return; _layout = value; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(ContentAlignment.MiddleCenter)]
    public ContentAlignment TextAlign
    {
        get => _textAlign;
        set { if (_textAlign == value) return; _textAlign = value; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(ContentAlignment.MiddleLeft)]
    public ContentAlignment ImageAlign
    {
        get => _imageAlign;
        set { if (_imageAlign == value) return; _imageAlign = value; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(TextImageRelation.ImageBeforeText)]
    public TextImageRelation ImageRelation
    {
        get => _imageRelation;
        set { if (_imageRelation == value) return; _imageRelation = value; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(8)]
    public int ImageTextSpacing
    {
        get => _imageTextSpacing;
        set { _imageTextSpacing = Math.Max(0, value); Invalidate(); }
    }

    #endregion

    #region Properties - Image

    [Category("Appearance"), DefaultValue(null)]
    public Image? Image
    {
        get => _image;
        set { _image = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(typeof(Size), "20,20")]
    public Size ImageSize
    {
        get => _imageSize;
        set { _imageSize = new Size(Math.Max(1, value.Width), Math.Max(1, value.Height)); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(typeof(Size), "0,0")]
    public Size ImageHoverSize
    {
        get => _imageHoverSize;
        set { _imageHoverSize = new Size(Math.Max(0, value.Width), Math.Max(0, value.Height)); Invalidate(); }
    }

    #endregion

    #region Properties - Text

    [Category("Appearance"), DefaultValue("")]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", typeof(System.Drawing.Design.UITypeEditor))]
    [AllowNull]
    public override string Text
    {
        get => _text;
        set { _text = value ?? ""; Invalidate(); }
    }

    [Category("Appearance")]
    [AllowNull]
    public override Font Font
    {
        get => _font ?? base.Font;
        set { _font = value; base.Font = value; Invalidate(); }
    }

    [Category("Appearance")]
    public Color TextColor
    {
        get => _textColor;
        set { _textColor = value; _customColors = true; RefreshPalette(); Invalidate(); }
    }

    public void ResetTextColor() { _customColors = false; RefreshPalette(); Invalidate(); }

    #endregion

    #region Properties - Custom Colors

    [Category("Colors")] public Color BackNormalColor1 { get => _backNormal1; set { _backNormal1 = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BackNormalColor2 { get => _backNormal2; set { _backNormal2 = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BackHoverColor1 { get => _backHover1; set { _backHover1 = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BackHoverColor2 { get => _backHover2; set { _backHover2 = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BackPressColor1 { get => _backPress1; set { _backPress1 = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BackPressColor2 { get => _backPress2; set { _backPress2 = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color BorderNormalColor { get => _borderNormal; set { _borderNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BorderHoverColor { get => _borderHover; set { _borderHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BorderPressColor { get => _borderPress; set { _borderPress = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color TextNormalColor { get => _textNormal; set { _textNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TextHoverColor { get => _textHover; set { _textHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TextPressColor { get => _textPress; set { _textPress = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color RippleColor { get => _rippleColor; set { _rippleColor = value; _rippleColorOverridden = true; Invalidate(); } }
    [Category("Colors")] public Color FocusColor { get => _focusColor; set { _focusColor = value; Invalidate(); } }

    #endregion

    #region Properties - Tooltip

    [Category("Behavior"), DefaultValue(false)] public bool ShowTooltip { get => _showTooltip; set => _showTooltip = value; }
    [Category("Behavior"), DefaultValue("")] public string TooltipText { get => _tooltipText; set => _tooltipText = value ?? ""; }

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
        if (!_customColors && !_rippleColorOverridden) RefreshPalette();
    }

    protected override void OnThemeChanged(ThemeChangedEventArgs e)
    {
        if (!_customColors && !_rippleColorOverridden) RefreshPalette();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            _rippleOrigin = e.Location;
            if (AnimationMode == AnimationMode.Ripple) AnimationManager.StartAnimation(AnimationDirection.In, _rippleOrigin);
            else if (AnimationMode == AnimationMode.Scale) AnimationManager.StartAnimation(AnimationDirection.In);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (AnimationMode == AnimationMode.Ripple) AnimationManager.StartAnimation(AnimationDirection.In, _rippleOrigin);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (AnimationMode == AnimationMode.ColorTransition || AnimationMode == AnimationMode.Fade) AnimationManager.StartAnimation(AnimationDirection.In);
        else if (AnimationMode == AnimationMode.Scale) AnimationManager.StartAnimation(AnimationDirection.In);

        if (_showTooltip && !string.IsNullOrEmpty(_tooltipText) && _toolTip != null)
        {
            _toolTip.Show(_tooltipText, this, Width / 2, -20, 5000);
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (AnimationMode == AnimationMode.ColorTransition || AnimationMode == AnimationMode.Fade) AnimationManager.StartAnimation(AnimationDirection.Out);
        else if (AnimationMode == AnimationMode.Scale) AnimationManager.StartAnimation(AnimationDirection.Out);
        _toolTip?.Hide(this);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (AnimationMode == AnimationMode.Ripple) AnimationManager.StartAnimation(AnimationDirection.In, e.Location);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;

        // Get interpolated colors
        var (back1, back2, foreColor, borderColor) = GetCurrentColors();

        // Outer bounds (accounting for shadow padding if any)
        RectangleF outer = new RectangleF(0, 0, Width, Height);

        // Build inner path
        var path = BuildInnerPath();

        // ===== Off-screen bitmap for pixel-perfect rendering =====
        int bmpW = Math.Max(1, (int)Math.Ceiling(outer.Width));
        int bmpH = Math.Max(1, (int)Math.Ceiling(outer.Height));
        int bmpX = (int)outer.X, bmpY = (int)outer.Y;

        using (Bitmap bmp = new Bitmap(bmpW, bmpH, PixelFormat.Format32bppArgb))
        {
            using (Graphics bg = Graphics.FromImage(bmp))
            {
                bg.SmoothingMode = SmoothingMode.AntiAlias;
                bg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                bg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                bg.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                bg.CompositingQuality = CompositingQuality.HighQuality;

                // Translate to 0,0 for off-screen drawing
                bg.TranslateTransform(-bmpX, -bmpY);

                // Background
                using (var gradBrush = new LinearGradientBrush(outer, back1, back2, LinearGradientMode.Vertical))
                    bg.FillPath(gradBrush, path);

                // Image
                if (_image != null) DrawImage(bg, outer);

                // Text
                if (!string.IsNullOrEmpty(_text)) DrawButtonText(bg, outer, foreColor);

                // Ripple effect
                if (AnimationMode == AnimationMode.Ripple && AnimationManager.IsAnimating) DrawRipple(bg, outer);

                // Border
                if (BorderThickness > 0)
                    DrawBorder(bg, path, borderColor, BorderThickness);
            }

            // ===== 1:1 Pixel copy - no blur =====
            DrawHelper.ApplyPixelPerfectCopy(g);
            g.DrawImage(bmp, new Rectangle(bmpX, bmpY, bmpW, bmpH), new Rectangle(0, 0, bmpW, bmpH), GraphicsUnit.Pixel);
        }

        // Focus ring (drawn on top, not in off-screen buffer)
        if (Focused)
            DrawFocusRing(g, path, _focusColor, 2, 3, DashStyle.Dot);
    }

    #endregion

    #region Painting Helpers

    private void DrawImage(Graphics g, RectangleF bounds)
    {
        var image = _image; if (image == null) return;

        bool isHover = IsHovered && !IsPressed;
        int imgW = isHover && _imageHoverSize.Width > 0 ? _imageHoverSize.Width : _imageSize.Width;
        int imgH = isHover && _imageHoverSize.Height > 0 ? _imageHoverSize.Height : _imageSize.Height;

        RectangleF imgRect = CalculateImageRect(bounds, imgW, imgH);

        if (imgRect.Width > 0 && imgRect.Height > 0)
        {
            if (ShapeType == ShapeType.Circular)
            {
                using var clipPath = new GraphicsPath();
                clipPath.AddEllipse(imgRect);
                g.SetClip(clipPath);
                g.DrawImage(image, imgRect);
                g.ResetClip();
            }
            else g.DrawImage(image, imgRect);
        }
    }

    private RectangleF CalculateImageRect(RectangleF bounds, int imgW, int imgH)
    {
        int x, y;
        int padding = BorderThickness + Padding.Left + CornerRadius.TopLeft + 4;

        switch (_layout)
        {
            case ButtonLayoutMode.Standard:
                switch (_imageAlign)
                {
                    case ContentAlignment.MiddleLeft:
                        x = (int)(bounds.Left + Padding.Left + _imageTextSpacing / 2);
                        y = (int)(bounds.Top + (bounds.Height - imgH) / 2);
                        break;
                    case ContentAlignment.MiddleRight:
                        x = (int)(bounds.Right - Padding.Right - imgW - _imageTextSpacing / 2);
                        y = (int)(bounds.Top + (bounds.Height - imgH) / 2);
                        break;
                    case ContentAlignment.MiddleCenter:
                        x = (int)(bounds.Left + (bounds.Width - imgW) / 2);
                        y = (int)(bounds.Top + (bounds.Height - imgH) / 2);
                        break;
                    default:
                        x = (int)(bounds.Left + Padding.Left);
                        y = (int)(bounds.Top + (bounds.Height - imgH) / 2);
                        break;
                }
                break;

            case ButtonLayoutMode.Vertical:
            case ButtonLayoutMode.VerticalWithSubtitle:
                x = (int)(bounds.Left + (bounds.Width - imgW) / 2);
                y = (int)(bounds.Top + Padding.Top + 8);
                break;

            case ButtonLayoutMode.IconOnly:
                x = (int)(bounds.Left + (bounds.Width - imgW) / 2);
                y = (int)(bounds.Top + (bounds.Height - imgH) / 2);
                break;

            default:
                x = (int)(bounds.Left + Padding.Left);
                y = (int)(bounds.Top + (bounds.Height - imgH) / 2);
                break;
        }

        return new RectangleF(x, y, imgW, imgH);
    }

    private void DrawButtonText(Graphics g, RectangleF bounds, Color foreColor)
    {
        if (_layout == ButtonLayoutMode.IconOnly) return;

        RectangleF textRect = bounds;
        textRect.Inflate(-Padding.Horizontal, -Padding.Vertical);

        if (_layout == ButtonLayoutMode.Standard && _image != null)
        {
            int imgW = IsHovered && !IsPressed && _imageHoverSize.Width > 0 ? _imageHoverSize.Width : _imageSize.Width;
            if (_imageRelation == TextImageRelation.ImageBeforeText)
            {
                textRect.X += imgW + _imageTextSpacing;
                textRect.Width -= imgW + _imageTextSpacing;
            }
            else if (_imageRelation == TextImageRelation.TextBeforeImage)
            {
                textRect.Width -= imgW + _imageTextSpacing;
            }
        }

        using var brush = new SolidBrush(foreColor);
        DrawText(g, _text, Font, brush, textRect, _textAlign);
    }

    private void DrawRipple(Graphics g, RectangleF bounds)
    {
        for (int i = 0; i < AnimationManager.AnimationCount; i++)
        {
            double progress = AnimationManager.GetProgress(i);
            Point origin = AnimationManager.GetSource(i);

            int maxRadius = (int)Math.Sqrt(bounds.Width * bounds.Width + bounds.Height * bounds.Height);
            int radius = (int)(progress * maxRadius);
            int alpha = (int)((1 - progress) * 80);

            if (radius > 0 && alpha > 0)
            {
                using var brush = new SolidBrush(Color.FromArgb(alpha, _rippleColor));
                g.FillEllipse(brush, origin.X - radius, origin.Y - radius, radius * 2, radius * 2);
            }
        }
    }

    private (Color back1, Color back2, Color fore, Color border) GetCurrentColors()
    {
        // Color transition animation
        if ((AnimationMode == AnimationMode.ColorTransition || AnimationMode == AnimationMode.Fade) && AnimationManager.IsAnimating)
        {
            double progress = AnimationManager.GetProgress();
            return (
                ColorHelper.Lerp(_backNormal1, _backHover1, (float)progress),
                ColorHelper.Lerp(_backNormal2, _backHover2, (float)progress),
                ColorHelper.Lerp(_textNormal, _textHover, (float)progress),
                ColorHelper.Lerp(_borderNormal, _borderHover, (float)progress)
            );
        }

        // Scale animation
        if (AnimationMode == AnimationMode.Scale && AnimationManager.IsAnimating)
        {
            double progress = AnimationManager.GetProgress();
            _scaleFactor = (float)(1 + (IsPressed ? -0.02 : IsHovered ? 0.01 : 0) * progress);
        }

        return GetVisualState() switch
        {
            ControlVisualState.Hover => (_backHover1, _backHover2, _textHover, _borderHover),
            ControlVisualState.Pressed => (_backPress1, _backPress2, _textPress, _borderPress),
            ControlVisualState.Disabled => (ZidimiStyle.DisabledBackground, ZidimiStyle.DisabledBackground, ZidimiStyle.DisabledText, ZidimiStyle.DisabledBorder),
            _ => (_backNormal1, _backNormal2, _textNormal, _borderNormal)
        };
    }

    #endregion

    #region Palette Management

    public void RefreshPalette()
    {
        if (_customColors) return;

        switch (_style)
        {
            case ButtonStyle.Primary:
                _backNormal1 = ZidimiStyle.Primary; _backNormal2 = ZidimiStyle.Primary;
                _backHover1 = ZidimiStyle.PrimaryHover; _backHover2 = ZidimiStyle.PrimaryHover;
                _backPress1 = ZidimiStyle.PrimaryPress; _backPress2 = ZidimiStyle.PrimaryPress;
                _textNormal = ZidimiStyle.TextOnPrimary; _textHover = ZidimiStyle.TextOnPrimary; _textPress = ZidimiStyle.TextOnPrimary;
                _borderNormal = Color.Transparent; _borderHover = Color.Transparent; _borderPress = Color.Transparent;
                if (!_rippleColorOverridden) _rippleColor = Color.FromArgb(80, ZidimiStyle.TextOnPrimary);
                break;

            case ButtonStyle.Default:
                _backNormal1 = ZidimiStyle.BackgroundSecondary; _backNormal2 = ZidimiStyle.BackgroundSecondary;
                _backHover1 = ColorHelper.Lerp(ZidimiStyle.BackgroundSecondary, ZidimiStyle.Primary, 0.15f);
                _backHover2 = ColorHelper.Lerp(ZidimiStyle.BackgroundSecondary, ZidimiStyle.Primary, 0.15f);
                _backPress1 = ColorHelper.Lerp(ZidimiStyle.BackgroundSecondary, ZidimiStyle.Primary, 0.3f);
                _backPress2 = ColorHelper.Lerp(ZidimiStyle.BackgroundSecondary, ZidimiStyle.Primary, 0.3f);
                _textNormal = ZidimiStyle.TextPrimary; _textHover = ZidimiStyle.Primary; _textPress = ZidimiStyle.PrimaryPress;
                _borderNormal = ZidimiStyle.Border; _borderHover = ZidimiStyle.Primary; _borderPress = ZidimiStyle.PrimaryPress;
                if (!_rippleColorOverridden) _rippleColor = ZidimiStyle.Primary;
                break;

            case ButtonStyle.Outline:
                _backNormal1 = Color.Transparent; _backNormal2 = Color.Transparent;
                _backHover1 = Color.FromArgb(20, ZidimiStyle.Primary); _backHover2 = Color.FromArgb(20, ZidimiStyle.Primary);
                _backPress1 = Color.FromArgb(40, ZidimiStyle.Primary); _backPress2 = Color.FromArgb(40, ZidimiStyle.Primary);
                _textNormal = ZidimiStyle.Primary; _textHover = ZidimiStyle.PrimaryHover; _textPress = ZidimiStyle.PrimaryPress;
                _borderNormal = ZidimiStyle.Primary; _borderHover = ZidimiStyle.PrimaryHover; _borderPress = ZidimiStyle.PrimaryPress;
                if (!_rippleColorOverridden) _rippleColor = ZidimiStyle.Primary;
                break;

            case ButtonStyle.Text:
                _backNormal1 = Color.Transparent; _backNormal2 = Color.Transparent;
                _backHover1 = Color.FromArgb(15, ZidimiStyle.Primary); _backHover2 = Color.FromArgb(15, ZidimiStyle.Primary);
                _backPress1 = Color.FromArgb(30, ZidimiStyle.Primary); _backPress2 = Color.FromArgb(30, ZidimiStyle.Primary);
                _textNormal = ZidimiStyle.TextPrimary; _textHover = ZidimiStyle.Primary; _textPress = ZidimiStyle.PrimaryPress;
                _borderNormal = Color.Transparent; _borderHover = Color.Transparent; _borderPress = Color.Transparent;
                if (!_rippleColorOverridden) _rippleColor = ZidimiStyle.Primary;
                break;

            case ButtonStyle.Danger:
                _backNormal1 = ZidimiStyle.Error; _backNormal2 = ZidimiStyle.Error;
                _backHover1 = ZidimiStyle.ErrorHover; _backHover2 = ZidimiStyle.ErrorHover;
                _backPress1 = ZidimiStyle.ErrorPress; _backPress2 = ZidimiStyle.ErrorPress;
                _textNormal = ZidimiStyle.TextOnPrimary; _textHover = ZidimiStyle.TextOnPrimary; _textPress = ZidimiStyle.TextOnPrimary;
                _borderNormal = Color.Transparent; _borderHover = Color.Transparent; _borderPress = Color.Transparent;
                if (!_rippleColorOverridden) _rippleColor = Color.FromArgb(80, ZidimiStyle.TextOnPrimary);
                break;

            case ButtonStyle.Success:
                _backNormal1 = ZidimiStyle.Success; _backNormal2 = ZidimiStyle.Success;
                _backHover1 = ZidimiStyle.SuccessHover; _backHover2 = ZidimiStyle.SuccessHover;
                _backPress1 = ZidimiStyle.SuccessPress; _backPress2 = ZidimiStyle.SuccessPress;
                _textNormal = ZidimiStyle.TextOnPrimary; _textHover = ZidimiStyle.TextOnPrimary; _textPress = ZidimiStyle.TextOnPrimary;
                _borderNormal = Color.Transparent; _borderHover = Color.Transparent; _borderPress = Color.Transparent;
                if (!_rippleColorOverridden) _rippleColor = Color.FromArgb(80, ZidimiStyle.TextOnPrimary);
                break;

            case ButtonStyle.Warning:
                _backNormal1 = ZidimiStyle.Warning; _backNormal2 = ZidimiStyle.Warning;
                _backHover1 = ZidimiStyle.WarningHover; _backHover2 = ZidimiStyle.WarningHover;
                _backPress1 = ZidimiStyle.WarningPress; _backPress2 = ZidimiStyle.WarningPress;
                _textNormal = Color.Black; _textHover = Color.Black; _textPress = Color.Black;
                _borderNormal = Color.Transparent; _borderHover = Color.Transparent; _borderPress = Color.Transparent;
                if (!_rippleColorOverridden) _rippleColor = Color.FromArgb(80, Color.Black);
                break;

            case ButtonStyle.Info:
                _backNormal1 = ZidimiStyle.Info; _backNormal2 = ZidimiStyle.Info;
                _backHover1 = ZidimiStyle.InfoHover; _backHover2 = ZidimiStyle.InfoHover;
                _backPress1 = ZidimiStyle.InfoPress; _backPress2 = ZidimiStyle.InfoPress;
                _textNormal = ZidimiStyle.TextOnPrimary; _textHover = ZidimiStyle.TextOnPrimary; _textPress = ZidimiStyle.TextOnPrimary;
                _borderNormal = Color.Transparent; _borderHover = Color.Transparent; _borderPress = Color.Transparent;
                if (!_rippleColorOverridden) _rippleColor = Color.FromArgb(80, ZidimiStyle.TextOnPrimary);
                break;

            case ButtonStyle.Ghost:
                _backNormal1 = Color.Transparent; _backNormal2 = Color.Transparent;
                _backHover1 = ZidimiStyle.BackgroundHover; _backHover2 = ZidimiStyle.BackgroundHover;
                _backPress1 = ZidimiStyle.BackgroundPress; _backPress2 = ZidimiStyle.BackgroundPress;
                _textNormal = ZidimiStyle.TextPrimary; _textHover = ZidimiStyle.Primary; _textPress = ZidimiStyle.PrimaryPress;
                _borderNormal = Color.Transparent; _borderHover = Color.Transparent; _borderPress = Color.Transparent;
                if (!_rippleColorOverridden) _rippleColor = ZidimiStyle.Primary;
                break;

            case ButtonStyle.Link:
                _backNormal1 = Color.Transparent; _backNormal2 = Color.Transparent;
                _backHover1 = Color.Transparent; _backHover2 = Color.Transparent;
                _backPress1 = Color.Transparent; _backPress2 = Color.Transparent;
                _textNormal = ZidimiStyle.Primary; _textHover = ZidimiStyle.PrimaryHover; _textPress = ZidimiStyle.PrimaryPress;
                _borderNormal = Color.Transparent; _borderHover = Color.Transparent; _borderPress = Color.Transparent;
                if (!_rippleColorOverridden) _rippleColor = Color.Transparent;
                break;
        }

        if (_customColors)
        {
            _textNormal = _textColor; _textHover = _textColor; _textPress = _textColor;
        }
    }

    public void ResetColors()
    {
        _customColors = false;
        _rippleColorOverridden = false;
        RefreshPalette();
        Invalidate();
    }

    #endregion

    #region Cleanup

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _toolTip?.Dispose();
            _font?.Dispose();
            AnimationManager.Dispose();
        }
        base.Dispose(disposing);
    }

    #endregion
}