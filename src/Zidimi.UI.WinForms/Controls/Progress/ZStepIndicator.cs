using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Progress;

/// <summary>
/// Horizontal step indicator: numbered circles connected by lines, with completed, active and pending states.
/// </summary>
[ToolboxBitmap(typeof(ProgressBar))]
public class ZStepIndicator : ZControl
{
    private int _stepCount = 4;
    private int _currentStep;
    private int _circleSize = 28;

    /// <summary>Occurs when <see cref="CurrentStep"/> changes.</summary>
    [Category("Action"), Description("Occurs when the active step changes.")]
    public event EventHandler? CurrentStepChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="ZStepIndicator"/> class.
    /// </summary>
    public ZStepIndicator()
    {
        Size = new Size(320, 48);
    }

    /// <summary>Gets or sets the number of steps.</summary>
    [Category("Behavior"), DefaultValue(4)]
    public int StepCount
    {
        get => _stepCount;
        set
        {
            _stepCount = Math.Max(1, value);
            if (_currentStep >= _stepCount) _currentStep = _stepCount - 1;
            Invalidate();
        }
    }

    /// <summary>Gets or sets the zero-based active step.</summary>
    [Category("Behavior"), DefaultValue(0)]
    public int CurrentStep
    {
        get => _currentStep;
        set
        {
            int clamped = Net48Polyfills.Clamp(value, 0, _stepCount - 1);
            if (clamped == _currentStep) return;
            _currentStep = clamped;
            CurrentStepChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    /// <summary>Gets or sets the circle diameter in pixels.</summary>
    [Category("Appearance"), DefaultValue(28)]
    public int CircleSize
    {
        get => _circleSize;
        set { _circleSize = Math.Max(16, value); Invalidate(); }
    }

    /// <summary>
    /// Moves to the next step. Returns false when already on the last step.
    /// </summary>
    public bool Next()
    {
        if (_currentStep >= _stepCount - 1) return false;
        CurrentStep++;
        return true;
    }

    /// <summary>
    /// Moves to the previous step. Returns false when already on the first step.
    /// </summary>
    public bool Previous()
    {
        if (_currentStep <= 0) return false;
        CurrentStep--;
        return true;
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        ApplyQualityGraphics(g);

        int count = _stepCount;
        float cy = Height / 2f;
        float spacing = count == 1 ? 0f : (Width - _circleSize) / (float)(count - 1);

        // Connector lines
        for (int i = 0; i < count - 1; i++)
        {
            float x1 = _circleSize / 2f + spacing * i;
            float x2 = _circleSize / 2f + spacing * (i + 1);
            Color lineColor = i < _currentStep ? ZidimiStyle.Primary : ZidimiStyle.Border;
            using var pen = new Pen(lineColor, 2f);
            g.DrawLine(pen, x1 + _circleSize / 2f + 4, cy, x2 - _circleSize / 2f - 4, cy);
        }

        using var numberFont = new Font(Font.FontFamily, Math.Max(7f, _circleSize * 0.36f), FontStyle.Bold, GraphicsUnit.Point);

        for (int i = 0; i < count; i++)
        {
            float cx = _circleSize / 2f + spacing * i;
            var circle = new RectangleF(cx - _circleSize / 2f, cy - _circleSize / 2f, _circleSize, _circleSize);

            bool completed = i < _currentStep;
            bool active = i == _currentStep;

            Color fillColor = completed || active
                ? ZidimiStyle.Primary
                : ZidimiStyle.BackgroundSecondary;
            Color outline = completed || active ? ZidimiStyle.Primary : ZidimiStyle.Border;
            Color textColor = completed || active ? ZidimiStyle.TextOnPrimary : ZidimiStyle.TextSecondary;

            using (var fill = new SolidBrush(fillColor))
            {
                g.FillEllipse(fill, circle);
            }

            using (var pen = new Pen(outline, active ? 2.5f : 1.5f))
            {
                g.DrawEllipse(pen, circle);
            }

            if (active)
            {
                using var halo = new Pen(Color.FromArgb(70, ZidimiStyle.Primary), 4f);
                g.DrawEllipse(halo, circle.X - 2, circle.Y - 2, circle.Width + 4, circle.Height + 4);
            }

            if (completed)
            {
                using var mark = new Pen(textColor, Math.Max(2f, _circleSize / 12f))
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                    LineJoin = LineJoin.Round
                };
                g.DrawLines(mark, new[]
                {
                    new PointF(cx - _circleSize * 0.2f, cy),
                    new PointF(cx - _circleSize * 0.05f, cy + _circleSize * 0.14f),
                    new PointF(cx + _circleSize * 0.22f, cy - _circleSize * 0.16f)
                });
            }
            else
            {
                string label = (i + 1).ToString();
                using var brush = new SolidBrush(textColor);
                using var format = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                g.DrawString(label, numberFont, brush, circle, format);
            }
        }
    }
}
