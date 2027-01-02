using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Themes;
using WinFormsTimer = System.Windows.Forms.Timer;

namespace Zidimi.UI.WinForms.Controls.SeekBar;

/// <summary>
/// Media seek bar with animated audio-reactive effects.
/// <para>
/// <see cref="Value"/> is the playback position from 0 to 1. Click or drag to seek; the control
/// raises <see cref="SeekRequested"/>. Push real spectrum data with <see cref="SetSpectrum"/> or
/// let the control simulate audio with <see cref="SimulateAudio"/>.
/// </para>
/// </summary>
[ToolboxBitmap(typeof(TrackBar))]
[DefaultEvent("ValueChanged")]
public class ZSeekBar : Control
{
    private const int BandCount = 64;

    private static readonly Color[] DefaultPalette =
    {
        Color.FromArgb(139, 92, 246),
        Color.FromArgb(245, 158, 11),
        Color.FromArgb(236, 72, 153),
        Color.FromArgb(56, 189, 248),
        Color.FromArgb(52, 211, 153)
    };

    private sealed class InkDrop
    {
        public float X;
        public float Y;
        public float Size;
        public float Born;
        public int ColorIndex;
    }

    private sealed class Bubble
    {
        public float X;
        public float Y;
        public float R;
        public float Speed;
        public float Phase;
    }

    private sealed class Spot
    {
        public float X;
        public float Y;
        public float R;
        public float Speed;
        public float Phase;
        public float Depth;
        public int Band;
        public int ColorIndex;
    }

    // ----- State -----
    private readonly WinFormsTimer _timer;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly float[] _bands = new float[BandCount];
    private readonly float[] _external = new float[BandCount];
    private readonly Spot[] _spots;
    private long _externalStamp;
    private bool _hasExternal;
    private float _lastTime;
    private float _frameTime;
    private float _level;
    private float _bass;
    private double _value;
    private Image? _cover;
    private Color[] _palette = DefaultPalette;
    private bool _playing = true;
    private int _radius = 8;
    private bool _seeking;
    private SeekEffect _effect = SeekEffect.Classic;
    private float[]? _waveform;
    private readonly float[] _spectrumPeaks = new float[512];
    private readonly List<InkDrop> _inkDrops = new();
    private readonly Random _inkRandom = new(5);
    private float _inkAccumulator;
    private readonly Bubble[] _bubbles;
    private Bitmap? _blurSample;
    private Bitmap? _stripeSample;

    // ----- Events -----
    /// <summary>Occurs when <see cref="Value"/> changes.</summary>
    [Category("Action"), Description("Occurs when the playback position changes.")]
    public event EventHandler? ValueChanged;

    /// <summary>Occurs when the user clicks or drags on the bar to seek.</summary>
    [Category("Action"), Description("Occurs when the user requests a new position.")]
    public event EventHandler? SeekRequested;

    /// <summary>
    /// Initializes a new instance of the <see cref="ZSeekBar"/> class.
    /// </summary>
    public ZSeekBar()
    {
        SetStyle(
            ControlStyles.UserPaint
            | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);
        DoubleBuffered = true;
        BackColor = Color.FromArgb(10, 9, 14);
        ForeColor = Color.White;
        Cursor = Cursors.Hand;

        _timer = new WinFormsTimer { Interval = 33 };
        _timer.Tick += (_, _) => Step();

        _spots = CreateSpots();
        _bubbles = CreateBubbles();
    }

    // ----- Properties -----

    /// <summary>Gets or sets the playback position from 0 to 1.</summary>
    [Category("Seek"), DefaultValue(0.0)]
    [Description("Playback position from 0 to 1.")]
    public double Value
    {
        get => _value;
        set
        {
            double clamped = Math.Max(0.0, Math.Min(1.0, value));
            if (Math.Abs(clamped - _value) < 1e-9) return;
            _value = clamped;
            ValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    /// <summary>Gets or sets whether audio effects are active. When false, effects fall to zero.</summary>
    [Category("Seek"), DefaultValue(true)]
    [Description("False pauses the audio effects.")]
    public bool Playing
    {
        get => _playing;
        set => _playing = value;
    }

    /// <summary>Gets or sets the corner radius in pixels.</summary>
    [Category("Appearance"), DefaultValue(8)]
    [Description("Corner radius in pixels.")]
    public int Radius
    {
        get => _radius;
        set { _radius = Math.Max(0, value); Invalidate(); }
    }

    /// <summary>Gets or sets the visual effect drawn while playing.</summary>
    [Category("Appearance"), DefaultValue(SeekEffect.Classic)]
    [Description("Visual effect drawn while playing.")]
    public SeekEffect Effect
    {
        get => _effect;
        set { _effect = value; Invalidate(); }
    }

    /// <summary>Gets or sets whether to simulate audio bands when no external spectrum is supplied.</summary>
    [Category("Behavior"), DefaultValue(true)]
    [Description("Simulate audio bands when SetSpectrum is not used.")]
    public bool SimulateAudio { get; set; } = true;

    /// <summary>Gets or sets the cover image. Its dominant colors become the accent palette.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image? Cover
    {
        get => _cover;
        set
        {
            _cover = value;
            _palette = value != null ? ExtractPalette(value) : DefaultPalette;
            _waveform = null;
            ReleaseImageSamples();
            _inkDrops.Clear();
            Invalidate();
        }
    }

    /// <summary>Gets or sets the accent palette used by the effects (at least two colors).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color[] AccentColors
    {
        get => _palette;
        set
        {
            _palette = value != null && value.Length >= 2 ? (Color[])value.Clone() : DefaultPalette;
            ReleaseImageSamples();
            _inkDrops.Clear();
            Invalidate();
        }
    }

    // ----- Public methods -----

    /// <summary>
    /// Pushes spectrum magnitudes (values 0..1, low to high frequency). Call repeatedly while playing.
    /// </summary>
    public void SetSpectrum(float[]? magnitudes)
    {
        if (magnitudes == null || magnitudes.Length == 0)
        {
            _hasExternal = false;
            return;
        }

        int n = magnitudes.Length;
        for (int i = 0; i < BandCount; i++)
        {
            int lo = i * n / BandCount;
            int hi = Math.Max(lo + 1, (i + 1) * n / BandCount);
            float m = 0f;
            for (int k = lo; k < hi && k < n; k++)
            {
                if (magnitudes[k] > m) m = magnitudes[k];
            }
            _external[i] = Clamp01(m);
        }

        _hasExternal = true;
        _externalStamp = _clock.ElapsedMilliseconds;
    }

    /// <summary>
    /// Supplies waveform peak values (0..1) for <see cref="SeekEffect.Waveform"/>.
    /// Pass null to return to the simulated waveform.
    /// </summary>
    public void SetWaveform(float[]? peaks)
    {
        _waveform = peaks != null && peaks.Length > 0 ? peaks : null;
        Invalidate();
    }

    // ----- Lifecycle -----

    /// <inheritdoc />
    protected override Size DefaultSize => new Size(280, 36);

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!DesignMode) _timer.Start();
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
            ReleaseImageSamples();
        }
        base.Dispose(disposing);
    }

    private void ReleaseImageSamples()
    {
        if (_blurSample != null)
        {
            _blurSample.Dispose();
            _blurSample = null;
        }
        if (_stripeSample != null)
        {
            _stripeSample.Dispose();
            _stripeSample = null;
        }
    }

    // ----- Animation -----

    private void Step()
    {
        if (IsDisposed || !Visible || Width < 2 || Height < 2) return;

        float t = (float)_clock.Elapsed.TotalSeconds;
        float dt = Math.Min(0.1f, Math.Max(0.001f, t - _lastTime));
        _lastTime = t;
        _frameTime = t;

        UpdateAudio(dt, t);
        UpdateEffects(dt);
        Invalidate();
    }

    private void UpdateEffects(float dt)
    {
        // Falling spectrum peak markers.
        for (int i = 0; i < _spectrumPeaks.Length; i++)
        {
            _spectrumPeaks[i] = Math.Max(0f, _spectrumPeaks[i] - dt * 0.35f);
        }

        if (_effect != SeekEffect.InkBloom) return;

        float px = (float)(_value * Width);
        if (_inkDrops.Count == 0 && px > 10f)
        {
            for (int i = 0; i < 24; i++)
            {
                SpawnInkDrop((float)_inkRandom.NextDouble() * px, _frameTime - (float)_inkRandom.NextDouble() * 10f);
            }
        }

        if (!_playing) return;
        _inkAccumulator += dt * (1f + 5f * _bass);
        if (_inkAccumulator > 0.28f)
        {
            _inkAccumulator = 0f;
            SpawnInkDrop(px - (float)_inkRandom.NextDouble() * 6f, _frameTime);
        }
    }

    private void SpawnInkDrop(float x, float born)
    {
        _inkDrops.Add(new InkDrop
        {
            X = x,
            Y = (float)_inkRandom.NextDouble() * Height,
            Size = Height * (0.7f + (float)_inkRandom.NextDouble() * 0.9f),
            Born = born,
            ColorIndex = _inkRandom.Next(5)
        });

        if (_inkDrops.Count > 80) _inkDrops.RemoveAt(0);
    }

    private void UpdateAudio(float dt, float t)
    {
        bool ext = _hasExternal && (_clock.ElapsedMilliseconds - _externalStamp) < 400;
        float up = 1f - (float)Math.Exp(-dt * 28f);
        float down = 1f - (float)Math.Exp(-dt * 7f);
        float sum = 0f, bass = 0f, mid = 0f, high = 0f;

        for (int i = 0; i < BandCount; i++)
        {
            float target = 0f;
            if (_playing)
            {
                if (ext)
                {
                    target = _external[i];
                }
                else if (SimulateAudio)
                {
                    float u = i / (float)(BandCount - 1);
                    float a = 0.5f + 0.5f * (float)Math.Sin(t * 2.1f + i * 0.55f);
                    float b = 0.5f + 0.5f * (float)Math.Sin(t * 3.3f - i * 0.21f);
                    float beat = 0.6f + 0.4f * (float)Math.Sin(t * 5.2f);
                    target = Clamp01(a * b * (1f - 0.65f * u) * (0.6f + 0.4f * beat)
                                     + 0.1f * Hash((int)(t * 20f) * 97 + i));
                }
            }

            _bands[i] = Lerp(_bands[i], target, target > _bands[i] ? up : down);
            sum += _bands[i];
            if (i < 8) bass += _bands[i];
            else if (i < 32) mid += _bands[i];
            else high += _bands[i];
        }

        _level = sum / BandCount;
        _bass = bass / 8f;
    }

    // ----- Mouse -----

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            _seeking = true;
            SeekTo(e.X);
        }
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_seeking) SeekTo(e.X);
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _seeking = false;
    }

    private void SeekTo(int x)
    {
        Value = Width > 0 ? x / (double)Width : 0.0;
        SeekRequested?.Invoke(this, EventArgs.Empty);
    }

    // ----- Painting -----

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.Clear(Parent != null ? Parent.BackColor : ZidimiStyle.Background);

        if (Width < 4 || Height < 4) return;

        var rect = new RectangleF(0, 0, Width, Height);
        float px = (float)(_value * Width);

        using GraphicsPath clip = RoundedRect(new RectangleF(0, 0, Width - 1, Height - 1), _radius);
        using (var background = new SolidBrush(BackColor))
        {
            g.FillPath(background, clip);
        }

        GraphicsState state = g.Save();
        g.SetClip(clip, CombineMode.Replace);
        PaintLayers(g, rect, px);
        g.Restore(state);

        using var border = new Pen(Color.FromArgb(40, 255, 255, 255));
        g.DrawPath(border, clip);
    }

    private void PaintLayers(Graphics g, RectangleF rect, float px)
    {
        bool clipToPlayed = _effect == SeekEffect.Aurora
            || _effect == SeekEffect.Cinema
            || _effect == SeekEffect.ColorMesh
            || _effect == SeekEffect.Holographic
            || _effect == SeekEffect.InkBloom;
        bool showPlayhead = _effect == SeekEffect.Classic
            || clipToPlayed
            || _effect == SeekEffect.CoverStripes;
        float edgeFade = GetEdgeFade();

        if (clipToPlayed)
        {
            if (px > 0.5f)
            {
                GraphicsState clipState = g.Save();
                g.IntersectClip(new RectangleF(0, 0, px, rect.Height));
                DrawEffect(g, rect, px);
                g.Restore(clipState);

                float fade = Math.Min(edgeFade, px);
                if (fade > 1f)
                {
                    var fadeRect = new RectangleF(px - fade - 0.5f, 0, fade + 1f, rect.Height);
                    using var fadeBrush = new LinearGradientBrush(
                        fadeRect, Alpha(BackColor, 0f), BackColor, LinearGradientMode.Horizontal);
                    g.FillRectangle(fadeBrush, px - fade - 0.5f, 0, fade + 1f, rect.Height);
                }
            }
        }
        else
        {
            DrawEffect(g, rect, px);
        }

        // Unplayed part of the bar.
        if (px < rect.Width - 0.5f)
        {
            DrawUnplayed(g, rect, px);
        }

        if (showPlayhead && px > 0.5f)
        {
            using var pen = new Pen(Color.FromArgb(200, 255, 255, 255), 1.5f);
            g.DrawLine(pen, px, 0, px, rect.Height);
        }
    }

    private float GetEdgeFade()
    {
        switch (_effect)
        {
            case SeekEffect.Aurora: return 40f;
            case SeekEffect.Cinema: return 24f;
            case SeekEffect.ColorMesh: return 36f;
            case SeekEffect.CoverStripes: return 60f;
            case SeekEffect.Holographic: return 30f;
            case SeekEffect.InkBloom: return 18f;
            case SeekEffect.Silk: return 0f;
            default: return 28f;
        }
    }

    private void DrawUnplayed(Graphics g, RectangleF r, float px)
    {
        switch (_effect)
        {
            case SeekEffect.NeonTube:
                {
                    float ty = Math.Max(4f, r.Height * 0.16f);
                    using var pen = new Pen(Color.FromArgb(70, 150, 150, 170), 1.5f);
                    g.DrawLine(pen, px, ty, r.Width + 4f, ty);
                    break;
                }
            case SeekEffect.Cinema:
                DrawCinemaScene(g, r, 0.22f);
                break;
            case SeekEffect.Silk:
                {
                    using var pen = new Pen(Color.FromArgb(45, 200, 200, 230), 1f);
                    g.DrawLine(pen, px, r.Height / 2f, r.Width, r.Height / 2f);
                    break;
                }
        }
    }

    private void DrawEffect(Graphics g, RectangleF r, float px)
    {
        if (px < 2f) return;

        switch (_effect)
        {
            case SeekEffect.Aurora:
                DrawAurora(g, r, px);
                break;
            case SeekEffect.NeonTube:
                DrawNeonTube(g, r, px);
                break;
            case SeekEffect.Bokeh:
                DrawBokeh(g, r, px);
                break;
            case SeekEffect.Waveform:
                DrawWaveform(g, r, px);
                break;
            case SeekEffect.Cinema:
                DrawCinemaScene(g, r, 0.75f + 0.25f * Clamp01(_level * 2f));
                break;
            case SeekEffect.CoverStripes:
                DrawCoverStripes(g, r, px);
                break;
            case SeekEffect.ColorMesh:
                DrawColorMesh(g, r, px);
                break;
            case SeekEffect.Holographic:
                DrawHolographic(g, r, px);
                break;
            case SeekEffect.InkBloom:
                DrawInkBloom(g, r, px);
                break;
            case SeekEffect.LedGrid:
                DrawLedGrid(g, r, px);
                break;
            case SeekEffect.Liquid:
                DrawLiquid(g, r, px);
                break;
            case SeekEffect.Silk:
                DrawSilk(g, r, px);
                break;
            case SeekEffect.Spectrum:
                DrawSpectrum(g, r, px);
                break;
            default:
                DrawClassic(g, r, px);
                break;
        }
    }

    private void DrawClassic(Graphics g, RectangleF r, float px)
    {
        float h = r.Height;
        Color c = PaletteColor(0);

        using (var fill = new LinearGradientBrush(
            new RectangleF(0, 0, px + 1f, h), Alpha(c, 0.10f), Alpha(c, 0.85f), LinearGradientMode.Horizontal))
        {
            g.FillRectangle(fill, 0, 0, px, h);
        }

        using (var sheen = new LinearGradientBrush(
            new RectangleF(0, 0, px + 1f, h), Color.FromArgb(50, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
        {
            g.FillRectangle(sheen, 0, 0, px, h);
        }

        Blob(g, px, h / 2f, 46f + 20f * _level, h * 0.9f, Mix(c, Color.White, 0.3f), 0.55f);

        using var pen = new Pen(Color.FromArgb(225, 255, 255, 255), 2f);
        g.DrawLine(pen, px, 0, px, h);
    }

    private void DrawAurora(Graphics g, RectangleF r, float px)
    {
        const int step = 4;
        int n = (int)(px / step) + 2;
        float h = r.Height;
        float cy = h / 2f;
        float swell = 0.35f + 0.9f * _level + 0.35f * _bass;

        for (int k = 0; k < 3; k++)
        {
            var points = new PointF[n];
            float f1 = 0.017f + 0.006f * k;
            float f2 = 0.043f - 0.009f * k;
            float speed = 0.7f + 0.35f * k;

            for (int i = 0; i < n; i++)
            {
                float x = Math.Min(i * step, px);
                float u = x / px;
                float env = 0.25f + 0.75f * Smooth(u * 1.5f);
                float amp = h * 0.32f * swell * env;
                float y = cy
                          + (float)Math.Sin(x * f1 + _frameTime * speed + k * 2.1f) * amp
                          + (float)Math.Sin(x * f2 - _frameTime * speed * 1.3f + k) * amp * 0.45f;
                points[i] = new PointF(x, y);
            }

            GlowLine(g, points, Mix(PaletteColor(k), Color.White, 0.15f), 1.5f, 6f, 1f);
        }

        Blob(g, px, cy, 34f, h, PaletteColor(1), 0.35f);
    }

    private void DrawNeonTube(Graphics g, RectangleF r, float px)
    {
        float h = r.Height;
        float ty = Math.Max(4f, h * 0.16f);
        float flicker = 0.82f + 0.18f * Noise1(_frameTime * 16f);
        if (Noise1(_frameTime * 2.3f + 50f) > 0.9f)
        {
            flicker *= 0.55f + 0.3f * Noise1(_frameTime * 40f);
        }

        Color c = Mix(PaletteColor(0), Color.White, 0.25f);

        GraphicsState state = g.Save();
        g.IntersectClip(new RectangleF(0, 0, px, h));

        using (var spill = new LinearGradientBrush(
            new RectangleF(0, ty, Math.Max(px, 2f), h - ty + 1f),
            Alpha(c, 0.25f * flicker), Alpha(c, 0f), LinearGradientMode.Vertical))
        {
            g.FillRectangle(spill, 0, ty, px, h - ty + 1f);
        }

        GlowLine(g, new[] { new PointF(-4f, ty), new PointF(px, ty) }, c, 1.6f, 5f, flicker);
        g.Restore(state);

        Blob(g, px, ty, 14f, 14f, Color.White, 0.85f * flicker);
        using var dot = new SolidBrush(Alpha(Color.White, flicker));
        g.FillEllipse(dot, px - 2f, ty - 2f, 4f, 4f);
    }

    private void DrawBokeh(Graphics g, RectangleF r, float px)
    {
        float h = r.Height;
        float scale = h / 36f;

        foreach (Spot spot in _spots)
        {
            float energy = Band(spot.Band / (float)(BandCount - 1));
            float x = ((spot.X + _frameTime * spot.Speed) % 1f) * r.Width;
            float fade = Smooth((px - x) / 50f);
            if (fade <= 0.01f) continue;

            float y = spot.Y * h + (float)Math.Sin(_frameTime * 0.6f + spot.Phase) * 3f;
            float radius = spot.R * scale * (0.8f + 0.6f * energy);
            float a = (0.18f + 0.7f * energy) * (1f - 0.45f * spot.Depth) * fade;
            Color c = PaletteColor(spot.ColorIndex);

            Blob(g, x, y, radius * 1.8f, radius * 1.8f, c, a * 0.5f);
            using (var fill = new SolidBrush(Alpha(c, a * 0.35f)))
            {
                g.FillEllipse(fill, x - radius, y - radius, radius * 2f, radius * 2f);
            }
            using (var outline = new Pen(Alpha(Mix(c, Color.White, 0.4f), a * 0.7f), 1f))
            {
                g.DrawEllipse(outline, x - radius, y - radius, radius * 2f, radius * 2f);
            }
        }

        Blob(g, px, h * 0.3f, 9f, 9f, Color.White, 0.9f);
        using var marker = new SolidBrush(Color.White);
        g.FillEllipse(marker, px - 2f, h * 0.3f - 2f, 4f, 4f);
    }

    private void DrawWaveform(Graphics g, RectangleF r, float px)
    {
        const int barWidth = 2;
        const int gap = 1;
        const int pitch = barWidth + gap;

        float[] peaks = GetWaveformPeaks();
        int n = (int)(r.Width / pitch);
        if (n < 2) return;

        float h = r.Height;
        float cy = h / 2f;
        float maxHalf = h / 2f - 2f;

        g.SmoothingMode = SmoothingMode.None;
        using (var brush = new SolidBrush(Color.White))
        {
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                int lo = (int)(i * (long)peaks.Length / n);
                int hi = Math.Max(lo + 1, (int)((i + 1) * (long)peaks.Length / n));
                float v = 0f;
                for (int k = lo; k < hi && k < peaks.Length; k++)
                {
                    if (peaks[k] > v) v = peaks[k];
                }

                float x = i * pitch + (r.Width - n * pitch + gap) / 2f;
                bool played = x + barWidth <= px;
                float near = (float)Math.Exp(-Math.Abs(x - px) / 40f);
                float half = Math.Max(1.5f, v * maxHalf * (1f + 0.35f * _level * near));
                half = Math.Min(half, h / 2f - 1f);

                brush.Color = played
                    ? (near > 0.9f ? Color.White : Mix(PaletteAt(u), Color.White, near * 0.5f))
                    : Color.FromArgb(95, 150, 150, 165);

                g.FillRectangle(brush, (int)x, (int)(cy - half), barWidth, (int)Math.Ceiling(half * 2f));
            }
        }
        g.SmoothingMode = SmoothingMode.AntiAlias;
    }

    private float[] GetWaveformPeaks()
    {
        if (_waveform != null) return _waveform;

        var peaks = new float[600];
        for (int i = 0; i < peaks.Length; i++)
        {
            float env = 0.55f + 0.45f * (float)Math.Sin(i * 0.011f + 1f);
            float v = 0.5f * Noise1(i * 0.08f) + 0.3f * Noise1(i * 0.31f + 9f) + 0.2f * Hash(i);
            peaks[i] = Clamp01(0.12f + v * env);
        }

        _waveform = peaks;
        return peaks;
    }

    private Bitmap CreateCoverSample(int w, int h)
    {
        var bmp = new Bitmap(w, h);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            if (_cover != null)
            {
                g.DrawImage(_cover, new Rectangle(0, 0, w, h));
            }
            else
            {
                var rect = new Rectangle(0, 0, w, h);
                using var brush = new LinearGradientBrush(rect, Color.Black, Color.White, LinearGradientMode.Horizontal);
                int n = _palette.Length;
                var blend = new ColorBlend(n);
                for (int i = 0; i < n; i++)
                {
                    blend.Positions[i] = n == 1 ? 0f : i / (float)(n - 1);
                    blend.Colors[i] = _palette[i];
                }
                brush.InterpolationColors = blend;
                g.FillRectangle(brush, rect);
            }
        }
        return bmp;
    }

    private void DrawCinemaScene(Graphics g, RectangleF r, float opacity)
    {
        if (_blurSample == null) _blurSample = CreateCoverSample(24, 24);

        float w = r.Width;
        float h = r.Height;
        float s = Math.Max(w * 1.4f, h * 3f);
        float ox = -(s - w) / 2f + (float)Math.Sin(_frameTime * 0.12f) * (s - w) / 2f * 0.9f;
        float oy = -(s - h) / 2f + (float)Math.Cos(_frameTime * 0.09f) * (s - h) / 2f * 0.8f;

        var matrix = new ColorMatrix { Matrix33 = Clamp01(opacity) };
        using (var attributes = new ImageAttributes())
        {
            attributes.SetColorMatrix(matrix);
            attributes.SetWrapMode(WrapMode.TileFlipXY);
            var dest = new[]
            {
                new PointF(ox, oy),
                new PointF(ox + s, oy),
                new PointF(ox, oy + s)
            };
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(_blurSample, dest, new RectangleF(0, 0, _blurSample.Width, _blurSample.Height), GraphicsUnit.Pixel, attributes);
        }

        // Film-style vignette: darker at the top and bottom edges.
        var vignetteRect = new RectangleF(0, 0, w, h);
        using var vignette = new LinearGradientBrush(vignetteRect, Color.White, Color.White, LinearGradientMode.Vertical);
        var blend = new ColorBlend(3);
        blend.Positions[0] = 0f;
        blend.Colors[0] = Color.FromArgb(130, 0, 0, 0);
        blend.Positions[1] = 0.5f;
        blend.Colors[1] = Color.FromArgb(0, 0, 0, 0);
        blend.Positions[2] = 1f;
        blend.Colors[2] = Color.FromArgb(130, 0, 0, 0);
        vignette.InterpolationColors = blend;
        g.FillRectangle(vignette, vignetteRect);
    }

    private void DrawCoverStripes(Graphics g, RectangleF r, float px)
    {
        const int cols = 96;
        const int rows = 4;
        if (_stripeSample == null) _stripeSample = CreateCoverSample(cols, rows);

        using (var attributes = new ImageAttributes())
        {
            attributes.SetWrapMode(WrapMode.TileFlipXY);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(_stripeSample, new Rectangle(0, 0, (int)r.Width, (int)r.Height),
                0, 0, cols, rows, GraphicsUnit.Pixel, attributes);
        }

        float h = r.Height;
        for (float x = 0; x < px; x += 3f)
        {
            float wave = 0.5f + 0.5f * (float)Math.Sin(x * 0.08f - _frameTime * 2f);
            using var pen = new Pen(Color.FromArgb((int)(30 + 40 * (1f - wave)), 0, 0, 0), 1f);
            g.DrawLine(pen, x, 0, x, h);
        }

        using var sheen = new SolidBrush(Color.FromArgb((int)(Clamp01(_level) * 28f), 255, 255, 255));
        g.FillRectangle(sheen, 0, 0, px, h);
    }

    private void DrawColorMesh(Graphics g, RectangleF r, float px)
    {
        float h = r.Height;
        using (var baseFill = new SolidBrush(Mix(BackColor, PaletteColor(0), 0.25f)))
        {
            g.FillRectangle(baseFill, 0, 0, px, h);
        }

        const int count = 6;
        for (int i = 0; i < count; i++)
        {
            float energy = Band(i / (float)(count - 1));
            float cx = px * (i + 0.5f) / count + (float)Math.Sin(_frameTime * 0.3f + i * 1.9f) * px * 0.12f;
            float cy = h * (0.5f + 0.35f * (float)Math.Sin(_frameTime * 0.37f + i * 2.3f));
            float rx = (50f + px * 0.2f) * (1f + 0.3f * energy);
            float ry = h * 1.1f * (1f + 0.6f * energy);
            Blob(g, cx, cy, rx, ry, PaletteColor(i), 0.85f);
        }
    }

    private void DrawHolographic(Graphics g, RectangleF r, float px)
    {
        float h = r.Height;
        var rect = new RectangleF(0, 0, px, h);

        ToHsv(PaletteColor(0), out float h0, out float s0, out float v0);

        const int stops = 7;
        var blend = new ColorBlend(stops);
        for (int i = 0; i < stops; i++)
        {
            blend.Positions[i] = i / (float)(stops - 1);
            float hue = h0 + 50f * (float)Math.Sin(_frameTime * 0.5f + i * 1.1f) + i * 18f;
            blend.Colors[i] = FromHsv(hue, 0.35f + 0.25f * _level, 0.85f, 1f);
        }

        using (var baseBrush = new LinearGradientBrush(rect, Color.Black, Color.White, LinearGradientMode.Horizontal))
        {
            baseBrush.InterpolationColors = blend;
            g.FillRectangle(baseBrush, rect);
        }

        using (var tint = new SolidBrush(Alpha(PaletteColor(0), 0.22f)))
        {
            g.FillRectangle(tint, rect);
        }

        using (var grain = new Pen(Color.FromArgb(28, 0, 0, 0), 1f))
        {
            for (float x = 0; x < px; x += 3f) g.DrawLine(grain, x, 0, x, h);
        }

        using (var sheen = new LinearGradientBrush(rect, Color.FromArgb(80, 255, 255, 255), Color.FromArgb(70, 0, 0, 0), LinearGradientMode.Vertical))
        {
            g.FillRectangle(sheen, rect);
        }

        float gx = ((_frameTime * 0.22f) % 1.3f - 0.15f) * px;
        float sw = 90f;
        var sweep = new ColorBlend(3);
        sweep.Positions[0] = 0f;
        sweep.Colors[0] = Color.FromArgb(0, 255, 255, 255);
        sweep.Positions[1] = 0.5f;
        sweep.Colors[1] = Color.FromArgb(130, 255, 255, 255);
        sweep.Positions[2] = 1f;
        sweep.Colors[2] = Color.FromArgb(0, 255, 255, 255);
        var sweepRect = new RectangleF(gx - sw / 2f, 0, sw, h);
        using var sweepBrush = new LinearGradientBrush(sweepRect, Color.Black, Color.White, LinearGradientMode.Horizontal);
        sweepBrush.InterpolationColors = sweep;
        g.FillRectangle(sweepBrush, sweepRect);
    }

    private void DrawInkBloom(Graphics g, RectangleF r, float px)
    {
        foreach (InkDrop drop in _inkDrops)
        {
            float age = Math.Max(0f, _frameTime - drop.Born);
            float grow = 1f - (float)Math.Exp(-age * 0.45f);
            float radius = drop.Size * (0.35f + 1.3f * grow);
            float alpha = 0.5f * (0.55f + 0.45f * (float)Math.Exp(-age * 0.3f));
            Color c = PaletteColor(drop.ColorIndex);

            Blob(g, drop.X, drop.Y, radius * 1.5f, radius, c, alpha);
            Blob(g, drop.X - radius * 0.2f, drop.Y + radius * 0.1f, radius * 0.8f, radius * 0.6f, Mix(c, Color.Black, 0.35f), alpha * 0.5f);
        }
    }

    private void DrawLedGrid(Graphics g, RectangleF r, float px)
    {
        const int cell = 8;
        const int pitch = 10;

        int cols = (int)(r.Width / pitch);
        int rows = Math.Max(1, (int)(r.Height / pitch));
        if (cols < 2) return;
        float ox = (r.Width - cols * pitch + (pitch - cell)) / 2f;
        float oy = (r.Height - rows * pitch + (pitch - cell)) / 2f;

        g.SmoothingMode = SmoothingMode.None;
        using (var brush = new SolidBrush(Color.White))
        {
            for (int c = 0; c < cols; c++)
            {
                float u = c / (float)(cols - 1);
                float x = ox + c * pitch;
                bool played = x + cell / 2f <= px;
                float density = Band(u);
                for (int row = 0; row < rows; row++)
                {
                    float y = oy + row * pitch;
                    float shimmer = 0.45f + 0.55f * Noise1(_frameTime * 3f + c * 1.7f + row * 5.3f);
                    float level = Clamp01(shimmer * (0.6f + 0.8f * density));

                    if (played)
                    {
                        Color color = Mix(BackColor, PaletteAt(u), 0.25f + 0.75f * level);
                        float near = 1f - Clamp01(Math.Abs(x - px) / (pitch * 1.5f));
                        brush.Color = Mix(color, Color.White, near * 0.6f);
                    }
                    else
                    {
                        brush.Color = Color.FromArgb(18, 255, 255, 255);
                    }
                    g.FillRectangle(brush, (int)x, (int)y, cell, cell);
                }
            }
        }
        g.SmoothingMode = SmoothingMode.AntiAlias;
    }

    private void DrawLiquid(Graphics g, RectangleF r, float px)
    {
        float h = r.Height;
        float amp = 2.5f + 6f * _level + 3f * _bass;

        // Back wave layer.
        PointF[] back = BuildLiquidEdge(px, h, amp, 1.7f, -9f);
        using (var backFill = new SolidBrush(Alpha(PaletteColor(1), 0.35f)))
        {
            g.FillPolygon(backFill, back);
        }

        // Front wave layer.
        PointF[] front = BuildLiquidEdge(px, h, amp, 0f, 0f);
        using (var frontFill = new LinearGradientBrush(
            new RectangleF(0, 0, px + amp + 2f, h), Alpha(PaletteColor(1), 0.30f), Alpha(PaletteColor(0), 0.92f), LinearGradientMode.Horizontal))
        {
            g.FillPolygon(frontFill, front);
        }

        // Depth shading.
        using (var shade = new LinearGradientBrush(
            new RectangleF(0, 0, px + amp, h), Color.FromArgb(55, 255, 255, 255), Color.FromArgb(60, 0, 0, 0), LinearGradientMode.Vertical))
        {
            g.FillPolygon(shade, front);
        }

        // Bubbles.
        foreach (Bubble bubble in _bubbles)
        {
            float frac = (_frameTime * bubble.Speed + bubble.Y) % 1f;
            float y = h + bubble.R - frac * (h + 2f * bubble.R);
            float x = bubble.X * Math.Max(px - 8f, 1f) + (float)Math.Sin(_frameTime * 1.5f + bubble.Phase) * 2f;
            using (var fill = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
            {
                g.FillEllipse(fill, x - bubble.R, y - bubble.R, bubble.R * 2f, bubble.R * 2f);
            }
            using (var outline = new Pen(Color.FromArgb(120, 255, 255, 255), 1f))
            {
                g.DrawEllipse(outline, x - bubble.R, y - bubble.R, bubble.R * 2f, bubble.R * 2f);
            }
            using (var highlight = new SolidBrush(Color.FromArgb(190, 255, 255, 255)))
            {
                g.FillEllipse(highlight, x - bubble.R * 0.4f, y - bubble.R * 0.5f, bubble.R * 0.6f, bubble.R * 0.6f);
            }
        }

        // Bright water edge.
        var edge = new PointF[front.Length - 2];
        Array.Copy(front, 1, edge, 0, edge.Length);
        using (var edgePen = new Pen(Color.FromArgb(150, 255, 255, 255), 1.5f))
        {
            g.DrawLines(edgePen, edge);
        }

        Blob(g, px, h / 2f, 20f, h, PaletteColor(0), 0.5f);
    }

    private PointF[] BuildLiquidEdge(float px, float h, float amp, float phase, float yShift)
    {
        int rows = (int)(h / 2f) + 1;
        var points = new List<PointF>
        {
            new PointF(0, -1)
        };
        for (int i = 0; i <= rows; i++)
        {
            float y = i * (h / rows);
            float x = px + yShift
                      + (float)Math.Sin(y * 0.42f + _frameTime * 3.2f + phase) * amp
                      + (float)Math.Sin(y * 0.9f - _frameTime * 2.1f + phase) * amp * 0.45f;
            points.Add(new PointF(x, y));
        }
        points.Add(new PointF(0, h + 1));
        return points.ToArray();
    }

    private void DrawSilk(Graphics g, RectangleF r, float px)
    {
        const int threads = 16;
        const int step = 3;
        int n = (int)(px / step) + 2;
        float h = r.Height;
        float cy = h / 2f;
        float spread = Math.Max(30f, Math.Min(px * 0.8f, 220f));
        float energy = 0.5f + _level;

        for (int i = 0; i < threads; i++)
        {
            var points = new PointF[n];
            float phase = i * 0.7f;
            float freq = 0.02f + 0.004f * (i % 5);
            float speed = 1.1f + 0.15f * (i % 4);
            float amplitude = h * 0.38f * (0.55f + 0.45f * ((i % 3) / 2f)) * energy;
            for (int k = 0; k < n; k++)
            {
                float x = Math.Min(k * step, px);
                float convergence = Smooth((px - x) / spread);
                float y = cy + (float)Math.Sin(x * freq - _frameTime * speed + phase) * amplitude * convergence
                             + (float)Math.Sin(x * 0.011f + _frameTime * 0.8f + i) * h * 0.08f * convergence;
                points[k] = new PointF(x, y);
            }

            Color c = Mix(PaletteColor(i), Color.White, 0.25f);
            using var pen = new Pen(Alpha(c, 0.55f), 1f);
            g.DrawLines(pen, points);
        }

        Blob(g, px, cy, 22f, 22f, Color.White, 0.9f);
        using var dot = new SolidBrush(Color.White);
        g.FillEllipse(dot, px - 2f, cy - 2f, 4f, 4f);
    }

    private void DrawSpectrum(Graphics g, RectangleF r, float px)
    {
        const int barWidth = 3;
        const int gap = 1;
        const int pitch = barWidth + gap;

        int n = Math.Min((int)(r.Width / pitch), _spectrumPeaks.Length);
        if (n < 2) return;
        float h = r.Height;
        float maxHeight = h - 4f;

        g.SmoothingMode = SmoothingMode.None;
        using (var brush = new SolidBrush(Color.White))
        {
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                float value = Band(u);
                float barHeight = Math.Max(2f, value * maxHeight);
                int x = (int)(i * pitch + (r.Width - n * pitch + gap) / 2f);
                bool played = x + barWidth / 2f <= px;

                brush.Color = played
                    ? Mix(PaletteAt(u), Color.White, value * 0.3f)
                    : Color.FromArgb(40, 255, 255, 255);
                g.FillRectangle(brush, x, (int)(h - 2f - barHeight), barWidth, (int)Math.Ceiling(barHeight));

                if (value > _spectrumPeaks[i]) _spectrumPeaks[i] = value;
                float peakY = h - 2f - _spectrumPeaks[i] * maxHeight - 3f;
                brush.Color = played ? Alpha(Color.White, 0.75f) : Color.FromArgb(70, 255, 255, 255);
                g.FillRectangle(brush, x, (int)Math.Max(0f, peakY), barWidth, 2);
            }
        }
        g.SmoothingMode = SmoothingMode.AntiAlias;
    }

    private static Bubble[] CreateBubbles()
    {
        var random = new Random(23);
        var bubbles = new Bubble[22];
        for (int i = 0; i < bubbles.Length; i++)
        {
            bubbles[i] = new Bubble
            {
                X = (float)random.NextDouble(),
                Y = (float)random.NextDouble(),
                R = 1.2f + (float)random.NextDouble() * 2.6f,
                Speed = 0.12f + (float)random.NextDouble() * 0.25f,
                Phase = (float)random.NextDouble() * 6.28f
            };
        }
        return bubbles;
    }

    // ----- Helpers -----

    private static Spot[] CreateSpots()
    {
        var random = new Random(11);
        var spots = new Spot[30];
        for (int i = 0; i < spots.Length; i++)
        {
            float depth = (float)random.NextDouble();
            spots[i] = new Spot
            {
                X = (float)random.NextDouble(),
                Y = (float)random.NextDouble(),
                Depth = depth,
                R = 5f + (1f - depth) * 16f,
                Speed = 0.004f + 0.012f * (1f - depth),
                Phase = (float)random.NextDouble() * 6.28f,
                Band = random.Next(BandCount),
                ColorIndex = random.Next(5)
            };
        }

        Array.Sort(spots, (a, b) => b.Depth.CompareTo(a.Depth));
        return spots;
    }

    private float Band(float u)
    {
        float f = Clamp01(u) * (BandCount - 1);
        int i = (int)f;
        if (i >= BandCount - 1) return _bands[BandCount - 1];
        return Lerp(_bands[i], _bands[i + 1], f - i);
    }

    private Color PaletteColor(int index)
    {
        return _palette[((index % _palette.Length) + _palette.Length) % _palette.Length];
    }

    private Color PaletteAt(float u)
    {
        int n = _palette.Length;
        float f = Clamp01(u) * (n - 1);
        int i = (int)f;
        if (i >= n - 1) return _palette[n - 1];
        return Mix(_palette[i], _palette[i + 1], f - i);
    }

    private static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
        if (d < 1f)
        {
            path.AddRectangle(r);
            return path;
        }

        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static float Clamp01(float v)
    {
        if (v < 0f) return 0f;
        if (v > 1f) return 1f;
        return v;
    }

    private static float Lerp(float a, float b, float t)
    {
        return a + (b - a) * t;
    }

    private static float Smooth(float t)
    {
        t = Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    private static Color Alpha(Color c, float a)
    {
        return Color.FromArgb((int)(255f * Clamp01(a)), c.R, c.G, c.B);
    }

    private static Color Mix(Color a, Color b, float t)
    {
        t = Clamp01(t);
        return Color.FromArgb(
            (int)Lerp(a.A, b.A, t),
            (int)Lerp(a.R, b.R, t),
            (int)Lerp(a.G, b.G, t),
            (int)Lerp(a.B, b.B, t));
    }

    private static float Hash(int n)
    {
        unchecked
        {
            n = (n << 13) ^ n;
            int t = (n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff;
            return t / 2147483647f;
        }
    }

    private static float Noise1(float x)
    {
        int i = (int)Math.Floor(x);
        float f = x - i;
        f = f * f * (3f - 2f * f);
        return Lerp(Hash(i), Hash(i + 1), f);
    }

    private static void ToHsv(Color c, out float h, out float s, out float v)
    {
        float r = c.R / 255f, g = c.G / 255f, b = c.B / 255f;
        float max = Math.Max(r, Math.Max(g, b));
        float min = Math.Min(r, Math.Min(g, b));
        float d = max - min;
        v = max;
        s = max <= 0f ? 0f : d / max;
        if (d < 1e-6f) h = 0f;
        else if (max == r) h = 60f * (((g - b) / d) % 6f);
        else if (max == g) h = 60f * ((b - r) / d + 2f);
        else h = 60f * ((r - g) / d + 4f);
        if (h < 0f) h += 360f;
    }

    private static Color FromHsv(float h, float s, float v, float a)
    {
        h = h % 360f;
        if (h < 0f) h += 360f;
        s = Clamp01(s);
        v = Clamp01(v);
        float c = v * s;
        float x = c * (1f - Math.Abs((h / 60f) % 2f - 1f));
        float m = v - c;
        float r, g, b;
        if (h < 60f) { r = c; g = x; b = 0; }
        else if (h < 120f) { r = x; g = c; b = 0; }
        else if (h < 180f) { r = 0; g = c; b = x; }
        else if (h < 240f) { r = 0; g = x; b = c; }
        else if (h < 300f) { r = x; g = 0; b = c; }
        else { r = c; g = 0; b = x; }
        return Color.FromArgb(
            (int)(Clamp01(a) * 255f),
            (int)((r + m) * 255f),
            (int)((g + m) * 255f),
            (int)((b + m) * 255f));
    }

    private static void Blob(Graphics g, float cx, float cy, float rx, float ry, Color c, float alpha)
    {
        if (rx < 0.5f || ry < 0.5f || alpha <= 0.003f) return;

        using var path = new GraphicsPath();
        path.AddEllipse(cx - rx, cy - ry, rx * 2f, ry * 2f);
        using var brush = new PathGradientBrush(path);
        brush.CenterPoint = new PointF(cx, cy);
        var blend = new ColorBlend(3);
        blend.Positions[0] = 0f;
        blend.Colors[0] = Alpha(c, 0f);
        blend.Positions[1] = 0.55f;
        blend.Colors[1] = Alpha(c, alpha * 0.45f);
        blend.Positions[2] = 1f;
        blend.Colors[2] = Alpha(c, alpha);
        brush.InterpolationColors = blend;
        g.FillPath(brush, path);
    }

    private static void GlowLine(Graphics g, PointF[] points, Color c, float core, float spread, float intensity)
    {
        if (points == null || points.Length < 2) return;

        float[] widths = { core * spread, core * spread * 0.55f, core * spread * 0.25f, core };
        float[] alphas = { 0.06f, 0.13f, 0.28f, 0.65f };

        for (int i = 0; i < 4; i++)
        {
            using var pen = new Pen(Alpha(c, alphas[i] * intensity), widths[i]);
            pen.LineJoin = LineJoin.Round;
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            g.DrawLines(pen, points);
        }

        using var brightPen = new Pen(Alpha(Mix(c, Color.White, 0.7f), 0.9f * intensity), Math.Max(0.8f, core * 0.45f));
        brightPen.LineJoin = LineJoin.Round;
        g.DrawLines(brightPen, points);
    }

    private static Color[] ExtractPalette(Image image)
    {
        const int size = 24;
        var count = new int[512];
        var sumR = new long[512];
        var sumG = new long[512];
        var sumB = new long[512];

        try
        {
            using var sample = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(sample))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(image, new Rectangle(0, 0, size, size));
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color c = sample.GetPixel(x, y);
                    int k = ((c.R >> 5) << 6) | ((c.G >> 5) << 3) | (c.B >> 5);
                    count[k]++;
                    sumR[k] += c.R;
                    sumG[k] += c.G;
                    sumB[k] += c.B;
                }
            }
        }
        catch
        {
            return DefaultPalette;
        }

        var picked = new List<Color>();
        var used = new bool[512];
        for (int n = 0; n < 5; n++)
        {
            int best = -1;
            double bestScore = 0;
            for (int k = 0; k < 512; k++)
            {
                if (count[k] == 0 || used[k]) continue;

                Color c = Color.FromArgb((int)(sumR[k] / count[k]), (int)(sumG[k] / count[k]), (int)(sumB[k] / count[k]));
                bool similar = false;
                foreach (Color p in picked)
                {
                    int dr = p.R - c.R, dg = p.G - c.G, db = p.B - c.B;
                    if (Math.Sqrt(dr * dr + dg * dg + db * db) < 70)
                    {
                        similar = true;
                        break;
                    }
                }
                if (similar) continue;

                ToHsv(c, out _, out float s, out float v);
                double score = count[k] * (0.25 + s) * (0.4 + v);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = k;
                }
            }

            if (best < 0) break;
            used[best] = true;

            Color chosen = Color.FromArgb((int)(sumR[best] / count[best]), (int)(sumG[best] / count[best]), (int)(sumB[best] / count[best]));
            ToHsv(chosen, out float h, out float sat, out float val);
            picked.Add(FromHsv(h, Math.Max(sat, 0.25f), Math.Max(val, 0.55f), 1f));
        }

        while (picked.Count < 3)
        {
            Color baseColor = picked.Count > 0 ? picked[0] : DefaultPalette[0];
            ToHsv(baseColor, out float h, out float sat, out float val);
            picked.Add(FromHsv(h + 40f * picked.Count, Math.Max(sat, 0.5f), Math.Max(val, 0.8f), 1f));
        }

        return picked.ToArray();
    }
}
