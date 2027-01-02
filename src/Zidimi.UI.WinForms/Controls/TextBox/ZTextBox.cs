using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;
using WinFormsTextBox = System.Windows.Forms.TextBox;

namespace Zidimi.UI.WinForms.Controls.TextBox;

/// <summary>
/// Modern text box control with theme support, floating label, validation states,
/// and animations.
/// </summary>
[ToolboxBitmap(typeof(WinFormsTextBox))]
[DefaultEvent("TextChanged")]
public class ZTextBox : ZControl
{
    #region Fields

    private WinFormsTextBox _innerTextBox = null!;
    private string _placeholder = "";
    private string _label = "";
    private bool _showLabel = false;
    private bool _floatLabel = true;
    private bool _showClearButton = false;
    private bool _showPasswordToggle = false;
    private bool _isPassword = false;
    private Image? _leadingIcon;
    private Image? _trailingIcon;
    private Color _labelColor = ZidimiStyle.TextSecondary;
    private Color _placeholderColor = ZidimiStyle.TextDisabled;
    private Color _iconColor = ZidimiStyle.TextSecondary;
    private bool _hasError = false;
    private string _errorText = "";
    private bool _customColors = false;

    // Animation
    private float _labelProgress = 0f;
    private float _borderProgress = 0f;

    #endregion

    #region Constructor

    /// <summary>
    /// Initializes a new instance of the <see cref="ZTextBox"/> class.
    /// </summary>
    public ZTextBox()
    {
        Size = new Size(250, 48);
        MinimumSize = new Size(100, 40);
        Padding = new Padding(12, 8, 12, 8);

        InitializeInnerTextBox();
        OnRefreshTheme();
    }

    private void InitializeInnerTextBox()
    {
        _innerTextBox = new WinFormsTextBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = Color.Transparent,
            ForeColor = ZidimiStyle.TextPrimary,
            Font = Font,
            Location = new Point(Padding.Left, Padding.Top + (_floatLabel && !string.IsNullOrEmpty(_label) ? 16 : 0)),
            Size = new Size(Width - Padding.Horizontal - 40, Height - Padding.Vertical - (_floatLabel && !string.IsNullOrEmpty(_label) ? 16 : 0)),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            TabStop = true,
            Multiline = false,
            UseSystemPasswordChar = _isPassword
        };

        _innerTextBox.TextChanged += (_, _) =>
        {
            Text = _innerTextBox.Text;
            OnTextChanged(EventArgs.Empty);
            UpdateLabelAnimation();
        };

        _innerTextBox.Enter += (_, _) =>
        {
            IsHovered = true;
            AnimationManager.StartAnimation(AnimationDirection.In);
            Invalidate();
        };

        _innerTextBox.Leave += (_, _) =>
        {
            IsHovered = false;
            AnimationManager.StartAnimation(AnimationDirection.Out);
            UpdateLabelAnimation();
            Invalidate();
        };

        _innerTextBox.KeyDown += (_, e) =>
        {
            OnKeyDown(e);
        };

        _innerTextBox.KeyPress += (_, e) =>
        {
            OnKeyPress(e);
        };

        Controls.Add(_innerTextBox);
    }

    #endregion

    #region Properties

    /// <summary>
    /// Gets or sets the text content.
    /// </summary>
    [Category("Appearance"), DefaultValue("")]
    [Description("Text content.")]
    [AllowNull]
    public override string Text
    {
        get => _innerTextBox.Text;
        set
        {
            if (_innerTextBox.Text != value)
            {
                _innerTextBox.Text = value;
                UpdateLabelAnimation();
                Invalidate();
            }
        }
    }

    /// <summary>
    /// Gets or sets the placeholder text.
    /// </summary>
    [Category("Appearance"), DefaultValue("")]
    [Description("Placeholder text when empty.")]
    public string Placeholder
    {
        get => _placeholder;
        set { _placeholder = value ?? ""; Invalidate(); }
    }

    /// <summary>
    /// Gets or sets the floating label text.
    /// </summary>
    [Category("Appearance"), DefaultValue("")]
    [Description("Floating label text.")]
    public string Label
    {
        get => _label;
        set { _label = value ?? ""; UpdateLabelAnimation(); Invalidate(); }
    }

    /// <summary>
    /// Gets or sets whether to show the floating label.
    /// </summary>
    [Category("Appearance"), DefaultValue(false)]
    [Description("Show floating label.")]
    public bool ShowLabel
    {
        get => _showLabel;
        set { _showLabel = value; UpdateLabelAnimation(); Invalidate(); }
    }

    /// <summary>
    /// Gets or sets whether the label should float.
    /// </summary>
    [Category("Appearance"), DefaultValue(true)]
    [Description("Animate label floating.")]
    public bool FloatLabel
    {
        get => _floatLabel;
        set { _floatLabel = value; UpdateLabelAnimation(); Invalidate(); }
    }

    /// <summary>
    /// Gets or sets whether to show clear button.
    /// </summary>
    [Category("Appearance"), DefaultValue(false)]
    [Description("Show clear button when text is not empty.")]
    public bool ShowClearButton
    {
        get => _showClearButton;
        set { _showClearButton = value; Invalidate(); }
    }

    /// <summary>
    /// Gets or sets whether to show password toggle.
    /// </summary>
    [Category("Appearance"), DefaultValue(false)]
    [Description("Show password visibility toggle.")]
    public bool ShowPasswordToggle
    {
        get => _showPasswordToggle;
        set { _showPasswordToggle = value; UpdateInnerTextBox(); Invalidate(); }
    }

    /// <summary>
    /// Gets or sets whether the text is password.
    /// </summary>
    [Category("Behavior"), DefaultValue(false)]
    [Description("Password mode.")]
    public bool UsePasswordChar
    {
        get => _isPassword;
        set { _isPassword = value; UpdateInnerTextBox(); }
    }

    /// <summary>
    /// Gets or sets the leading icon.
    /// </summary>
    [Category("Appearance"), DefaultValue(null)]
    [Description("Leading icon.")]
    public Image? LeadingIcon
    {
        get => _leadingIcon;
        set { _leadingIcon = value; Invalidate(); }
    }

    /// <summary>
    /// Gets or sets the trailing icon.
    /// </summary>
    [Category("Appearance"), DefaultValue(null)]
    [Description("Trailing icon.")]
    public Image? TrailingIcon
    {
        get => _trailingIcon;
        set { _trailingIcon = value; Invalidate(); }
    }

    /// <summary>
    /// Gets or sets the label color.
    /// </summary>
    [Category("Colors")]
    [Description("Label color.")]
    public Color LabelColor
    {
        get => _labelColor;
        set { _labelColor = value; _customColors = true; Invalidate(); }
    }

    /// <summary>
    /// Gets or sets the placeholder color.
    /// </summary>
    [Category("Colors")]
    [Description("Placeholder text color.")]
    public Color PlaceholderColor
    {
        get => _placeholderColor;
        set { _placeholderColor = value; _customColors = true; Invalidate(); }
    }

    /// <summary>
    /// Gets or sets the icon color.
    /// </summary>
    [Category("Colors")]
    [Description("Icon color.")]
    public Color IconColor
    {
        get => _iconColor;
        set { _iconColor = value; _customColors = true; Invalidate(); }
    }

    /// <summary>
    /// Gets or sets whether the control has an error.
    /// </summary>
    [Category("Validation"), DefaultValue(false)]
    [Description("Error state.")]
    public bool HasError
    {
        get => _hasError;
        set { _hasError = value; Invalidate(); }
    }

    /// <summary>
    /// Gets or sets the error message.
    /// </summary>
    [Category("Validation"), DefaultValue("")]
    [Description("Error message.")]
    public string ErrorText
    {
        get => _errorText;
        set { _errorText = value ?? ""; Invalidate(); }
    }

    /// <summary>
    /// Gets the inner TextBox for advanced customization.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public WinFormsTextBox InnerTextBox => _innerTextBox;

    #endregion

    #region Core Overrides

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdateInnerTextBox();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateInnerTextBox();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        _innerTextBox.Font = Font;
        UpdateInnerTextBox();
    }

    protected override void OnForeColorChanged(EventArgs e)
    {
        base.OnForeColorChanged(e);
        _innerTextBox.ForeColor = ForeColor;
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _innerTextBox.Enabled = Enabled;
        Invalidate();
    }

    protected override void OnRefreshTheme()
    {
        if (!_customColors)
        {
            _labelColor = ZidimiStyle.TextSecondary;
            _placeholderColor = ZidimiStyle.TextDisabled;
            _iconColor = ZidimiStyle.TextSecondary;
        }
        _innerTextBox.BackColor = Color.Transparent;
        _innerTextBox.ForeColor = Enabled ? ZidimiStyle.TextPrimary : ZidimiStyle.DisabledText;
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        AnimationManager.StartAnimation(AnimationDirection.In);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        AnimationManager.StartAnimation(AnimationDirection.Out);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        ApplyQualityGraphics(g);

        var bounds = ClientRectangle;
        var path = BuildClientPath();

        // Background
        Color backColor = Enabled ? ZidimiStyle.Background : ZidimiStyle.DisabledBackground;
        using (var brush = new SolidBrush(backColor))
        {
            g.FillPath(brush, path);
        }

        // Border animation
        double animProgress = AnimationManager.IsAnimating ? AnimationManager.GetProgress() : (IsHovered || Focused ? 1.0 : 0.0);
        _borderProgress = (float)animProgress;

        // Determine border color
        Color borderColor;
        if (_hasError)
        {
            borderColor = ZidimiStyle.Error;
        }
        else if (Focused || IsHovered)
        {
            borderColor = ZidimiStyle.Primary;
        }
        else
        {
            borderColor = ZidimiStyle.Border;
        }

        // Draw border with animation
        if (BorderThickness > 0)
        {
            int animatedThickness = BorderThickness + (Focused ? 1 : 0);
            DrawBorder(g, path, borderColor, animatedThickness);
        }

        // Draw floating label
        if (_showLabel && !string.IsNullOrEmpty(_label))
        {
            DrawFloatingLabel(g, bounds);
        }

        // Draw leading icon
        if (_leadingIcon != null)
        {
            DrawLeadingIcon(g, bounds);
        }

        // Draw trailing icon / clear button / password toggle
        if (_trailingIcon != null || _showClearButton || _showPasswordToggle)
        {
            DrawTrailingArea(g, bounds);
        }
    }

    #endregion

    #region Painting Helpers

    private void UpdateInnerTextBox()
    {
        if (_innerTextBox == null) return;

        int labelOffset = (_floatLabel && _showLabel && !string.IsNullOrEmpty(_label)) ? 16 : 0;
        int iconPadding = _leadingIcon != null ? 28 : 0;
        int trailingPadding = (_trailingIcon != null || _showClearButton || _showPasswordToggle) ? 36 : 12;

        _innerTextBox.Location = new Point(Padding.Left + iconPadding, Padding.Top + labelOffset);
        _innerTextBox.Size = new Size(
            Math.Max(50, Width - Padding.Horizontal - iconPadding - trailingPadding),
            Height - Padding.Vertical - labelOffset);
        _innerTextBox.Font = Font;
        _innerTextBox.ForeColor = Enabled ? ForeColor : ZidimiStyle.DisabledText;
        _innerTextBox.UseSystemPasswordChar = _isPassword;
        _innerTextBox.Multiline = Multiline;
    }

    private void UpdateLabelAnimation()
    {
        bool shouldFloat = _floatLabel && _showLabel && !string.IsNullOrEmpty(_label) &&
                          (!string.IsNullOrEmpty(Text) || Focused);

        if (shouldFloat && _labelProgress < 1f)
        {
            AnimationManager.StartAnimation(AnimationDirection.In);
        }
        else if (!shouldFloat && _labelProgress > 0f)
        {
            AnimationManager.StartAnimation(AnimationDirection.Out);
        }
    }

    private void DrawFloatingLabel(Graphics g, Rectangle bounds)
    {
        float progress = AnimationManager.IsAnimating ? (float)AnimationManager.GetProgress() : _labelProgress;
        if (Focused || !string.IsNullOrEmpty(Text)) progress = 1f;

        // Label position: starts at placeholder position, moves up
        float labelY = Padding.Top + 4 - progress * 18;
        float labelSize = 12 - progress * 2;

        using var font = new Font(Font.FontFamily, labelSize, FontStyle.Regular, Font.Unit);
        using var brush = new SolidBrush(_hasError ? ZidimiStyle.Error : Focused ? ZidimiStyle.Primary : _labelColor);

        var labelRect = new RectangleF(Padding.Left + 2, labelY, bounds.Width - Padding.Horizontal - 4, 20);
        DrawText(g, _label, font, brush, labelRect, ContentAlignment.TopLeft);
    }

    private void DrawLeadingIcon(Graphics g, Rectangle bounds)
    {
        var icon = _leadingIcon;
        if (icon == null) return;

        int iconSize = 20;
        int x = Padding.Left + 4;
        int y = bounds.Top + (bounds.Height - iconSize) / 2;

        var iconRect = new Rectangle(x, y, iconSize, iconSize);
        using var attributes = new System.Drawing.Imaging.ImageAttributes();
        var matrix = new System.Drawing.Imaging.ColorMatrix();
        matrix.Matrix33 = 0.7f; // Slightly transparent
        attributes.SetColorMatrix(matrix);
        g.DrawImage(icon, iconRect, 0, 0, icon.Width, icon.Height, GraphicsUnit.Pixel, attributes);
    }

    private void DrawTrailingArea(Graphics g, Rectangle bounds)
    {
        int x = bounds.Right - Padding.Right - 28;
        int y = bounds.Top + (bounds.Height - 24) / 2;
        var iconRect = new Rectangle(x, y, 24, 24);

        // Password toggle
        if (_showPasswordToggle)
        {
            DrawEyeIcon(g, iconRect, _isPassword);
            return;
        }

        // Clear button
        if (_showClearButton && !string.IsNullOrEmpty(Text))
        {
            DrawClearIcon(g, iconRect);
            return;
        }

        // Custom trailing icon
        if (_trailingIcon != null)
        {
            using var attributes = new System.Drawing.Imaging.ImageAttributes();
            var matrix = new System.Drawing.Imaging.ColorMatrix();
            matrix.Matrix33 = 0.7f;
            attributes.SetColorMatrix(matrix);
            g.DrawImage(_trailingIcon, iconRect, 0, 0, _trailingIcon.Width, _trailingIcon.Height, GraphicsUnit.Pixel, attributes);
        }
    }

    private void DrawEyeIcon(Graphics g, Rectangle rect, bool isPassword)
    {
        using var pen = new Pen(_iconColor, 1.5f);
        int cx = rect.X + rect.Width / 2;
        int cy = rect.Y + rect.Height / 2;
        int rx = rect.Width / 2 - 2;
        int ry = rect.Height / 2 - 4;

        // Eye shape
        var path = new GraphicsPath();
        path.AddEllipse(cx - rx, cy - ry, rx * 2, ry * 2);
        g.DrawPath(pen, path);

        // Pupil
        if (!isPassword)
        {
            using var brush = new SolidBrush(_iconColor);
            g.FillEllipse(brush, cx - 3, cy - 3, 6, 6);
        }
        else
        {
            // Slash for password hidden
            g.DrawLine(pen, rect.Left + 4, rect.Bottom - 4, rect.Right - 4, rect.Top + 4);
        }
    }

    private void DrawClearIcon(Graphics g, Rectangle rect)
    {
        using var pen = new Pen(_iconColor, 2f);
        int pad = 6;
        g.DrawLine(pen, rect.Left + pad, rect.Top + pad, rect.Right - pad, rect.Bottom - pad);
        g.DrawLine(pen, rect.Right - pad, rect.Top + pad, rect.Left + pad, rect.Bottom - pad);
    }

    #endregion

    #region Cleanup

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _innerTextBox?.Dispose();
            AnimationManager.Dispose();
        }
        base.Dispose(disposing);
    }

    #endregion

    // Proxy properties for inner TextBox
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Multiline
    {
        get => _innerTextBox.Multiline;
        set { _innerTextBox.Multiline = value; UpdateInnerTextBox(); }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ReadOnly
    {
        get => _innerTextBox.ReadOnly;
        set { _innerTextBox.ReadOnly = value; }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int MaxLength
    {
        get => _innerTextBox.MaxLength;
        set { _innerTextBox.MaxLength = value; }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public char PasswordChar
    {
        get => _innerTextBox.PasswordChar;
        set { _innerTextBox.PasswordChar = value; }
    }
}