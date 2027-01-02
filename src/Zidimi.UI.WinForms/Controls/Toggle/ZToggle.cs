using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Toggle;

/// <summary>
/// Modern toggle switch with smooth animations.
/// </summary>
[ToolboxBitmap(typeof(CheckBox))]
[DefaultEvent("CheckedChanged")]
public class ZToggle : ZControl
{
    #region Fields

    private bool _checked = false;
    private ToggleStyle _style = ToggleStyle.Modern;
    private bool _showText = true;
    private string _onText = "ON";
    private string _offText = "OFF";
    private ContentAlignment _textAlign = ContentAlignment.MiddleLeft;
    private int _textSpacing = 8;

    // Animation
    private float _thumbPosition = 0f; // 0 = off, 1 = on
    private float _thumbTarget = 0f;

    // Dimensions
    private int _trackHeight = 22;
    private int _thumbSize = 18;
    private int _trackWidth = 44;

    #endregion

    #region Events

    public event EventHandler? CheckedChanged;

    #endregion

    #region Constructor

    public ZToggle()
    {
        Size = new Size(60, 30);
        MinimumSize = new Size(44, 22);
        Cursor = Cursors.Hand;
        TabStop = true;

        AnimationManager.Singular = true;
        AnimationManager.Increment = 0.15;
        AnimationManager.AnimationType = AnimationType.EaseOut;
        AnimationManager.AnimationProgress += (_, _) => Invalidate();
    }

    #endregion

    #region Properties

    [Category("Appearance"), DefaultValue(false)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            _checked = value;
            _thumbTarget = _checked ? 1f : 0f;
            AnimationManager.StartAnimation(AnimationDirection.In);
            CheckedChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(ToggleStyle.Modern)]
    public ToggleStyle Style
    {
        get => _style;
        set { _style = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowText
    {
        get => _showText;
        set { _showText = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue("ON")]
    public string OnText
    {
        get => _onText;
        set { _onText = value ?? "ON"; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue("OFF")]
    public string OffText
    {
        get => _offText;
        set { _offText = value ?? "OFF"; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(ContentAlignment.MiddleLeft)]
    public ContentAlignment TextAlign
    {
        get => _textAlign;
        set { _textAlign = value; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(8)]
    public int TextSpacing
    {
        get => _textSpacing;
        set { _textSpacing = Math.Max(0, value); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(22)]
    public int TrackHeight
    {
        get => _trackHeight;
        set { _trackHeight = Math.Max(16, value); _thumbSize = _trackHeight - 4; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(44)]
    public int TrackWidth
    {
        get => _trackWidth;
        set { _trackWidth = Math.Max(32, value); Invalidate(); }
    }

    #endregion

    #region Core Overrides

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && Enabled)
        {
            Checked = !_checked;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
        {
            e.Handled = true;
            Checked = !_checked;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        DrawHelper.ApplyQualityGraphics(g);

        // Animate thumb position
        if (AnimationManager.IsAnimating)
        {
            _thumbPosition = (float)AnimationManager.GetProgress();
            if (!_checked) _thumbPosition = 1f - _thumbPosition;
        }
        else
        {
            _thumbPosition = _checked ? 1f : 0f;
        }

        var bounds = ClientRectangle;
        int trackY = (bounds.Height - _trackHeight) / 2;
        int trackX = bounds.Left;

        var trackRect = new RectangleF(trackX, trackY, _trackWidth, _trackHeight);
        int thumbDiameter = _thumbSize;
        int thumbX = (int)(trackX + 2 + _thumbPosition * (_trackWidth - thumbDiameter - 4));
        int thumbY = trackY + (_trackHeight - thumbDiameter) / 2;
        var thumbRect = new RectangleF(thumbX, thumbY, thumbDiameter, thumbDiameter);

        // Colors
        Color trackColor, thumbColor, thumbBorderColor;

        if (!Enabled)
        {
            trackColor = ZidimiStyle.DisabledBackground;
            thumbColor = ZidimiStyle.DisabledText;
            thumbBorderColor = ZidimiStyle.DisabledBorder;
        }
        else if (_checked)
        {
            trackColor = ZidimiStyle.ToggleTrackOn;
            thumbColor = ZidimiStyle.ToggleLever;
            thumbBorderColor = Color.Transparent;
        }
        else
        {
            trackColor = ZidimiStyle.ToggleTrackOff;
            thumbColor = ZidimiStyle.ToggleLever;
            thumbBorderColor = Color.Transparent;
        }

        // Track
        using (var trackPath = DrawHelper.CreateRoundedPath(trackRect, new CornerRadius((int)(_trackHeight / 2f))))
        using (var trackBrush = new SolidBrush(trackColor))
            g.FillPath(trackBrush, trackPath);

        // Thumb with shadow
        using (var thumbPath = DrawHelper.CreateRoundedPath(thumbRect, new CornerRadius((int)(thumbDiameter / 2f))))
        {
            // Shadow
            if (Enabled)
            {
                DrawHelper.DrawMaterialShadow(g, thumbRect, new CornerRadius((int)(thumbDiameter / 2f)), 1);
            }

            using (var thumbBrush = new SolidBrush(thumbColor))
                g.FillPath(thumbBrush, thumbPath);

            if (thumbBorderColor != Color.Transparent)
            {
                using var pen = new Pen(thumbBorderColor, 1.5f);
                g.DrawPath(pen, thumbPath);
            }
        }

        // Text labels
        if (_showText)
        {
            string onLabel = _onText, offLabel = _offText;
            using var font = new Font(Font.FontFamily, Font.Size * 0.8f, FontStyle.Bold);
            using var onBrush = new SolidBrush(Color.FromArgb((int)(255 * _thumbPosition), _checked ? ZidimiStyle.TextOnPrimary : ZidimiStyle.TextDisabled));
            using var offBrush = new SolidBrush(Color.FromArgb((int)(255 * (1 - _thumbPosition)), !_checked ? ZidimiStyle.TextOnPrimary : ZidimiStyle.TextDisabled));

            var onSize = g.MeasureString(onLabel, font);
            var offSize = g.MeasureString(offLabel, font);

            float onX = trackX + _trackWidth + _textSpacing;
            float offX = onX + onSize.Width + _textSpacing;

            float textY = bounds.Top + (bounds.Height - onSize.Height) / 2;

            g.DrawString(onLabel, font, onBrush, onX, textY);
            g.DrawString(offLabel, font, offBrush, offX, textY);
        }

        // Focus ring
        if (Focused)
        {
            using var focusPath = DrawHelper.CreateRoundedPath(trackRect, new CornerRadius((int)(_trackHeight / 2f + 3)));
            DrawFocusRing(g, focusPath, ZidimiStyle.FocusRing, 2, 3, DashStyle.Dot);
        }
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

public enum ToggleStyle { Modern, Classic, iOS, Material }