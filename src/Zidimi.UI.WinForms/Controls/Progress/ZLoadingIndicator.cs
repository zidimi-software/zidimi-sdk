using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Progress;

/// <summary>
/// Animated loading indicators: spinner, rings, dots, bars and orbit.
/// </summary>
[ToolboxBitmap(typeof(ProgressBar))]
public class ZLoadingIndicator : ZControl
{
    private readonly System.Windows.Forms.Timer _timer;
    private float _phase;
    private LoadingIndicatorStyle _style = LoadingIndicatorStyle.Spinner;
    private float _thickness = 4f;
    private Color _color = ZidimiStyle.Primary;
    private bool _customColor;
    private bool _active = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="ZLoadingIndicator"/> class.
    /// </summary>
    public ZLoadingIndicator()
    {
        Size = new Size(40, 40);
        _timer = new System.Windows.Forms.Timer { Interval = 30 };
        _timer.Tick += (_, _) =>
        {
            _phase += 0.045f;
            if (_phase > 1f) _phase -= 1f;
            Invalidate();
        };
    }

    /// <summary>Gets or sets the indicator style.</summary>
    [Category("Appearance"), DefaultValue(LoadingIndicatorStyle.Spinner)]
    public LoadingIndicatorStyle Style
    {
        get => _style;
        set { _style = value; Invalidate(); }
    }

    /// <summary>Gets or sets the accent color.</summary>
    [Category("Appearance")]
    public Color Color
    {
        get => _color;
        set { _color = value; _customColor = true; Invalidate(); }
    }

    /// <summary>Resets <see cref="Color"/> to the theme primary color.</summary>
    public void ResetColor()
    {
        _customColor = false;
        _color = ZidimiStyle.Primary;
        Invalidate();
    }

    /// <summary>Gets or sets the stroke thickness in pixels.</summary>
    [Category("Appearance"), DefaultValue(4f)]
    public float Thickness
    {
        get => _thickness;
        set { _thickness = Math.Max(1f, value); Invalidate(); }
    }

    /// <summary>Gets or sets whether the animation runs.</summary>
    [Category("Behavior"), DefaultValue(true)]
    public bool Active
    {
        get => _active;
        set
        {
            _active = value;
            if (value && IsHandleCreated && !DesignMode) _timer.Start();
            else _timer.Stop();
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnRefreshTheme()
    {
        if (!_customColor) _color = ZidimiStyle.Primary;
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!DesignMode && _active) _timer.Start();
    }

    /// <inheritdoc />
    protected override void OnHandleDestroyed(EventArgs e)
    {
        _timer.Stop();
        base.OnHandleDestroyed(e);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Stop();
            _timer.Dispose();
        }
        base.Dispose(disposing);
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        ApplyQualityGraphics(g);

        float size = Math.Min(Width, Height);
        float cx = Width / 2f;
        float cy = Height / 2f;
        Color accent = Enabled ? _color : ZidimiStyle.DisabledBorder;
        float thickness = Math.Min(_thickness, size / 4f);

        switch (_style)
        {
            case LoadingIndicatorStyle.Spinner:
                DrawSpinner(g, cx, cy, size, thickness, accent);
                break;
            case LoadingIndicatorStyle.Ring:
                DrawRing(g, cx, cy, size, thickness, accent);
                break;
            case LoadingIndicatorStyle.DualRing:
                DrawDualRing(g, cx, cy, size, thickness, accent);
                break;
            case LoadingIndicatorStyle.Dots:
                DrawDots(g, cx, cy, size, accent, false);
                break;
            case LoadingIndicatorStyle.WaveDots:
                DrawDots(g, cx, cy, size, accent, true);
                break;
            case LoadingIndicatorStyle.BouncingBars:
                DrawBouncingBars(g, cx, cy, size, accent);
                break;
            case LoadingIndicatorStyle.PulseRing:
                DrawPulseRing(g, cx, cy, size, accent);
                break;
            case LoadingIndicatorStyle.Orbit:
                DrawOrbit(g, cx, cy, size, thickness, accent);
                break;
            default:
                DrawPieSpinner(g, cx, cy, size, accent);
                break;
        }
    }

    private void DrawSpinner(Graphics g, float cx, float cy, float size, float thickness, Color accent)
    {
        float radius = size / 2f - thickness / 2f - 2f;
        using var track = new Pen(Color.FromArgb(50, accent), thickness);
        g.DrawEllipse(track, cx - radius, cy - radius, radius * 2f, radius * 2f);

        using var arc = new Pen(accent, thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawArc(arc, cx - radius, cy - radius, radius * 2f, radius * 2f, _phase * 360f, 90f);
    }

    private void DrawRing(Graphics g, float cx, float cy, float size, float thickness, Color accent)
    {
        float radius = size / 2f - thickness / 2f - 2f;
        using var track = new Pen(Color.FromArgb(45, accent), thickness);
        g.DrawEllipse(track, cx - radius, cy - radius, radius * 2f, radius * 2f);

        float sweep = 60f + 120f * (float)Math.Abs(Math.Sin(_phase * Math.PI * 2.0));
        using var arc = new Pen(accent, thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawArc(arc, cx - radius, cy - radius, radius * 2f, radius * 2f, _phase * 360f, sweep);
    }

    private void DrawDualRing(Graphics g, float cx, float cy, float size, float thickness, Color accent)
    {
        float outer = size / 2f - thickness / 2f - 1f;
        float inner = outer - thickness * 2f;
        using var arc1 = new Pen(accent, thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawArc(arc1, cx - outer, cy - outer, outer * 2f, outer * 2f, _phase * 360f, 120f);
        if (inner > 2f)
        {
            using var arc2 = new Pen(Color.FromArgb(140, accent), thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(arc2, cx - inner, cy - inner, inner * 2f, inner * 2f, -_phase * 540f, 120f);
        }
    }

    private void DrawDots(Graphics g, float cx, float cy, float size, Color accent, bool wave)
    {
        const int count = 5;
        float spacing = size / (count + 1);
        float dot = Math.Max(4f, spacing * 0.55f);

        for (int i = 0; i < count; i++)
        {
            float t = _phase - i * 0.14f;
            float bounce = (float)Math.Sin(t * Math.PI * 2.0);
            if (bounce < 0f) bounce = 0f;

            float x = cx - size / 2f + spacing * (i + 1) - dot / 2f;
            float y = wave
                ? cy - dot / 2f - bounce * (size * 0.28f)
                : cy - dot / 2f;
            int alpha = wave ? 80 + (int)(175 * bounce) : 70 + (int)(180 * ((i / (float)count + _phase) % 1f));

            using var brush = new SolidBrush(Color.FromArgb(Math.Min(255, Math.Max(40, alpha)), accent));
            g.FillEllipse(brush, x, y, dot, dot);
        }
    }

    private void DrawBouncingBars(Graphics g, float cx, float cy, float size, Color accent)
    {
        const int count = 5;
        float spacing = size / (count + 1);
        float barWidth = Math.Max(3f, spacing * 0.5f);
        float maxHeight = size * 0.85f;

        for (int i = 0; i < count; i++)
        {
            float t = (float)Math.Abs(Math.Sin((_phase * 2f + i * 0.18f) * Math.PI * 2.0));
            float height = Math.Max(barWidth, maxHeight * (0.25f + 0.75f * t));
            float x = cx - size / 2f + spacing * (i + 1) - barWidth / 2f;
            var rect = new RectangleF(x, cy - height / 2f, barWidth, height);
            using GraphicsPath path = DrawHelper.CreateRoundedPath(rect, new CornerRadius((int)(barWidth / 2f)));
            using var brush = new SolidBrush(accent);
            g.FillPath(brush, path);
        }
    }

    private void DrawPulseRing(Graphics g, float cx, float cy, float size, Color accent)
    {
        float radius = size / 2f - 3f;
        for (int i = 0; i < 2; i++)
        {
            float p = (_phase + i * 0.5f) % 1f;
            float r = radius * (0.25f + 0.75f * p);
            int alpha = (int)(180 * (1f - p));
            using var pen = new Pen(Color.FromArgb(Math.Max(0, alpha), accent), 2.5f);
            g.DrawEllipse(pen, cx - r, cy - r, r * 2f, r * 2f);
        }

        using var core = new SolidBrush(accent);
        float dot = size * 0.16f;
        g.FillEllipse(core, cx - dot / 2f, cy - dot / 2f, dot, dot);
    }

    private void DrawOrbit(Graphics g, float cx, float cy, float size, float thickness, Color accent)
    {
        float radius = size / 2f - thickness - 3f;
        using (var track = new Pen(Color.FromArgb(40, accent), 1.5f))
        {
            g.DrawEllipse(track, cx - radius, cy - radius, radius * 2f, radius * 2f);
        }

        float d = thickness * 1.6f;
        for (int i = 0; i < 3; i++)
        {
            double angle = (_phase * 2.0 + i / 3.0) * Math.PI * 2.0;
            float x = cx + (float)Math.Cos(angle) * radius;
            float y = cy + (float)Math.Sin(angle) * radius;
            using var brush = new SolidBrush(Color.FromArgb(90 + i * 60, accent));
            g.FillEllipse(brush, x - d / 2f, y - d / 2f, d, d);
        }
    }

    private void DrawPieSpinner(Graphics g, float cx, float cy, float size, Color accent)
    {
        float radius = size / 2f - 2f;
        float startAngle = _phase * 720f;
        using var brush = new SolidBrush(accent);
        using var path = new GraphicsPath();
        path.AddPie(cx - radius, cy - radius, radius * 2f, radius * 2f, startAngle, 90f);
        path.AddPie(cx - radius, cy - radius, radius * 2f, radius * 2f, startAngle + 180f, 45f);
        g.FillPath(brush, path);
    }
}

/// <summary>
/// Animated shapes available for <see cref="ZLoadingIndicator"/>.
/// </summary>
public enum LoadingIndicatorStyle
{
    /// <summary>Rotating arc on a faint ring.</summary>
    Spinner,

    /// <summary>Arc with variable length rotating on a ring.</summary>
    Ring,

    /// <summary>Two arcs rotating in opposite directions.</summary>
    DualRing,

    /// <summary>Row of dots pulsing in sequence.</summary>
    Dots,

    /// <summary>Row of dots jumping like a wave.</summary>
    WaveDots,

    /// <summary>Five vertical bars that grow and shrink.</summary>
    BouncingBars,

    /// <summary>Expanding pulse rings around a dot.</summary>
    PulseRing,

    /// <summary>Three dots orbiting around a circle.</summary>
    Orbit,

    /// <summary>Two pie wedges rotating around the center.</summary>
    PieSpinner
}
