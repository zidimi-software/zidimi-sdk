using System.Windows.Media.Imaging;

namespace Zidimi.UI.Wpf.Controls.ImageView;

internal static class ZidimiImageProcessor
{
    public static BitmapSource? Process(
        ImageSource source,
        double brightness,
        double contrast,
        double saturation,
        double grayscale,
        double sepia,
        Color tint,
        double tintOpacity,
        double blurRadius,
        ImageBlurMode blurMode,
        CancellationToken cancellationToken,
        double motionAngle = 45.0)
    {
        if (source is not BitmapSource bitmap) return null;

        brightness = NumericMath.Clamp(brightness, -1, 1);
        contrast = NumericMath.Clamp(contrast, -1, 1);
        saturation = NumericMath.Clamp(saturation, 0, 2);
        grayscale = NumericMath.Clamp(grayscale, 0, 1);
        sepia = NumericMath.Clamp(sepia, 0, 1);
        tintOpacity = NumericMath.Clamp(tintOpacity, 0, 1);
        blurRadius = NumericMath.Clamp(NumericMath.IsFinite(blurRadius) ? blurRadius : 0, 0, 24);

        bool hasColorEffect = Math.Abs(brightness) > 0.0001
                              || Math.Abs(contrast) > 0.0001
                              || Math.Abs(saturation - 1) > 0.0001
                              || grayscale > 0.0001
                              || sepia > 0.0001
                              || (tintOpacity > 0.0001 && tint.A > 0);

        // The overwhelmingly common path is an unmodified image. Do not materialize
        // pixels or allocate a WriteableBitmap when the original source is already suitable.
        if (!hasColorEffect && blurRadius < 0.5)
            return bitmap;

        // Process() runs on a worker thread. The caller must provide a frozen/materialized
        // BitmapSource so this conversion never touches a dispatcher-affine BitmapDecoder.
        var converted = bitmap.Format == PixelFormats.Pbgra32
            ? bitmap
            : new FormatConvertedBitmap(bitmap, PixelFormats.Pbgra32, null, 0);

        if (!converted.IsFrozen)
            converted.Freeze();

        int width = converted.PixelWidth;
        int height = converted.PixelHeight;
        if (width <= 0 || height <= 0)
            return bitmap;

        int stride;
        int bufferLength;
        try
        {
            stride = checked(width * 4);
            bufferLength = checked(stride * height);
        }
        catch (OverflowException)
        {
            return null;
        }

        var pixels = new byte[bufferLength];
        converted.CopyPixels(pixels, stride, 0);

        double contrastFactor = (259.0 * (contrast * 255.0 + 255.0)) / (255.0 * (259.0 - contrast * 255.0));
        double brightnessOffset = brightness * 255.0;

        if (hasColorEffect)
        {
            try
            {
                Parallel.For(0, height, new ParallelOptions { CancellationToken = cancellationToken }, y =>
                {
                    int rowStart = y * stride;
                    int rowEnd = rowStart + stride;
                    for (int i = rowStart; i < rowEnd; i += 4)
                    {
                        ApplyColor(ref pixels[i + 2], ref pixels[i + 1], ref pixels[i], pixels[i + 3], contrastFactor, brightnessOffset, saturation, grayscale, sepia, tint, tintOpacity);
                    }
                });
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return null;
            }
        }

        if (blurRadius >= 0.5)
        {
            int radius = Math.Max(1, (int)Math.Round(blurRadius));
            var blurred = blurMode switch
            {
                ImageBlurMode.Box => BoxBlur(pixels, width, height, stride, radius, cancellationToken),
                ImageBlurMode.Stack => StackBlur(pixels, width, height, stride, radius, cancellationToken),
                ImageBlurMode.Kawase => KawaseBlur(pixels, width, height, stride, radius, cancellationToken),
                ImageBlurMode.DualKawase => DualKawaseBlur(pixels, width, height, stride, radius, cancellationToken),
                ImageBlurMode.Motion => MotionBlur(pixels, width, height, stride, radius, motionAngle, cancellationToken),
                ImageBlurMode.Radial => RadialBlur(pixels, width, height, stride, radius, cancellationToken),
                ImageBlurMode.Bilateral => BilateralBlur(pixels, width, height, stride, radius, cancellationToken),
                ImageBlurMode.Surface => SurfaceBlur(pixels, width, height, stride, radius, cancellationToken),
                ImageBlurMode.Median => MedianBlur(pixels, width, height, stride, radius, cancellationToken),
                _ => GaussianBlur(pixels, width, height, stride, radius, cancellationToken)
            };
            if (blurred is null)
                return null;
            pixels = blurred;
        }

        if (!hasColorEffect && blurRadius < 0.5)
            return bitmap;

        var result = new WriteableBitmap(width, height, converted.DpiX, converted.DpiY, PixelFormats.Pbgra32, null);
        result.WritePixels(new System.Windows.Int32Rect(0, 0, width, height), pixels, stride, 0);
        result.Freeze();
        return result;
    }

    private static void ApplyColor(ref byte r8, ref byte g8, ref byte b8, byte a8, double contrastFactor, double brightnessOffset, double saturation, double grayscale, double sepia, Color tint, double tintOpacity)
    {
        if (a8 == 0)
        {
            r8 = 0;
            g8 = 0;
            b8 = 0;
            return;
        }

        double r, g, b;
        if (a8 == 255)
        {
            r = r8;
            g = g8;
            b = b8;
        }
        else
        {
            double invA = 255.0 / a8;
            r = r8 * invA;
            g = g8 * invA;
            b = b8 * invA;
        }

        // Brightness first, then Contrast (matching shader pipeline)
        r = ClampByte(r + brightnessOffset);
        g = ClampByte(g + brightnessOffset);
        b = ClampByte(b + brightnessOffset);

        r = ClampByte((r - 128.0) * contrastFactor + 128.0);
        g = ClampByte((g - 128.0) * contrastFactor + 128.0);
        b = ClampByte((b - 128.0) * contrastFactor + 128.0);

        double luminance = 0.2126 * r + 0.7152 * g + 0.0722 * b;
        r = luminance + (r - luminance) * saturation;
        g = luminance + (g - luminance) * saturation;
        b = luminance + (b - luminance) * saturation;

        if (grayscale > 0)
        {
            r = Lerp(r, luminance, grayscale);
            g = Lerp(g, luminance, grayscale);
            b = Lerp(b, luminance, grayscale);
        }

        if (sepia > 0)
        {
            double sr = 0.393 * r + 0.769 * g + 0.189 * b;
            double sg = 0.349 * r + 0.686 * g + 0.168 * b;
            double sb = 0.272 * r + 0.534 * g + 0.131 * b;
            r = Lerp(r, sr, sepia);
            g = Lerp(g, sg, sepia);
            b = Lerp(b, sb, sepia);
        }

        if (tintOpacity > 0 && tint.A > 0)
        {
            double alpha = tintOpacity * (tint.A / 255.0);
            r = Lerp(r, tint.R, alpha);
            g = Lerp(g, tint.G, alpha);
            b = Lerp(b, tint.B, alpha);
        }

        if (a8 == 255)
        {
            r8 = ClampByte(r);
            g8 = ClampByte(g);
            b8 = ClampByte(b);
        }
        else
        {
            double aFactor = a8 / 255.0;
            r8 = (byte)NumericMath.Clamp(Math.Round(r * aFactor), 0, a8);
            g8 = (byte)NumericMath.Clamp(Math.Round(g * aFactor), 0, a8);
            b8 = (byte)NumericMath.Clamp(Math.Round(b * aFactor), 0, a8);
        }
    }

    private static byte[]? BoxBlur(byte[] source, int width, int height, int stride, int radius, CancellationToken token)
    {
        var horizontal = new byte[source.Length];
        int diameter = radius * 2 + 1;
        for (int y = 0; y < height; y++)
        {
            int row = y * stride;
            for (int channel = 0; channel < 4; channel++)
            {
                if (width < diameter)
                {
                    for (int x = 0; x < width; x++)
                    {
                        int sum = 0;
                        for (int k = -radius; k <= radius; k++)
                        {
                            int sampleX = NumericMath.Clamp(x + k, 0, width - 1);
                            sum += source[row + sampleX * 4 + channel];
                        }
                        horizontal[row + x * 4 + channel] = (byte)(sum / diameter);
                    }
                }
                else
                {
                    int sum = 0;
                    for (int x = -radius; x <= radius; x++) sum += source[row + NumericMath.Clamp(x, 0, width - 1) * 4 + channel];
                    for (int x = 0; x < width; x++)
                    {
                        horizontal[row + x * 4 + channel] = (byte)(sum / diameter);
                        int remove = Math.Max(0, x - radius);
                        int add = Math.Min(width - 1, x + radius + 1);
                        sum += source[row + add * 4 + channel] - source[row + remove * 4 + channel];
                    }
                }
            }
            if (token.IsCancellationRequested)
                return null;
        }
        return VerticalBoxBlur(horizontal, width, height, stride, radius, token);
    }

    private static byte[]? VerticalBoxBlur(byte[] source, int width, int height, int stride, int radius, CancellationToken token)
    {
        var output = new byte[source.Length];
        int diameter = radius * 2 + 1;
        for (int x = 0; x < width; x++)
        {
            for (int channel = 0; channel < 4; channel++)
            {
                if (height < diameter)
                {
                    for (int y = 0; y < height; y++)
                    {
                        int sum = 0;
                        for (int k = -radius; k <= radius; k++)
                        {
                            int sampleY = NumericMath.Clamp(y + k, 0, height - 1);
                            sum += source[sampleY * stride + x * 4 + channel];
                        }
                        output[y * stride + x * 4 + channel] = (byte)(sum / diameter);
                    }
                }
                else
                {
                    int sum = 0;
                    for (int y = -radius; y <= radius; y++) sum += source[NumericMath.Clamp(y, 0, height - 1) * stride + x * 4 + channel];
                    for (int y = 0; y < height; y++)
                    {
                        output[y * stride + x * 4 + channel] = (byte)(sum / diameter);
                        int remove = Math.Max(0, y - radius);
                        int add = Math.Min(height - 1, y + radius + 1);
                        sum += source[add * stride + x * 4 + channel] - source[remove * stride + x * 4 + channel];
                    }
                }
            }
            if (token.IsCancellationRequested)
                return null;
        }
        ClampPbgraAlpha(output);
        return output;
    }

    private static byte[]? GaussianBlur(byte[] source, int width, int height, int stride, int radius, CancellationToken token)
    {
        int kernelSize = radius * 2 + 1;
        var kernel = new float[kernelSize];
        double sigma = Math.Max(0.5, radius / 2.0);
        double normalization = 0;
        for (int i = -radius; i <= radius; i++)
        {
            float weight = (float)Math.Exp(-(i * i) / (2 * sigma * sigma));
            kernel[i + radius] = weight;
            normalization += weight;
        }
        float inverseNormalization = (float)(1.0 / normalization);
        for (int i = 0; i < kernel.Length; i++)
            kernel[i] *= inverseNormalization;

        var horizontal = new byte[source.Length];
        try
        {
            Parallel.For(0, height, new ParallelOptions { CancellationToken = token }, y =>
            {
                int row = y * stride;
                for (int x = 0; x < width; x++)
                {
                    int pixel = row + x * 4;
                    for (int channel = 0; channel < 4; channel++)
                    {
                        float value = 0;
                        for (int k = -radius; k <= radius; k++)
                        {
                            int sampleX = NumericMath.Clamp(x + k, 0, width - 1);
                            value += source[row + sampleX * 4 + channel] * kernel[k + radius];
                        }
                        horizontal[pixel + channel] = ClampByte(value);
                    }
                }
            });

            var output = new byte[source.Length];
            Parallel.For(0, width, new ParallelOptions { CancellationToken = token }, x =>
            {
                for (int y = 0; y < height; y++)
                {
                    int pixel = y * stride + x * 4;
                    for (int channel = 0; channel < 4; channel++)
                    {
                        float value = 0;
                        for (int k = -radius; k <= radius; k++)
                        {
                            int sampleY = NumericMath.Clamp(y + k, 0, height - 1);
                            value += horizontal[sampleY * stride + x * 4 + channel] * kernel[k + radius];
                        }
                        output[pixel + channel] = ClampByte(value);
                    }
                }
            });

            ClampPbgraAlpha(output);
            return output;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return null;
        }
    }

    private static byte[]? StackBlur(byte[] source, int width, int height, int stride, int radius, CancellationToken token)
    {
        int r1 = Math.Max(1, radius);
        int r2 = Math.Max(1, radius - 1);
        int r3 = Math.Max(1, radius + 1);
        var p1 = BoxBlur(source, width, height, stride, r1, token);
        if (p1 is null || token.IsCancellationRequested) return null;
        var p2 = BoxBlur(p1, width, height, stride, r2, token);
        if (p2 is null || token.IsCancellationRequested) return null;
        return BoxBlur(p2, width, height, stride, r3, token);
    }

    private static byte[]? KawaseBlur(byte[] source, int width, int height, int stride, int radius, CancellationToken token)
    {
        int passes = NumericMath.Clamp(radius, 2, 6);
        byte[] current = source;
        for (int pass = 0; pass < passes; pass++)
        {
            if (token.IsCancellationRequested) return null;
            int offset = Math.Max(1, (pass + 1) * radius / passes);
            var next = new byte[source.Length];
            for (int y = 0; y < height; y++)
            {
                int row = y * stride;
                for (int x = 0; x < width; x++)
                {
                    int x0 = Math.Max(0, x - offset);
                    int x1 = Math.Min(width - 1, x + offset);
                    int y0 = Math.Max(0, y - offset);
                    int y1 = Math.Min(height - 1, y + offset);

                    int idx00 = y0 * stride + x0 * 4;
                    int idx10 = y0 * stride + x1 * 4;
                    int idx01 = y1 * stride + x0 * 4;
                    int idx11 = y1 * stride + x1 * 4;
                    int dest = row + x * 4;

                    for (int c = 0; c < 4; c++)
                    {
                        int sum = current[idx00 + c] + current[idx10 + c] + current[idx01 + c] + current[idx11 + c];
                        next[dest + c] = (byte)(sum >> 2);
                    }
                }
            }
            current = next;
        }
        ClampPbgraAlpha(current);
        return current;
    }

    private static byte[]? DualKawaseBlur(byte[] source, int width, int height, int stride, int radius, CancellationToken token)
    {
        int passes = NumericMath.Clamp(radius, 2, 5);
        byte[] current = source;
        for (int pass = 0; pass < passes; pass++)
        {
            if (token.IsCancellationRequested) return null;
            int offset = Math.Max(1, (pass + 1) * radius / passes);
            var next = new byte[source.Length];
            bool diagonal = (pass % 2) == 1;

            for (int y = 0; y < height; y++)
            {
                int row = y * stride;
                for (int x = 0; x < width; x++)
                {
                    int dest = row + x * 4;
                    int sumB = 0, sumG = 0, sumR = 0, sumA = 0;

                    if (diagonal)
                    {
                        int x0 = Math.Max(0, x - offset), x1 = Math.Min(width - 1, x + offset);
                        int y0 = Math.Max(0, y - offset), y1 = Math.Min(height - 1, y + offset);
                        int i0 = y0 * stride + x0 * 4;
                        int i1 = y0 * stride + x1 * 4;
                        int i2 = y1 * stride + x0 * 4;
                        int i3 = y1 * stride + x1 * 4;
                        sumB = current[i0] + current[i1] + current[i2] + current[i3];
                        sumG = current[i0 + 1] + current[i1 + 1] + current[i2 + 1] + current[i3 + 1];
                        sumR = current[i0 + 2] + current[i1 + 2] + current[i2 + 2] + current[i3 + 2];
                        sumA = current[i0 + 3] + current[i1 + 3] + current[i2 + 3] + current[i3 + 3];
                    }
                    else
                    {
                        int x0 = Math.Max(0, x - offset), x1 = Math.Min(width - 1, x + offset);
                        int y0 = Math.Max(0, y - offset), y1 = Math.Min(height - 1, y + offset);
                        int iL = row + x0 * 4;
                        int iR = row + x1 * 4;
                        int iT = y0 * stride + x * 4;
                        int iB = y1 * stride + x * 4;
                        sumB = current[iL] + current[iR] + current[iT] + current[iB];
                        sumG = current[iL + 1] + current[iR + 1] + current[iT + 1] + current[iB + 1];
                        sumR = current[iL + 2] + current[iR + 2] + current[iT + 2] + current[iB + 2];
                        sumA = current[iL + 3] + current[iR + 3] + current[iT + 3] + current[iB + 3];
                    }

                    next[dest] = (byte)(sumB >> 2);
                    next[dest + 1] = (byte)(sumG >> 2);
                    next[dest + 2] = (byte)(sumR >> 2);
                    next[dest + 3] = (byte)(sumA >> 2);
                }
            }
            current = next;
        }
        ClampPbgraAlpha(current);
        return current;
    }

    private static byte[]? MotionBlur(byte[] source, int width, int height, int stride, int radius, double angleDegrees, CancellationToken token)
    {
        var output = new byte[source.Length];
        double rad = angleDegrees * Math.PI / 180.0;
        double cos = Math.Cos(rad);
        double sin = Math.Sin(rad);
        int count = radius * 2 + 1;

        int[] dx = new int[count];
        int[] dy = new int[count];
        for (int i = -radius; i <= radius; i++)
        {
            dx[i + radius] = (int)Math.Round(i * cos);
            dy[i + radius] = (int)Math.Round(i * sin);
        }

        for (int y = 0; y < height; y++)
        {
            if ((y & 0x0F) == 0 && token.IsCancellationRequested) return null;
            int row = y * stride;
            for (int x = 0; x < width; x++)
            {
                int dest = row + x * 4;
                int sumB = 0, sumG = 0, sumR = 0, sumA = 0;

                for (int k = 0; k < count; k++)
                {
                    int nx = NumericMath.Clamp(x + dx[k], 0, width - 1);
                    int ny = NumericMath.Clamp(y + dy[k], 0, height - 1);
                    int srcIdx = ny * stride + nx * 4;
                    sumB += source[srcIdx];
                    sumG += source[srcIdx + 1];
                    sumR += source[srcIdx + 2];
                    sumA += source[srcIdx + 3];
                }

                output[dest] = (byte)(sumB / count);
                output[dest + 1] = (byte)(sumG / count);
                output[dest + 2] = (byte)(sumR / count);
                output[dest + 3] = (byte)(sumA / count);
            }
        }
        ClampPbgraAlpha(output);
        return output;
    }

    private static byte[]? RadialBlur(byte[] source, int width, int height, int stride, int radius, CancellationToken token)
    {
        var output = new byte[source.Length];
        double cx = width / 2.0;
        double cy = height / 2.0;
        int samples = NumericMath.Clamp(radius * 2, 6, 24);
        double strength = Math.Min(0.5, radius * 0.04);

        for (int y = 0; y < height; y++)
        {
            if ((y & 0x0F) == 0 && token.IsCancellationRequested) return null;
            int row = y * stride;
            double dy = y - cy;

            for (int x = 0; x < width; x++)
            {
                int dest = row + x * 4;
                double dx = x - cx;
                int sumB = 0, sumG = 0, sumR = 0, sumA = 0;

                for (int i = 0; i < samples; i++)
                {
                    double factor = 1.0 - strength * (i / (double)samples);
                    int sx = NumericMath.Clamp((int)(cx + dx * factor), 0, width - 1);
                    int sy = NumericMath.Clamp((int)(cy + dy * factor), 0, height - 1);
                    int srcIdx = sy * stride + sx * 4;
                    sumB += source[srcIdx];
                    sumG += source[srcIdx + 1];
                    sumR += source[srcIdx + 2];
                    sumA += source[srcIdx + 3];
                }

                output[dest] = (byte)(sumB / samples);
                output[dest + 1] = (byte)(sumG / samples);
                output[dest + 2] = (byte)(sumR / samples);
                output[dest + 3] = (byte)(sumA / samples);
            }
        }
        ClampPbgraAlpha(output);
        return output;
    }

    private static byte[]? BilateralBlur(byte[] source, int width, int height, int stride, int radius, CancellationToken token)
    {
        var output = new byte[source.Length];
        int r = NumericMath.Clamp(radius, 1, 8);
        double sigmaSpace = Math.Max(1.0, r / 2.0);
        double sigmaColor = 28.0;
        double twoSpaceSq = 2.0 * sigmaSpace * sigmaSpace;
        double twoColorSq = 2.0 * sigmaColor * sigmaColor;

        int dim = r * 2 + 1;
        double[] spatialWeights = new double[dim * dim];
        for (int dy = -r; dy <= r; dy++)
        {
            for (int dx = -r; dx <= r; dx++)
            {
                spatialWeights[(dy + r) * dim + (dx + r)] = Math.Exp(-(dx * dx + dy * dy) / twoSpaceSq);
            }
        }

        for (int y = 0; y < height; y++)
        {
            if ((y & 0x07) == 0 && token.IsCancellationRequested) return null;
            int row = y * stride;
            for (int x = 0; x < width; x++)
            {
                int dest = row + x * 4;
                byte centerB = source[dest];
                byte centerG = source[dest + 1];
                byte centerR = source[dest + 2];

                double sumB = 0, sumG = 0, sumR = 0, sumA = 0, weightSum = 0;

                for (int dy = -r; dy <= r; dy++)
                {
                    int ny = NumericMath.Clamp(y + dy, 0, height - 1);
                    int nRow = ny * stride;
                    int weightRowOffset = (dy + r) * dim + r;

                    for (int dx = -r; dx <= r; dx++)
                    {
                        int nx = NumericMath.Clamp(x + dx, 0, width - 1);
                        int srcIdx = nRow + nx * 4;

                        int db = source[srcIdx] - centerB;
                        int dg = source[srcIdx + 1] - centerG;
                        int dr = source[srcIdx + 2] - centerR;
                        double colorDistSq = db * db + dg * dg + dr * dr;

                        double colorWeight = Math.Exp(-colorDistSq / twoColorSq);
                        double w = spatialWeights[weightRowOffset + dx] * colorWeight;

                        sumB += source[srcIdx] * w;
                        sumG += source[srcIdx + 1] * w;
                        sumR += source[srcIdx + 2] * w;
                        sumA += source[srcIdx + 3] * w;
                        weightSum += w;
                    }
                }

                if (weightSum > 1e-6)
                {
                    output[dest] = ClampByte(sumB / weightSum);
                    output[dest + 1] = ClampByte(sumG / weightSum);
                    output[dest + 2] = ClampByte(sumR / weightSum);
                    output[dest + 3] = ClampByte(sumA / weightSum);
                }
                else
                {
                    output[dest] = centerB;
                    output[dest + 1] = centerG;
                    output[dest + 2] = centerR;
                    output[dest + 3] = source[dest + 3];
                }
            }
        }
        ClampPbgraAlpha(output);
        return output;
    }

    private static byte[]? SurfaceBlur(byte[] source, int width, int height, int stride, int radius, CancellationToken token)
    {
        var output = new byte[source.Length];
        int r = NumericMath.Clamp(radius, 1, 8);
        int threshold = 24;

        for (int y = 0; y < height; y++)
        {
            if ((y & 0x07) == 0 && token.IsCancellationRequested) return null;
            int row = y * stride;
            for (int x = 0; x < width; x++)
            {
                int dest = row + x * 4;
                byte centerB = source[dest];
                byte centerG = source[dest + 1];
                byte centerR = source[dest + 2];

                int sumB = 0, sumG = 0, sumR = 0, sumA = 0, count = 0;

                for (int dy = -r; dy <= r; dy++)
                {
                    int ny = NumericMath.Clamp(y + dy, 0, height - 1);
                    int nRow = ny * stride;

                    for (int dx = -r; dx <= r; dx++)
                    {
                        int nx = NumericMath.Clamp(x + dx, 0, width - 1);
                        int srcIdx = nRow + nx * 4;

                        int db = Math.Abs(source[srcIdx] - centerB);
                        int dg = Math.Abs(source[srcIdx + 1] - centerG);
                        int dr = Math.Abs(source[srcIdx + 2] - centerR);

                        if (dr <= threshold && dg <= threshold && db <= threshold)
                        {
                            sumB += source[srcIdx];
                            sumG += source[srcIdx + 1];
                            sumR += source[srcIdx + 2];
                            sumA += source[srcIdx + 3];
                            count++;
                        }
                    }
                }

                if (count > 0)
                {
                    output[dest] = (byte)(sumB / count);
                    output[dest + 1] = (byte)(sumG / count);
                    output[dest + 2] = (byte)(sumR / count);
                    output[dest + 3] = (byte)(sumA / count);
                }
                else
                {
                    output[dest] = centerB;
                    output[dest + 1] = centerG;
                    output[dest + 2] = centerR;
                    output[dest + 3] = source[dest + 3];
                }
            }
        }
        ClampPbgraAlpha(output);
        return output;
    }

    private static byte[]? MedianBlur(byte[] source, int width, int height, int stride, int radius, CancellationToken token)
    {
        var output = new byte[source.Length];
        int r = NumericMath.Clamp(radius, 1, 4);
        int count = (r * 2 + 1) * (r * 2 + 1);
        var bVals = new byte[count];
        var gVals = new byte[count];
        var rVals = new byte[count];
        var aVals = new byte[count];
        int mid = count / 2;

        for (int y = 0; y < height; y++)
        {
            if ((y & 0x07) == 0 && token.IsCancellationRequested) return null;
            int row = y * stride;
            for (int x = 0; x < width; x++)
            {
                int dest = row + x * 4;
                int n = 0;

                for (int dy = -r; dy <= r; dy++)
                {
                    int ny = NumericMath.Clamp(y + dy, 0, height - 1);
                    int nRow = ny * stride;
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int nx = NumericMath.Clamp(x + dx, 0, width - 1);
                        int srcIdx = nRow + nx * 4;
                        bVals[n] = source[srcIdx];
                        gVals[n] = source[srcIdx + 1];
                        rVals[n] = source[srcIdx + 2];
                        aVals[n] = source[srcIdx + 3];
                        n++;
                    }
                }

                Array.Sort(bVals);
                Array.Sort(gVals);
                Array.Sort(rVals);
                Array.Sort(aVals);

                output[dest] = bVals[mid];
                output[dest + 1] = gVals[mid];
                output[dest + 2] = rVals[mid];
                output[dest + 3] = aVals[mid];
            }
        }
        ClampPbgraAlpha(output);
        return output;
    }

    private static void ClampPbgraAlpha(byte[] pixels)
    {
        for (int i = 0; i < pixels.Length; i += 4)
        {
            byte a = pixels[i + 3];
            if (pixels[i] > a) pixels[i] = a;
            if (pixels[i + 1] > a) pixels[i + 1] = a;
            if (pixels[i + 2] > a) pixels[i + 2] = a;
        }
    }

    private static double Lerp(double from, double to, double amount) => from + (to - from) * amount;
    private static byte ClampByte(double value) => (byte)NumericMath.Clamp(Math.Round(value), 0, 255);
}
