using System;
using System.Collections.Generic;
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
/// Modern radio button control with group support, smooth animations, and theme-aware styling.
/// Only one radio button in a group can be checked at a time.
/// </summary>
[ToolboxBitmap(typeof(RadioButton))]
[DefaultEvent("CheckedChanged")]
public class ZRadioButton : ZControl
{
    #region Fields

    private bool _checked = false;
    private RadioButtonStyle _style = RadioButtonStyle.Standard;
    private bool _autoCheck = true;
    private ContentAlignment _textAlign = ContentAlignment.MiddleLeft;
    private int _buttonSize = 20;
    private int _textSpacing = 8;
    private string _groupName = "";

    // Static group management
    private static readonly Dictionary<string, List<WeakReference<ZRadioButton>>> _groups = new(StringComparer.OrdinalIgnoreCase);

    // Custom color tracking
    private bool _customColors = false;

    // Colors per state
    private Color _buttonBackNormal, _buttonBackHover, _buttonBackPress;
    private Color _buttonBorderNormal, _buttonBorderHover, _buttonBorderPress;
    private Color _dotColor, _dotDisabledColor;
    private Color _textNormal, _textHover, _textPress, _textDisabled;

    // Ripple
    private Color _rippleColor = ZidimiStyle.Primary;
    private Point _rippleOrigin = Point.Empty;

    // Animation
    private float _dotProgress = 0f; // 0 = unchecked, 1 = checked

    // DPI
    private float _dpiScale = 1f;

    #endregion

    #region Events

    /// <summary>
    /// Occurs when the <see cref="Checked"/> property changes.
    /// </summary>
    [Category("Action")]
    public event EventHandler? CheckedChanged;

    #endregion

    #region Constructor

    public ZRadioButton()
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

    [Category("Appearance"), DefaultValue(false)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            if (value)
            {
                SetChecked(true);
            }
            else if (_autoCheck)
            {
                // Can't uncheck via property if AutoCheck is true (would need another in group to check)
                return;
            }
            else
            {
                _checked = false;
                _dotProgress = 0f;
                CheckedChanged?.Invoke(this, EventArgs.Empty);
                Invalidate();
            }
        }
    }

    [Category("Appearance"), DefaultValue(RadioButtonStyle.Standard)]
    public RadioButtonStyle Style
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
    public int ButtonSize
    {
        get => _buttonSize;
        set { _buttonSize = Math.Max(14, value); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(8)]
    public int TextSpacing
    {
        get => _textSpacing;
        set { _textSpacing = Math.Max(0, value); Invalidate(); }
    }

    [Category("Behavior"), DefaultValue("")]
    public string GroupName
    {
        get => _groupName;
        set
        {
            if (_groupName == value) return;
            // Remove from old group
            if (!string.IsNullOrEmpty(_groupName))
                RemoveFromGroup(_groupName, this);
            _groupName = value ?? "";
            // Add to new group
            if (!string.IsNullOrEmpty(_groupName) && _checked)
                AddToGroup(_groupName, this);
        }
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

    [Category("Colors")] public Color ButtonBackNormalColor { get => _buttonBackNormal; set { _buttonBackNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ButtonBackHoverColor { get => _buttonBackHover; set { _buttonBackHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ButtonBackPressColor { get => _buttonBackPress; set { _buttonBackPress = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color ButtonBorderNormalColor { get => _buttonBorderNormal; set { _buttonBorderNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ButtonBorderHoverColor { get => _buttonBorderHover; set { _buttonBorderHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ButtonBorderPressColor { get => _buttonBorderPress; set { _buttonBorderPress = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color DotColor { get => _dotColor; set { _dotColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color DotDisabledColor { get => _dotDisabledColor; set { _dotDisabledColor = value; _customColors = true; Invalidate(); } }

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

    #region Group Management

    private static void AddToGroup(string groupName, ZRadioButton button)
    {
        if (!_groups.TryGetValue(groupName, out var list))
        {
            list = new List<WeakReference<ZRadioButton>>();
            _groups[groupName] = list;
        }
        list.Add(new WeakReference<ZRadioButton>(button));
        CleanupGroup(groupName);
    }

    private static void RemoveFromGroup(string groupName, ZRadioButton button)
    {
        if (_groups.TryGetValue(groupName, out var list))
        {
            list.RemoveAll(wr => !wr.TryGetTarget(out var btn) || btn == button);
            CleanupGroup(groupName);
        }
    }

    private static void CleanupGroup(string groupName)
    {
        if (_groups.TryGetValue(groupName, out var list))
        {
            list.RemoveAll(wr => !wr.TryGetTarget(out _));
            if (list.Count == 0)
                _groups.Remove(groupName);
        }
    }

    private static IEnumerable<ZRadioButton> GetGroupMembers(string groupName)
    {
        if (_groups.TryGetValue(groupName, out var list))
        {
            foreach (var wr in list)
            {
                if (wr.TryGetTarget(out var btn))
                    yield return btn;
            }
        }
    }

    private void SetChecked(bool value)
    {
        if (_checked == value) return;

        // Uncheck others in group
        if (value && !string.IsNullOrEmpty(_groupName))
        {
            foreach (var other in GetGroupMembers(_groupName))
            {
                if (other != this && other._checked)
                {
                    other._checked = false;
                    other._dotProgress = 0f;
                    other.CheckedChanged?.Invoke(other, EventArgs.Empty);
                    other.Invalidate();
                }
            }
            AddToGroup(_groupName, this);
        }
        else if (!value && !string.IsNullOrEmpty(_groupName))
        {
            RemoveFromGroup(_groupName, this);
        }

        _checked = value;
        _dotProgress = value ? 1f : 0f;

        if (AnimationMode != AnimationMode.None)
            AnimationManager.StartAnimation(AnimationDirection.In);

        CheckedChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    #endregion

    #region Core Overrides

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try { using var g = CreateGraphics(); _dpiScale = g.DpiX / 96f; } catch { _dpiScale = 1f; }
        RefreshPalette();

        // Register with group if checked
        if (_checked && !string.IsNullOrEmpty(_groupName))
            AddToGroup(_groupName, this);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (!string.IsNullOrEmpty(_groupName))
            RemoveFromGroup(_groupName, this);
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
            SetChecked(true);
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
            SetChecked(true);
        }
        // Arrow keys for navigation within group
        else if ((e.KeyCode == Keys.Up || e.KeyCode == Keys.Left || e.KeyCode == Keys.Down || e.KeyCode == Keys.Right) && !string.IsNullOrEmpty(_groupName))
        {
            e.Handled = true;
            NavigateGroup(e.KeyCode == Keys.Up || e.KeyCode == Keys.Left);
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
        var (btnBack, btnBorder, dotClr, textColor) = GetCurrentColors();

        // Layout
        RectangleF bounds = new RectangleF(0, 0, Width, Height);
        int btnY = (int)(bounds.Top + (bounds.Height - _buttonSize) / 2);
        var btnRect = new RectangleF(bounds.Left, btnY, _buttonSize, _buttonSize);

        // Text rectangle
        RectangleF textRect = bounds;
        textRect.X = btnRect.Right + _textSpacing;
        textRect.Width -= _buttonSize + _textSpacing;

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

                // Draw button background (circular)
                DrawButtonBackground(bg, btnRect, btnBack, btnBorder);

                // Draw inner dot
                if (_checked || _dotProgress > 0)
                    DrawInnerDot(bg, btnRect, dotClr);

                // Draw text
                if (!string.IsNullOrEmpty(Text))
                    DrawRadioButtonText(bg, textRect, textColor);

                // Ripple effect
                if (AnimationMode == AnimationMode.Ripple && AnimationManager.IsAnimating)
                    DrawRipple(bg, btnRect);
            }

            // ===== 1:1 Pixel copy - no blur =====
            DrawHelper.ApplyPixelPerfectCopy(g);
            g.DrawImage(bmp, new Rectangle(bmpX, bmpY, bmpW, bmpH), new Rectangle(0, 0, bmpW, bmpH), GraphicsUnit.Pixel);
        }

        // Focus ring (drawn on top, not in off-screen buffer)
        if (Focused)
        {
            using var focusPath = DrawHelper.CreateRoundedPath(btnRect, new CornerRadius((int)(_buttonSize / 2f + 2)));
            DrawFocusRing(g, focusPath, ZidimiStyle.FocusRing, 2, 3, DashStyle.Dot);
        }
    }

    #endregion

    #region Painting Helpers

    private void DrawButtonBackground(Graphics g, RectangleF rect, Color backColor, Color borderColor)
    {
        float radius = rect.Height / 2f;
        using var path = DrawHelper.CreateRoundedPath(rect, new CornerRadius((int)radius));

        // Background
        using (var brush = new SolidBrush(backColor))
            g.FillPath(brush, path);

        // Border
        int thickness = BorderThickness > 0 ? BorderThickness : (_style == RadioButtonStyle.Filled ? 0 : 2);
        if (thickness > 0)
        {
            using var pen = new Pen(borderColor, thickness) { Alignment = PenAlignment.Inset };
            g.DrawPath(pen, path);
        }
    }

    private void DrawInnerDot(Graphics g, RectangleF btnRect, Color color)
    {
        // Animate dot appearance (scale from center)
        float progress = AnimationManager.IsAnimating && _checked
            ? (float)AnimationManager.GetProgress()
            : _dotProgress;

        if (progress <= 0) return;

        // Ease out for spring effect
        float eased = 1f - (1f - progress) * (1f - progress);

        float cx = btnRect.X + btnRect.Width / 2f;
        float cy = btnRect.Y + btnRect.Height / 2f;
        float maxDotSize = btnRect.Width * 0.5f;
        float dotSize = maxDotSize * eased;

        var dotRect = new RectangleF(cx - dotSize / 2f, cy - dotSize / 2f, dotSize, dotSize);

        using var path = DrawHelper.CreateRoundedPath(dotRect, new CornerRadius((int)(dotSize / 2f)));
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }

    private void DrawRadioButtonText(Graphics g, RectangleF bounds, Color color)
    {
        using var brush = new SolidBrush(color);
        DrawText(g, Text, Font, brush, bounds, _textAlign);
    }

    private void DrawRipple(Graphics g, RectangleF btnRect)
    {
        for (int i = 0; i < AnimationManager.AnimationCount; i++)
        {
            double progress = AnimationManager.GetProgress(i);
            Point origin = AnimationManager.GetSource(i);

            // Ripple centered on radio button
            float cx = btnRect.X + btnRect.Width / 2f;
            float cy = btnRect.Y + btnRect.Height / 2f;
            float maxRadius = (float)Math.Sqrt(btnRect.Width * btnRect.Width + btnRect.Height * btnRect.Height);
            float radius = (float)(progress * maxRadius);
            int alpha = (int)((1 - progress) * 60);

            if (radius > 0 && alpha > 0)
            {
                using var brush = new SolidBrush(Color.FromArgb(alpha, _rippleColor));
                g.FillEllipse(brush, cx - radius, cy - radius, radius * 2, radius * 2);
            }
        }
    }

    private (Color btnBack, Color btnBorder, Color dot, Color text) GetCurrentColors()
    {
        // Color transition animation
        if ((AnimationMode == AnimationMode.ColorTransition || AnimationMode == AnimationMode.Fade) && AnimationManager.IsAnimating)
        {
            double progress = AnimationManager.GetProgress();
            return (
                ColorHelper.Lerp(_buttonBackNormal, _buttonBackHover, (float)progress),
                ColorHelper.Lerp(_buttonBorderNormal, _buttonBorderHover, (float)progress),
                _dotColor,
                ColorHelper.Lerp(_textNormal, _textHover, (float)progress)
            );
        }

        var state = GetVisualState();
        return state switch
        {
            ControlVisualState.Hover => (_buttonBackHover, _buttonBorderHover, _dotColor, _textHover),
            ControlVisualState.Pressed => (_buttonBackPress, _buttonBorderPress, _dotColor, _textPress),
            ControlVisualState.Disabled => (ZidimiStyle.DisabledBackground, ZidimiStyle.DisabledBorder, _dotDisabledColor, _textDisabled),
            _ => (_buttonBackNormal, _buttonBorderNormal, _dotColor, _textNormal)
        };
    }

    private void NavigateGroup(bool previous)
    {
        var members = GetGroupMembers(_groupName).ToList();
        if (members.Count <= 1) return;

        int currentIndex = members.IndexOf(this);
        if (currentIndex < 0) return;

        int nextIndex = previous
            ? (currentIndex - 1 + members.Count) % members.Count
            : (currentIndex + 1) % members.Count;

        var next = members[nextIndex];
        if (next != this && next.Enabled)
        {
            next.Focus();
            next.SetChecked(true);
        }
    }

    #endregion

    #region Palette Management

    public void RefreshPalette()
    {
        if (_customColors) return;

        switch (_style)
        {
            case RadioButtonStyle.Standard:
                _buttonBackNormal = ZidimiStyle.Background;
                _buttonBackHover = ZidimiStyle.BackgroundHover;
                _buttonBackPress = ZidimiStyle.BackgroundPress;
                _buttonBorderNormal = ZidimiStyle.Border;
                _buttonBorderHover = ZidimiStyle.Primary;
                _buttonBorderPress = ZidimiStyle.PrimaryPress;
                _dotColor = ZidimiStyle.Primary;
                _dotDisabledColor = ZidimiStyle.DisabledText;
                _textNormal = ZidimiStyle.TextPrimary;
                _textHover = ZidimiStyle.TextPrimary;
                _textPress = ZidimiStyle.Primary;
                _textDisabled = ZidimiStyle.DisabledText;
                _rippleColor = ZidimiStyle.Primary;
                break;

            case RadioButtonStyle.Filled:
                _buttonBackNormal = ZidimiStyle.BackgroundSecondary;
                _buttonBackHover = ColorHelper.Lerp(ZidimiStyle.BackgroundSecondary, ZidimiStyle.Primary, 0.15f);
                _buttonBackPress = ColorHelper.Lerp(ZidimiStyle.BackgroundSecondary, ZidimiStyle.Primary, 0.3f);
                _buttonBorderNormal = ZidimiStyle.Border;
                _buttonBorderHover = ZidimiStyle.Primary;
                _buttonBorderPress = ZidimiStyle.PrimaryPress;
                _dotColor = ZidimiStyle.TextOnPrimary;
                _dotDisabledColor = ZidimiStyle.DisabledText;
                _textNormal = ZidimiStyle.TextPrimary;
                _textHover = ZidimiStyle.TextPrimary;
                _textPress = ZidimiStyle.Primary;
                _textDisabled = ZidimiStyle.DisabledText;
                _rippleColor = ZidimiStyle.Primary;
                break;

            case RadioButtonStyle.Outline:
                _buttonBackNormal = Color.Transparent;
                _buttonBackHover = Color.FromArgb(15, ZidimiStyle.Primary);
                _buttonBackPress = Color.FromArgb(30, ZidimiStyle.Primary);
                _buttonBorderNormal = ZidimiStyle.Border;
                _buttonBorderHover = ZidimiStyle.Primary;
                _buttonBorderPress = ZidimiStyle.PrimaryPress;
                _dotColor = ZidimiStyle.Primary;
                _dotDisabledColor = ZidimiStyle.DisabledText;
                _textNormal = ZidimiStyle.TextPrimary;
                _textHover = ZidimiStyle.TextPrimary;
                _textPress = ZidimiStyle.Primary;
                _textDisabled = ZidimiStyle.DisabledText;
                _rippleColor = ZidimiStyle.Primary;
                break;

            case RadioButtonStyle.Ring:
                _buttonBackNormal = Color.Transparent;
                _buttonBackHover = Color.FromArgb(10, ZidimiStyle.Primary);
                _buttonBackPress = Color.FromArgb(20, ZidimiStyle.Primary);
                _buttonBorderNormal = ZidimiStyle.Border;
                _buttonBorderHover = ZidimiStyle.Primary;
                _buttonBorderPress = ZidimiStyle.PrimaryPress;
                _dotColor = ZidimiStyle.Primary;
                _dotDisabledColor = ZidimiStyle.DisabledText;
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
            if (!string.IsNullOrEmpty(_groupName))
                RemoveFromGroup(_groupName, this);
            AnimationManager.Dispose();
        }
        base.Dispose(disposing);
    }

    #endregion
}

/// <summary>
/// RadioButton visual styles.
/// </summary>
public enum RadioButtonStyle
{
    /// <summary>Standard circular with border.</summary>
    Standard = 0,

    /// <summary>Filled background when checked.</summary>
    Filled = 1,

    /// <summary>Outline only, transparent background.</summary>
    Outline = 2,

    /// <summary>Thin ring style (minimal border).</summary>
    Ring = 3,
}
