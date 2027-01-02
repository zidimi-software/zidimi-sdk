using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.CompilerServices;

namespace Zidimi.UI.WinForms.Structs;

/// <summary>
/// Represents the corner radius for a rounded rectangle with individual control
/// over each corner. Immutable struct with value semantics.
/// </summary>
[TypeConverter(typeof(CornerRadiusConverter))]
public readonly struct CornerRadius : IEquatable<CornerRadius>
{
    /// <summary>Top-left corner radius.</summary>
    public readonly int TopLeft;

    /// <summary>Top-right corner radius.</summary>
    public readonly int TopRight;

    /// <summary>Bottom-right corner radius.</summary>
    public readonly int BottomRight;

    /// <summary>Bottom-left corner radius.</summary>
    public readonly int BottomLeft;

    /// <summary>
    /// Creates a uniform corner radius for all corners.
    /// </summary>
    public CornerRadius(int uniformRadius)
        : this(uniformRadius, uniformRadius, uniformRadius, uniformRadius) { }

    /// <summary>
    /// Creates a corner radius with horizontal and vertical symmetry.
    /// </summary>
    public CornerRadius(int top, int bottom)
        : this(top, top, bottom, bottom) { }

    /// <summary>
    /// Creates a corner radius with individual control over each corner.
    /// </summary>
    public CornerRadius(int topLeft, int topRight, int bottomRight, int bottomLeft)
    {
        TopLeft = Math.Max(0, topLeft);
        TopRight = Math.Max(0, topRight);
        BottomRight = Math.Max(0, bottomRight);
        BottomLeft = Math.Max(0, bottomLeft);
    }

    /// <summary>Gets a value indicating whether all corners have the same radius.</summary>
    public bool IsUniform => TopLeft == TopRight && TopRight == BottomRight && BottomRight == BottomLeft;

    /// <summary>Gets the uniform radius value if <see cref="IsUniform"/> is true; otherwise 0.</summary>
    public int UniformRadius => IsUniform ? TopLeft : 0;

    /// <summary>Gets a value indicating whether all corners are zero (sharp rectangle).</summary>
    public bool IsEmpty => TopLeft == 0 && TopRight == 0 && BottomRight == 0 && BottomLeft == 0;

    /// <summary>Gets the maximum radius among all corners.</summary>
    public int MaxRadius => Math.Max(Math.Max(TopLeft, TopRight), Math.Max(BottomRight, BottomLeft));

    /// <summary>Creates a new <see cref="CornerRadius"/> with the specified top-left radius.</summary>
    public CornerRadius WithTopLeft(int radius) => new(Math.Max(0, radius), TopRight, BottomRight, BottomLeft);

    /// <summary>Creates a new <see cref="CornerRadius"/> with the specified top-right radius.</summary>
    public CornerRadius WithTopRight(int radius) => new(TopLeft, Math.Max(0, radius), BottomRight, BottomLeft);

    /// <summary>Creates a new <see cref="CornerRadius"/> with the specified bottom-right radius.</summary>
    public CornerRadius WithBottomRight(int radius) => new(TopLeft, TopRight, Math.Max(0, radius), BottomLeft);

    /// <summary>Creates a new <see cref="CornerRadius"/> with the specified bottom-left radius.</summary>
    public CornerRadius WithBottomLeft(int radius) => new(TopLeft, TopRight, BottomRight, Math.Max(0, radius));

    /// <summary>Creates a new <see cref="CornerRadius"/> scaled by the given factor.</summary>
    public CornerRadius Scale(float factor)
    {
        return new CornerRadius(
            (int)Math.Round(TopLeft * factor),
            (int)Math.Round(TopRight * factor),
            (int)Math.Round(BottomRight * factor),
            (int)Math.Round(BottomLeft * factor));
    }

    /// <summary>Creates a new <see cref="CornerRadius"/> clamped to the given maximum.</summary>
    public CornerRadius Clamp(int maxRadius)
    {
        return new CornerRadius(
            Math.Min(TopLeft, maxRadius),
            Math.Min(TopRight, maxRadius),
            Math.Min(BottomRight, maxRadius),
            Math.Min(BottomLeft, maxRadius));
    }

    // ----- Equality -----

    public bool Equals(CornerRadius other) =>
        TopLeft == other.TopLeft &&
        TopRight == other.TopRight &&
        BottomRight == other.BottomRight &&
        BottomLeft == other.BottomLeft;

    public override bool Equals(object? obj) => obj is CornerRadius other && Equals(other);

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 23 + TopLeft;
            hash = hash * 23 + TopRight;
            hash = hash * 23 + BottomRight;
            hash = hash * 23 + BottomLeft;
            return hash;
        }
    }

    public static bool operator ==(CornerRadius left, CornerRadius right) => left.Equals(right);

    public static bool operator !=(CornerRadius left, CornerRadius right) => !left.Equals(right);

    // ----- Implicit conversions -----

    public static implicit operator CornerRadius(int uniformRadius) => new(uniformRadius);

    public override string ToString()
    {
        if (IsUniform) return $"Uniform({TopLeft})";
        if (TopLeft == TopRight && BottomRight == BottomLeft)
            return $"Horizontal({TopLeft}, {BottomRight})";
        return $"TL:{TopLeft} TR:{TopRight} BR:{BottomRight} BL:{BottomLeft}";
    }

    /// <summary>Empty (sharp) corner radius.</summary>
    public static readonly CornerRadius Empty = new(0);

    /// <summary>Default small radius (4px).</summary>
    public static readonly CornerRadius Small = new(4);

    /// <summary>Default medium radius (8px).</summary>
    public static readonly CornerRadius Medium = new(8);

    /// <summary>Default large radius (12px).</summary>
    public static readonly CornerRadius Large = new(12);

    /// <summary>Default extra large radius (16px).</summary>
    public static readonly CornerRadius ExtraLarge = new(16);
}

/// <summary>
/// Type converter for <see cref="CornerRadius"/> to support designer serialization.
/// </summary>
public sealed class CornerRadiusConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
    {
        return sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
    }

    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
    {
        return destinationType == typeof(string) || base.CanConvertTo(context, destinationType);
    }

    public override object? ConvertFrom(ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object value)
    {
        if (value is string s)
        {
            var parts = s.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1 && int.TryParse(parts[0].Trim(), out int uniform))
                return new CornerRadius(uniform);
            if (parts.Length == 4 &&
                int.TryParse(parts[0].Trim(), out int tl) &&
                int.TryParse(parts[1].Trim(), out int tr) &&
                int.TryParse(parts[2].Trim(), out int br) &&
                int.TryParse(parts[3].Trim(), out int bl))
                return new CornerRadius(tl, tr, br, bl);
        }
        return base.ConvertFrom(context, culture, value);
    }

    public override object? ConvertTo(ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object? value, Type destinationType)
    {
        if (destinationType == typeof(string) && value is CornerRadius cr)
        {
            if (cr.IsUniform) return cr.UniformRadius.ToString();
            return $"{cr.TopLeft}, {cr.TopRight}, {cr.BottomRight}, {cr.BottomLeft}";
        }
        return base.ConvertTo(context, culture, value, destinationType);
    }
}