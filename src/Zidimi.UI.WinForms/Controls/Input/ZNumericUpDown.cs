using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Input;

/// <summary>
/// Numeric input with increment and decrement buttons drawn in the Zidimi style.
/// </summary>
[ToolboxBitmap(typeof(NumericUpDown))]
[DefaultEvent("ValueChanged")]
public class ZNumericUpDown : ZControl
{
    private readonly System.Windows.Forms.TextBox _editor;
    private decimal _minimum;
    private decimal _maximum = 100m;
    private decimal _value;
    private decimal _increment = 1m;
    private int _decimals;
    private bool _hoverUp;
    private bool _hoverDown;

    /// <summary>Occurs when <see cref="Value"/> changes.</summary>
    [Category("Action"), Description("Occurs when the numeric value changes.")]
    public event EventHandler? ValueChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="ZNumericUpDown"/> class.
    /// </summary>
    public ZNumericUpDown()
    {
        Size = new Size(140, 34);
        Radius = 8;
        BorderThickness = 1;
        BorderColor = ZidimiStyle.Border;

        _editor = new System.Windows.Forms.TextBox
        {
            BorderStyle = BorderStyle.None,
            Text = "0",
            TextAlign = HorizontalAlignment.Left,
            BackColor = ZidimiStyle.BackgroundSecondary,
            ForeColor = ZidimiStyle.TextPrimary
        };
        _editor.TextChanged += (_, _) => OnEditorTextChanged();
        _editor.KeyDown += OnEditorKeyDown;
        _editor.LostFocus += (_, _) => CommitText();
        Controls.Add(_editor);
    }

    /// <summary>Gets or sets the minimum value.</summary>
    [Category("Behavior"), DefaultValue(typeof(decimal), "0")]
    public decimal Minimum
    {
        get => _minimum;
        set
        {
            _minimum = value;
            if (_maximum < _minimum) _maximum = _minimum;
            Value = _value;
        }
    }

    /// <summary>Gets or sets the maximum value.</summary>
    [Category("Behavior"), DefaultValue(typeof(decimal), "100")]
    public decimal Maximum
    {
        get => _maximum;
        set
        {
            _maximum = value;
            if (_minimum > _maximum) _minimum = _maximum;
            Value = _value;
        }
    }

    /// <summary>Gets or sets the current value.</summary>
    [Category("Behavior"), DefaultValue(typeof(decimal), "0")]
    public decimal Value
    {
        get => _value;
        set
        {
            decimal clamped = Net48Polyfills.Clamp(value, _minimum, _maximum);
            if (clamped == _value)
            {
                UpdateEditorText();
                return;
            }
            _value = clamped;
            UpdateEditorText();
            ValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    /// <summary>Gets or sets the value added or removed by one button click.</summary>
    [Category("Behavior"), DefaultValue(typeof(decimal), "1")]
    public decimal Increment
    {
        get => _increment;
        set => _increment = value <= 0m ? 1m : value;
    }

    /// <summary>Gets or sets the number of decimal places.</summary>
    [Category("Appearance"), DefaultValue(0)]
    public int DecimalPlaces
    {
        get => _decimals;
        set
        {
            _decimals = Net48Polyfills.Clamp(value, 0, 6);
            UpdateEditorText();
        }
    }

    /// <summary>Gets or sets whether the editor text can be selected and edited.</summary>
    [Category("Behavior"), DefaultValue(true)]
    public bool ReadOnly
    {
        get => _editor.ReadOnly;
        set => _editor.ReadOnly = value;
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        LayoutEditor();
    }

    /// <inheritdoc />
    protected override void OnRefreshTheme()
    {
        BorderColor = ZidimiStyle.Border;
        _editor.BackColor = ZidimiStyle.BackgroundSecondary;
        _editor.ForeColor = ZidimiStyle.TextPrimary;
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutEditor();
    }

    /// <inheritdoc />
    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        _editor.Font = Font;
        LayoutEditor();
    }

    /// <inheritdoc />
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _editor.Enabled = Enabled;
    }

    /// <inheritdoc />
    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _editor.Focus();
    }

    private void LayoutEditor()
    {
        if (_editor == null) return;
        int buttonWidth = 28;
        _editor.SetBounds(Padding.Left + 10, (Height - _editor.PreferredHeight) / 2,
            Math.Max(10, Width - buttonWidth - Padding.Left - 12), _editor.PreferredHeight);
    }

    private void UpdateEditorText()
    {
        string text = _value.ToString("F" + _decimals, CultureInfo.CurrentCulture);
        if (_editor.Text != text) _editor.Text = text;
    }

    private void CommitText()
    {
        if (decimal.TryParse(_editor.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out decimal parsed))
        {
            Value = parsed;
        }
        else
        {
            UpdateEditorText();
        }
    }

    private void OnEditorTextChanged()
    {
        if (!_editor.Focused) return;
        if (decimal.TryParse(_editor.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out decimal parsed) &&
            parsed >= _minimum && parsed <= _maximum)
        {
            _value = parsed;
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnEditorKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Up)
        {
            Step(1);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Down)
        {
            Step(-1);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Enter)
        {
            CommitText();
            e.Handled = true;
        }
    }

    private void Step(int direction)
    {
        CommitText();
        Value = _value + _increment * direction;
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool up = UpButtonRect().Contains(e.Location);
        bool down = DownButtonRect().Contains(e.Location);
        if (up != _hoverUp || down != _hoverDown)
        {
            _hoverUp = up;
            _hoverDown = down;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverUp = false;
        _hoverDown = false;
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !Enabled) return;

        if (UpButtonRect().Contains(e.Location))
        {
            Step(1);
        }
        else if (DownButtonRect().Contains(e.Location))
        {
            Step(-1);
        }
        else
        {
            _editor.Focus();
        }
    }

    private Rectangle UpButtonRect()
    {
        int w = 28;
        int h = Height / 2;
        return new Rectangle(Width - w, 0, w, h);
    }

    private Rectangle DownButtonRect()
    {
        int w = 28;
        int h = Height / 2;
        return new Rectangle(Width - w, Height - h, w, h);
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        ApplyQualityGraphics(g);

        using GraphicsPath frame = DrawHelper.CreateRoundedPath(ClientRectangle, Radius);
        using (var fill = new SolidBrush(ZidimiStyle.BackgroundSecondary))
        {
            g.FillPath(fill, frame);
        }

        using (var border = new Pen(IsHovered ? ZidimiStyle.Primary : (Enabled ? ZidimiStyle.Border : ZidimiStyle.DisabledBorder), 1f) { Alignment = PenAlignment.Inset })
        {
            g.DrawPath(border, frame);
        }

        if (Focused) DrawFocusRing(g, frame, ZidimiStyle.FocusRing, 1, 1, System.Drawing.Drawing2D.DashStyle.Dot);

        Rectangle up = UpButtonRect();
        Rectangle down = DownButtonRect();
        using (var divider = new Pen(ZidimiStyle.Border, 1f))
        {
            g.DrawLine(divider, up.Left, 0, up.Left, Height);
            g.DrawLine(divider, up.Left, up.Bottom, up.Right, up.Bottom);
        }

        Color arrow = Enabled ? ZidimiStyle.TextSecondary : ZidimiStyle.TextDisabled;
        if (_hoverUp && Enabled) arrow = ZidimiStyle.Primary;
        DrawChevron(g, up, arrow, true);

        arrow = Enabled ? ZidimiStyle.TextSecondary : ZidimiStyle.TextDisabled;
        if (_hoverDown && Enabled) arrow = ZidimiStyle.Primary;
        DrawChevron(g, down, arrow, false);
    }

    private static void DrawChevron(Graphics g, Rectangle bounds, Color color, bool up)
    {
        float cx = bounds.Left + bounds.Width / 2f;
        float cy = bounds.Top + bounds.Height / 2f;
        float half = 4.5f;
        using var pen = new Pen(color, 1.6f)
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round,
            LineJoin = System.Drawing.Drawing2D.LineJoin.Round
        };
        if (up)
        {
            g.DrawLines(pen, new[] { new PointF(cx - half, cy + half / 2), new PointF(cx, cy - half), new PointF(cx + half, cy + half / 2) });
        }
        else
        {
            g.DrawLines(pen, new[] { new PointF(cx - half, cy - half / 2), new PointF(cx, cy + half), new PointF(cx + half, cy - half / 2) });
        }
    }
}
