using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using WinFormsTextBox = System.Windows.Forms.TextBox;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Input;

/// <summary>
/// Modern text box with placeholder, icon, validation states, and animations.
/// </summary>
[ToolboxBitmap(typeof(WinFormsTextBox))]
[DefaultEvent("TextChanged")]
public class ZTextBox : ZControl
{
    #region Fields

    private string _placeholder = "";
    private Color _placeholderColor = ZidimiStyle.TextDisabled;
    private Image? _leadingIcon, _trailingIcon;
    private int _iconSize = 20;
    private int _iconPadding = 12;

    private bool _useSystemPasswordChar = false;
    private char _passwordChar = '●';

    private TextBoxState _state = TextBoxState.Normal;
    private bool _hasFocus = false;
    private bool _isReadOnly = false;

    // Validation
    private bool _showValidation = false;
    private TextBoxValidationState _validationState = TextBoxValidationState.None;
    private string _validationMessage = "";

    // Animation
    private float _borderAlpha = 0.3f;
    private float _placeholderAlpha = 1f;

    // Internal text storage
    private string _text = "";

    #endregion

    #region Constructor

    public ZTextBox()
    {
        Size = new Size(200, 40);
        MinimumSize = new Size(60, 32);
        Font = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
        TabStop = true;

        AnimationManager.Singular = true;
        AnimationManager.Increment = 0.08;
        AnimationManager.AnimationType = AnimationType.EaseOut;
        AnimationManager.AnimationProgress += (_, _) => Invalidate();
    }

    #endregion

    #region Properties

    [Category("Appearance"), DefaultValue("")]
    public string Placeholder
    {
        get => _placeholder;
        set { _placeholder = value ?? ""; Invalidate(); }
    }

    [Category("Appearance")]
    public Color PlaceholderColor
    {
        get => _placeholderColor;
        set { _placeholderColor = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(null)]
    public Image? LeadingIcon
    {
        get => _leadingIcon;
        set { _leadingIcon = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(null)]
    public Image? TrailingIcon
    {
        get => _trailingIcon;
        set { _trailingIcon = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(20)]
    public int IconSize
    {
        get => _iconSize;
        set { _iconSize = Math.Max(8, value); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(12)]
    public int IconPadding
    {
        get => _iconPadding;
        set { _iconPadding = Math.Max(0, value); Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool UseSystemPasswordChar
    {
        get => _useSystemPasswordChar;
        set { _useSystemPasswordChar = value; Invalidate(); }
    }

    [Category("Behavior"), DefaultValue('●')]
    public char PasswordChar
    {
        get => _passwordChar;
        set { _passwordChar = value; Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool ReadOnly
    {
        get => _isReadOnly;
        set { _isReadOnly = value; Invalidate(); }
    }

    [Category("Appearance")]
    public override string Text
    {
        get => _text;
        set
        {
            if (_text == value) return;
            _text = value ?? "";
            Invalidate();
            OnTextChanged(EventArgs.Empty);
        }
    }

    [Category("Validation")]
    public bool ShowValidation
    {
        get => _showValidation;
        set { _showValidation = value; Invalidate(); }
    }

    [Category("Validation")]
    public TextBoxValidationState ValidationState
    {
        get => _validationState;
        set { _validationState = value; Invalidate(); }
    }

    [Category("Validation")]
    public string ValidationMessage
    {
        get => _validationMessage;
        set { _validationMessage = value ?? ""; Invalidate(); }
    }

    #endregion

    #region Enums

    private enum TextBoxState { Normal, Hover, Focused, Disabled }
    public enum TextBoxValidationState { None, Success, Warning, Error }

    #endregion

    #region Core Overrides

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ImeMode = ImeMode.On;
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (Enabled && !_hasFocus) _state = TextBoxState.Hover;
        AnimationManager.StartAnimation(AnimationDirection.In);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (Enabled && !_hasFocus) _state = TextBoxState.Normal;
        AnimationManager.StartAnimation(AnimationDirection.Out);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _hasFocus = true;
        _state = TextBoxState.Focused;
        AnimationManager.StartAnimation(AnimationDirection.In);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        _hasFocus = false;
        _state = Enabled ? TextBoxState.Normal : TextBoxState.Disabled;
        AnimationManager.StartAnimation(AnimationDirection.Out);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _state = Enabled ? TextBoxState.Normal : TextBoxState.Disabled;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        DrawHelper.ApplyQualityGraphics(g);

        var bounds = ClientRectangle;
        var path = BuildInnerPath();

        // Determine colors based on state
        Color backColor, borderColor, textColor, placeholderColor;

        if (!Enabled)
        {
            backColor = ZidimiStyle.DisabledBackground;
            borderColor = ZidimiStyle.DisabledBorder;
            textColor = ZidimiStyle.DisabledText;
            placeholderColor = ZidimiStyle.DisabledText;
        }
        else if (_validationState == TextBoxValidationState.Error && _showValidation)
        {
            backColor = Color.FromArgb(30, ZidimiStyle.Error);
            borderColor = ZidimiStyle.Error;
            textColor = ZidimiStyle.TextPrimary;
            placeholderColor = ZidimiStyle.TextDisabled;
        }
        else if (_validationState == TextBoxValidationState.Warning && _showValidation)
        {
            backColor = Color.FromArgb(30, ZidimiStyle.Warning);
            borderColor = ZidimiStyle.Warning;
            textColor = ZidimiStyle.TextPrimary;
            placeholderColor = ZidimiStyle.TextDisabled;
        }
        else if (_validationState == TextBoxValidationState.Success && _showValidation)
        {
            backColor = Color.FromArgb(30, ZidimiStyle.Success);
            borderColor = ZidimiStyle.Success;
            textColor = ZidimiStyle.TextPrimary;
            placeholderColor = ZidimiStyle.TextDisabled;
        }
        else if (_hasFocus)
        {
            backColor = ZidimiStyle.Background;
            borderColor = ZidimiStyle.FocusRing;
            textColor = ZidimiStyle.TextPrimary;
            placeholderColor = Color.FromArgb(120, ZidimiStyle.TextPrimary);
        }
        else if (IsHovered)
        {
            backColor = ZidimiStyle.BackgroundHover;
            borderColor = ZidimiStyle.BorderHover;
            textColor = ZidimiStyle.TextPrimary;
            placeholderColor = ZidimiStyle.TextDisabled;
        }
        else
        {
            backColor = ZidimiStyle.Background;
            borderColor = Color.FromArgb((int)(ZidimiStyle.Border.A * _borderAlpha), ZidimiStyle.Border);
            textColor = ZidimiStyle.TextPrimary;
            placeholderColor = _placeholderColor;
        }

        // Background
        using (var bgBrush = new SolidBrush(backColor))
            g.FillPath(bgBrush, path);

        // Border
        if (BorderThickness > 0)
        {
            float thickness = _hasFocus ? BorderThickness * 1.5f : BorderThickness;
            using var pen = new Pen(borderColor, thickness) { Alignment = PenAlignment.Inset };
            g.DrawPath(pen, path);
        }

        // Content rectangle (inset for border and padding)
        float inset = BorderThickness + 2;
        var contentRect = new RectangleF(
            bounds.X + inset + (_leadingIcon != null ? _iconSize + _iconPadding : Padding.Left),
            bounds.Y + inset,
            bounds.Width - inset * 2 - (_leadingIcon != null ? _iconSize + _iconPadding : 0) - (_trailingIcon != null ? _iconSize + _iconPadding : 0) - Padding.Right,
            bounds.Height - inset * 2);

        // Leading icon
        if (_leadingIcon != null)
        {
            var iconRect = new RectangleF(
                bounds.X + inset + _iconPadding,
                bounds.Y + (bounds.Height - _iconSize) / 2f,
                _iconSize, _iconSize);
            DrawHelper.DrawImageAlpha(g, _leadingIcon, iconRect, _hasFocus ? 1f : 0.6f);
        }

        // Trailing icon
        if (_trailingIcon != null)
        {
            var iconRect = new RectangleF(
                bounds.Right - inset - _iconPadding - _iconSize,
                bounds.Y + (bounds.Height - _iconSize) / 2f,
                _iconSize, _iconSize);
            DrawHelper.DrawImageAlpha(g, _trailingIcon, iconRect, _hasFocus ? 1f : 0.6f);
        }

        // Text or placeholder
        string displayText = string.IsNullOrEmpty(_text) ? _placeholder : _text;
        bool isPlaceholder = string.IsNullOrEmpty(_text);
        Color foreColor = isPlaceholder ? placeholderColor : textColor;

        // Password masking
        if (!isPlaceholder && _useSystemPasswordChar)
            displayText = new string(_passwordChar, displayText.Length);

        if (!string.IsNullOrEmpty(displayText))
        {
            using var brush = new SolidBrush(foreColor);
            using var sf = new StringFormat
            {
                Alignment = StringAlignment.Near,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            };
            g.DrawString(displayText, Font, brush, contentRect, sf);
        }

        // Validation message (drawn below control in layout)
        // This would typically be handled by a parent container
    }

    #endregion

    #region Cleanup

    protected override void Dispose(bool disposing)
    {
        if (disposing) AnimationManager.Dispose();
        base.Dispose(disposing);
    }

    #endregion
}