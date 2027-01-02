using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Themes;
using WinFormsListBox = System.Windows.Forms.ListBox;

namespace Zidimi.UI.WinForms.Controls.Input;

/// <summary>
/// Theme-aware owner-drawn list box with hover and selection highlights.
/// </summary>
[ToolboxBitmap(typeof(WinFormsListBox))]
public class ZListBox : WinFormsListBox
{
    private int _hoverIndex = -1;
    private bool _subscribed;
    private event EventHandler<ThemeChangedEventArgs>? _themeHandler;

    /// <summary>
    /// Initializes a new instance of the <see cref="ZListBox"/> class.
    /// </summary>
    public ZListBox()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        BorderStyle = BorderStyle.None;
        ItemHeight = 28;
        IntegralHeight = false;
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTheme();
        if (!_subscribed)
        {
            _subscribed = true;
            _themeHandler = (_, _) =>
            {
                if (IsDisposed) return;
                ApplyTheme();
                Invalidate();
            };
            ZidimiStyle.ThemeChanged += _themeHandler;
        }
    }

    /// <inheritdoc />
    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (_subscribed)
        {
            _subscribed = false;
            if (_themeHandler != null) ZidimiStyle.ThemeChanged -= _themeHandler;
        }
        base.OnHandleDestroyed(e);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing && _subscribed)
        {
            _subscribed = false;
            if (_themeHandler != null) ZidimiStyle.ThemeChanged -= _themeHandler;
        }
        base.Dispose(disposing);
    }

    private void ApplyTheme()
    {
        BackColor = ZidimiStyle.BackgroundSecondary;
        ForeColor = ZidimiStyle.TextPrimary;
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int index = IndexFromPoint(e.Location);
        if (index == -2) index = -1;
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverIndex != -1)
        {
            _hoverIndex = -1;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= Items.Count)
        {
            e.DrawBackground();
            return;
        }

        Graphics g = e.Graphics;
        bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        Color background = selected
            ? ZidimiStyle.Primary
            : (e.Index == _hoverIndex ? ZidimiStyle.BackgroundHover : ZidimiStyle.BackgroundSecondary);

        using (var brush = new SolidBrush(background))
        {
            g.FillRectangle(brush, e.Bounds);
        }

        string text = GetItemText(Items[e.Index]) ?? "";
        var textRect = new Rectangle(e.Bounds.X + 10, e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height);
        using var textBrush = new SolidBrush(selected ? ZidimiStyle.TextOnPrimary : (Enabled ? ZidimiStyle.TextPrimary : ZidimiStyle.TextDisabled));
        using var format = new StringFormat
        {
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        g.DrawString(text, Font, textBrush, textRect, format);

        if ((e.State & DrawItemState.Focus) == DrawItemState.Focus && Focused && !selected)
        {
            using var focusPen = new Pen(ZidimiStyle.FocusRing, 1f) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot };
            g.DrawRectangle(focusPen, e.Bounds.X, e.Bounds.Y, e.Bounds.Width - 1, e.Bounds.Height - 1);
        }
    }
}
