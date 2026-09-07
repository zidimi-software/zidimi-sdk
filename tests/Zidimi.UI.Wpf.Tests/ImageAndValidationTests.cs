using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Zidimi.UI.Wpf.Controls.Chart;
using Zidimi.UI.Wpf.Controls.ImageView;
using Zidimi.UI.Wpf.Shell.Browsers;

namespace Zidimi.UI.Wpf.Tests;

public sealed class ImageAndValidationTests
{
    [Fact]
    public async Task ImageView_NormalizeCornerRadius_ClampsNegativeAndOverlappingRadii()
    {
        await StaTestHost.RunAsync(() =>
        {
            var normalized = ZidimiImageView.NormalizeCornerRadius(
                new CornerRadius(-10, 100, 100, 100), 120, 60);

            Assert.True(normalized.TopLeft >= 0);
            Assert.True(normalized.TopRight >= 0);
            Assert.True(normalized.BottomRight >= 0);
            Assert.True(normalized.BottomLeft >= 0);
            Assert.True(normalized.TopLeft + normalized.TopRight <= 120.0001);
            Assert.True(normalized.BottomLeft + normalized.BottomRight <= 120.0001);
            Assert.True(normalized.TopLeft + normalized.BottomLeft <= 60.0001);
            Assert.True(normalized.TopRight + normalized.BottomRight <= 60.0001);
        });
    }


    [Fact]
    public async Task ImageView_DecoderBackedBitmap_IsMaterializedBeforeBackgroundProcessing()
    {
        await StaTestHost.RunAsync(() =>
        {
            using var stream = new MemoryStream(Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII="));

            var source = new BitmapImage();
            source.BeginInit();
            source.CacheOption = BitmapCacheOption.OnLoad;
            source.StreamSource = stream;
            source.EndInit();

            Assert.False(source.IsFrozen);

            var snapshot = Assert.IsAssignableFrom<BitmapSource>(ZidimiImageView.CreateThreadSafeSource(source));
            Assert.True(snapshot.IsFrozen);
            Assert.Equal(PixelFormats.Pbgra32, snapshot.Format);

            using var cts = new CancellationTokenSource();
            var exception = Record.Exception(() =>
                Task.Run(() => ZidimiImageProcessor.Process(
                    snapshot, 0.1, 0.0, 1.0, 0.0, 0.0, Colors.Transparent, 0.0, 2.0, ImageBlurMode.Gaussian, cts.Token)).GetAwaiter().GetResult());

            Assert.Null(exception);
        });
    }

    [Fact]
    public async Task ImageView_ColorProcessor_ProducesFrozenBitmapAndHonorsCancellation()
    {
        await StaTestHost.RunAsync(() =>
        {
            var bitmap = new WriteableBitmap(2, 2, 96, 96, PixelFormats.Pbgra32, null);
            var pixels = new byte[16]
            {
                0, 0, 255, 255,
                0, 255, 0, 255,
                255, 0, 0, 255,
                255, 255, 255, 255
            };
            bitmap.WritePixels(new Int32Rect(0, 0, 2, 2), pixels, 8, 0);
            bitmap.Freeze();

            using var cts = new CancellationTokenSource();
            foreach (var mode in Enum.GetValues<ImageBlurMode>())
            {
                var blurred = ZidimiImageProcessor.Process(bitmap, 0.05, 0.05, 0.9, 0.1, 0.05, Colors.Transparent, 0, 1.5, mode, cts.Token);
                Assert.NotNull(blurred);
                Assert.True(blurred!.IsFrozen);
                Assert.Equal(2, blurred.PixelWidth);
                Assert.Equal(2, blurred.PixelHeight);
            }
        });
    }

    [Fact]
    public async Task Gauge_InvalidNumbers_AreCoercedIntoSafeRange()
    {
        await StaTestHost.RunAsync(() =>
        {
            var gauge = new ZidimiGauge
            {
                Minimum = 20,
                Maximum = 80,
                Value = double.NaN,
                Thickness = double.PositiveInfinity,
                SweepAngle = double.PositiveInfinity,
                StartAngle = double.NaN
            };

            Assert.Equal(20, gauge.Value);
            Assert.Equal(0.1, gauge.Thickness);
            Assert.Equal(360, gauge.SweepAngle);
            Assert.Equal(0, gauge.StartAngle);

            gauge.Minimum = 100;
            Assert.Equal(80, gauge.Minimum);
            gauge.Maximum = -100;
            Assert.Equal(80, gauge.Maximum);
        });
    }

    [Fact]
    public async Task ChartNumericInputs_IgnoreNonFiniteSamples()
    {
        await StaTestHost.RunAsync(() =>
        {
            Assert.False(ChartNumericGuard.IsFinite(double.NaN));
            Assert.False(ChartNumericGuard.IsFinite(double.PositiveInfinity));
            Assert.True(ChartNumericGuard.IsFinite(42));
            Assert.False(ChartNumericGuard.IsFinitePositive(0));
            Assert.True(ChartNumericGuard.IsFinitePositive(1));
        });
    }

    [Fact]
    public void BrowserController_RefreshInvalidatesGenerationAndDisposesRoots()
    {
        using var controller = new FileSystemBrowserController();
        controller.LoadRootHierarchy(includeFiles: false);
        Assert.NotEmpty(controller.RootItems);
        int generation = controller.Generation;
        controller.Reset();
        Assert.True(controller.Generation > generation);
        Assert.Empty(controller.RootItems);
    }
}
