using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;
using WinFormsTimer = System.Windows.Forms.Timer;

namespace Zidimi.UI.WinForms.Controls.Visualizer;

/// <summary>
/// Base class for music-progress visualizer controls.
/// Combines thread-safe audio data input (MusicVisualizerControls) with procedural audio fallback (SeekEffects).
/// </summary>
public abstract class ZAudioVisualizerBase : ZControl
{
    // Audio data constants
    public const int DefaultBandCount = 64;
    public const int MaxSpectrumLength = 8192;

    // Animation
    private readonly WinFormsTimer _animationTimer;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly object _audioLock = new();
    private readonly object _paletteLock = new();

    // Audio data (thread-safe access)
    private float[] _spectrumData = Array.Empty<float>();
    private float[] _waveformData = Array.Empty<float>();
    private long _externalDataTimestamp = 0;
    private bool _hasExternalData = false;

    // Procedural audio simulation (SeekEffects-style)
    private readonly float[] _simulatedBands = new float[DefaultBandCount];
    private float _lastTime = 0f;
    private float _frameTime = 0f;
    private float _level = 0.55f, _bass = 0f, _mid = 0f, _high = 0f;

    // Visual state
    protected float _progress = 0f;
    private bool _isPlaying = true;
    private Image? _coverImage;
    private Color[] _palette = ColorHelper.DefaultPalette;
    protected Color _accentColor = Color.FromArgb(150, 105, 255);
    protected Color _secondaryColor = Color.FromArgb(55, 205, 220);

    // DPI
    private float _dpiScale = 1f;

    // Interaction
    private bool _seeking = false;

    // Cover palette extraction (background)
    private CancellationTokenSource? _paletteExtractionCts;

    public ZAudioVisualizerBase()
    {
        SetStyle(ControlStyles.UserPaint |
                 ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw |
                 ControlStyles.Selectable, true);

        DoubleBuffered = true;
        BackColor = Color.FromArgb(10, 10, 15);
        ForeColor = Color.White;
        MinimumSize = new Size(90, 24);
        Height = 42;
        Cursor = Cursors.Hand;
        TabStop = true;

        _animationTimer = new WinFormsTimer { Interval = 16 }; // ~60 FPS
        _animationTimer.Tick += (_, _) =>
        {
            _frameTime += 0.016f;
            if (_frameTime > 10000f) _frameTime = 0f;
            UpdateAudioSimulation();
            Invalidate();
        };
        _animationTimer.Start();
    }

    // ==================== Public Properties ====================

    /// <summary>
    /// Playback position from 0.0 to 1.0.
    /// </summary>
    [DefaultValue(0f), Category("Visualizer")]
    public float Progress
    {
        get => _progress;
        set
        {
            float next = ColorHelper.Clamp01(value);
            if (Math.Abs(_progress - next) < 0.0001f) return;
            _progress = next;
            Invalidate();
        }
    }

    /// <summary>
    /// Enables or pauses the animated motion.
    /// </summary>
    [DefaultValue(true), Category("Visualizer")]
    public bool IsPlaying
    {
        get => _isPlaying;
        set
        {
            if (_isPlaying == value) return;
            _isPlaying = value;
            _animationTimer.Enabled = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Approximate overall loudness, normalized to 0.0..1.0.
    /// </summary>
    [DefaultValue(0.55f), Category("Visualizer")]
    public float AudioLevel
    {
        get => _level;
        set { _level = ColorHelper.Clamp01(value); Invalidate(); }
    }

    /// <summary>
    /// Primary color used by the visualizer.
    /// </summary>
    [Category("Appearance")]
    public Color AccentColor
    {
        get => _accentColor;
        set { _accentColor = value; Invalidate(); }
    }

    /// <summary>
    /// Secondary color used by the visualizer.
    /// </summary>
    [Category("Appearance")]
    public Color SecondaryColor
    {
        get => _secondaryColor;
        set { _secondaryColor = value; Invalidate(); }
    }

    /// <summary>
    /// Optional album-cover image. Automatically extracts color palette in background.
    /// </summary>
    [DefaultValue(null), Category("Appearance")]
    public Image? CoverImage
    {
        get => _coverImage;
        set
        {
            _coverImage = value;
            ExtractPaletteAsync(value);
            Invalidate();
        }
    }

    /// <summary>
    /// Explicit color palette override.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color[] Palette
    {
        get
        {
            lock (_paletteLock) return (Color[])_palette.Clone();
        }
        set
        {
            lock (_paletteLock)
            {
                _palette = (value != null && value.Length >= 2) ? (Color[])value.Clone() : ColorHelper.DefaultPalette;
            }
            Invalidate();
        }
    }

    /// <summary>
    /// Visualizer style.
    /// </summary>
    [Category("Appearance"), DefaultValue(VisualizerStyle.Bars)]
    public VisualizerStyle Style { get; set; } = VisualizerStyle.Bars;

    /// <summary>
    /// Raised when user clicks or drags to seek.
    /// </summary>
    public event EventHandler<VisualizerSeekEventArgs>? SeekRequested;

    /// <summary>
    /// Raised when cover palette extraction completes.
    /// </summary>
    public event EventHandler<Color[]>? PaletteExtracted;

    // ==================== Protected Helpers ====================

    protected float FrameTime => _frameTime;
    protected float Level => _level;
    protected float Bass => _bass;
    protected float Mid => _mid;
    protected float High => _high;
    protected float PlayheadX(RectangleF bounds) => bounds.Left + bounds.Width * Progress;

    /// <summary>
    /// Gets spectrum magnitude at normalized position u (0 = lowest freq, 1 = highest).
    /// </summary>
    protected float Band(float u)
    {
        lock (_audioLock)
        {
            float[] data = _hasExternalData ? _spectrumData : _simulatedBands;
            if (data.Length == 0) return 0.12f;
            float f = ColorHelper.Clamp01(u) * (data.Length - 1);
            int i = (int)f;
            if (i >= data.Length - 1) return data[^1];
            return ColorHelper.Lerp(data[i], data[i + 1], f - i);
        }
    }

    /// <summary>
    /// Gets waveform sample at normalized position u.
    /// </summary>
    protected float Wave(float u)
    {
        lock (_audioLock)
        {
            if (_waveformData.Length == 0) return 0f;
            float f = ColorHelper.Clamp01(u) * (_waveformData.Length - 1);
            int i = (int)f;
            if (i >= _waveformData.Length - 1) return _waveformData[^1];
            return ColorHelper.Lerp(_waveformData[i], _waveformData[i + 1], f - i);
        }
    }

    /// <summary>
    /// Animation phase (elapsed time in seconds), used for procedural motion.
    /// </summary>
    protected float Phase => _frameTime;

    /// <summary>
    /// Number of spectrum bins currently available (external data or simulated).
    /// </summary>
    protected int SpectrumCount
    {
        get { lock (_audioLock) return _hasExternalData ? _spectrumData.Length : _simulatedBands.Length; }
    }

    /// <summary>
    /// Gets spectrum magnitude at a discrete bin index (clamped to the valid range).
    /// </summary>
    protected float GetSpectrumValue(int index)
    {
        lock (_audioLock)
        {
            float[] data = _hasExternalData ? _spectrumData : _simulatedBands;
            if (data.Length == 0) return 0f;
            if (index < 0) index = 0;
            else if (index >= data.Length) index = data.Length - 1;
            return data[index];
        }
    }

    /// <summary>
    /// Number of waveform samples currently available.
    /// </summary>
    protected int WaveformCount
    {
        get { lock (_audioLock) return _waveformData.Length; }
    }

    /// <summary>
    /// Gets waveform sample at a discrete index (clamped to the valid range).
    /// </summary>
    protected float GetWaveformValue(int index)
    {
        lock (_audioLock)
        {
            if (_waveformData.Length == 0) return 0f;
            if (index < 0) index = 0;
            else if (index >= _waveformData.Length) index = _waveformData.Length - 1;
            return _waveformData[index];
        }
    }

    /// <summary>
    /// Checks if real audio spectrum data is available.
    /// </summary>
    protected bool HasSpectrumData
    {
        get { lock (_audioLock) return _hasExternalData && _spectrumData.Length > 0; }
    }

    /// <summary>
    /// Checks if real waveform data is available.
    /// </summary>
    protected bool HasWaveformData
    {
        get { lock (_audioLock) return _waveformData.Length > 0; }
    }

    // ==================== Audio Data Input (Thread-Safe) ====================

    /// <summary>
    /// Supplies audio analysis data from audio callback thread.
    /// Spectrum values: magnitudes 0..1. Waveform values: signed samples -1..1.
    /// </summary>
    public void SetAudioData(float[]? spectrum, float[]? waveform, float? audioLevel = null)
    {
        float[] safeSpectrum = Sanitize(spectrum, signed: false);
        float[] safeWaveform = Sanitize(waveform, signed: true);

        lock (_audioLock)
        {
            _spectrumData = safeSpectrum;
            _waveformData = safeWaveform;
            _hasExternalData = safeSpectrum.Length > 0;
            _externalDataTimestamp = Stopwatch.GetTimestamp();
        }

        if (audioLevel.HasValue) _level = ColorHelper.Clamp01(audioLevel.Value);
        RequestRedraw();
    }

    /// <summary>
    /// Supplies spectrum magnitudes only (0..1).
    /// </summary>
    public void SetSpectrumData(float[]? spectrum)
    {
        float[] safe = Sanitize(spectrum, signed: false);
        lock (_audioLock)
        {
            _spectrumData = safe;
            _hasExternalData = safe.Length > 0;
            _externalDataTimestamp = Stopwatch.GetTimestamp();
        }
        RequestRedraw();
    }

    /// <summary>
    /// Supplies waveform samples only (-1..1).
    /// </summary>
    public void SetWaveformData(float[]? waveform)
    {
        float[] safe = Sanitize(waveform, signed: true);
        lock (_audioLock) _waveformData = safe;
        RequestRedraw();
    }

    // ==================== Palette Extraction (Background) ====================

    private void ExtractPaletteAsync(Image? image)
    {
        _paletteExtractionCts?.Cancel();
        _paletteExtractionCts = new CancellationTokenSource();
        var token = _paletteExtractionCts.Token;

        if (image == null)
        {
            lock (_paletteLock) _palette = ColorHelper.DefaultPalette;
            return;
        }

        Task.Run(() =>
        {
            try
            {
                Color[] palette = ColorHelper.ExtractPalette(image);
                lock (_paletteLock) _palette = palette;
                if (!token.IsCancellationRequested)
                {
                    // Raise event on UI thread
                    if (IsHandleCreated)
                        BeginInvoke((Action)(() => PaletteExtracted?.Invoke(this, palette)));
                }
            }
            catch
            {
                lock (_paletteLock) _palette = ColorHelper.DefaultPalette;
            }
        }, token);
    }

    // ==================== Audio Simulation (SeekEffects-style) ====================

    private void UpdateAudioSimulation()
    {
        // Check if external data is stale (>400ms)
        bool externalStale;
        lock (_audioLock)
        {
            long elapsed = Stopwatch.GetTimestamp() - _externalDataTimestamp;
            externalStale = !_hasExternalData || elapsed > Stopwatch.Frequency * 0.4; // 400ms
        }

        float dt = 0.016f; // ~60fps fixed step for simulation
        float t = _frameTime;

        // Attack/Release envelope
        float up = 1f - (float)Math.Exp(-dt * 28f);   // attack
        float down = 1f - (float)Math.Exp(-dt * 7f);  // release

        float sum = 0f, bass = 0f, mid = 0f, high = 0f;

        lock (_audioLock)
        {
            for (int i = 0; i < DefaultBandCount; i++)
            {
                float target = 0f;
                if (_isPlaying)
                {
                    if (!externalStale && _hasExternalData)
                    {
                        target = _spectrumData.Length > 0 ? _spectrumData[i % _spectrumData.Length] : 0f;
                    }
                    else
                    {
                        // Procedural generation (SeekEffects algorithm)
                        float u = i / (float)(DefaultBandCount - 1);
                        float a = 0.5f + 0.5f * (float)Math.Sin(t * 2.1f + i * 0.55f);
                        float b = 0.5f + 0.5f * (float)Math.Sin(t * 3.3f - i * 0.21f);
                        float beat = 0.6f + 0.4f * (float)Math.Sin(t * 5.2f);
                        float noise = 0.1f * ColorHelper.Hash((int)(t * 20f) * 97 + i);
                        target = ColorHelper.Clamp01(a * b * (1f - 0.65f * u) * (0.6f + 0.4f * beat) + noise);
                    }
                }

                _simulatedBands[i] = ColorHelper.Lerp(_simulatedBands[i], target, target > _simulatedBands[i] ? up : down);
                sum += _simulatedBands[i];
                if (i < 8) bass += _simulatedBands[i];
                else if (i < 32) mid += _simulatedBands[i];
                else high += _simulatedBands[i];
            }

            _level = sum / DefaultBandCount;
            _bass = bass / 8f;
            _mid = mid / 24f;
            _high = high / 32f;
        }
    }

    // ==================== Rendering ====================

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width <= 1 || Height <= 1) return;

        var g = e.Graphics;
        DrawHelper.ApplyQualityGraphics(g);

        RectangleF bounds = new(0.5f, 0.5f, Width - 1f, Height - 1f);
        float radius = Math.Min(Height / 2f, 12f);

        using var clipPath = DrawHelper.CreateRoundedPath(bounds, new CornerRadius((int)radius));
        using var bgBrush = new SolidBrush(BackColor);
        g.FillPath(bgBrush, clipPath);

        GraphicsState state = g.Save();
        try
        {
            g.SetClip(clipPath);
            DrawVisualizer(g, bounds);

            // Dim unplayed section
            float px = PlayheadX(bounds);
            if (px < bounds.Right)
            {
                using var dim = new SolidBrush(Color.FromArgb(112, 4, 4, 9));
                g.FillRectangle(dim, px, bounds.Top, Math.Max(0f, bounds.Right - px), bounds.Height);
            }
            DrawPlayhead(g, bounds, px);
        }
        finally
        {
            g.Restore(state);
        }

        using var borderPen = new Pen(Color.FromArgb(55, 220, 220, 240), 1f);
        g.DrawPath(borderPen, clipPath);
    }

    /// <summary>
    /// Override to draw the visualizer effect.
    /// </summary>
    protected abstract void DrawVisualizer(Graphics g, RectangleF bounds);

    /// <summary>
    /// Draws the playhead indicator.
    /// </summary>
    protected virtual void DrawPlayhead(Graphics g, RectangleF bounds, float x)
    {
        float strength = 0.65f + _level * 0.35f;
        DrawHelper.DrawBlob(g, x, bounds.Top + bounds.Height / 2f, 11f, bounds.Height * 0.85f, _accentColor, 0.35f * strength);
        using var pen = new Pen(Color.FromArgb(225, Color.White), 1.25f);
        g.DrawLine(pen, x, bounds.Top + 1f, x, bounds.Bottom - 1f);
    }

    // ==================== Interaction ====================

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left) { _seeking = true; SeekTo(e.X); Focus(); }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (e.Button == MouseButtons.Left && _seeking) SeekTo(e.X);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _seeking = false;
    }

    private void SeekTo(int x)
    {
        Progress = Width > 0 ? ColorHelper.Clamp01(x / (float)Width) : 0f;
        SeekRequested?.Invoke(this, new VisualizerSeekEventArgs(Progress));
    }

    // ==================== Helpers ====================

    private void RequestRedraw()
    {
        if (IsDisposed || !IsHandleCreated) return;
        try
        {
            if (InvokeRequired) BeginInvoke((Action)Invalidate);
            else Invalidate();
        }
        catch (InvalidOperationException) { /* handle destroyed */ }
    }

    private static float[] Sanitize(float[]? data, bool signed)
    {
        if (data == null || data.Length == 0) return Array.Empty<float>();
        int len = Math.Min(data.Length, MaxSpectrumLength);
        var result = new float[len];
        for (int i = 0; i < len; i++)
        {
            float v = Net48Polyfills.IsFinite(data[i]) ? data[i] : 0f;
            result[i] = signed ? Net48Polyfills.Clamp(v, -1f, 1f) : Net48Polyfills.Clamp01(v);
        }
        return result;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _animationTimer.Stop();
            _animationTimer.Dispose();
            _paletteExtractionCts?.Cancel();
            _paletteExtractionCts?.Dispose();
        }
        base.Dispose(disposing);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            using var g = CreateGraphics();
            _dpiScale = g.DpiX / 96f;
        }
        catch { _dpiScale = 1f; }
    }
}

/// <summary>
/// Visualizer styles.
/// </summary>
public enum VisualizerStyle
{
    /// <summary>Vertical bars.</summary>
    Bars = 0,

    /// <summary>Waveform line.</summary>
    Waveform = 1,

    /// <summary>Silk/smooth curve.</summary>
    Silk = 2,

    /// <summary>Circular/radial.</summary>
    Circular = 3,

    /// <summary>Spectrum/mountain.</summary>
    Spectrum = 4,

    /// <summary>Dot grid.</summary>
    Dots = 5,

    /// <summary>Liquid/fluid.</summary>
    Liquid = 6,

    /// <summary>Neon tube.</summary>
    Neon = 7,
}

/// <summary>
/// Event args for seek requests.
/// </summary>
public sealed class VisualizerSeekEventArgs(float progress) : EventArgs
{
    public float Progress { get; } = ColorHelper.Clamp01(progress);
}