using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Zidimi.UI.WinForms.Compat;

/// <summary>
/// Comprehensive polyfills for .NET Framework 4.8 compatibility.
/// Provides missing APIs from .NET Standard 2.1 / .NET 5+ that are not available in .NET Framework 4.8.
/// </summary>
internal static class Net48Polyfills
{
    // ========================================================================
    // Math & Numeric Polyfills
    // ========================================================================

    /// <summary>
    /// Clamps a value between min and max (generic).
    /// </summary>
    public static T Clamp<T>(T value, T min, T max) where T : IComparable<T>
    {
        if (value.CompareTo(min) < 0) return min;
        if (value.CompareTo(max) > 0) return max;
        return value;
    }

    /// <summary>
    /// Clamps a float value between min and max.
    /// </summary>
    public static float Clamp(float value, float min, float max)
    {
        if (value < min) return min;
        if (value > max) return max;
        return value;
    }

    /// <summary>
    /// Clamps a double value between min and max.
    /// </summary>
    public static double Clamp(double value, double min, double max)
    {
        if (value < min) return min;
        if (value > max) return max;
        return value;
    }

    /// <summary>
    /// Clamps an int value between min and max.
    /// </summary>
    public static int Clamp(int value, int min, int max)
    {
        if (value < min) return min;
        if (value > max) return max;
        return value;
    }

    /// <summary>
    /// Clamps a long value between min and max.
    /// </summary>
    public static long Clamp(long value, long min, long max)
    {
        if (value < min) return min;
        if (value > max) return max;
        return value;
    }

    /// <summary>
    /// Clamps a value between 0 and 1.
    /// </summary>
    public static float Clamp01(float value)
    {
        if (value < 0f) return 0f;
        if (value > 1f) return 1f;
        return value;
    }

    /// <summary>
    /// Clamps a value between 0 and 1.
    /// </summary>
    public static double Clamp01(double value)
    {
        if (value < 0.0) return 0.0;
        if (value > 1.0) return 1.0;
        return value;
    }

    /// <summary>
    /// Linear interpolation between two values.
    /// </summary>
    public static float Lerp(float a, float b, float t)
    {
        return a + (b - a) * Clamp01(t);
    }

    /// <summary>
    /// Linear interpolation between two doubles.
    /// </summary>
    public static double Lerp(double a, double b, double t)
    {
        return a + (b - a) * Clamp01(t);
    }

    /// <summary>
    /// Linear interpolation for int.
    /// </summary>
    public static int Lerp(int a, int b, float t)
    {
        return (int)Math.Round(a + (b - a) * Clamp01(t));
    }

    /// <summary>
    /// Smoothstep interpolation (cubic Hermite).
    /// </summary>
    public static float SmoothStep(float a, float b, float t)
    {
        t = Clamp01(t);
        t = t * t * (3f - 2f * t);
        return a + (b - a) * t;
    }

    /// <summary>
    /// Checks if a float is finite (not NaN or infinity).
    /// </summary>
    public static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    /// <summary>
    /// Checks if a double is finite (not NaN or infinity).
    /// </summary>
    public static bool IsFinite(double value)
    {
        return !double.IsNaN(value) && !double.IsInfinity(value);
    }

    /// <summary>
    /// Returns the sign of a number (-1, 0, or 1).
    /// </summary>
    public static int Sign(float value)
    {
        if (value < 0f) return -1;
        if (value > 0f) return 1;
        return 0;
    }

    /// <summary>
    /// Returns the sign of a double (-1, 0, or 1).
    /// </summary>
    public static int Sign(double value)
    {
        if (value < 0.0) return -1;
        if (value > 0.0) return 1;
        return 0;
    }

    // ========================================================================
    // Rectangle & Geometry Extensions
    // ========================================================================

    /// <summary>
    /// Insets a rectangle by the specified amounts.
    /// </summary>
    public static void Inset(this ref Rectangle rect, int horizontal, int vertical)
    {
        rect.X += horizontal;
        rect.Y += vertical;
        rect.Width -= horizontal * 2;
        rect.Height -= vertical * 2;
    }

    /// <summary>
    /// Insets a rectangle by the specified amounts (float version).
    /// </summary>
    public static void Inset(this ref RectangleF rect, float horizontal, float vertical)
    {
        rect.X += horizontal;
        rect.Y += vertical;
        rect.Width -= horizontal * 2;
        rect.Height -= vertical * 2;
    }

    /// <summary>
    /// Returns an inset copy of the rectangle.
    /// </summary>
    public static Rectangle Inset(this Rectangle rect, int horizontal, int vertical)
    {
        return new Rectangle(
            rect.X + horizontal,
            rect.Y + vertical,
            rect.Width - horizontal * 2,
            rect.Height - vertical * 2);
    }

    /// <summary>
    /// Returns an inset copy of the rectangle (float version).
    /// </summary>
    public static RectangleF Inset(this RectangleF rect, float horizontal, float vertical)
    {
        return new RectangleF(
            rect.X + horizontal,
            rect.Y + vertical,
            rect.Width - horizontal * 2,
            rect.Height - vertical * 2);
    }

    /// <summary>
    /// Centers a rectangle within another rectangle.
    /// </summary>
    public static Rectangle CenterIn(this Rectangle inner, Rectangle outer)
    {
        return new Rectangle(
            outer.X + (outer.Width - inner.Width) / 2,
            outer.Y + (outer.Height - inner.Height) / 2,
            inner.Width,
            inner.Height);
    }

    /// <summary>
    /// Centers a rectangle within another rectangle (float version).
    /// </summary>
    public static RectangleF CenterIn(this RectangleF inner, RectangleF outer)
    {
        return new RectangleF(
            outer.X + (outer.Width - inner.Width) / 2f,
            outer.Y + (outer.Height - inner.Height) / 2f,
            inner.Width,
            inner.Height);
    }

    /// <summary>
    /// Inflates a rectangle by the specified amount.
    /// </summary>
    public static Rectangle Inflate(this Rectangle rect, int amount)
    {
        return new Rectangle(
            rect.X - amount,
            rect.Y - amount,
            rect.Width + amount * 2,
            rect.Height + amount * 2);
    }

    /// <summary>
    /// Inflates a rectangle by the specified amount (float version).
    /// </summary>
    public static RectangleF Inflate(this RectangleF rect, float amount)
    {
        return new RectangleF(
            rect.X - amount,
            rect.Y - amount,
            rect.Width + amount * 2,
            rect.Height + amount * 2);
    }

    // ========================================================================
    // Color Extensions
    // ========================================================================

    /// <summary>
    /// Creates a color with the specified alpha value (0-255).
    /// </summary>
    public static Color WithAlpha(this Color color, int alpha)
    {
        return Color.FromArgb(Clamp(alpha, 0, 255), color.R, color.G, color.B);
    }

    /// <summary>
    /// Creates a color with the specified alpha value (0.0-1.0).
    /// </summary>
    public static Color WithAlpha(this Color color, float alpha)
    {
        return color.WithAlpha((int)(Clamp01(alpha) * 255));
    }

    /// <summary>
    /// Interpolates between two colors.
    /// </summary>
    public static Color Lerp(Color from, Color to, float t)
    {
        t = Clamp01(t);
        return Color.FromArgb(
            (int)(from.A + (to.A - from.A) * t),
            (int)(from.R + (to.R - from.R) * t),
            (int)(from.G + (to.G - from.G) * t),
            (int)(from.B + (to.B - from.B) * t));
    }

    /// <summary>
    /// Mixes two colors with a blend factor (alias for Lerp).
    /// </summary>
    public static Color Mix(Color color1, Color color2, float amount)
    {
        return Lerp(color1, color2, amount);
    }

    /// <summary>
    /// Gets the perceived brightness of a color (0.0 to 1.0).
    /// </summary>
    public static float GetBrightness(this Color color)
    {
        return (0.299f * color.R + 0.587f * color.G + 0.114f * color.B) / 255f;
    }

    /// <summary>
    /// Returns white or black for optimal contrast against the given background.
    /// </summary>
    public static Color GetContrastColor(this Color background)
    {
        return background.GetBrightness() > 0.5f ? Color.Black : Color.White;
    }

    /// <summary>
    /// Converts RGB to HSV.
    /// </summary>
    public static void RgbToHsv(Color color, out float h, out float s, out float v)
    {
        float rf = color.R / 255f;
        float gf = color.G / 255f;
        float bf = color.B / 255f;

        float max = Math.Max(rf, Math.Max(gf, bf));
        float min = Math.Min(rf, Math.Min(gf, bf));
        float delta = max - min;

        v = max;
        s = max == 0 ? 0 : delta / max;

        if (delta == 0)
        {
            h = 0;
        }
        else if (max == rf)
        {
            h = 60f * (((gf - bf) / delta) % 6f);
        }
        else if (max == gf)
        {
            h = 60f * (((bf - rf) / delta) + 2f);
        }
        else
        {
            h = 60f * (((rf - gf) / delta) + 4f);
        }

        if (h < 0) h += 360f;
    }

    /// <summary>
    /// Converts HSV to RGB.
    /// </summary>
    public static Color HsvToRgb(float h, float s, float v, float a = 1f)
    {
        h = h % 360f;
        if (h < 0f) h += 360f;
        s = Clamp01(s);
        v = Clamp01(v);
        a = Clamp01(a);

        int hi = (int)(h / 60f) % 6;
        float f = h / 60f - hi;
        float p = v * (1f - s);
        float q = v * (1f - f * s);
        float t = v * (1f - (1f - f) * s);

        float r, g, b;
        switch (hi)
        {
            case 0: r = v; g = t; b = p; break;
            case 1: r = q; g = v; b = p; break;
            case 2: r = p; g = v; b = t; break;
            case 3: r = p; g = q; b = v; break;
            case 4: r = t; g = p; b = v; break;
            default: r = v; g = p; b = q; break;
        }

        return Color.FromArgb(
            (int)(Clamp01(a) * 255f),
            (int)(Clamp01(r) * 255f),
            (int)(Clamp01(g) * 255f),
            (int)(Clamp01(b) * 255f));
    }

    // ========================================================================
    // String Polyfills (.NET 5+ String methods)
    // ========================================================================

    /// <summary>
    /// Determines whether the beginning of this string instance matches the specified string.
    /// </summary>
    public static bool StartsWith(this string? str, string value, StringComparison comparisonType)
    {
        if (str == null) return false;
        return str.StartsWith(value, comparisonType);
    }

    /// <summary>
    /// Determines whether the end of this string instance matches the specified string.
    /// </summary>
    public static bool EndsWith(this string? str, string value, StringComparison comparisonType)
    {
        if (str == null) return false;
        return str.EndsWith(value, comparisonType);
    }

    /// <summary>
    /// Returns a new string in which all occurrences of a specified string are replaced.
    /// </summary>
    public static string Replace(this string str, string oldValue, string newValue, StringComparison comparisonType)
    {
        if (str == null) return null!;
        if (oldValue == null) throw new ArgumentNullException(nameof(oldValue));
        if (oldValue.Length == 0) return str;

        StringBuilder sb = new StringBuilder();
        int startIndex = 0;
        int index;

        while ((index = str.IndexOf(oldValue, startIndex, comparisonType)) >= 0)
        {
            sb.Append(str, startIndex, index - startIndex);
            sb.Append(newValue);
            startIndex = index + oldValue.Length;
        }

        sb.Append(str, startIndex, str.Length - startIndex);
        return sb.ToString();
    }

    /// <summary>
    /// Trims whitespace from the start and end of a string (alloc-free when possible).
    /// </summary>
    public static string Trim(this string str)
    {
        return str?.Trim() ?? string.Empty;
    }

    // ========================================================================
    // Span & Memory Polyfills (minimal)
    // ========================================================================

    /// <summary>
    /// Creates a span from an array segment.
    /// </summary>
    public static Span<T> AsSpan<T>(this T[] array, int start, int length)
    {
        return new Span<T>(array, start, length);
    }

    /// <summary>
    /// Creates a span from an array.
    /// </summary>
    public static Span<T> AsSpan<T>(this T[] array)
    {
        return new Span<T>(array);
    }

    // ========================================================================
    // Enumerable Polyfills (.NET 6+ LINQ methods)
    // ========================================================================

    /// <summary>
    /// Returns the maximum value in a sequence.
    /// </summary>
    public static T MaxBy<T, TKey>(this IEnumerable<T> source, Func<T, TKey> keySelector) where TKey : IComparable<TKey>
    {
        using var enumerator = source.GetEnumerator();
        if (!enumerator.MoveNext()) throw new InvalidOperationException("Sequence contains no elements");

        T maxItem = enumerator.Current;
        TKey maxKey = keySelector(maxItem);

        while (enumerator.MoveNext())
        {
            TKey key = keySelector(enumerator.Current);
            if (key.CompareTo(maxKey) > 0)
            {
                maxKey = key;
                maxItem = enumerator.Current;
            }
        }

        return maxItem;
    }

    /// <summary>
    /// Returns the minimum value in a sequence.
    /// </summary>
    public static T MinBy<T, TKey>(this IEnumerable<T> source, Func<T, TKey> keySelector) where TKey : IComparable<TKey>
    {
        using var enumerator = source.GetEnumerator();
        if (!enumerator.MoveNext()) throw new InvalidOperationException("Sequence contains no elements");

        T minItem = enumerator.Current;
        TKey minKey = keySelector(minItem);

        while (enumerator.MoveNext())
        {
            TKey key = keySelector(enumerator.Current);
            if (key.CompareTo(minKey) < 0)
            {
                minKey = key;
                minItem = enumerator.Current;
            }
        }

        return minItem;
    }

    /// <summary>
    /// Returns distinct elements by key selector.
    /// </summary>
    public static IEnumerable<T> DistinctBy<T, TKey>(this IEnumerable<T> source, Func<T, TKey> keySelector)
    {
        var seen = new HashSet<TKey>();
        foreach (var item in source)
        {
            var key = keySelector(item);
            if (seen.Add(key))
            {
                yield return item;
            }
        }
    }

    /// <summary>
    /// Returns a specified number of contiguous elements from the start of a sequence.
    /// </summary>
    public static IEnumerable<T> Take<T>(this IEnumerable<T> source, int count)
    {
        if (count <= 0) yield break;
        int taken = 0;
        foreach (var item in source)
        {
            if (taken >= count) yield break;
            yield return item;
            taken++;
        }
    }

    /// <summary>
    /// Bypasses a specified number of elements in a sequence and then returns the remaining elements.
    /// </summary>
    public static IEnumerable<T> Skip<T>(this IEnumerable<T> source, int count)
    {
        int skipped = 0;
        foreach (var item in source)
        {
            if (skipped >= count)
            {
                yield return item;
            }
            else
            {
                skipped++;
            }
        }
    }

    /// <summary>
    /// Returns the only element of a sequence, or a default value if the sequence is empty.
    /// </summary>
    public static T? SingleOrDefault<T>(this IEnumerable<T> source) where T : class
    {
        using var enumerator = source.GetEnumerator();
        if (!enumerator.MoveNext()) return default;
        T result = enumerator.Current;
        if (enumerator.MoveNext()) throw new InvalidOperationException("Sequence contains more than one element");
        return result;
    }

    /// <summary>
    /// Returns the first element of a sequence, or a default value if the sequence is empty.
    /// </summary>
    public static T? FirstOrDefault<T>(this IEnumerable<T> source) where T : class
    {
        foreach (var item in source)
        {
            return item;
        }
        return default;
    }

    /// <summary>
    /// Returns the last element of a sequence, or a default value if the sequence is empty.
    /// </summary>
    public static T? LastOrDefault<T>(this IEnumerable<T> source) where T : class
    {
        T? last = default;
        foreach (var item in source)
        {
            last = item;
        }
        return last;
    }

    // ========================================================================
    // Random Polyfills (.NET 6+ NextInt64, etc.)
    // ========================================================================

    /// <summary>
    /// Returns a random 64-bit integer.
    /// </summary>
    public static long NextInt64(this Random random)
    {
        byte[] bytes = new byte[8];
        random.NextBytes(bytes);
        return BitConverter.ToInt64(bytes, 0) & long.MaxValue;
    }

    /// <summary>
    /// Returns a random 64-bit integer within a range.
    /// </summary>
    public static long NextInt64(this Random random, long minValue, long maxValue)
    {
        if (minValue >= maxValue) throw new ArgumentOutOfRangeException(nameof(minValue));
        long range = maxValue - minValue;
        return minValue + (long)(random.NextDouble() * range);
    }

    // ========================================================================
    // HashCode Polyfill (.NET Core 2.1+)
    // ========================================================================

    /// <summary>
    /// Combines hash codes for multiple values.
    /// </summary>
    public static int CombineHashCodes(params object?[] values)
    {
        unchecked
        {
            int hash = 17;
            foreach (var value in values)
            {
                hash = hash * 31 + (value?.GetHashCode() ?? 0);
            }
            return hash;
        }
    }

    // ========================================================================
    // OperatingSystem Polyfills (.NET 5+)
    // ========================================================================

    /// <summary>
    /// Checks if the current OS is Windows.
    /// </summary>
    public static bool IsWindows()
    {
        return Environment.OSVersion.Platform == PlatformID.Win32NT;
    }

    /// <summary>
    /// Checks if the current OS is Windows 10 or later.
    /// </summary>
    public static bool IsWindows10OrGreater()
    {
        if (!IsWindows()) return false;
        var version = Environment.OSVersion.Version;
        return version.Major > 10 || (version.Major == 10 && version.Build >= 10240);
    }

    // ========================================================================
    // Graphics & Drawing Polyfills
    // ========================================================================

    /// <summary>
    /// Creates a rounded rectangle graphics path.
    /// </summary>
    public static GraphicsPath CreateRoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
        if (d < 1f)
        {
            path.AddRectangle(rect);
            return path;
        }

        path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
        path.CloseFigure();
        return path;
    }

    /// <summary>
    /// Creates a pill/stadium shape graphics path.
    /// </summary>
    public static GraphicsPath CreatePillPath(RectangleF rect, bool vertical = false)
    {
        var path = new GraphicsPath();
        if (vertical)
        {
            float radius = rect.Width / 2f;
            path.AddArc(rect.Left, rect.Top, rect.Width, rect.Width, 180f, 180f);
            path.AddArc(rect.Left, rect.Bottom - rect.Width, rect.Width, rect.Width, 0f, 180f);
        }
        else
        {
            float radius = rect.Height / 2f;
            path.AddArc(rect.Left, rect.Top, rect.Height, rect.Height, 90f, 180f);
            path.AddArc(rect.Right - rect.Height, rect.Top, rect.Height, rect.Height, 270f, 180f);
        }
        path.CloseFigure();
        return path;
    }

    // ========================================================================
    // BitOperations Polyfills (.NET Core 3.0+)
    // ========================================================================

    /// <summary>
    /// Counts the number of leading zeros in a 32-bit integer.
    /// </summary>
    public static int LeadingZeroCount(uint value)
    {
        if (value == 0) return 32;
        int count = 0;
        if ((value & 0xFFFF0000) == 0) { count += 16; value <<= 16; }
        if ((value & 0xFF000000) == 0) { count += 8; value <<= 8; }
        if ((value & 0xF0000000) == 0) { count += 4; value <<= 4; }
        if ((value & 0xC0000000) == 0) { count += 2; value <<= 2; }
        if ((value & 0x80000000) == 0) { count += 1; }
        return count;
    }

    /// <summary>
    /// Counts the number of trailing zeros in a 32-bit integer.
    /// </summary>
    public static int TrailingZeroCount(uint value)
    {
        if (value == 0) return 32;
        int count = 0;
        if ((value & 0x0000FFFF) == 0) { count += 16; value >>= 16; }
        if ((value & 0x000000FF) == 0) { count += 8; value >>= 8; }
        if ((value & 0x0000000F) == 0) { count += 4; value >>= 4; }
        if ((value & 0x00000003) == 0) { count += 2; value >>= 2; }
        if ((value & 0x00000001) == 0) { count += 1; }
        return count;
    }

    /// <summary>
    /// Rotates a 32-bit integer left.
    /// </summary>
    public static uint RotateLeft(uint value, int offset)
    {
        offset &= 31;
        return (value << offset) | (value >> (32 - offset));
    }

    /// <summary>
    /// Rotates a 32-bit integer right.
    /// </summary>
    public static uint RotateRight(uint value, int offset)
    {
        offset &= 31;
        return (value >> offset) | (value << (32 - offset));
    }

    // ========================================================================
    // Runtime Helpers Polyfills
    // ========================================================================

    /// <summary>
    /// Throws an exception if the condition is false (polyfill for ArgumentNullException.ThrowIfNull).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void ThrowIfNull<T>(T? argument, [CallerArgumentExpression("argument")] string? paramName = null) where T : class
    {
        if (argument == null)
        {
            ThrowArgumentNullException(paramName);
        }
    }

    /// <summary>
    /// Throws an exception if the condition is false (polyfill for ArgumentException.ThrowIfNullOrEmpty).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void ThrowIfNullOrEmpty(string? argument, [CallerArgumentExpression("argument")] string? paramName = null)
    {
        if (string.IsNullOrEmpty(argument))
        {
            ThrowArgumentException(paramName, "Value cannot be null or empty.");
        }
    }

    /// <summary>
    /// Throws an exception if the condition is false (polyfill for ArgumentException.ThrowIfNullOrWhiteSpace).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void ThrowIfNullOrWhiteSpace(string? argument, [CallerArgumentExpression("argument")] string? paramName = null)
    {
        if (string.IsNullOrWhiteSpace(argument))
        {
            ThrowArgumentException(paramName, "Value cannot be null or whitespace.");
        }
    }

    private static void ThrowArgumentNullException(string? paramName)
    {
        throw new ArgumentNullException(paramName);
    }

    private static void ThrowArgumentException(string? paramName, string message)
    {
        throw new ArgumentException(message, paramName);
    }
}

/// <summary>
/// Extension methods for Rectangle and RectangleF.
/// </summary>
internal static class RectangleExtensions
{
    /// <summary>
    /// Insets a rectangle by the specified amounts.
    /// </summary>
    public static void Inset(this ref Rectangle rect, int horizontal, int vertical)
    {
        rect.X += horizontal;
        rect.Y += vertical;
        rect.Width -= horizontal * 2;
        rect.Height -= vertical * 2;
    }

    /// <summary>
    /// Insets a rectangle by the specified amounts (float version).
    /// </summary>
    public static void Inset(this ref RectangleF rect, float horizontal, float vertical)
    {
        rect.X += horizontal;
        rect.Y += vertical;
        rect.Width -= horizontal * 2;
        rect.Height -= vertical * 2;
    }

    /// <summary>
    /// Returns the center point of the rectangle.
    /// </summary>
    public static PointF Center(this RectangleF rect)
    {
        return new PointF(rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f);
    }

    /// <summary>
    /// Returns the center point of the rectangle.
    /// </summary>
    public static Point Center(this Rectangle rect)
    {
        return new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
    }
}