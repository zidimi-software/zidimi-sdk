using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Themes;
using WinFormsComboBox = System.Windows.Forms.ComboBox;

namespace Zidimi.UI.WinForms.Controls.Input;

/// <summary>
/// Theme-aware owner-drawn combo box based on the standard ComboBox.
/// </summary>
[ToolboxBitmap(typeof(WinFormsComboBox))]
public class ZComboBox : WinFormsComboBox
{
    private bool _subscribed;
    private event EventHandler<ThemeChangedEventArgs>? _themeHandler;

    /// <summary>
    /// Initializes a new instance of the <see cref="ZComboBox"/> class.
    /// </summary>
    public ZComboBox()
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        FlatStyle = FlatStyle.Flat;
        DrawMode = DrawMode.OwnerDrawFixed;
        ItemHeight = 24;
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
        Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        BackColor = ZidimiStyle.BackgroundSecondary;
        ForeColor = ZidimiStyle.TextPrimary;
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
        using (var background = new SolidBrush(selected ? ZidimiStyle.Primary : ZidimiStyle.BackgroundSecondary))
        {
            g.FillRectangle(background, e.Bounds);
        }

        string text = GetItemText(Items[e.Index]) ?? "";
        var textRect = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height);
        using var textBrush = new SolidBrush(selected ? ZidimiStyle.TextOnPrimary : ZidimiStyle.TextPrimary);
        using var format = new StringFormat
        {
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        g.DrawString(text, Font, textBrush, textRect, format);
    }
}
