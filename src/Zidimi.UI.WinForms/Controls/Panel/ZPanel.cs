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
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Panel;

/// <summary>
/// Modern panel control with elevation, shadow, rounded corners,
/// and theme-aware styling. Supports animated elevation changes.
/// </summary>
[ToolboxBitmap(typeof(WinFormsPanel))]
[DesignerCategory("Code")]
public class ZPanel : ZControl
{
    #region Fields

    private PanelStyle _style = PanelStyle.Default;
    private int _elevation = 0;
    private bool _showBorder = true;
    private ContentAlignment _contentAlignment = ContentAlignment.TopLeft;

    // Custom color tracking
    private bool _customColors = false;

    // Colors per state
    private Color _backNormal;
    private Color _borderNormal, _borderHover, _borderFocus;
    private Color _shadowColor;

    // Animation
    private int _targetElevation = 0;
    private float _currentElevation = 0f;

    // DPI
    private float _dpiScale = 1f;

    #endregion

    #region Events

    [Category("Action")] public event EventHandler? ElevationChanged;

    #endregion

    #region Constructor

    public ZPanel()
    {
        Size = new Size(200, 150);
        MinimumSize = new Size(10, 10);
        Padding = new Padding(12);

        Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        BorderThickness = 1;
        CornerRadius = new CornerRadius(8);

        AnimationManager.Singular = true;
        AnimationManager.Increment = 0.15;
        AnimationManager.AnimationType = AnimationType.EaseOut;
        AnimationManager.AnimationProgress += (_, _) => Invalidate();

        RefreshPalette();
    }

    #endregion

    #region Properties - Style & Layout

    [Category("Appearance"), DefaultValue(PanelStyle.Default)]
    public PanelStyle Style
    {
        get => _style;
        set { if (_style == value) return; _style = value; RefreshPalette(); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(0)]
    public int Elevation
    {
        get => _elevation;
        set
        {
            value = Net48Polyfills.Clamp(value, 0, 5);
            if (_elevation == value) return;
            _elevation = value;
            _targetElevation = value;
            AnimationManager.StartAnimation(AnimationDirection.In);
            ElevationChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowBorder
    {
        get => _showBorder;
        set { if (_showBorder == value) return; _showBorder = value; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(ContentAlignment.TopLeft)]
    public ContentAlignment ContentAlignment
    {
        get => _contentAlignment;
        set { if (_contentAlignment == value) return; _contentAlignment = value; Invalidate(); }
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
    [Category("Colors")] public Color BorderHoverColor { get => _borderHover; set { _borderHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BorderFocusColor { get => _borderFocus; set { _borderFocus = value; _customColors = true; Invalidate(); } }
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
        if (AnimationMode == AnimationMode.ColorTransition || AnimationMode == AnimationMode.Fade)
            AnimationManager.StartAnimation(AnimationDirection.In);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (AnimationMode == AnimationMode.ColorTransition || AnimationMode == AnimationMode.Fade)
            AnimationManager.StartAnimation(AnimationDirection.Out);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;

        var (back, border, shadow) = GetCurrentColors();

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

                // Animate elevation
                if (AnimationManager.IsAnimating)
                {
                    float progress = (float)AnimationManager.GetProgress();
                    _currentElevation = (float)_elevation * progress;
                }
                else
                {
                    _currentElevation = _elevation;
                }

                // Draw shadow first (behind panel)
                if (_currentElevation > 0)
                {
                    DrawShadow(bg, bounds, shadow);
                }

                // Background
                using (var path = BuildInnerPath())
                using (var brush = new SolidBrush(back))
                    bg.FillPath(brush, path);

                // Border
                if (_showBorder && BorderThickness > 0)
                {
                    using var pen = new Pen(border, BorderThickness) { Alignment = PenAlignment.Inset };
                    using var path = BuildInnerPath();
                    bg.DrawPath(pen, path);
                }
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

    private void DrawShadow(Graphics g, RectangleF bounds, Color shadowColor)
    {
        if (_currentElevation <= 0) return;

        // Use Material Design elevation levels
        int elevation = (int)Math.Round(_currentElevation);
        elevation = Net48Polyfills.Clamp(elevation, 1, 5);

        // Draw material shadow using helper
        DrawHelper.DrawMaterialShadow(g, bounds, _radius, elevation);
    }

    private (Color back, Color border, Color shadow) GetCurrentColors()
    {
        var state = GetVisualState();
        Color borderColor = state switch
        {
            ControlVisualState.Hover => _borderHover,
            ControlVisualState.Focused => _borderFocus,
            ControlVisualState.Disabled => ZidimiStyle.DisabledBorder,
            _ => _borderNormal
        };

        return (_backNormal, borderColor, _shadowColor);
    }

    #endregion

    #region Palette Management

    public void RefreshPalette()
    {
        if (_customColors) return;

        _backNormal = ZidimiStyle.Background;
        _borderNormal = ZidimiStyle.Border;
        _borderHover = ZidimiStyle.Primary;
        _borderFocus = ZidimiStyle.FocusRing;
        _shadowColor = Color.FromArgb(40, 0, 0, 0);

        // Style-specific adjustments
        switch (_style)
        {
            case PanelStyle.Default:
                _backNormal = ZidimiStyle.Background;
                _borderNormal = ZidimiStyle.Border;
                break;
            case PanelStyle.Elevated:
                _backNormal = ZidimiStyle.Background;
                _borderNormal = Color.Transparent;
                _shadowColor = Color.FromArgb(60, 0, 0, 0);
                break;
            case PanelStyle.Outlined:
                _backNormal = Color.Transparent;
                _borderNormal = ZidimiStyle.Border;
                _shadowColor = Color.Transparent;
                break;
            case PanelStyle.Filled:
                _backNormal = ZidimiStyle.BackgroundSecondary;
                _borderNormal = Color.Transparent;
                break;
            case PanelStyle.Card:
                _backNormal = ZidimiStyle.CardBackground;
                _borderNormal = ZidimiStyle.CardBorder;
                _shadowColor = ZidimiStyle.CardShadow;
                break;
            case PanelStyle.Glass:
                _backNormal = Color.FromArgb(200, ZidimiStyle.Background);
                _borderNormal = Color.FromArgb(50, ZidimiStyle.Border);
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
/// Panel visual styles.
/// </summary>
public enum PanelStyle
{
    /// <summary>Default panel with border.</summary>
    Default = 0,

    /// <summary>Elevated panel with shadow, no border.</summary>
    Elevated = 1,

    /// <summary>Outlined panel with border, transparent background.</summary>
    Outlined = 2,

    /// <summary>Filled panel with background color, no border.</summary>
    Filled = 3,

    /// <summary>Card style with card colors and shadow.</summary>
    Card = 4,

    /// <summary>Glass/frosted glass effect.</summary>
    Glass = 5,
}
