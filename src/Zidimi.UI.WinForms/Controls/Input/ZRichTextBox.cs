using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Themes;
using WinFormsRichTextBox = System.Windows.Forms.RichTextBox;

namespace Zidimi.UI.WinForms.Controls.Input;

/// <summary>
/// Theme-aware RichTextBox with a flat border and Zidimi colors.
/// </summary>
[ToolboxBitmap(typeof(WinFormsRichTextBox))]
public class ZRichTextBox : WinFormsRichTextBox
{
    private bool _subscribed;
    private event EventHandler<ThemeChangedEventArgs>? _themeHandler;

    /// <summary>
    /// Initializes a new instance of the <see cref="ZRichTextBox"/> class.
    /// </summary>
    public ZRichTextBox()
    {
        BorderStyle = BorderStyle.None;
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
}
