using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Zidimi.UI.Wpf.Animations;
using Zidimi.UI.Wpf.Helpers;

namespace Zidimi.UI.Wpf.Controls.ImageView;

/// <summary>
/// Toolkit-grade image surface with safe rounded clipping, shadow, hover motion, blur and color effects.
/// Color processing is cancellable and runs off the UI thread when possible.
/// </summary>
public class ZidimiImageView : ContentControl
{
    private FrameworkElement? _contentGrid;
    private FrameworkElement? _imageElement;
    private CancellationTokenSource? _processingCts;
    private CancellationTokenSource? _refreshDebounceCts;
    private ZidimiGpuImageEffect? _gpuEffect;
    private BitmapSource? _activeDownloadingBitmap;
    private EventHandler? _downloadCompletedHandler;
    private EventHandler<ExceptionEventArgs>? _downloadFailedHandler;

    private static readonly TimeSpan EffectDebounceDelay = TimeSpan.FromMilliseconds(80);

    private static readonly CornerRadius DefaultCornerRadius = new(8);

    public static readonly DependencyProperty SourceProperty =
        DependencyProperty.Register(nameof(Source), typeof(ImageSource), typeof(ZidimiImageView),
            new FrameworkPropertyMetadata(null, OnImageEffectPropertyChanged));

    public static readonly DependencyProperty DisplaySourceProperty =
        DependencyProperty.Register(nameof(DisplaySource), typeof(ImageSource), typeof(ZidimiImageView),
            new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(ZidimiImageView),
            new FrameworkPropertyMetadata(DefaultCornerRadius, OnCornerRadiusChanged));

    public static readonly DependencyProperty HasShadowProperty =
        DependencyProperty.Register(nameof(HasShadow), typeof(bool), typeof(ZidimiImageView),
            new PropertyMetadata(true));

    public static readonly DependencyProperty ShadowBlurRadiusProperty =
        DependencyProperty.Register(nameof(ShadowBlurRadius), typeof(double), typeof(ZidimiImageView),
            new FrameworkPropertyMetadata(16.0, null, CoerceNonNegativeFinite));

    public static readonly DependencyProperty ShadowOpacityProperty =
        DependencyProperty.Register(nameof(ShadowOpacity), typeof(double), typeof(ZidimiImageView),
            new FrameworkPropertyMetadata(0.35, null, CoerceUnit));

    public static readonly DependencyProperty ImageBlurProperty =
        DependencyProperty.Register(nameof(ImageBlur), typeof(double), typeof(ZidimiImageView),
            new FrameworkPropertyMetadata(0.0, OnImageEffectPropertyChanged, CoerceNonNegativeFinite));

    public static readonly DependencyProperty ImageBlurModeProperty =
        DependencyProperty.Register(nameof(ImageBlurMode), typeof(ImageBlurMode), typeof(ZidimiImageView),
            new PropertyMetadata(ImageBlurMode.Gaussian, OnImageEffectPropertyChanged));

    public static readonly DependencyProperty BrightnessProperty =
        DependencyProperty.Register(nameof(Brightness), typeof(double), typeof(ZidimiImageView),
            new FrameworkPropertyMetadata(0.0, OnImageEffectPropertyChanged, CoerceSignedUnit));

    public static readonly DependencyProperty ContrastProperty =
        DependencyProperty.Register(nameof(Contrast), typeof(double), typeof(ZidimiImageView),
            new FrameworkPropertyMetadata(0.0, OnImageEffectPropertyChanged, CoerceSignedUnit));

    public static readonly DependencyProperty SaturationProperty =
        DependencyProperty.Register(nameof(Saturation), typeof(double), typeof(ZidimiImageView),
            new FrameworkPropertyMetadata(1.0, OnImageEffectPropertyChanged, CoerceNonNegativeFinite));

    public static readonly DependencyProperty GrayscaleProperty =
        DependencyProperty.Register(nameof(Grayscale), typeof(double), typeof(ZidimiImageView),
            new FrameworkPropertyMetadata(0.0, OnImageEffectPropertyChanged, CoerceUnit));

    public static readonly DependencyProperty SepiaProperty =
        DependencyProperty.Register(nameof(Sepia), typeof(double), typeof(ZidimiImageView),
            new FrameworkPropertyMetadata(0.0, OnImageEffectPropertyChanged, CoerceUnit));

    public static readonly DependencyProperty TintProperty =
        DependencyProperty.Register(nameof(Tint), typeof(Color), typeof(ZidimiImageView),
            new FrameworkPropertyMetadata(Colors.Transparent, OnImageEffectPropertyChanged));

    public static readonly DependencyProperty TintOpacityProperty =
        DependencyProperty.Register(nameof(TintOpacity), typeof(double), typeof(ZidimiImageView),
            new FrameworkPropertyMetadata(0.0, OnImageEffectPropertyChanged, CoerceUnit));

    public static readonly DependencyProperty StretchProperty =
        DependencyProperty.Register(nameof(Stretch), typeof(Stretch), typeof(ZidimiImageView),
            new PropertyMetadata(Stretch.UniformToFill, OnStretchChanged));

    public static readonly DependencyProperty MotionBlurAngleProperty =
        DependencyProperty.Register(nameof(MotionBlurAngle), typeof(double), typeof(ZidimiImageView),
            new FrameworkPropertyMetadata(45.0, OnImageEffectPropertyChanged));

    public static readonly DependencyProperty HoverZoomProperty =
        DependencyProperty.Register(nameof(HoverZoom), typeof(bool), typeof(ZidimiImageView),
            new PropertyMetadata(true, OnHoverZoomChanged));

    public ImageSource? Source { get => (ImageSource?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    public ImageSource? DisplaySource { get => (ImageSource?)GetValue(DisplaySourceProperty); private set => SetValue(DisplaySourceProperty, value); }
    public CornerRadius CornerRadius { get => (CornerRadius)GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
    public bool HasShadow { get => (bool)GetValue(HasShadowProperty); set => SetValue(HasShadowProperty, value); }
    public double ShadowBlurRadius { get => (double)GetValue(ShadowBlurRadiusProperty); set => SetValue(ShadowBlurRadiusProperty, value); }
    public double ShadowOpacity { get => (double)GetValue(ShadowOpacityProperty); set => SetValue(ShadowOpacityProperty, value); }
    public double ImageBlur { get => (double)GetValue(ImageBlurProperty); set => SetValue(ImageBlurProperty, value); }
    public ImageBlurMode ImageBlurMode { get => (ImageBlurMode)GetValue(ImageBlurModeProperty); set => SetValue(ImageBlurModeProperty, value); }
    public double MotionBlurAngle { get => (double)GetValue(MotionBlurAngleProperty); set => SetValue(MotionBlurAngleProperty, value); }
    public double Brightness { get => (double)GetValue(BrightnessProperty); set => SetValue(BrightnessProperty, value); }
    public double Contrast { get => (double)GetValue(ContrastProperty); set => SetValue(ContrastProperty, value); }
    public double Saturation { get => (double)GetValue(SaturationProperty); set => SetValue(SaturationProperty, value); }
    public double Grayscale { get => (double)GetValue(GrayscaleProperty); set => SetValue(GrayscaleProperty, value); }
    public double Sepia { get => (double)GetValue(SepiaProperty); set => SetValue(SepiaProperty, value); }
    public Color Tint { get => (Color)GetValue(TintProperty); set => SetValue(TintProperty, value); }
    public double TintOpacity { get => (double)GetValue(TintOpacityProperty); set => SetValue(TintOpacityProperty, value); }
    public Stretch Stretch { get => (Stretch)GetValue(StretchProperty); set => SetValue(StretchProperty, value); }
    public bool HoverZoom { get => (bool)GetValue(HoverZoomProperty); set => SetValue(HoverZoomProperty, value); }

    static ZidimiImageView()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiImageView), new FrameworkPropertyMetadata(typeof(ZidimiImageView)));
    }

    public ZidimiImageView()
    {
    }

    public override void OnApplyTemplate()
    {
        DetachTemplateHandlers();
        base.OnApplyTemplate();

        _contentGrid = GetTemplateChild("PART_ContentGrid") as FrameworkElement
                       ?? GetTemplateChild("PART_ClipBorder") as FrameworkElement;
        _imageElement = GetTemplateChild("PART_Image") as FrameworkElement;

        if (_contentGrid != null)
        {
            _contentGrid.SizeChanged += OnContentGridSizeChanged;
            UpdateClip();
        }

        if (_imageElement != null)
        {
            _imageElement.SizeChanged += OnImageSizeChanged;
            UpdateHoverScale(false, animate: false);
        }

        UpdateGpuEffect();
        RefreshDisplaySource(debounce: false);
    }

    private void DetachTemplateHandlers()
    {
        DetachDownloadingHandlers();
        if (_contentGrid != null)
            _contentGrid.SizeChanged -= OnContentGridSizeChanged;
        if (_imageElement != null)
        {
            _imageElement.SizeChanged -= OnImageSizeChanged;
            if (_imageElement is Image image) image.Effect = null;
        }
        _gpuEffect = null;
        _contentGrid = null;
        _imageElement = null;
    }

    private void OnImageSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateGpuEffect();
    }

    private void DetachDownloadingHandlers()
    {
        if (_activeDownloadingBitmap is not null)
        {
            if (_downloadCompletedHandler is not null)
                _activeDownloadingBitmap.DownloadCompleted -= _downloadCompletedHandler;
            if (_downloadFailedHandler is not null)
                _activeDownloadingBitmap.DownloadFailed -= _downloadFailedHandler;
            _activeDownloadingBitmap = null;
            _downloadCompletedHandler = null;
            _downloadFailedHandler = null;
        }
    }

    private static void OnStretchChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiImageView view)
            view.UpdateGpuEffect();
    }

    private void OnContentGridSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateClip();
        UpdateGpuEffect();
    }

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        if (HoverZoom) UpdateHoverScale(true, animate: true);
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        UpdateHoverScale(false, animate: true);
    }

    private static void OnHoverZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiImageView view && !(bool)e.NewValue)
            view.UpdateHoverScale(false, animate: true);
    }

    private void UpdateHoverScale(bool hovered, bool animate)
    {
        if (_imageElement == null) return;
        double target = hovered && HoverZoom ? 1.06 : 1.0;
        _imageElement.RenderTransformOrigin = new Point(0.5, 0.5);

        var current = ZidimiAnimationEngine.GetCurrentScale(_imageElement, 1.0);

        ZidimiAnimationEngine.PlayScale(
            _imageElement,
            current,
            target,
            animate ? ZidimiAnimationTiming.Standard : TimeSpan.Zero,
            animate ? (hovered ? ZidimiAnimationTiming.EnterEasing : ZidimiAnimationTiming.ExitEasing) : null);
    }

    private static void OnCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiImageView view) view.UpdateClip();
    }

    private static void OnImageEffectPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiImageView view)
        {
            view.UpdateGpuEffect();
            view.RefreshDisplaySource(debounce: e.Property != SourceProperty);
        }
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        UpdateClip();
    }

    private void RefreshDisplaySource(bool debounce)
    {
        CancelDebounce();
        if (!debounce)
        {
            _ = RefreshDisplaySourceAsync();
            return;
        }

        var cts = new CancellationTokenSource();
        _refreshDebounceCts = cts;
        _ = DebounceRefreshAsync(cts);
    }

    private async Task DebounceRefreshAsync(CancellationTokenSource cts)
    {
        try
        {
            await Task.Delay(EffectDebounceDelay, cts.Token);
            if (!cts.IsCancellationRequested)
                await RefreshDisplaySourceAsync();
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            Interlocked.CompareExchange(ref _refreshDebounceCts, null, cts);
            cts.Dispose();
        }
    }

    private async Task RefreshDisplaySourceAsync()
    {
        CancelCurrentProcessing();

        var source = Source;
        if (source == null)
        {
            DetachDownloadingHandlers();
            DisplaySource = null;
            return;
        }

        if (source is BitmapSource { IsDownloading: true } downloadingBitmap)
        {
            DetachDownloadingHandlers();
            _activeDownloadingBitmap = downloadingBitmap;
            _downloadCompletedHandler = (s, e) =>
            {
                DetachDownloadingHandlers();
                RefreshDisplaySource(debounce: false);
            };
            _downloadFailedHandler = (s, e) =>
            {
                DetachDownloadingHandlers();
            };
            downloadingBitmap.DownloadCompleted += _downloadCompletedHandler;
            downloadingBitmap.DownloadFailed += _downloadFailedHandler;
            DisplaySource = source;
            return;
        }
        else
        {
            DetachDownloadingHandlers();
        }

        if (HasGpuEffects())
        {
            DisplaySource = source;
            UpdateGpuEffect();
            return;
        }

        if (!HasImageEffects())
        {
            if (_imageElement is Image image) image.Effect = null;
            DisplaySource = source;
            return;
        }

        var cts = new CancellationTokenSource();
        Interlocked.Exchange(ref _processingCts, cts);
        try
        {
            var processingSource = CreateThreadSafeSource(source);

            var brightness = Brightness;
            var contrast = Contrast;
            var saturation = Saturation;
            var grayscale = Grayscale;
            var sepia = Sepia;
            var tint = Tint;
            var tintOpacity = TintOpacity;
            var blurRadius = ImageBlur;
            var blurMode = ImageBlurMode;
            var motionAngle = MotionBlurAngle;

            var processed = await Task.Run(
                () => ZidimiImageProcessor.Process(
                    processingSource,
                    brightness,
                    contrast,
                    saturation,
                    grayscale,
                    sepia,
                    tint,
                    tintOpacity,
                    blurRadius,
                    blurMode,
                    cts.Token,
                    motionAngle),
                cts.Token);

            if (processed != null)
                ApplyProcessedResult(cts, source, processed);
        }
        catch (OperationCanceledException)
        {
        }
        catch (InvalidOperationException ex)
        {
            System.Diagnostics.Debug.WriteLine($"ZidimiImageView image processing failed: {ex}");
            ApplyProcessedResult(cts, source, source);
        }
        catch (ArgumentException ex)
        {
            System.Diagnostics.Debug.WriteLine($"ZidimiImageView image processing failed: {ex}");
            ApplyProcessedResult(cts, source, source);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"ZidimiImageView image processing failed: {ex}");
            ApplyProcessedResult(cts, source, source);
        }
        finally
        {
            Interlocked.CompareExchange(ref _processingCts, null, cts);
            cts.Dispose();
        }
    }

    private bool HasGpuEffects()
        => HasImageEffects() && ZidimiGpuImageEffect.IsAvailable;

    private void UpdateGpuEffect()
    {
        if (_imageElement is not Image image)
            return;

        if (Source is null || !HasImageEffects() || !ZidimiGpuImageEffect.IsAvailable)
        {
            _gpuEffect = null;
            image.Effect = null;
            return;
        }

        try
        {
            _gpuEffect ??= new ZidimiGpuImageEffect();

            // Do not override _gpuEffect.Input with an explicit ImageBrush.
            // Leaving Input null allows WPF's ShaderEffect composition pipeline to use
            // the implicit input, automatically sampling PART_Image with native Stretch,
            // DPI scaling, and hardware acceleration without dirty backbuffer leaks.
            _gpuEffect.ClearValue(ZidimiGpuImageEffect.InputProperty);
            _gpuEffect.Brightness = Brightness;
            _gpuEffect.Contrast = Contrast;
            _gpuEffect.Saturation = Saturation;
            _gpuEffect.Grayscale = Grayscale;
            _gpuEffect.Sepia = Sepia;
            _gpuEffect.Tint = Tint;
            _gpuEffect.TintOpacity = TintOpacity;
            _gpuEffect.BlurRadius = ImageBlur;
            _gpuEffect.BlurMode = (double)ImageBlurMode;
            _gpuEffect.MotionAngle = MotionBlurAngle * Math.PI / 180.0;

            double renderWidth = image.ActualWidth > 0 ? image.ActualWidth : (_contentGrid?.ActualWidth > 0 ? _contentGrid.ActualWidth : (Source?.Width ?? 0));
            double renderHeight = image.ActualHeight > 0 ? image.ActualHeight : (_contentGrid?.ActualHeight > 0 ? _contentGrid.ActualHeight : (Source?.Height ?? 0));

            if (renderWidth > 0 && renderHeight > 0)
                _gpuEffect.TexelSize = new Vector(1.0 / renderWidth, 1.0 / renderHeight);
            else if (Source is BitmapSource bitmap && bitmap.PixelWidth > 0 && bitmap.PixelHeight > 0)
                _gpuEffect.TexelSize = new Vector(1.0 / bitmap.PixelWidth, 1.0 / bitmap.PixelHeight);
            else
                _gpuEffect.TexelSize = new Vector(1.0 / 400.0, 1.0 / 300.0);

            image.Effect = _gpuEffect;
        }
        catch (Exception exception) when (exception is PlatformNotSupportedException or InvalidOperationException)
        {
            _gpuEffect = null;
            image.Effect = null;
            System.Diagnostics.Debug.WriteLine($"ZidimiImageView GPU effect unavailable: {exception.Message}");
        }
    }

    private void ApplyProcessedResult(CancellationTokenSource cts, ImageSource originalSource, ImageSource newDisplaySource)
    {
        if (cts.IsCancellationRequested || !ReferenceEquals(_processingCts, cts))
            return;

        if (Dispatcher.CheckAccess())
        {
            if (ReferenceEquals(Source, originalSource))
                DisplaySource = newDisplaySource;
        }
        else
        {
            Dispatcher.Invoke(() =>
            {
                if (!cts.IsCancellationRequested && ReferenceEquals(_processingCts, cts) && ReferenceEquals(Source, originalSource))
                    DisplaySource = newDisplaySource;
            });
        }
    }

    private void CancelDebounce()
    {
        var current = Interlocked.Exchange(ref _refreshDebounceCts, null);
        current?.Cancel();
    }

    private void CancelCurrentProcessing()
    {
        var current = Interlocked.Exchange(ref _processingCts, null);
        current?.Cancel();
    }

    /// <summary>
    /// Materializes a UI-owned bitmap on the dispatcher thread before it is handed
    /// to the background image processor. The returned image is always a frozen
    /// Pbgra32 pixel snapshot and therefore has no live BitmapDecoder dependency.
    /// </summary>
    internal static ImageSource CreateThreadSafeSource(ImageSource source)
    {
        BitmapSource bitmap;
        if (source is BitmapSource bs)
        {
            bitmap = bs;
        }
        else
        {
            int renderWidth = Math.Max(1, (int)Math.Round(source.Width));
            int renderHeight = Math.Max(1, (int)Math.Round(source.Height));
            if (double.IsNaN(source.Width) || double.IsInfinity(source.Width) || renderWidth <= 1) renderWidth = 400;
            if (double.IsNaN(source.Height) || double.IsInfinity(source.Height) || renderHeight <= 1) renderHeight = 300;

            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawImage(source, new Rect(0, 0, renderWidth, renderHeight));
            }
            var rtb = new RenderTargetBitmap(renderWidth, renderHeight, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(visual);
            bitmap = rtb;
        }

        if (bitmap.IsFrozen && bitmap.Format == PixelFormats.Pbgra32)
            return bitmap;

        // All decoder access and pixel copying happens on the WPF dispatcher thread.
        // Do not call Freeze() on a decoder-backed FormatConvertedBitmap from Task.Run.
        var converted = new FormatConvertedBitmap(bitmap, PixelFormats.Pbgra32, null, 0);
        int width = converted.PixelWidth;
        int height = converted.PixelHeight;

        if (width <= 0 || height <= 0)
            throw new InvalidOperationException("The source image has invalid dimensions.");

        int stride = checked(width * 4);
        var pixels = new byte[checked(stride * height)];
        converted.CopyPixels(pixels, stride, 0);

        var snapshot = BitmapSource.Create(
            width,
            height,
            converted.DpiX,
            converted.DpiY,
            PixelFormats.Pbgra32,
            null,
            pixels,
            stride);

        snapshot.Freeze();
        return snapshot;
    }

    private bool HasImageEffects() =>
        Math.Abs(Brightness) > 0.0001 ||
        Math.Abs(Contrast) > 0.0001 ||
        Math.Abs(Saturation - 1) > 0.0001 ||
        Grayscale > 0.0001 ||
        Sepia > 0.0001 ||
        (TintOpacity > 0.0001 && Tint.A > 0) ||
        ImageBlur >= 0.5;

    private void UpdateClip()
    {
        if (_contentGrid != null)
            ClipHelper.Apply(_contentGrid);
    }

    /// <summary>Clamps negative radii and scales all corner radii so opposing radii never overlap.</summary>
    internal static CornerRadius NormalizeCornerRadius(CornerRadius value, double width, double height)
    {
        double tl = Math.Max(0, value.TopLeft);
        double tr = Math.Max(0, value.TopRight);
        double br = Math.Max(0, value.BottomRight);
        double bl = Math.Max(0, value.BottomLeft);

        double scale = 1.0;
        scale = Math.Min(scale, width / Math.Max(1e-9, tl + tr));
        scale = Math.Min(scale, width / Math.Max(1e-9, bl + br));
        scale = Math.Min(scale, height / Math.Max(1e-9, tl + bl));
        scale = Math.Min(scale, height / Math.Max(1e-9, tr + br));
        if (double.IsNaN(scale) || double.IsInfinity(scale)) scale = 1.0;
        scale = Math.Clamp(scale, 0.0, 1.0);

        return new CornerRadius(tl * scale, tr * scale, br * scale, bl * scale);
    }

    private static object CoerceNonNegativeFinite(DependencyObject d, object baseValue)
    {
        var value = (double)baseValue;
        return double.IsFinite(value) ? Math.Max(0, value) : 0.0;
    }

    private static object CoerceUnit(DependencyObject d, object baseValue)
    {
        var value = (double)baseValue;
        return double.IsFinite(value) ? Math.Clamp(value, 0, 1) : 0.0;
    }

    private static object CoerceSignedUnit(DependencyObject d, object baseValue)
    {
        var value = (double)baseValue;
        return double.IsFinite(value) ? Math.Clamp(value, -1, 1) : 0.0;
    }

    protected override void OnVisualParentChanged(DependencyObject? oldParent)
    {
        base.OnVisualParentChanged(oldParent);
        if (VisualParent == null)
        {
            CancelDebounce();
            CancelCurrentProcessing();
            if (_imageElement is Image image) image.Effect = null;
            _gpuEffect = null;
        }
    }
}
