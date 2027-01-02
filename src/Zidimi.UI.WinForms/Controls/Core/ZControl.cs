using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Core;

/// <summary>
/// Base class for Zidimi UI controls that paint themselves with modern look:
/// rounded corners, crisp borders, hover/pressed state tracking, double buffering,
/// anti-aliasing, and runtime theme switching via <see cref="ZidimiStyle.ThemeChanged"/>.
/// </summary>
/// <remarks>
/// <para>
/// Subclasses should NOT set <c>SetStyle</c> themselves — the constructor
/// already applies <c>OptimizedDoubleBuffer | SupportsTransparentBackColor
/// | UserPaint | AllPaintingInWmPaint | ResizeRedraw | CacheText</c>.
/// </para>
/// <para>
/// Subclasses that cache palette-derived colours should override
/// <see cref="OnThemeChanged"/> and refresh their state, then call
/// <see cref="Control.Invalidate()"/>.
/// </para>
/// <para>
/// Theme subscription uses a weak-reference wrapper so that a control instance
/// that is GC-collected without going through <see cref="Control.OnHandleDestroyed"/>
/// (e.g. designer reload, abrupt form close) does not keep the global
/// <see cref="ZidimiStyle.ThemeChanged"/> event alive.
/// </para>
/// </remarks>
[ToolboxBitmap(typeof(UserControl))]
public abstract class ZControl : Control, IZidimiControlVisual
{
    // ----- Construction -----

    /// <summary>
    /// Initializes a new instance of the <see cref="ZControl"/> class.
    /// </summary>
    protected ZControl()
    {
        // Modern render flags
        SetStyle(
            ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.SupportsTransparentBackColor
            | ControlStyles.UserPaint
            | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.ResizeRedraw
            | ControlStyles.CacheText
            | ControlStyles.Selectable,
            true);
        DoubleBuffered = true;

        // Default appearance
        BackColor = Color.Transparent;
        ForeColor = ZidimiStyle.TextPrimary;
        Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        Margin = new Padding(0);
        Padding = new Padding(0);

        // Animation manager (singular by default)
        _animationManager = new AnimationManager(true)
        {
            Increment = 0.05,
            AnimationType = AnimationType.EaseOut
        };
        _animationManager.AnimationProgress += (_, _) => Invalidate();
    }

    // ----- Radius -----

    protected CornerRadius _radius = CornerRadius.Empty;

    /// <summary>
    /// Corner radius for all corners. Use <see cref="Radius"/> for uniform radius
    /// or <see cref="CornerRadius"/> for per-corner control.
    /// </summary>
    [Category("Appearance"), DefaultValue(0)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Radius
    {
        get => _radius.UniformRadius;
        set => CornerRadius = new CornerRadius(value);
    }

    /// <summary>
    /// Per-corner radius control.
    /// </summary>
    [Category("Appearance")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public CornerRadius CornerRadius
    {
        get => _radius;
        set
        {
            if (_radius.Equals(value)) return;
            _radius = value;
            OnRadiusChanged();
            Invalidate();
        }
    }

    /// <summary>
    /// Called when the corner radius changes.
    /// </summary>
    protected virtual void OnRadiusChanged() { }

    // ----- Border -----

    private int _borderThickness = 0;

    /// <summary>
    /// Border thickness in pixels. 0 means no border.
    /// </summary>
    [Category("Appearance"), DefaultValue(0)]
    public int BorderThickness
    {
        get => _borderThickness;
        set
        {
            if (_borderThickness == value) return;
            _borderThickness = Math.Max(0, value);
            Invalidate();
        }
    }

    private Color _borderColor = ZidimiStyle.Border;

    /// <summary>
    /// Border colour (defaults to the current theme's border slot).
    /// </summary>
    [Category("Appearance")]
    public Color BorderColor
    {
        get => _borderColor;
        set
        {
            if (_borderColor == value) return;
            _borderColor = value;
            Invalidate();
        }
    }

    // ----- Shape -----

    private ShapeType _shapeType = ShapeType.RoundedRectangle;

    /// <summary>
    /// Control shape type.
    /// </summary>
    [Category("Appearance"), DefaultValue(ShapeType.RoundedRectangle)]
    public ShapeType ShapeType
    {
        get => _shapeType;
        set
        {
            if (_shapeType == value) return;
            _shapeType = value;
            Invalidate();
        }
    }

    // ----- Hover / Pressed state tracking -----

    /// <summary>
    /// True while the mouse cursor is inside the control bounds.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsHovered { get; protected set; }

    /// <summary>
    /// True while the left mouse button is held down inside the control.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsPressed { get; protected set; }

    /// <summary>
    /// True while the control has keyboard focus.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new bool Focused => base.Focused;

    protected override void OnMouseEnter(EventArgs e)
    {
        IsHovered = true;
        if (!DesignMode) Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        IsHovered = false;
        IsPressed = false;
        if (!DesignMode) Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            IsPressed = true;
            if (!DesignMode) Invalidate();
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            IsPressed = false;
            if (!DesignMode) Invalidate();
        }
        base.OnMouseUp(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        if (!DesignMode) Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        if (!DesignMode) Invalidate();
        base.OnLostFocus(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        if (!DesignMode) Invalidate();
        base.OnEnabledChanged(e);
    }

    // ----- Animation -----

    private readonly AnimationManager _animationManager;

    /// <summary>
    /// Gets the animation manager for this control.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    protected AnimationManager AnimationManager => _animationManager;

    /// <summary>
    /// Gets or sets the animation mode.
    /// </summary>
    [Category("Behavior"), DefaultValue(AnimationMode.None)]
    public AnimationMode AnimationMode
    {
        get => _animationMode;
        set
        {
            if (_animationMode == value) return;
            _animationMode = value;
            ConfigureAnimationManager();
            Invalidate();
        }
    }
    private AnimationMode _animationMode = AnimationMode.None;

    private void ConfigureAnimationManager()
    {
        _animationManager.Singular = _animationMode != AnimationMode.Ripple;
        _animationManager.Increment = 0.05;
        _animationManager.AnimationType = AnimationType.EaseOut;

        switch (_animationMode)
        {
            case AnimationMode.Ripple:
                _animationManager.Singular = false;
                _animationManager.Increment = 0.03;
                break;
            case AnimationMode.ColorTransition:
            case AnimationMode.Fade:
                _animationManager.Singular = true;
                _animationManager.Increment = 0.08;
                break;
            case AnimationMode.Scale:
                _animationManager.Singular = true;
                _animationManager.Increment = 0.1;
                break;
            case AnimationMode.Slide:
                _animationManager.Singular = true;
                _animationManager.Increment = 0.08;
                break;
        }
    }

    // ----- Theme subscription -----

    private ThemeSubscription? _themeSubscription;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!DesignMode && _themeSubscription == null)
        {
            _themeSubscription = new ThemeSubscription(this);
            ZidimiStyle.ThemeChanged += _themeSubscription.OnThemeChanged;
            // Apply initial theme
            OnRefreshTheme();
        }
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (_themeSubscription != null && !DesignMode)
        {
            ZidimiStyle.ThemeChanged -= _themeSubscription.OnThemeChanged;
            _themeSubscription = null;
        }
        base.OnHandleDestroyed(e);
    }

    private void OnGlobalThemeChanged(object? sender, ThemeChangedEventArgs e)
    {
        if (DesignMode) return;
        OnRefreshTheme();
        OnThemeChanged(e);
        Invalidate();
    }

    /// <summary>
    /// Override to refresh cached palette-derived colours when the global theme changes.
    /// Default implementation does nothing.
    /// </summary>
    protected virtual void OnThemeChanged(ThemeChangedEventArgs e) { }

    /// <summary>
    /// Called to refresh theme-dependent properties. Override to update cached colors.
    /// </summary>
    protected virtual void OnRefreshTheme() { }

    /// <summary>
    /// Internal weak-reference subscription holder.
    /// </summary>
    private sealed class ThemeSubscription
    {
        private readonly WeakReference<ZControl> _target;

        public ThemeSubscription(ZControl owner) => _target = new WeakReference<ZControl>(owner);

        public void OnThemeChanged(object? sender, ThemeChangedEventArgs e)
        {
            if (_target.TryGetTarget(out var owner) && owner != null)
            {
                owner.OnGlobalThemeChanged(sender, e);
            }
            else
            {
                ZidimiStyle.ThemeChanged -= OnThemeChanged;
            }
        }
    }

    // ----- Render helpers -----

    /// <summary>
    /// Applies high-quality GDI+ settings.
    /// </summary>
    protected static void ApplyQualityGraphics(Graphics g) => DrawHelper.ApplyQualityGraphics(g);

    /// <summary>
    /// Builds a rounded rectangle path for the control's client area.
    /// </summary>
    protected GraphicsPath BuildClientPath()
    {
        return ShapeType switch
        {
            ShapeType.Rectangle => CreateRectanglePath(ClientRectangle),
            ShapeType.Circular => CreateCircularPath(ClientRectangle),
            ShapeType.Pill => DrawHelper.CreatePillPath(ClientRectangle, ClientRectangle.Height > ClientRectangle.Width),
            _ => DrawHelper.CreateRoundedPath(ClientRectangle, _radius)
        };
    }

    private static GraphicsPath CreateRectanglePath(Rectangle rect)
    {
        var path = new GraphicsPath();
        path.AddRectangle(rect);
        return path;
    }

    private static GraphicsPath CreateCircularPath(Rectangle rect)
    {
        var path = new GraphicsPath();
        int d = Math.Min(rect.Width, rect.Height);
        path.AddEllipse((rect.Width - d) / 2, (rect.Height - d) / 2, d, d);
        return path;
    }

    /// <summary>
    /// Builds a path inset by the border thickness.
    /// </summary>
    protected GraphicsPath BuildInnerPath(int inset = 0)
    {
        var rect = ClientRectangle;
        int offset = inset + _borderThickness;
        rect.X += offset;
        rect.Y += offset;
        rect.Width -= offset * 2;
        rect.Height -= offset * 2;
        return ShapeType switch
        {
            ShapeType.Rectangle => CreateRectanglePath(rect),
            ShapeType.Circular => CreateCircularPath(rect),
            ShapeType.Pill => DrawHelper.CreatePillPath(rect, rect.Height > rect.Width),
            _ => DrawHelper.CreateRoundedPath(rect, _radius)
        };
    }

    /// <summary>
    /// Draws the background with optional gradient, respecting shape and radius.
    /// </summary>
    protected void DrawBackground(Graphics g, GraphicsPath path, Color color1, Color color2, LinearGradientMode mode = LinearGradientMode.Vertical)
    {
        using var brush = new LinearGradientBrush(path.GetBounds(), color1, color2, mode);
        g.FillPath(brush, path);
    }

    /// <summary>
    /// Draws a solid background.
    /// </summary>
    protected void DrawBackground(Graphics g, GraphicsPath path, Color color)
    {
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }

    /// <summary>
    /// Draws the border.
    /// </summary>
    protected void DrawBorder(Graphics g, GraphicsPath path, Color color, int thickness = 0, PenAlignment alignment = PenAlignment.Inset)
    {
        if (thickness <= 0) return;
        using var pen = new Pen(color, thickness) { Alignment = alignment };
        g.DrawPath(pen, path);
    }

    /// <summary>
    /// Draws a focus ring.
    /// </summary>
    protected void DrawFocusRing(Graphics g, GraphicsPath path, Color color, int thickness = 2, float offset = 2f, DashStyle dashStyle = DashStyle.Solid)
    {
        if (!Focused) return;
        using var pen = new Pen(color, thickness) { Alignment = PenAlignment.Inset, DashStyle = dashStyle };
        using var focusPath = (GraphicsPath)path.Clone();
        // Inflate path for focus ring
        using var matrix = new System.Drawing.Drawing2D.Matrix();
        matrix.Translate(offset, offset);
        focusPath.Transform(matrix);
        g.DrawPath(pen, focusPath);
    }

    /// <summary>
    /// Draws text within the bounds.
    /// </summary>
    protected void DrawText(Graphics g, string text, Font font, Brush brush, RectangleF bounds, ContentAlignment alignment, StringTrimming trimming = StringTrimming.EllipsisCharacter)
    {
        if (string.IsNullOrEmpty(text)) return;
        using var sf = new StringFormat { Trimming = trimming, FormatFlags = StringFormatFlags.NoWrap };
        TextHelper.SetStringAlign(sf, alignment);
        g.DrawString(text, font, brush, bounds, sf);
    }

    /// <summary>
    /// Gets the visual state for color selection.
    /// </summary>
    protected ControlVisualState GetVisualState()
    {
        if (!Enabled) return ControlVisualState.Disabled;
        if (IsPressed) return ControlVisualState.Pressed;
        if (IsHovered) return ControlVisualState.Hover;
        if (Focused) return ControlVisualState.Focused;
        return ControlVisualState.Normal;
    }

    /// <summary>
    /// Gets colors for the current visual state.
    /// </summary>
    protected (Color back1, Color back2, Color fore, Color border) GetStateColors(
        Color normalBack1, Color normalBack2,
        Color hoverBack1, Color hoverBack2,
        Color pressBack1, Color pressBack2,
        Color normalFore, Color hoverFore, Color pressFore,
        Color normalBorder, Color hoverBorder, Color pressBorder)
    {
        var state = GetVisualState();
        return state switch
        {
            ControlVisualState.Hover => (hoverBack1, hoverBack2, hoverFore, hoverBorder),
            ControlVisualState.Pressed => (pressBack1, pressBack2, pressFore, pressBorder),
            ControlVisualState.Disabled => (ZidimiStyle.DisabledBackground, ZidimiStyle.DisabledBackground, ZidimiStyle.DisabledText, ZidimiStyle.DisabledBorder),
            _ => (normalBack1, normalBack2, normalFore, normalBorder)
        };
    }

    // ----- IZidimiControlVisual implementation -----

    /// <inheritdoc />
#pragma warning disable CS0067 // Raised by controls that forward theme change requests to the application.
    public event EventHandler? ThemeChangedRequest;
#pragma warning restore CS0067

    /// <inheritdoc />
    public void RefreshTheme()
    {
        OnThemeChanged(new ThemeChangedEventArgs(ZidimiStyle.Mode, ZidimiStyle.Current, ThemeChangeReason.ModeChanged));
        Invalidate();
    }
}

/// <summary>
/// Interface for controls that support visual theming.
/// </summary>
public interface IZidimiControlVisual
{
    /// <summary>
    /// Event raised when theme change is requested.
    /// </summary>
    event EventHandler? ThemeChangedRequest;

    /// <summary>
    /// Refreshes the theme.
    /// </summary>
    void RefreshTheme();
}