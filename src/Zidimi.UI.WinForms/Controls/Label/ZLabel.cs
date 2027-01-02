using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

using System.Windows.Forms;
using WinFormsLabel = System.Windows.Forms.Label;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Label;

/// <summary>
/// Modern label control with markdown-like formatting, auto-sizing, ellipsis,
/// and theme-aware styling.
/// </summary>
[ToolboxBitmap(typeof(WinFormsLabel))]
[DefaultEvent("Click")]
[DesignerCategory("Code")]
public class ZLabel : ZControl
{
    #region Fields

    private string _text = "";
    private LabelStyle _style = LabelStyle.Normal;
    private ContentAlignment _textAlign = ContentAlignment.MiddleLeft;
    private bool _autoSize = true;
    private bool _autoEllipsis = true;
    private bool _useMarkdown = false;
    private int _maxLines = 0; // 0 = unlimited
    private int _lineSpacing = 0;
    private int _characterSpacing = 0;
    private StringTrimming _trimming = StringTrimming.EllipsisCharacter;

    // Custom color tracking
    private bool _customColors = false;

    // Colors per state
    private Color _textNormal, _textHover, _textDisabled;
    private Color _linkColor, _linkHover, _linkVisited;
    private Color _backNormal;

    // Animation
    private float _hoverProgress = 0f;

    // Link handling
    private readonly List<LinkInfo> _links = new();
    private int _hoveredLinkIndex = -1;

    // DPI
    private float _dpiScale = 1f;

    #endregion

    #region Events

    [Category("Action")] public event EventHandler? Click;
    [Category("Action")] public event EventHandler<LinkClickedEventArgs>? LinkClicked;

    #endregion

    #region Constructor

    public ZLabel()
    {
        Size = new Size(100, 24);
        MinimumSize = new Size(10, 10);
        TabStop = false;

        Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        Padding = new Padding(0);
        BorderThickness = 0;
        BackColor = Color.Transparent;

        AnimationManager.Singular = true;
        AnimationManager.Increment = 0.15;
        AnimationManager.AnimationType = AnimationType.EaseOut;
        AnimationManager.AnimationProgress += (_, _) => Invalidate();

        RefreshPalette();
    }

    #endregion

    #region Properties - Content

    [Category("Appearance"), DefaultValue("")]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", typeof(System.Drawing.Design.UITypeEditor))]
    [AllowNull]
    public override string Text
    {
        get => _text;
        set
        {
            _text = value ?? "";
            ParseLinks();
            if (_autoSize) UpdateAutoSize();
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(LabelStyle.Normal)]
    public LabelStyle Style
    {
        get => _style;
        set { if (_style == value) return; _style = value; RefreshPalette(); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(ContentAlignment.MiddleLeft)]
    public ContentAlignment TextAlign
    {
        get => _textAlign;
        set { if (_textAlign == value) return; _textAlign = value; Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AutoSize
    {
        get => _autoSize;
        set
        {
            if (_autoSize == value) return;
            _autoSize = value;
            if (_autoSize) UpdateAutoSize();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AutoEllipsis
    {
        get => _autoEllipsis;
        set { if (_autoEllipsis == value) return; _autoEllipsis = value; _trimming = value ? StringTrimming.EllipsisCharacter : StringTrimming.None; Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool UseMarkdown
    {
        get => _useMarkdown;
        set { if (_useMarkdown == value) return; _useMarkdown = value; ParseLinks(); Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(0)]
    public int MaxLines
    {
        get => _maxLines;
        set { _maxLines = Math.Max(0, value); if (_autoSize) UpdateAutoSize(); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(0)]
    public int LineSpacing
    {
        get => _lineSpacing;
        set { _lineSpacing = Math.Max(-2, value); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(0)]
    public int CharacterSpacing
    {
        get => _characterSpacing;
        set { _characterSpacing = value; Invalidate(); }
    }

    [Category("Appearance")]
    [AllowNull]
    public override Font Font
    {
        get => base.Font;
        set { base.Font = value; if (_autoSize) UpdateAutoSize(); Invalidate(); }
    }

    #endregion

    #region Properties - Custom Colors

    [Category("Colors")] public Color TextNormalColor { get => _textNormal; set { _textNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TextHoverColor { get => _textHover; set { _textHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TextDisabledColor { get => _textDisabled; set { _textDisabled = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color LinkColor { get => _linkColor; set { _linkColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color LinkHoverColor { get => _linkHover; set { _linkHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color LinkVisitedColor { get => _linkVisited; set { _linkVisited = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BackNormalColor { get => _backNormal; set { _backNormal = value; _customColors = true; Invalidate(); } }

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
        ParseLinks();
        if (_autoSize) UpdateAutoSize();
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
        _hoveredLinkIndex = -1;
        if (AnimationMode == AnimationMode.ColorTransition || AnimationMode == AnimationMode.Fade)
            AnimationManager.StartAnimation(AnimationDirection.Out);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int prevHover = _hoveredLinkIndex;
        _hoveredLinkIndex = -1;

        for (int i = 0; i < _links.Count; i++)
        {
            if (_links[i].Bounds.Contains(e.Location))
            {
                _hoveredLinkIndex = i;
                Cursor = Cursors.Hand;
                break;
            }
        }

        if (_hoveredLinkIndex == -1)
            Cursor = Cursors.Default;

        if (prevHover != _hoveredLinkIndex)
            Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && _hoveredLinkIndex >= 0)
        {
            var link = _links[_hoveredLinkIndex];
            LinkClicked?.Invoke(this, new LinkClickedEventArgs(link.Url, link.Text));
        }
        else if (e.Button == MouseButtons.Left)
        {
            Click?.Invoke(this, EventArgs.Empty);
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

        var (back, textNorm, textHover, textDisabled, linkClr, linkHover, linkVisited) = GetCurrentColors();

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

                // Background
                if (back.A > 0)
                {
                    using var brush = new SolidBrush(back);
                    bg.FillRectangle(brush, bounds);
                }

                // Draw text with links
                DrawTextWithLinks(bg, bounds, textNorm, textHover, textDisabled, linkClr, linkHover, linkVisited);
            }

            DrawHelper.ApplyPixelPerfectCopy(g);
            g.DrawImage(bmp, new Rectangle(bmpX, bmpY, bmpW, bmpH), new Rectangle(0, 0, bmpW, bmpH), GraphicsUnit.Pixel);
        }
    }

    #endregion

    #region Text Drawing & Link Parsing

    private void ParseLinks()
    {
        _links.Clear();
        // Simple markdown link parsing: [text](url)
        // For now, just detect URLs in text
        if (!_useMarkdown) return;

        // TODO: Implement proper markdown parsing
        // This is a simplified version
    }

    private void DrawTextWithLinks(Graphics g, RectangleF bounds,
        Color textNorm, Color textHover, Color textDisabled,
        Color linkClr, Color linkHover, Color linkVisited)
    {
        if (string.IsNullOrEmpty(_text)) return;

        RectangleF textRect = bounds;
        textRect.Inflate(-Padding.Horizontal, -Padding.Vertical);

        // Apply alignment offset
        SizeF textSize = g.MeasureString(_text, Font, (int)textRect.Width, 
            new StringFormat { Trimming = _trimming, FormatFlags = StringFormatFlags.NoWrap });

        float x = textRect.X;
        float y = textRect.Y;

        switch (_textAlign)
        {
            case ContentAlignment.TopCenter:
            case ContentAlignment.MiddleCenter:
            case ContentAlignment.BottomCenter:
                x += (textRect.Width - textSize.Width) / 2;
                break;
            case ContentAlignment.TopRight:
            case ContentAlignment.MiddleRight:
            case ContentAlignment.BottomRight:
                x += textRect.Width - textSize.Width;
                break;
        }

        switch (_textAlign)
        {
            case ContentAlignment.MiddleLeft:
            case ContentAlignment.MiddleCenter:
            case ContentAlignment.MiddleRight:
                y += (textRect.Height - textSize.Height) / 2;
                break;
            case ContentAlignment.BottomLeft:
            case ContentAlignment.BottomCenter:
            case ContentAlignment.BottomRight:
                y += textRect.Height - textSize.Height;
                break;
        }

        // Draw text
        Color textColor = Enabled ? textNorm : textDisabled;
        if (IsHovered && _links.Count == 0)
            textColor = textHover;

        using var brush = new SolidBrush(textColor);
        using var sf = new StringFormat { Trimming = _trimming, FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces };
        TextHelper.SetStringAlign(sf, _textAlign);

        // Handle character spacing
        if (_characterSpacing != 0)
        {
            DrawSpacedText(g, _text, Font, brush, new RectangleF(x, y, textRect.Width, textRect.Height), sf);
        }
        else
        {
            // Handle max lines
            if (_maxLines > 0)
            {
                // Use StringFormat with line limit (not directly supported in GDI+, so we measure)
                DrawMultilineText(g, _text, Font, brush, new RectangleF(x, y, textRect.Width, textRect.Height), sf);
            }
            else
            {
                g.DrawString(_text, Font, brush, new RectangleF(x, y, textRect.Width, textRect.Height), sf);
            }
        }
    }

    private void DrawSpacedText(Graphics g, string text, Font font, Brush brush, RectangleF rect, StringFormat sf)
    {
        float x = rect.X;
        float y = rect.Y;

        foreach (char c in text)
        {
            string charStr = c.ToString();
            SizeF charSize = g.MeasureString(charStr, font);
            
            if (x + charSize.Width > rect.Right)
            {
                x = rect.X;
                y += charSize.Height + _lineSpacing;
                if (y > rect.Bottom) break;
            }

            g.DrawString(charStr, font, brush, x, y, sf);
            x += charSize.Width + _characterSpacing;
        }
    }

    private void DrawMultilineText(Graphics g, string text, Font font, Brush brush, RectangleF rect, StringFormat sf)
    {
        string[] lines = text.Split('\n');
        float y = rect.Y;
        float lineHeight = g.MeasureString("Ag", font).Height + _lineSpacing;
        int lineCount = 0;

        foreach (string line in lines)
        {
            if (_maxLines > 0 && lineCount >= _maxLines)
            {
                // Draw ellipsis on last line
                string ellipsis = "...";
                SizeF ellSize = g.MeasureString(ellipsis, font);
                g.DrawString(ellipsis, font, brush, rect.X, y, sf);
                break;
            }

            g.DrawString(line, font, brush, new RectangleF(rect.X, y, rect.Width, lineHeight), sf);
            y += lineHeight;
            lineCount++;
        }
    }

    private void UpdateAutoSize()
    {
        using var g = CreateGraphics();
        SizeF size = g.MeasureString(_text ?? "", Font, int.MaxValue, 
            new StringFormat { Trimming = StringTrimming.None, FormatFlags = StringFormatFlags.MeasureTrailingSpaces });
        
        Size = new Size((int)Math.Ceiling(size.Width) + Padding.Horizontal, 
            (int)Math.Ceiling(size.Height) + Padding.Vertical);
    }

    private (Color back, Color textNorm, Color textHover, Color textDisabled, Color link, Color linkHover, Color linkVisited) GetCurrentColors()
    {
        var state = GetVisualState();
        Color textColor = state switch
        {
            ControlVisualState.Hover => _textHover,
            ControlVisualState.Disabled => _textDisabled,
            _ => _textNormal
        };

        return (_backNormal, textColor, _textHover, _textDisabled, _linkColor, _linkHover, _linkVisited);
    }

    #endregion

    #region Palette Management

    public void RefreshPalette()
    {
        if (_customColors) return;

        switch (_style)
        {
            case LabelStyle.Normal:
                _textNormal = ZidimiStyle.TextPrimary;
                _textHover = ZidimiStyle.TextPrimary;
                _textDisabled = ZidimiStyle.DisabledText;
                _linkColor = ZidimiStyle.Primary;
                _linkHover = ZidimiStyle.PrimaryHover;
                _linkVisited = ZidimiStyle.PrimaryPress;
                _backNormal = Color.Transparent;
                break;

            case LabelStyle.Secondary:
                _textNormal = ZidimiStyle.TextSecondary;
                _textHover = ZidimiStyle.TextSecondary;
                _textDisabled = ZidimiStyle.DisabledText;
                _linkColor = ZidimiStyle.Primary;
                _linkHover = ZidimiStyle.PrimaryHover;
                _linkVisited = ZidimiStyle.PrimaryPress;
                _backNormal = Color.Transparent;
                break;

            case LabelStyle.Muted:
                _textNormal = ZidimiStyle.TextDisabled;
                _textHover = ZidimiStyle.TextDisabled;
                _textDisabled = ZidimiStyle.DisabledText;
                _linkColor = ZidimiStyle.Primary;
                _linkHover = ZidimiStyle.PrimaryHover;
                _linkVisited = ZidimiStyle.PrimaryPress;
                _backNormal = Color.Transparent;
                break;

            case LabelStyle.Primary:
                _textNormal = ZidimiStyle.Primary;
                _textHover = ZidimiStyle.PrimaryHover;
                _textDisabled = ZidimiStyle.DisabledText;
                _linkColor = ZidimiStyle.TextOnPrimary;
                _linkHover = ZidimiStyle.TextOnPrimary;
                _linkVisited = ZidimiStyle.TextOnPrimary;
                _backNormal = Color.Transparent;
                break;

            case LabelStyle.Success:
                _textNormal = ZidimiStyle.Success;
                _textHover = ZidimiStyle.SuccessHover;
                _textDisabled = ZidimiStyle.DisabledText;
                _linkColor = ZidimiStyle.Success;
                _linkHover = ZidimiStyle.SuccessHover;
                _linkVisited = ZidimiStyle.SuccessPress;
                _backNormal = Color.Transparent;
                break;

            case LabelStyle.Warning:
                _textNormal = ZidimiStyle.Warning;
                _textHover = ZidimiStyle.WarningHover;
                _textDisabled = ZidimiStyle.DisabledText;
                _linkColor = ZidimiStyle.Warning;
                _linkHover = ZidimiStyle.WarningHover;
                _linkVisited = ZidimiStyle.WarningPress;
                _backNormal = Color.Transparent;
                break;

            case LabelStyle.Error:
                _textNormal = ZidimiStyle.Error;
                _textHover = ZidimiStyle.ErrorHover;
                _textDisabled = ZidimiStyle.DisabledText;
                _linkColor = ZidimiStyle.Error;
                _linkHover = ZidimiStyle.ErrorHover;
                _linkVisited = ZidimiStyle.ErrorPress;
                _backNormal = Color.Transparent;
                break;

            case LabelStyle.Info:
                _textNormal = ZidimiStyle.Info;
                _textHover = ZidimiStyle.InfoHover;
                _textDisabled = ZidimiStyle.DisabledText;
                _linkColor = ZidimiStyle.Info;
                _linkHover = ZidimiStyle.InfoHover;
                _linkVisited = ZidimiStyle.InfoPress;
                _backNormal = Color.Transparent;
                break;

            case LabelStyle.Highlight:
                _textNormal = ZidimiStyle.TextOnPrimary;
                _textHover = ZidimiStyle.TextOnPrimary;
                _textDisabled = ZidimiStyle.DisabledText;
                _linkColor = ZidimiStyle.TextOnPrimary;
                _linkHover = ZidimiStyle.TextOnPrimary;
                _linkVisited = ZidimiStyle.TextOnPrimary;
                _backNormal = ZidimiStyle.Primary;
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
/// Label visual styles.
/// </summary>
public enum LabelStyle
{
    Normal = 0,
    Secondary = 1,
    Muted = 2,
    Primary = 3,
    Success = 4,
    Warning = 5,
    Error = 6,
    Info = 7,
    Highlight = 8,
}

/// <summary>
/// Link information for markdown-style links.
/// </summary>
internal class LinkInfo
{
    public string Text { get; set; } = "";
    public string Url { get; set; } = "";
    public Rectangle Bounds { get; set; }
    public bool Visited { get; set; } = false;
}

/// <summary>
/// Event arguments for link clicks.
/// </summary>
public class LinkClickedEventArgs : EventArgs
{
    public string Url { get; }
    public string Text { get; }

    public LinkClickedEventArgs(string url, string text)
    {
        Url = url;
        Text = text;
    }
}
