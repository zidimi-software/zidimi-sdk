using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Zidimi.UI.WinForms.Compat;

namespace Zidimi.UI.WinForms.Helper;

/// <summary>
/// High-performance bitmap blur/filter processor with multiple algorithms.
/// Based on Controls_Lib BitmapBlurOptimized with modern .NET improvements.
/// </summary>
public static class BlurProcessor
{
    /// <summary>
    /// Blur algorithm types.
    /// </summary>
    public enum Algorithm
    {
        Box,            // Simple average - fast, blocky
        Gaussian,       // Gaussian kernel - smooth, separable
        Quadratic,      // Quadratic falloff - between box and gaussian
        Stack,          // O(1) Stack Blur - best for large radius
        MultiBox,       // 3-pass box approximates gaussian
        Median,         // Edge-preserving noise reduction
        Bilateral,      // Edge-preserving smoothing
        Surface,        // Surface blur (threshold-based)
        Motion,         // Directional motion blur
        Radial          // Zoom/radial blur
    }

    /// <summary>
    /// Configuration options for blur operations.
    /// </summary>
    public sealed class Options
    {
        public Algorithm Algorithm { get; set; } = Algorithm.Gaussian;
        public int Radius { get; set; } = 8;
        public int Passes { get; set; } = 1;           // For MultiBox
        public float SigmaSpace { get; set; } = 3f;    // For Bilateral
        public float SigmaRange { get; set; } = 30f;   // For Bilateral
        public int Threshold { get; set; } = 15;       // For Surface
        public float Distance { get; set; } = 40f;     // For Motion
        public float AngleDegrees { get; set; } = 0f;  // For Motion
        public int Samples { get; set; } = 8;          // For Radial
        public float Strength { get; set; } = 0.5f;    // For Radial
        public Point? Center { get; set; }             // For Radial
        public CancellationToken CancellationToken { get; set; } = default;

        public static Options Default => new();
        public static Options Fast => new() { Algorithm = Algorithm.Stack, Radius = 8 };
        public static Options Quality => new() { Algorithm = Algorithm.Gaussian, Radius = 12 };
    }

    private static readonly ParallelOptions ParallelOpts = new()
    {
        MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2)
    };

    // ---- Public API ----

    /// <summary>
    /// Applies blur to a bitmap. Returns new bitmap (original unchanged).
    /// </summary>
    public static Bitmap Blur(Bitmap source, Options? options = null)
    {
        options ??= Options.Default;
        if (source == null) throw new ArgumentNullException(nameof(source));
        if (options.Radius < 1) return (Bitmap)source.Clone();

        Bitmap working = To24bppRgb(source);
        try
        {
            return options.Algorithm switch
            {
                Algorithm.Box => ApplyBoxBlur(working, options.Radius, options.CancellationToken),
                Algorithm.Gaussian => ApplyGaussianBlur(working, options.Radius, options.CancellationToken),
                Algorithm.Quadratic => ApplyQuadraticBlur(working, options.Radius, options.CancellationToken),
                Algorithm.Stack => ApplyStackBlur(working, options.Radius, options.CancellationToken),
                Algorithm.MultiBox => ApplyMultiBoxBlur(working, options.Radius, options.Passes, options.CancellationToken),
                Algorithm.Median => ApplyMedianBlur(working, options.Radius, options.CancellationToken),
                Algorithm.Bilateral => ApplyBilateralFilter(working, options.Radius, options.SigmaSpace, options.SigmaRange, options.CancellationToken),
                Algorithm.Surface => ApplySurfaceBlur(working, options.Radius, options.Threshold, options.CancellationToken),
                Algorithm.Motion => ApplyMotionBlur(working, (int)options.Distance, options.AngleDegrees, options.CancellationToken),
                Algorithm.Radial => ApplyRadialBlur(working, options.Samples, options.Strength, options.Center, options.CancellationToken),
                _ => ApplyGaussianBlur(working, options.Radius, options.CancellationToken)
            };
        }
        finally
        {
            if (working != source) working.Dispose();
        }
    }

    /// <summary>
    /// Applies blur in-place for performance (modifies source).
    /// </summary>
    public static void BlurInPlace(Bitmap bitmap, Options? options = null)
    {
        options ??= Options.Default;
        if (bitmap == null) throw new ArgumentNullException(nameof(bitmap));
        if (options.Radius < 1) return;

        // Ensure 24bpp for processing
        if (bitmap.PixelFormat != PixelFormat.Format24bppRgb)
        {
            using var converted = To24bppRgb(bitmap);
            BlurInPlaceCore(converted, options);
            // Copy back
            using var g = Graphics.FromImage(bitmap);
            g.DrawImage(converted, 0, 0);
        }
        else
        {
            BlurInPlaceCore(bitmap, options);
        }
    }

    private static void BlurInPlaceCore(Bitmap bmp, Options options)
    {
        switch (options.Algorithm)
        {
            case Algorithm.Box:
                ApplySeparableKernelInPlace(bmp, CreateBoxKernel(options.Radius), options.CancellationToken);
                break;
            case Algorithm.Gaussian:
                ApplySeparableKernelInPlace(bmp, CreateGaussianKernel(options.Radius), options.CancellationToken);
                break;
            case Algorithm.Quadratic:
                ApplySeparableKernelInPlace(bmp, CreateQuadraticKernel(options.Radius), options.CancellationToken);
                break;
            case Algorithm.Stack:
                ApplyStackBlurInPlace(bmp, options.Radius, options.CancellationToken);
                break;
            case Algorithm.MultiBox:
                var kernel = CreateBoxKernel(options.Radius);
                for (int i = 0; i < options.Passes; i++)
                    ApplySeparableKernelInPlace(bmp, kernel, options.CancellationToken);
                break;
            case Algorithm.Median:
                ApplyMedianBlurInPlace(bmp, options.Radius, options.CancellationToken);
                break;
            case Algorithm.Bilateral:
                ApplyBilateralFilterInPlace(bmp, options.Radius, options.SigmaSpace, options.SigmaRange, options.CancellationToken);
                break;
            case Algorithm.Surface:
                ApplySurfaceBlurInPlace(bmp, options.Radius, options.Threshold, options.CancellationToken);
                break;
            case Algorithm.Motion:
                ApplyMotionBlurInPlace(bmp, (int)options.Distance, options.AngleDegrees, options.CancellationToken);
                break;
            case Algorithm.Radial:
                ApplyRadialBlurInPlace(bmp, options.Samples, options.Strength, options.Center, options.CancellationToken);
                break;
        }
    }

    // ---- Async API ----

    /// <summary>
    /// Applies blur asynchronously on thread pool.
    /// </summary>
    public static Task<Bitmap> BlurAsync(Bitmap source, Options? options = null)
    {
        return Task.Run(() => Blur(source, options));
    }

    // ---- Core Implementations ----

    /// <summary>
    /// Converts bitmap to 24bppRgb format for processing.
    /// </summary>
    private static Bitmap To24bppRgb(Bitmap src)
    {
        if (src.PixelFormat == PixelFormat.Format24bppRgb)
            return (Bitmap)src.Clone();

        var bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height));
        }
        return bmp;
    }

    // ---- Kernel Creation ----

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float[] CreateBoxKernel(int radius)
    {
        int size = radius * 2 + 1;
        float[] k = new float[size];
        float inv = 1f / size;
        for (int i = 0; i < size; i++) k[i] = inv;
        return k;
    }

    private static float[] CreateGaussianKernel(int radius)
    {
        int size = radius * 2 + 1;
        float[] k = new float[size];
        double sigma = Math.Max(0.0001, radius / 2.0);
        double denom = 2 * sigma * sigma;
        for (int i = 0; i < size; i++)
        {
            int x = i - radius;
            k[i] = (float)Math.Exp(-(x * x) / denom);
        }
        Normalize(k);
        return k;
    }

    private static float[] CreateQuadraticKernel(int radius)
    {
        int size = radius * 2 + 1;
        float[] k = new float[size];
        float r2 = radius * radius;
        for (int i = 0; i < size; i++)
        {
            float x = i - radius;
            k[i] = Math.Max(0f, 1f - (x * x) / r2);
        }
        Normalize(k);
        return k;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Normalize(float[] kernel)
    {
        float sum = 0;
        for (int i = 0; i < kernel.Length; i++) sum += kernel[i];
        if (sum == 0) return;
        for (int i = 0; i < kernel.Length; i++) kernel[i] /= sum;
    }

    // ---- Separable Convolution (Horizontal + Vertical passes) ----

    private static Bitmap ApplyBoxBlur(Bitmap src, int radius, CancellationToken ct)
    {
        var bmp = (Bitmap)src.Clone();
        ApplySeparableKernelInPlace(bmp, CreateBoxKernel(radius), ct);
        return bmp;
    }

    private static Bitmap ApplyGaussianBlur(Bitmap src, int radius, CancellationToken ct)
    {
        var bmp = (Bitmap)src.Clone();
        ApplySeparableKernelInPlace(bmp, CreateGaussianKernel(radius), ct);
        return bmp;
    }

    private static Bitmap ApplyQuadraticBlur(Bitmap src, int radius, CancellationToken ct)
    {
        var bmp = (Bitmap)src.Clone();
        ApplySeparableKernelInPlace(bmp, CreateQuadraticKernel(radius), ct);
        return bmp;
    }

    private static Bitmap ApplyMultiBoxBlur(Bitmap src, int radius, int passes, CancellationToken ct)
    {
        var bmp = (Bitmap)src.Clone();
        var kernel = CreateBoxKernel(radius);
        for (int i = 0; i < passes; i++)
        {
            ct.ThrowIfCancellationRequested();
            ApplySeparableKernelInPlace(bmp, kernel, ct);
        }
        return bmp;
    }

    private static void ApplySeparableKernelInPlace(Bitmap bmp, float[] kernel, CancellationToken ct)
    {
        int width = bmp.Width, height = bmp.Height;
        var rect = new Rectangle(0, 0, width, height);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);
        int stride = data.Stride;
        int ksize = kernel.Length;
        int half = ksize / 2;

        unsafe
        {
            byte* scan0 = (byte*)data.Scan0.ToPointer();
            byte* tmp = (byte*)Marshal.AllocHGlobal(stride * height);

            try
            {
                // Horizontal pass
                Parallel.For(0, height, ParallelOpts, y =>
                {
                    ct.ThrowIfCancellationRequested();
                    byte* rowSrc = scan0 + y * stride;
                    byte* rowDst = tmp + y * stride;

                    for (int x = 0; x < width; x++)
                    {
                        float b = 0, g = 0, r = 0;
                        for (int k = -half; k <= half; k++)
                        {
                            int px = x + k;
                            if (px < 0) px = 0;
                            else if (px >= width) px = width - 1;

                            byte* p = rowSrc + px * 3;
                            float w = kernel[half + k];
                            b += p[0] * w;
                            g += p[1] * w;
                            r += p[2] * w;
                        }
                        byte* dst = rowDst + x * 3;
                        dst[0] = ClampByte(b);
                        dst[1] = ClampByte(g);
                        dst[2] = ClampByte(r);
                    }
                });

                // Vertical pass
                Parallel.For(0, height, ParallelOpts, y =>
                {
                    ct.ThrowIfCancellationRequested();
                    for (int x = 0; x < width; x++)
                    {
                        float b = 0, g = 0, r = 0;
                        for (int k = -half; k <= half; k++)
                        {
                            int py = y + k;
                            if (py < 0) py = 0;
                            else if (py >= height) py = height - 1;

                            byte* p = tmp + py * stride + x * 3;
                            float w = kernel[half + k];
                            b += p[0] * w;
                            g += p[1] * w;
                            r += p[2] * w;
                        }
                        byte* dst = scan0 + y * stride + x * 3;
                        dst[0] = ClampByte(r);
                        dst[1] = ClampByte(g);
                        dst[2] = ClampByte(b);
                    }
                });
            }
            finally
            {
                Marshal.FreeHGlobal((IntPtr)tmp);
            }
        }
        bmp.UnlockBits(data);
    }

    // ---- Stack Blur (O(1) per pixel) ----

    private static Bitmap ApplyStackBlur(Bitmap src, int radius, CancellationToken ct)
    {
        var bmp = (Bitmap)src.Clone();
        ApplyStackBlurInPlace(bmp, radius, ct);
        return bmp;
    }

    private static void ApplyStackBlurInPlace(Bitmap bmp, int radius, CancellationToken ct)
    {
        int w = bmp.Width, h = bmp.Height;
        var rect = new Rectangle(0, 0, w, h);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);
        int stride = data.Stride;
        int div = radius * 2 + 1;

        // Precompute division table
        int[] dv = new int[256 * div];
        for (int i = 0; i < dv.Length; i++) dv[i] = i / div;

        unsafe
        {
            byte* scan0 = (byte*)data.Scan0;

            // Intermediate buffers (stack allocated per row/col)
            int[,] rBuf = new int[h, w];
            int[,] gBuf = new int[h, w];
            int[,] bBuf = new int[h, w];

            // Horizontal pass
            Parallel.For(0, h, ParallelOpts, y =>
            {
                ct.ThrowIfCancellationRequested();
                int rsum = 0, gsum = 0, bsum = 0;
                byte* row = scan0 + y * stride;

                // Init window
                for (int i = -radius; i <= radius; i++)
                {
                    int px = Net48Polyfills.Clamp(i, 0, w - 1);
                    byte* p = row + px * 3;
                    bsum += p[0];
                    gsum += p[1];
                    rsum += p[2];
                }

                for (int x = 0; x < w; x++)
                {
                    rBuf[y, x] = dv[rsum];
                    gBuf[y, x] = dv[gsum];
                    bBuf[y, x] = dv[bsum];

                    int remove = Net48Polyfills.Clamp(x - radius, 0, w - 1);
                    int add = Net48Polyfills.Clamp(x + radius + 1, 0, w - 1);

                    byte* pRemove = row + remove * 3;
                    byte* pAdd = row + add * 3;

                    bsum += pAdd[0] - pRemove[0];
                    gsum += pAdd[1] - pRemove[1];
                    rsum += pAdd[2] - pRemove[2];
                }
            });

            // Vertical pass
            Parallel.For(0, w, ParallelOpts, x =>
            {
                ct.ThrowIfCancellationRequested();
                int rsum = 0, gsum = 0, bsum = 0;

                for (int i = -radius; i <= radius; i++)
                {
                    int py = Net48Polyfills.Clamp(i, 0, h - 1);
                    bsum += bBuf[py, x];
                    gsum += gBuf[py, x];
                    rsum += rBuf[py, x];
                }

                for (int y = 0; y < h; y++)
                {
                    byte* p = scan0 + y * stride + x * 3;
                    p[0] = (byte)dv[bsum];
                    p[1] = (byte)dv[gsum];
                    p[2] = (byte)dv[rsum];

                    int remove = Net48Polyfills.Clamp(y - radius, 0, h - 1);
                    int add = Net48Polyfills.Clamp(y + radius + 1, 0, h - 1);

                    bsum += bBuf[add, x] - bBuf[remove, x];
                    gsum += gBuf[add, x] - gBuf[remove, x];
                    rsum += rBuf[add, x] - rBuf[remove, x];
                }
            });
        }
        bmp.UnlockBits(data);
    }

    // ---- Median Blur ----

    private static Bitmap ApplyMedianBlur(Bitmap src, int radius, CancellationToken ct)
    {
        var bmp = (Bitmap)src.Clone();
        ApplyMedianBlurInPlace(bmp, radius, ct);
        return bmp;
    }

    private static void ApplyMedianBlurInPlace(Bitmap bmp, int radius, CancellationToken ct)
    {
        int w = bmp.Width, h = bmp.Height;
        var rect = new Rectangle(0, 0, w, h);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);
        int stride = data.Stride;

        unsafe
        {
            byte* scan0 = (byte*)data.Scan0;
            byte* outBuf = (byte*)Marshal.AllocHGlobal(stride * h);

            try
            {
                Parallel.For(0, h, ParallelOpts, y =>
                {
                    ct.ThrowIfCancellationRequested();
                    int[] histB = new int[256];
                    int[] histG = new int[256];
                    int[] histR = new int[256];

                    for (int x = 0; x < w; x++)
                    {
                        Array.Clear(histB, 0, 256);
                        Array.Clear(histG, 0, 256);
                        Array.Clear(histR, 0, 256);

                        int count = 0;
                        for (int dy = -radius; dy <= radius; dy++)
                        {
                            int py = y + dy;
                            if (py < 0 || py >= h) continue;
                            byte* row = scan0 + py * stride;
                            for (int dx = -radius; dx <= radius; dx++)
                            {
                                int px = x + dx;
                                if (px < 0 || px >= w) continue;
                                byte* p = row + px * 3;
                                histB[p[0]]++;
                                histG[p[1]]++;
                                histR[p[2]]++;
                                count++;
                            }
                        }

                        int mid = count / 2;
                        int acc = 0, mb = 0, mg = 0, mr = 0;
                        for (int i = 0; i < 256; i++) { acc += histB[i]; if (acc > mid) { mb = i; break; } }
                        acc = 0;
                        for (int i = 0; i < 256; i++) { acc += histG[i]; if (acc > mid) { mg = i; break; } }
                        acc = 0;
                        for (int i = 0; i < 256; i++) { acc += histR[i]; if (acc > mid) { mr = i; break; } }

                        byte* dst = outBuf + y * stride + x * 3;
                        dst[0] = (byte)mb;
                        dst[1] = (byte)mg;
                        dst[2] = (byte)mr;
                    }
                });

                Buffer.MemoryCopy(outBuf, scan0, stride * h, stride * h);
            }
            finally
            {
                Marshal.FreeHGlobal((IntPtr)outBuf);
            }
        }
        bmp.UnlockBits(data);
    }

    // ---- Bilateral Filter (Edge-Preserving) ----

    private static Bitmap ApplyBilateralFilter(Bitmap src, int radius, float sigmaSpace, float sigmaRange, CancellationToken ct)
    {
        var bmp = (Bitmap)src.Clone();
        ApplyBilateralFilterInPlace(bmp, radius, sigmaSpace, sigmaRange, ct);
        return bmp;
    }

    private static void ApplyBilateralFilterInPlace(Bitmap bmp, int radius, float sigmaSpace, float sigmaRange, CancellationToken ct)
    {
        int w = bmp.Width, h = bmp.Height;
        var rect = new Rectangle(0, 0, w, h);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);
        int stride = data.Stride;

        unsafe
        {
            byte* scan0 = (byte*)data.Scan0;
            byte* outBuf = (byte*)Marshal.AllocHGlobal(stride * h);

            // Precompute spatial gaussian
            float[,] spatial = new float[radius * 2 + 1, radius * 2 + 1];
            float sCoef = 2 * sigmaSpace * sigmaSpace;
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    spatial[dy + radius, dx + radius] = (float)Math.Exp(-(dx * dx + dy * dy) / sCoef);
                }
            }

            float rCoef = 2 * sigmaRange * sigmaRange;

            try
            {
                Parallel.For(0, h, ParallelOpts, y =>
                {
                    ct.ThrowIfCancellationRequested();
                    for (int x = 0; x < w; x++)
                    {
                        byte* center = scan0 + y * stride + x * 3;
                        float cb = center[0], cg = center[1], cr = center[2];

                        float wb = 0, wg = 0, wr = 0, wsum = 0;

                        for (int dy = -radius; dy <= radius; dy++)
                        {
                            int py = y + dy;
                            if (py < 0 || py >= h) continue;
                            byte* row = scan0 + py * stride;

                            for (int dx = -radius; dx <= radius; dx++)
                            {
                                int px = x + dx;
                                if (px < 0 || px >= w) continue;

                                byte* p = row + px * 3;
                                float pb = p[0], pg = p[1], pr = p[2];

                                float colorDist2 = (pb - cb) * (pb - cb) + (pg - cg) * (pg - cg) + (pr - cr) * (pr - cr);
                                float wSpatial = spatial[dy + radius, dx + radius];
                                float wRange = (float)Math.Exp(-colorDist2 / rCoef);
                                float wd = wSpatial * wRange;

                                wb += pb * wd;
                                wg += pg * wd;
                                wr += pr * wd;
                                wsum += wd;
                            }
                        }

                        byte* dst = outBuf + y * stride + x * 3;
                        dst[0] = ClampByte(wb / wsum);
                        dst[1] = ClampByte(wg / wsum);
                        dst[2] = ClampByte(wr / wsum);
                    }
                });

                Buffer.MemoryCopy(outBuf, scan0, stride * h, stride * h);
            }
            finally
            {
                Marshal.FreeHGlobal((IntPtr)outBuf);
            }
        }
        bmp.UnlockBits(data);
    }

    // ---- Surface Blur (Edge-Preserving by Threshold) ----

    private static Bitmap ApplySurfaceBlur(Bitmap src, int radius, int threshold, CancellationToken ct)
    {
        var bmp = (Bitmap)src.Clone();
        ApplySurfaceBlurInPlace(bmp, radius, threshold, ct);
        return bmp;
    }

    private static void ApplySurfaceBlurInPlace(Bitmap bmp, int radius, int threshold, CancellationToken ct)
    {
        int w = bmp.Width, h = bmp.Height;
        int rr = radius * radius;
        var rect = new Rectangle(0, 0, w, h);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);
        int stride = data.Stride;

        unsafe
        {
            byte* ptr = (byte*)data.Scan0;
            byte* outBuf = (byte*)Marshal.AllocHGlobal(stride * h);

            try
            {
                Parallel.For(0, h, ParallelOpts, y =>
                {
                    ct.ThrowIfCancellationRequested();
                    int rowOff = y * stride;

                    for (int x = 0; x < w; x++)
                    {
                        byte* pSrc = ptr + rowOff + x * 3;
                        int cb = pSrc[0], cg = pSrc[1], cr = pSrc[2];

                        int sumB = 0, sumG = 0, sumR = 0, count = 0;

                        for (int dy = -radius; dy <= radius; dy++)
                        {
                            int py = y + dy;
                            if ((uint)py >= (uint)h) continue;
                            int rowN = py * stride;

                            for (int dx = -radius; dx <= radius; dx++)
                            {
                                int px = x + dx;
                                if ((uint)px >= (uint)w) continue;
                                if (dx * dx + dy * dy > rr) continue;

                                byte* pN = ptr + rowN + px * 3;
                                int pb = pN[0], pg = pN[1], pr = pN[2];
                                int diff = Math.Abs(pb - cb) + Math.Abs(pg - cg) + Math.Abs(pr - cr);

                                if (diff <= threshold)
                                {
                                    sumB += pb;
                                    sumG += pg;
                                    sumR += pr;
                                    count++;
                                }
                            }
                        }

                        byte* pDst = outBuf + rowOff + x * 3;
                        if (count > 0)
                        {
                            pDst[0] = (byte)(sumB / count);
                            pDst[1] = (byte)(sumG / count);
                            pDst[2] = (byte)(sumR / count);
                        }
                        else
                        {
                            pDst[0] = (byte)cb;
                            pDst[1] = (byte)cg;
                            pDst[2] = (byte)cr;
                        }
                    }
                });

                Buffer.MemoryCopy(outBuf, ptr, stride * h, stride * h);
            }
            finally
            {
                Marshal.FreeHGlobal((IntPtr)outBuf);
            }
        }
        bmp.UnlockBits(data);
    }

    // ---- Motion Blur ----

    private static Bitmap ApplyMotionBlur(Bitmap src, int distance, float angleDegrees, CancellationToken ct)
    {
        var bmp = (Bitmap)src.Clone();
        ApplyMotionBlurInPlace(bmp, distance, angleDegrees, ct);
        return bmp;
    }

    private static void ApplyMotionBlurInPlace(Bitmap bmp, int distance, float angleDegrees, CancellationToken ct)
    {
        int w = bmp.Width, h = bmp.Height;
        var rect = new Rectangle(0, 0, w, h);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);
        int stride = data.Stride;

        double angle = angleDegrees * Math.PI / 180.0;
        double dx = Math.Cos(angle);
        double dy = Math.Sin(angle);

        unsafe
        {
            byte* scan0 = (byte*)data.Scan0;
            byte* outBuf = (byte*)Marshal.AllocHGlobal(stride * h);

            try
            {
                Parallel.For(0, h, ParallelOpts, y =>
                {
                    ct.ThrowIfCancellationRequested();
                    for (int x = 0; x < w; x++)
                    {
                        float rb = 0, rg = 0, rr = 0;
                        int count = 0;

                        for (int i = 0; i < distance; i++)
                        {
                            int sx = (int)Math.Round(x + dx * i);
                            int sy = (int)Math.Round(y + dy * i);
                            if ((uint)sx >= (uint)w || (uint)sy >= (uint)h) continue;

                            byte* pSrc = scan0 + sy * stride + sx * 3;
                            rb += pSrc[0];
                            rg += pSrc[1];
                            rr += pSrc[2];
                            count++;
                        }

                        int off = y * stride + x * 3;
                        if (count > 0)
                        {
                            outBuf[off] = ClampByte(rb / count);
                            outBuf[off + 1] = ClampByte(rg / count);
                            outBuf[off + 2] = ClampByte(rr / count);
                        }
                        else
                        {
                            byte* pSrc = scan0 + off;
                            outBuf[off] = pSrc[0];
                            outBuf[off + 1] = pSrc[1];
                            outBuf[off + 2] = pSrc[2];
                        }
                    }
                });

                Buffer.MemoryCopy(outBuf, scan0, stride * h, stride * h);
            }
            finally
            {
                Marshal.FreeHGlobal((IntPtr)outBuf);
            }
        }
        bmp.UnlockBits(data);
    }

    // ---- Radial Blur ----

    private static Bitmap ApplyRadialBlur(Bitmap src, int samples, float strength, Point? center, CancellationToken ct)
    {
        var bmp = (Bitmap)src.Clone();
        ApplyRadialBlurInPlace(bmp, samples, strength, center, ct);
        return bmp;
    }

    private static void ApplyRadialBlurInPlace(Bitmap bmp, int samples, float strength, Point? center, CancellationToken ct)
    {
        if (samples < 1) return;
        int w = bmp.Width, h = bmp.Height;
        PointF c = center ?? new PointF(w / 2f, h / 2f);
        var rect = new Rectangle(0, 0, w, h);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);
        int stride = data.Stride;

        unsafe
        {
            byte* srcPtr = (byte*)data.Scan0;
            int size = stride * h;
            byte* outBuf = (byte*)Marshal.AllocHGlobal(size);

            try
            {
                Parallel.For(0, h, ParallelOpts, y =>
                {
                    ct.ThrowIfCancellationRequested();
                    int rowOff = y * stride;
                    for (int x = 0; x < w; x++)
                    {
                        float rb = 0, rg = 0, rr = 0;
                        int count = 0;

                        float vx = x - c.X, vy = y - c.Y;

                        for (int s = 0; s < samples; s++)
                        {
                            float t = 1f - (s + 0.5f) / samples * strength;
                            float fx = c.X + vx * t;
                            float fy = c.Y + vy * t;

                            int x0 = (int)Math.Floor(fx);
                            int y0 = (int)Math.Floor(fy);
                            int x1 = x0 + 1;
                            int y1 = y0 + 1;

                            if ((uint)x0 >= (uint)w || (uint)x1 >= (uint)w || (uint)y0 >= (uint)h || (uint)y1 >= (uint)h)
                                continue;

                            float dx = fx - x0;
                            float dy = fy - y0;

                            byte* p00 = srcPtr + y0 * stride + x0 * 3;
                            byte* p10 = srcPtr + y0 * stride + x1 * 3;
                            byte* p01 = srcPtr + y1 * stride + x0 * 3;
                            byte* p11 = srcPtr + y1 * stride + x1 * 3;

                            // Bilinear interpolation
                            rb += (p00[0] * (1 - dx) + p10[0] * dx) * (1 - dy) + (p01[0] * (1 - dx) + p11[0] * dx) * dy;
                            rg += (p00[1] * (1 - dx) + p10[1] * dx) * (1 - dy) + (p01[1] * (1 - dx) + p11[1] * dx) * dy;
                            rr += (p00[2] * (1 - dx) + p10[2] * dx) * (1 - dy) + (p01[2] * (1 - dx) + p11[2] * dx) * dy;
                            count++;
                        }

                        byte* pDst = outBuf + rowOff + x * 3;
                        if (count > 0)
                        {
                            pDst[0] = ClampByte(rb / count);
                            pDst[1] = ClampByte(rg / count);
                            pDst[2] = ClampByte(rr / count);
                        }
                        else
                        {
                            byte* pSrc = srcPtr + rowOff + x * 3;
                            pDst[0] = pSrc[0];
                            pDst[1] = pSrc[1];
                            pDst[2] = pSrc[2];
                        }
                    }
                });

                Buffer.MemoryCopy(outBuf, srcPtr, size, size);
            }
            finally
            {
                Marshal.FreeHGlobal((IntPtr)outBuf);
            }
        }
        bmp.UnlockBits(data);
    }

    // ---- Helpers ----

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte ClampByte(float v) => v < 0 ? (byte)0 : (v > 255 ? (byte)255 : (byte)v);
}