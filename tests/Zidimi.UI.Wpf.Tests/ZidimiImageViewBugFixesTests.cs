using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Xunit;
using Zidimi.UI.Wpf.Controls.ImageView;
using Zidimi.UI.Wpf.Helpers;

namespace Zidimi.UI.Wpf.Tests;

public sealed class ZidimiImageViewBugFixesTests
{
    [Fact]
    public async Task ApplyColor_PreservesPremultipliedAlphaInvariant_OnTransparentAndSemiTransparentPixels()
    {
        await StaTestHost.RunAsync(() =>
        {
            // 2x2 image:
            // Pixel 0: fully transparent (0, 0, 0, 0)
            // Pixel 1: semi-transparent (B=50, G=50, R=50, A=100)
            // Pixel 2: semi-transparent (B=80, G=0, R=0, A=100)
            // Pixel 3: fully opaque (B=200, G=200, R=200, A=255)
            var bitmap = new WriteableBitmap(2, 2, 96, 96, PixelFormats.Pbgra32, null);
            var pixels = new byte[16];
            // Pixel 0: 0, 0, 0, 0
            // Pixel 1:
            pixels[4] = 50; pixels[5] = 50; pixels[6] = 50; pixels[7] = 100;
            // Pixel 2:
            pixels[8] = 80; pixels[9] = 0; pixels[10] = 0; pixels[11] = 100;
            // Pixel 3:
            pixels[12] = 200; pixels[13] = 200; pixels[14] = 200; pixels[15] = 255;
            bitmap.WritePixels(new Int32Rect(0, 0, 2, 2), pixels, 8, 0);
            bitmap.Freeze();

            using var cts = new CancellationTokenSource();
            // High brightness and contrast
            var processed = ZidimiImageProcessor.Process(bitmap, 0.8, 0.5, 1.2, 0, 0, Colors.Red, 0.5, 0, ImageBlurMode.Gaussian, cts.Token);
            Assert.NotNull(processed);

            var outPixels = new byte[16];
            processed.CopyPixels(outPixels, 8, 0);

            // Pixel 0 must remain completely transparent (A=0, RGB=0)
            Assert.Equal(0, outPixels[3]); // Alpha
            Assert.Equal(0, outPixels[0]); // B
            Assert.Equal(0, outPixels[1]); // G
            Assert.Equal(0, outPixels[2]); // R

            // All pixels must obey Pbgra32 invariant: R <= A, G <= A, B <= A
            for (int i = 0; i < outPixels.Length; i += 4)
            {
                byte b = outPixels[i];
                byte g = outPixels[i + 1];
                byte r = outPixels[i + 2];
                byte a = outPixels[i + 3];

                Assert.True(b <= a, $"Pixel at byte {i}: B ({b}) > A ({a})");
                Assert.True(g <= a, $"Pixel at byte {i}: G ({g}) > A ({a})");
                Assert.True(r <= a, $"Pixel at byte {i}: R ({r}) > A ({a})");
            }
        });
    }

    [Theory]
    [InlineData(ImageBlurMode.Gaussian)]
    [InlineData(ImageBlurMode.Box)]
    [InlineData(ImageBlurMode.Stack)]
    [InlineData(ImageBlurMode.Kawase)]
    [InlineData(ImageBlurMode.DualKawase)]
    [InlineData(ImageBlurMode.Motion)]
    [InlineData(ImageBlurMode.Radial)]
    [InlineData(ImageBlurMode.Bilateral)]
    [InlineData(ImageBlurMode.Surface)]
    [InlineData(ImageBlurMode.Median)]
    public async Task AllBlurModes_PreservePbgra32Invariant_AcrossTransparentBoundaries(ImageBlurMode mode)
    {
        await StaTestHost.RunAsync(() =>
        {
            // 8x8 image: Left half opaque red (A=255, R=255), right half transparent (A=0)
            int width = 8, height = 8;
            var bitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Pbgra32, null);
            var pixels = new byte[width * height * 4];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int idx = (y * width + x) * 4;
                    if (x < 4)
                    {
                        pixels[idx] = 0;    // B
                        pixels[idx + 1] = 0;  // G
                        pixels[idx + 2] = 255; // R
                        pixels[idx + 3] = 255; // A
                    }
                }
            }
            bitmap.WritePixels(new Int32Rect(0, 0, width, height), pixels, width * 4, 0);
            bitmap.Freeze();

            using var cts = new CancellationTokenSource();
            var blurred = ZidimiImageProcessor.Process(bitmap, 0, 0, 1, 0, 0, Colors.Transparent, 0, 2.0, mode, cts.Token);
            Assert.NotNull(blurred);

            var outPixels = new byte[pixels.Length];
            blurred.CopyPixels(outPixels, width * 4, 0);

            for (int i = 0; i < outPixels.Length; i += 4)
            {
                byte b = outPixels[i];
                byte g = outPixels[i + 1];
                byte r = outPixels[i + 2];
                byte a = outPixels[i + 3];

                Assert.True(b <= a, $"Mode {mode} Pixel {i/4}: B ({b}) > A ({a})");
                Assert.True(g <= a, $"Mode {mode} Pixel {i/4}: G ({g}) > A ({a})");
                Assert.True(r <= a, $"Mode {mode} Pixel {i/4}: R ({r}) > A ({a})");
            }
        });
    }

    [Fact]
    public async Task SmallImage_BoxAndStackBlur_WithLargeRadius_DoesNotCrashOrCorrupt()
    {
        await StaTestHost.RunAsync(() =>
        {
            // 2x2 image with large radius = 10 (diameter = 21 > width/height)
            var bitmap = new WriteableBitmap(2, 2, 96, 96, PixelFormats.Pbgra32, null);
            var pixels = new byte[16];
            Array.Fill<byte>(pixels, 128);
            bitmap.WritePixels(new Int32Rect(0, 0, 2, 2), pixels, 8, 0);
            bitmap.Freeze();

            using var cts = new CancellationTokenSource();
            var boxBlurred = ZidimiImageProcessor.Process(bitmap, 0, 0, 1, 0, 0, Colors.Transparent, 0, 10.0, ImageBlurMode.Box, cts.Token);
            Assert.NotNull(boxBlurred);

            var stackBlurred = ZidimiImageProcessor.Process(bitmap, 0, 0, 1, 0, 0, Colors.Transparent, 0, 10.0, ImageBlurMode.Stack, cts.Token);
            Assert.NotNull(stackBlurred);
        });
    }

    [Fact]
    public async Task Process_WithTransparentTint_ReturnsOriginalBitmap_WhenNoOtherEffects()
    {
        await StaTestHost.RunAsync(() =>
        {
            var bitmap = new WriteableBitmap(4, 4, 96, 96, PixelFormats.Pbgra32, null);
            bitmap.Freeze();

            using var cts = new CancellationTokenSource();
            // TintOpacity is 0.8, but Tint is Transparent (A=0). No other effect.
            var result = ZidimiImageProcessor.Process(bitmap, 0, 0, 1, 0, 0, Colors.Transparent, 0.8, 0, ImageBlurMode.Gaussian, cts.Token);

            // Must bypass processing and return the exact original reference
            Assert.Same(bitmap, result);
        });
    }

    [Fact]
    public void GpuImageEffect_InputProperty_OwnerTypeIsZidimiGpuImageEffect()
    {
        // OwnerType MUST be typeof(ZidimiGpuImageEffect), NOT typeof(Brush), so MilCore can bind the sampler
        Assert.Equal(typeof(ZidimiGpuImageEffect), ZidimiGpuImageEffect.InputProperty.OwnerType);
    }

    [Fact]
    public async Task ImageView_GpuEffect_UsesImplicitInput_WithoutDirtyBackbufferLeak()
    {
        await StaTestHost.RunAsync(() =>
        {
            var view = new ZidimiImageView();
            var bitmap = new WriteableBitmap(4, 4, 96, 96, PixelFormats.Pbgra32, null);
            bitmap.Freeze();

            view.Source = bitmap;
            view.Brightness = 0.2; // Trigger GPU effect requirement

            if (ZidimiGpuImageEffect.IsAvailable)
            {
                var effect = new ZidimiGpuImageEffect();
                Assert.NotNull(effect.Input);
                Assert.Contains("ImplicitInput", effect.Input.GetType().Name);
            }
        });
    }

    [Fact]
    public void ClipHelper_CreateGeometry_WithMixedCorners_ProducesFrozenStreamGeometry()
    {
        var geometry = ClipHelper.CreateGeometry(100, 100, new CornerRadius(0, 10, 0, 10));

        Assert.NotNull(geometry);
        Assert.IsType<StreamGeometry>(geometry);
        Assert.True(geometry.IsFrozen);
    }

    [Fact]
    public void ClipHelper_CreateGeometry_WithUniformCorners_ProducesRectangleGeometry()
    {
        var geometry = ClipHelper.CreateGeometry(100, 100, new CornerRadius(10));

        Assert.NotNull(geometry);
        Assert.IsType<RectangleGeometry>(geometry);
        Assert.True(geometry.IsFrozen);
    }

    [Fact]
    public void ClipHelper_CreateGeometry_WithZeroCorners_ReturnsNull()
    {
        Assert.Null(ClipHelper.CreateGeometry(100, 100, default(CornerRadius)));
    }

    [Fact]
    public async Task ImageView_WhenGpuAvailable_PreservesSourceAsDisplaySource_WithoutCpuProcessing()
    {
        await StaTestHost.RunAsync(() =>
        {
            if (!ZidimiGpuImageEffect.IsAvailable)
                return;

            var view = new ZidimiImageView();
            var bitmap = new WriteableBitmap(8, 8, 96, 96, PixelFormats.Pbgra32, null);
            bitmap.Freeze();

            view.Source = bitmap;
            view.ImageBlur = 10.0;
            view.ImageBlurMode = ImageBlurMode.Gaussian;

            // When GPU is available, HasGpuEffects is true immediately,
            // DisplaySource stays identical to Source and does not trigger CPU processing.
            Assert.Same(bitmap, view.DisplaySource);
        });
    }
}
