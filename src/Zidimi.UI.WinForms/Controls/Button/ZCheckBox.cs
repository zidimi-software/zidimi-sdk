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

namespace Zidimi.UI.WinForms.Controls.Button;

/// <summary>
/// Modern checkbox control with three states (Unchecked, Checked, Indeterminate),
/// ripple animation, and theme-aware styling.
/// </summary>
[ToolboxBitmap(typeof(CheckBox))]
[DefaultEvent("CheckedChanged")]
public class ZCheckBox : ZControl
{
    #region Fields

    private CheckState _checkState = CheckState.Unchecked;
    private CheckBoxStyle _style = CheckBoxStyle.Standard;
    private bool _autoCheck = true;
    private ContentAlignment _textAlign = ContentAlignment.MiddleLeft;
    private int _boxSize = 20;
    private int _textSpacing = 8;
    private bool _useVisualStyleBackColor = false;

    // Custom color tracking
    private bool _customColors = false;

    // Colors per state
    private Color _boxBackNormal, _boxBackHover, _boxBackPress;
    private Color _boxBorderNormal, _boxBorderHover, _boxBorderPress;
    private Color _checkColor, _checkDisabledColor;
    private Color _indeterminateColor;
    private Color _textNormal, _textHover, _textPress, _textDisabled;

    // Ripple
    private Color _rippleColor = ZidimiStyle.Primary;
    private Point _rippleOrigin = Point.Empty;

    // Animation
    private float _checkProgress = 0f; // 0 = unchecked, 1 = checked
    private float _indeterminateProgress = 0f;

    // DPI
    private float _dpiScale = 1f;

    #endregion

    #region Events

    /// <summary>
    /// Occurs when the <see cref="CheckState"/> property changes.
    /// </summary>
    [Category("Action")]
    public event EventHandler? CheckedChanged;

    /// <summary>
    /// Occurs when the <see cref="CheckState"/> property changes (provides the new state).
    /// </summary>
    [Category("Action")]
    public event EventHandler<CheckStateEventArgs>? CheckStateChanged;

    #endregion

    #region Constructor

    public ZCheckBox()
    {
        Size = new Size(150, 24);
        MinimumSize = new Size(24, 24);
        Cursor = Cursors.Hand;
        TabStop = true;

        Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);

        AnimationManager.Singular = true;
        AnimationManager.Increment = 0.15;
        AnimationManager.AnimationType = AnimationType.EaseOut;
        AnimationManager.AnimationProgress += (_, _) => Invalidate();

        RefreshPalette();
    }

    #endregion

    #region Properties - Style & Layout

    [Category("Appearance"), DefaultValue(CheckState.Unchecked)]
    public CheckState CheckState
    {
        get => _checkState;
        set
        {
            if (_checkState == value) return;
            _checkState = value;
            UpdateAnimationTargets();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
            CheckStateChanged?.Invoke(this, new CheckStateEventArgs(_checkState));
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(false)]
    public bool Checked
    {
        get => _checkState == CheckState.Checked;
        set => CheckState = value ? CheckState.Checked : CheckState.Unchecked;
    }

    [Category("Appearance"), DefaultValue(CheckBoxStyle.Standard)]
    public CheckBoxStyle Style
    {
        get => _style;
        set { if (_style == value) return; _style = value; RefreshPalette(); Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AutoCheck
    {
        get => _autoCheck;
        set => _autoCheck = value;
    }

    [Category("Layout"), DefaultValue(ContentAlignment.MiddleLeft)]
    public ContentAlignment TextAlign
    {
        get => _textAlign;
        set { if (_textAlign == value) return; _textAlign = value; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(20)]
    public int BoxSize
    {
        get => _boxSize;
        set { _boxSize = Math.Max(14, value); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(8)]
    public int TextSpacing
    {
        get => _textSpacing;
        set { _textSpacing = Math.Max(0, value); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue("")]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", typeof(System.Drawing.Design.UITypeEditor))]
    [AllowNull]
    public override string Text
    {
        get => base.Text;
        set { base.Text = value ?? ""; Invalidate(); }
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

    [Category("Colors")] public Color BoxBackNormalColor { get => _boxBackNormal; set { _boxBackNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BoxBackHoverColor { get => _boxBackHover; set { _boxBackHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BoxBackPressColor { get => _boxBackPress; set { _boxBackPress = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color BoxBorderNormalColor { get => _boxBorderNormal; set { _boxBorderNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BoxBorderHoverColor { get => _boxBorderHover; set { _boxBorderHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BoxBorderPressColor { get => _boxBorderPress; set { _boxBorderPress = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color CheckColor { get => _checkColor; set { _checkColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color CheckDisabledColor { get => _checkDisabledColor; set { _checkDisabledColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color IndeterminateColor { get => _indeterminateColor; set { _indeterminateColor = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color TextNormalColor { get => _textNormal; set { _textNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TextHoverColor { get => _textHover; set { _textHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TextPressColor { get => _textPress; set { _textPress = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TextDisabledColor { get => _textDisabled; set { _textDisabled = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color RippleColor { get => _rippleColor; set { _rippleColor = value; Invalidate(); } }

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

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && Enabled)
        {
            _rippleOrigin = e.Location;
            if (AnimationMode == AnimationMode.Ripple) AnimationManager.StartAnimation(AnimationDirection.In, _rippleOrigin);
            else if (AnimationMode == AnimationMode.Scale) AnimationManager.StartAnimation(AnimationDirection.In);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && Enabled && _autoCheck && ClientRectangle.Contains(e.Location))
        {
            CycleCheckState();
            if (AnimationMode == AnimationMode.Ripple) AnimationManager.StartAnimation(AnimationDirection.In, e.Location);
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (AnimationMode == AnimationMode.Ripple) AnimationManager.StartAnimation(AnimationDirection.In, e.Location);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && Enabled)
        {
            e.Handled = true;
            CycleCheckState();
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (AnimationMode == AnimationMode.ColorTransition || AnimationMode == AnimationMode.Fade) AnimationManager.StartAnimation(AnimationDirection.In);
        else if (AnimationMode == AnimationMode.Scale) AnimationManager.StartAnimation(AnimationDirection.In);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (AnimationMode == AnimationMode.ColorTransition || AnimationMode == AnimationMode.Fade) AnimationManager.StartAnimation(AnimationDirection.Out);
        else if (AnimationMode == AnimationMode.Scale) AnimationManager.StartAnimation(AnimationDirection.Out);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;

        // Get interpolated colors
        var (boxBack, boxBorder, checkClr, indeterminateClr, textColor) = GetCurrentColors();

        // Layout
        RectangleF bounds = new RectangleF(0, 0, Width, Height);
        int boxY = (int)(bounds.Top + (bounds.Height - _boxSize) / 2);
        var boxRect = new RectangleF(bounds.Left, boxY, _boxSize, _boxSize);

        // Text rectangle
        RectangleF textRect = bounds;
        textRect.X = boxRect.Right + _textSpacing;
        textRect.Width -= _boxSize + _textSpacing;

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

                // Translate to 0,0 for off-screen drawing
                bg.TranslateTransform(-bmpX, -bmpY);

                // Draw box background
                DrawBoxBackground(bg, boxRect, boxBack, boxBorder);

                // Draw check/indeterminate mark
                if (_checkState == CheckState.Checked)
                    DrawCheckMark(bg, boxRect, checkClr);
                else if (_checkState == CheckState.Indeterminate)
                    DrawIndeterminateMark(bg, boxRect, indeterminateClr);

                // Draw text
                if (!string.IsNullOrEmpty(Text))
                    DrawCheckBoxText(bg, textRect, textColor);

                // Ripple effect
                if (AnimationMode == AnimationMode.Ripple && AnimationManager.IsAnimating)
                    DrawRipple(bg, boxRect);
            }

            // ===== 1:1 Pixel copy - no blur =====
            DrawHelper.ApplyPixelPerfectCopy(g);
            g.DrawImage(bmp, new Rectangle(bmpX, bmpY, bmpW, bmpH), new Rectangle(0, 0, bmpW, bmpH), GraphicsUnit.Pixel);
        }

        // Focus ring (drawn on top, not in off-screen buffer)
        if (Focused)
        {
            using var focusPath = DrawHelper.CreateRoundedPath(boxRect, new CornerRadius(4));
            DrawFocusRing(g, focusPath, ZidimiStyle.FocusRing, 2, 3, DashStyle.Dot);
        }
    }

    #endregion

    #region Painting Helpers

    private void DrawBoxBackground(Graphics g, RectangleF rect, Color backColor, Color borderColor)
    {
        float radius = _style == CheckBoxStyle.Rounded ? 4f : _style == CheckBoxStyle.Circular ? rect.Height / 2f : 0f;
        using var path = DrawHelper.CreateRoundedPath(rect, new CornerRadius((int)radius));

        // Background
        using (var brush = new SolidBrush(backColor))
            g.FillPath(brush, path);

        // Border
        if (BorderThickness > 0 || _style != CheckBoxStyle.Filled)
        {
            int thickness = BorderThickness > 0 ? BorderThickness : (_style == CheckBoxStyle.Filled ? 0 : 2);
            if (thickness > 0)
            {
                using var pen = new Pen(borderColor, thickness) { Alignment = PenAlignment.Inset };
                g.DrawPath(pen, path);
            }
        }
    }

    private void DrawCheckMark(Graphics g, RectangleF boxRect, Color color)
    {
        // Animate check mark appearance
        float progress = AnimationManager.IsAnimating && _checkState == CheckState.Checked
            ? (float)AnimationManager.GetProgress()
            : _checkProgress;

        if (progress <= 0) return;

        // Check mark path (two lines forming a check)
        float cx = boxRect.X + boxRect.Width / 2f;
        float cy = boxRect.Y + boxRect.Height / 2f;
        float size = Math.Min(boxRect.Width, boxRect.Height) * 0.45f;

        // Points for the check mark: start -> middle -> end
        float startX = cx - size * 0.5f;
        float startY = cy;
        float midX = cx - size * 0.1f;
        float midY = cy + size * 0.3f;
        float endX = cx + size * 0.6f;
        float endY = cy - size * 0.5f;

        // Draw animated: first segment, then second
        using var pen = new Pen(color, Math.Max(2, _boxSize / 9f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        if (progress < 0.5f)
        {
            // First segment animating
            float t = progress * 2f;
            float curX = startX + (midX - startX) * t;
            float curY = startY + (midY - startY) * t;
            g.DrawLine(pen, startX, startY, curX, curY);
        }
        else
        {
            // First segment complete, second segment animating
            g.DrawLine(pen, startX, startY, midX, midY);
            float t = (progress - 0.5f) * 2f;
            float curX = midX + (endX - midX) * t;
            float curY = midY + (endY - midY) * t;
            g.DrawLine(pen, midX, midY, curX, curY);
        }
    }

    private void DrawIndeterminateMark(Graphics g, RectangleF boxRect, Color color)
    {
        // Animate indeterminate mark (horizontal line)
        float progress = AnimationManager.IsAnimating && _checkState == CheckState.Indeterminate
            ? (float)AnimationManager.GetProgress()
            : _indeterminateProgress;

        if (progress <= 0) return;

        float cx = boxRect.X + boxRect.Width / 2f;
        float cy = boxRect.Y + boxRect.Height / 2f;
        float halfWidth = boxRect.Width * 0.3f * progress;

        using var pen = new Pen(color, Math.Max(2, _boxSize / 9f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        g.DrawLine(pen, cx - halfWidth, cy, cx + halfWidth, cy);
    }

    private void DrawCheckBoxText(Graphics g, RectangleF bounds, Color color)
    {
        using var brush = new SolidBrush(color);
        DrawText(g, Text, Font, brush, bounds, _textAlign);
    }

    private void DrawRipple(Graphics g, RectangleF boxRect)
    {
        for (int i = 0; i < AnimationManager.AnimationCount; i++)
        {
            double progress = AnimationManager.GetProgress(i);
            Point origin = AnimationManager.GetSource(i);

            // Ripple centered on checkbox
            float cx = boxRect.X + boxRect.Width / 2f;
            float cy = boxRect.Y + boxRect.Height / 2f;
            float maxRadius = (float)Math.Sqrt(boxRect.Width * boxRect.Width + boxRect.Height * boxRect.Height);
            float radius = (float)(progress * maxRadius);
            int alpha = (int)((1 - progress) * 60);

            if (radius > 0 && alpha > 0)
            {
                using var brush = new SolidBrush(Color.FromArgb(alpha, _rippleColor));
                g.FillEllipse(brush, cx - radius, cy - radius, radius * 2, radius * 2);
            }
        }
    }

    private (Color boxBack, Color boxBorder, Color check, Color indeterminate, Color text) GetCurrentColors()
    {
        // Color transition animation
        if ((AnimationMode == AnimationMode.ColorTransition || AnimationMode == AnimationMode.Fade) && AnimationManager.IsAnimating)
        {
            double progress = AnimationManager.GetProgress();
            return (
                ColorHelper.Lerp(_boxBackNormal, _boxBackHover, (float)progress),
                ColorHelper.Lerp(_boxBorderNormal, _boxBorderHover, (float)progress),
                ColorHelper.Lerp(_checkColor, _checkColor, (float)progress),
                ColorHelper.Lerp(_indeterminateColor, _indeterminateColor, (float)progress),
                ColorHelper.Lerp(_textNormal, _textHover, (float)progress)
            );
        }

        // Scale animation (slight scale on hover/press)
        if (AnimationMode == AnimationMode.Scale && AnimationManager.IsAnimating)
        {
            double progress = AnimationManager.GetProgress();
            // Handled in visual state
        }

        var state = GetVisualState();
        return state switch
        {
            ControlVisualState.Hover => (_boxBackHover, _boxBorderHover, _checkColor, _indeterminateColor, _textHover),
            ControlVisualState.Pressed => (_boxBackPress, _boxBorderPress, _checkColor, _indeterminateColor, _textPress),
            ControlVisualState.Disabled => (ZidimiStyle.DisabledBackground, ZidimiStyle.DisabledBorder, _checkDisabledColor, _checkDisabledColor, _textDisabled),
            _ => (_boxBackNormal, _boxBorderNormal, _checkColor, _indeterminateColor, _textNormal)
        };
    }

    private void UpdateAnimationTargets()
    {
        // Reset progress and start animation for state change
        _checkProgress = _checkState == CheckState.Checked ? 1f : 0f;
        _indeterminateProgress = _checkState == CheckState.Indeterminate ? 1f : 0f;

        if (AnimationMode != AnimationMode.None)
        {
            AnimationManager.StartAnimation(AnimationDirection.In);
        }
    }

    private void CycleCheckState()
    {
        CheckState = _checkState switch
        {
            CheckState.Unchecked => CheckState.Checked,
            CheckState.Checked => CheckState.Unchecked,
            CheckState.Indeterminate => CheckState.Unchecked,
            _ => CheckState.Unchecked
        };
    }

    #endregion

    #region Palette Management

    public void RefreshPalette()
    {
        if (_customColors) return;

        switch (_style)
        {
            case CheckBoxStyle.Standard:
            case CheckBoxStyle.Rounded:
                _boxBackNormal = ZidimiStyle.Background;
                _boxBackHover = ZidimiStyle.BackgroundHover;
                _boxBackPress = ZidimiStyle.BackgroundPress;
                _boxBorderNormal = ZidimiStyle.Border;
                _boxBorderHover = ZidimiStyle.Primary;
                _boxBorderPress = ZidimiStyle.PrimaryPress;
                _checkColor = ZidimiStyle.Primary;
                _checkDisabledColor = ZidimiStyle.DisabledText;
                _indeterminateColor = ZidimiStyle.Primary;
                _textNormal = ZidimiStyle.TextPrimary;
                _textHover = ZidimiStyle.TextPrimary;
                _textPress = ZidimiStyle.Primary;
                _textDisabled = ZidimiStyle.DisabledText;
                _rippleColor = ZidimiStyle.Primary;
                break;

            case CheckBoxStyle.Filled:
                _boxBackNormal = ZidimiStyle.BackgroundSecondary;
                _boxBackHover = ColorHelper.Lerp(ZidimiStyle.BackgroundSecondary, ZidimiStyle.Primary, 0.15f);
                _boxBackPress = ColorHelper.Lerp(ZidimiStyle.BackgroundSecondary, ZidimiStyle.Primary, 0.3f);
                _boxBorderNormal = ZidimiStyle.Border;
                _boxBorderHover = ZidimiStyle.Primary;
                _boxBorderPress = ZidimiStyle.PrimaryPress;
                _checkColor = ZidimiStyle.TextOnPrimary;
                _checkDisabledColor = ZidimiStyle.DisabledText;
                _indeterminateColor = ZidimiStyle.TextOnPrimary;
                _textNormal = ZidimiStyle.TextPrimary;
                _textHover = ZidimiStyle.TextPrimary;
                _textPress = ZidimiStyle.Primary;
                _textDisabled = ZidimiStyle.DisabledText;
                _rippleColor = ZidimiStyle.Primary;
                break;

            case CheckBoxStyle.Circular:
                _boxBackNormal = ZidimiStyle.Background;
                _boxBackHover = ZidimiStyle.BackgroundHover;
                _boxBackPress = ZidimiStyle.BackgroundPress;
                _boxBorderNormal = ZidimiStyle.Border;
                _boxBorderHover = ZidimiStyle.Primary;
                _boxBorderPress = ZidimiStyle.PrimaryPress;
                _checkColor = ZidimiStyle.Primary;
                _checkDisabledColor = ZidimiStyle.DisabledText;
                _indeterminateColor = ZidimiStyle.Primary;
                _textNormal = ZidimiStyle.TextPrimary;
                _textHover = ZidimiStyle.TextPrimary;
                _textPress = ZidimiStyle.Primary;
                _textDisabled = ZidimiStyle.DisabledText;
                _rippleColor = ZidimiStyle.Primary;
                break;

            case CheckBoxStyle.Outline:
                _boxBackNormal = Color.Transparent;
                _boxBackHover = Color.FromArgb(15, ZidimiStyle.Primary);
                _boxBackPress = Color.FromArgb(30, ZidimiStyle.Primary);
                _boxBorderNormal = ZidimiStyle.Border;
                _boxBorderHover = ZidimiStyle.Primary;
                _boxBorderPress = ZidimiStyle.PrimaryPress;
                _checkColor = ZidimiStyle.Primary;
                _checkDisabledColor = ZidimiStyle.DisabledText;
                _indeterminateColor = ZidimiStyle.Primary;
                _textNormal = ZidimiStyle.TextPrimary;
                _textHover = ZidimiStyle.TextPrimary;
                _textPress = ZidimiStyle.Primary;
                _textDisabled = ZidimiStyle.DisabledText;
                _rippleColor = ZidimiStyle.Primary;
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
/// CheckBox visual styles.
/// </summary>
public enum CheckBoxStyle
{
    /// <summary>Standard square with border.</summary>
    Standard = 0,

    /// <summary>Rounded corners.</summary>
    Rounded = 1,

    /// <summary>Filled background with border.</summary>
    Filled = 2,

    /// <summary>Circular checkbox.</summary>
    Circular = 3,

    /// <summary>Outline only, transparent background.</summary>
    Outline = 4,
}

/// <summary>
/// Event arguments for CheckState changes.
/// </summary>
public class CheckStateEventArgs : EventArgs
{
    public CheckState CheckState { get; }

    public CheckStateEventArgs(CheckState checkState)
    {
        CheckState = checkState;
    }
}
