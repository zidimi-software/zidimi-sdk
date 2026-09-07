using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Xunit;
using Zidimi.UI.Wpf.Controls.ImageView;

namespace Zidimi.UI.Wpf.Tests;

public sealed class ImageViewTemplateTests
{
    [Fact]
    public void ImageViewTemplate_DoesNotDeclareAnEmptyEffectElement()
    {
        var path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Zidimi.UI.Wpf", "Controls", "ImageView", "ZidimiImageView.xaml"));
        if (!File.Exists(path))
            return; // Source-file assertion is intentionally skipped from packaged test output.

        var xaml = File.ReadAllText(path);
        Assert.DoesNotContain("<Image.Effect>", xaml);
    }

    [Fact]
    public async Task ImageView_BoxAndStackBlur_PreservesAlphaChannel()
    {
        await StaTestHost.RunAsync(() =>
        {
            var bitmap = new WriteableBitmap(4, 4, 96, 96, PixelFormats.Pbgra32, null);
            var pixels = new byte[4 * 4 * 4];
            Array.Fill<byte>(pixels, 255);
            bitmap.WritePixels(new Int32Rect(0, 0, 4, 4), pixels, 16, 0);
            bitmap.Freeze();

            using var cts = new CancellationTokenSource();
            var boxBlurred = ZidimiImageProcessor.Process(bitmap, 0, 0, 1, 0, 0, Colors.Transparent, 0, 2.0, ImageBlurMode.Box, cts.Token);
            Assert.NotNull(boxBlurred);
            var boxPixels = new byte[16 * 4];
            boxBlurred.CopyPixels(boxPixels, 16, 0);
            Assert.Equal(255, boxPixels[3]);

            var stackBlurred = ZidimiImageProcessor.Process(bitmap, 0, 0, 1, 0, 0, Colors.Transparent, 0, 2.0, ImageBlurMode.Stack, cts.Token);
            Assert.NotNull(stackBlurred);
            var stackPixels = new byte[16 * 4];
            stackBlurred.CopyPixels(stackPixels, 16, 0);
            Assert.Equal(255, stackPixels[3]);
        });
    }

    [Fact]
    public async Task ImageView_CreateThreadSafeSource_MaterializesDrawingImage()
    {
        await StaTestHost.RunAsync(() =>
        {
            var group = new DrawingGroup();
            using (var dc = group.Open())
            {
                dc.DrawRectangle(Brushes.Crimson, null, new Rect(0, 0, 100, 80));
            }
            group.Freeze();
            var drawing = new DrawingImage(group);

            var snapshot = Assert.IsAssignableFrom<BitmapSource>(ZidimiImageView.CreateThreadSafeSource(drawing));
            Assert.True(snapshot.IsFrozen);
            Assert.Equal(PixelFormats.Pbgra32, snapshot.Format);
            Assert.Equal(100, snapshot.PixelWidth);
            Assert.Equal(80, snapshot.PixelHeight);

            using var cts = new CancellationTokenSource();
            var blurred = ZidimiImageProcessor.Process(snapshot, 0, 0, 1, 0, 0, Colors.Transparent, 0, 3.0, ImageBlurMode.Gaussian, cts.Token);
            Assert.NotNull(blurred);
            Assert.True(blurred.IsFrozen);
        });
    }

    [Fact]
    public async Task ImageView_TemplateBinding_AppliesDisplaySourceToImagePart()
    {
        await StaTestHost.RunAsync(() =>
        {
            var view = new ZidimiImageView();
            view.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Dark.xaml", UriKind.Absolute) });
            view.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Generic.xaml", UriKind.Absolute) });
            view.ApplyTemplate();

            var image = Assert.IsType<Image>(view.Template.FindName("PART_Image", view));

            var bitmap = new WriteableBitmap(4, 4, 96, 96, PixelFormats.Pbgra32, null);
            var pixels = new byte[4 * 4 * 4];
            Array.Fill<byte>(pixels, 255);
            bitmap.WritePixels(new Int32Rect(0, 0, 4, 4), pixels, 16, 0);
            bitmap.Freeze();

            view.Source = bitmap;

            // Pump dispatcher until DisplaySource is populated
            for (int i = 0; i < 50 && view.DisplaySource == null; i++)
            {
                var frame = new System.Windows.Threading.DispatcherFrame();
                view.Dispatcher.BeginInvoke(
                    System.Windows.Threading.DispatcherPriority.Background,
                    new System.Windows.Threading.DispatcherOperationCallback(f => { ((System.Windows.Threading.DispatcherFrame)f!).Continue = false; return null; }),
                    frame);
                System.Windows.Threading.Dispatcher.PushFrame(frame);
                Thread.Sleep(10);
            }

            Assert.NotNull(view.DisplaySource);
            Assert.Same(view.DisplaySource, image.Source);
        });
    }
}
