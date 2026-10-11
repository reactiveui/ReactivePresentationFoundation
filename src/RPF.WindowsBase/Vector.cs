// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows;
#nullable disable annotations

/// <summary>Represents a mutable two-dimensional displacement.</summary>
[Serializable]
[TypeConverter(typeof(VectorConverter))]
[System.Windows.Markup.ValueSerializer(typeof(System.Windows.Converters.VectorValueSerializer))]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1066", Justification = "WPF Vector implements IFormattable only.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "Preserve WPF members without added readonly metadata.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1204", Justification = "Keep internal text helpers together after the public contract.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit storage preserves WPF public accessors without CompilerGenerated metadata.")]
public struct Vector : IFormattable
{
    /// <summary>The number of degrees in a half turn.</summary>
    private const double HalfTurnDegrees = 180;

    /// <summary>The horizontal component.</summary>
    private double _x;

    /// <summary>The vertical component.</summary>
    private double _y;

    /// <summary>Initializes a new instance of the <see cref="Vector"/> struct.</summary>
    /// <param name="x">The horizontal component.</param>
    /// <param name="y">The vertical component.</param>
    public Vector(double x, double y) => (_x, _y) = (x, y);

    /// <summary>Gets or sets the horizontal component.</summary>
    public double X
    {
        get => _x;
        set => _x = value;
    }

    /// <summary>Gets or sets the vertical component.</summary>
    public double Y
    {
        get => _y;
        set => _y = value;
    }

    /// <summary>Gets the vector length.</summary>
    public double Length => Math.Sqrt(LengthSquared);

    /// <summary>Gets the squared vector length.</summary>
    public double LengthSquared => (X * X) + (Y * Y);

    /// <summary>Adds two displacements.</summary>
    /// <param name="vector1">The first displacement.</param>
    /// <param name="vector2">The second displacement.</param>
    /// <returns>The sum.</returns>
    public static Vector Add(Vector vector1, Vector vector2) => new(vector1.X + vector2.X, vector1.Y + vector2.Y);

    /// <summary>Translates a point.</summary>
    /// <param name="vector">The displacement.</param>
    /// <param name="point">The point.</param>
    /// <returns>The translated point.</returns>
    public static Point Add(Vector vector, Point point) => new(point.X + vector.X, point.Y + vector.Y);

    /// <summary>Gets the signed angle from the first vector to the second, in degrees.</summary>
    /// <param name="vector1">The initial vector.</param>
    /// <param name="vector2">The final vector.</param>
    /// <returns>The signed angle.</returns>
    public static double AngleBetween(Vector vector1, Vector vector2) => Math.Atan2(Determinant(vector1, vector2), Multiply(vector1, vector2)) * (HalfTurnDegrees / Math.PI);

    /// <summary>Gets the signed area of the parallelogram spanned by two vectors.</summary>
    /// <param name="vector1">The first vector.</param>
    /// <param name="vector2">The second vector.</param>
    /// <returns>The signed area.</returns>
    public static double CrossProduct(Vector vector1, Vector vector2) => Determinant(vector1, vector2);

    /// <summary>Gets the determinant of two vectors.</summary>
    /// <param name="vector1">The first vector.</param>
    /// <param name="vector2">The second vector.</param>
    /// <returns>The determinant.</returns>
    public static double Determinant(Vector vector1, Vector vector2) => (vector1.X * vector2.Y) - (vector1.Y * vector2.X);

    /// <summary>Divides both components by a scalar.</summary>
    /// <param name="vector">The vector.</param>
    /// <param name="scalar">The divisor.</param>
    /// <returns>The scaled vector.</returns>
    public static Vector Divide(Vector vector, double scalar) => vector * (1.0 / scalar);

    /// <summary>Compares values, treating corresponding NaN components as equal.</summary>
    /// <param name="vector1">The first vector.</param>
    /// <param name="vector2">The second vector.</param>
    /// <returns>Whether the values match.</returns>
    public static bool Equals(Vector vector1, Vector vector2) => vector1.Equals(vector2);

    /// <summary>Scales a vector.</summary>
    /// <param name="vector">The vector.</param>
    /// <param name="scalar">The multiplier.</param>
    /// <returns>The scaled vector.</returns>
    public static Vector Multiply(Vector vector, double scalar) => new(vector.X * scalar, vector.Y * scalar);

    /// <summary>Scales a vector.</summary>
    /// <param name="scalar">The multiplier.</param>
    /// <param name="vector">The vector.</param>
    /// <returns>The scaled vector.</returns>
    public static Vector Multiply(double scalar, Vector vector) => Multiply(vector, scalar);

    /// <summary>Transforms a displacement by the matrix's linear components.</summary>
    /// <param name="vector">The displacement.</param>
    /// <param name="matrix">The transformation matrix.</param>
    /// <returns>The transformed displacement.</returns>
    public static Vector Multiply(Vector vector, System.Windows.Media.Matrix matrix) => matrix.Transform(vector);

    /// <summary>Gets the dot product.</summary>
    /// <param name="vector1">The first vector.</param>
    /// <param name="vector2">The second vector.</param>
    /// <returns>The dot product.</returns>
    public static double Multiply(Vector vector1, Vector vector2) => (vector1.X * vector2.X) + (vector1.Y * vector2.Y);

    /// <summary>Subtracts two displacements.</summary>
    /// <param name="vector1">The initial displacement.</param>
    /// <param name="vector2">The displacement to subtract.</param>
    /// <returns>The difference.</returns>
    public static Vector Subtract(Vector vector1, Vector vector2) => new(vector1.X - vector2.X, vector1.Y - vector2.Y);

    /// <summary>Parses two invariant-culture numeric components.</summary>
    /// <param name="source">The numeric representation.</param>
    /// <returns>The parsed vector.</returns>
    public static Vector Parse(string source) => Parse(source, CultureInfo.InvariantCulture);

    /// <summary>Adds two displacements.</summary>
    /// <param name="vector1">The first displacement.</param>
    /// <param name="vector2">The second displacement.</param>
    /// <returns>The sum.</returns>
    public static Vector operator +(Vector vector1, Vector vector2) => Add(vector1, vector2);

    /// <summary>Translates a point.</summary>
    /// <param name="vector">The displacement.</param>
    /// <param name="point">The point.</param>
    /// <returns>The translated point.</returns>
    public static Point operator +(Vector vector, Point point) => Add(vector, point);

    /// <summary>Subtracts displacements.</summary>
    /// <param name="vector1">The first displacement.</param>
    /// <param name="vector2">The second displacement.</param>
    /// <returns>The difference.</returns>
    public static Vector operator -(Vector vector1, Vector vector2) => Subtract(vector1, vector2);

    /// <summary>Reverses a displacement.</summary>
    /// <param name="vector">The displacement.</param>
    /// <returns>The opposite displacement.</returns>
    public static Vector operator -(Vector vector) => new(-vector.X, -vector.Y);

    /// <summary>Scales a vector.</summary>
    /// <param name="vector">The vector.</param>
    /// <param name="scalar">The multiplier.</param>
    /// <returns>The scaled vector.</returns>
    public static Vector operator *(Vector vector, double scalar) => Multiply(vector, scalar);

    /// <summary>Scales a vector.</summary>
    /// <param name="scalar">The multiplier.</param>
    /// <param name="vector">The vector.</param>
    /// <returns>The scaled vector.</returns>
    public static Vector operator *(double scalar, Vector vector) => Multiply(vector, scalar);

    /// <summary>Transforms a displacement by the matrix's linear components.</summary>
    /// <param name="vector">The displacement.</param>
    /// <param name="matrix">The transformation matrix.</param>
    /// <returns>The transformed displacement.</returns>
    public static Vector operator *(Vector vector, System.Windows.Media.Matrix matrix) => Multiply(vector, matrix);

    /// <summary>Gets the dot product.</summary>
    /// <param name="vector1">The first vector.</param>
    /// <param name="vector2">The second vector.</param>
    /// <returns>The dot product.</returns>
    public static double operator *(Vector vector1, Vector vector2) => Multiply(vector1, vector2);

    /// <summary>Divides a vector by a scalar.</summary>
    /// <param name="vector">The vector.</param>
    /// <param name="scalar">The divisor.</param>
    /// <returns>The scaled vector.</returns>
    public static Vector operator /(Vector vector, double scalar) => Divide(vector, scalar);

    /// <summary>Compares components using IEEE equality.</summary>
    /// <param name="vector1">The first vector.</param>
    /// <param name="vector2">The second vector.</param>
    /// <returns>Whether both components match.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1473", Justification = "WPF operator equality requires exact IEEE comparison, including NaN inequality.")]
    public static bool operator ==(Vector vector1, Vector vector2) => vector1.X == vector2.X && vector1.Y == vector2.Y;

    /// <summary>Compares components using IEEE inequality.</summary>
    /// <param name="vector1">The first vector.</param>
    /// <param name="vector2">The second vector.</param>
    /// <returns>Whether either component differs.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1473", Justification = "WPF inequality uses exact IEEE comparison.")]
    public static bool operator !=(Vector vector1, Vector vector2) => vector1.X != vector2.X || vector1.Y != vector2.Y;

    /// <summary>Converts the components to point coordinates.</summary>
    /// <param name="vector">The vector.</param>
    /// <returns>The point.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2225", Justification = "WPF exposes this conversion without an additional named method.")]
    public static explicit operator Point(Vector vector) => new(vector.X, vector.Y);

    /// <summary>Converts absolute component values to dimensions.</summary>
    /// <param name="vector">The vector.</param>
    /// <returns>The size.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2225", Justification = "WPF exposes this conversion without an additional named method.")]
    public static explicit operator Size(Vector vector) => new(Math.Abs(vector.X), Math.Abs(vector.Y));

    /// <summary>Negates this displacement in place.</summary>
    public void Negate() => (X, Y) = (-X, -Y);

    /// <summary>Normalizes this displacement in place using WPF reciprocal scaling semantics.</summary>
    public void Normalize()
    {
        var scale = Math.Max(Math.Abs(X), Math.Abs(Y));
        this /= scale;
        this /= Length;
    }

    /// <summary>Compares values, treating corresponding NaN components as equal.</summary>
    /// <param name="value">The other vector.</param>
    /// <returns>Whether the values match.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1473", Justification = "WPF Equals requires exact Double.Equals including NaN equality.")]
    public bool Equals(Vector value) => X.Equals(value.X) && Y.Equals(value.Y);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "WPF reference parameter name is o.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "WPF reference parameter name is o.")]
    public override bool Equals(object o) => o is Vector value && Equals(value);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1482", Justification = "WPF mutable vector hashing uses its current components.")]
    public override int GetHashCode() => X.GetHashCode() ^ Y.GetHashCode();

    /// <inheritdoc/>
    public override string ToString() => Format(null, CultureInfo.CurrentCulture);

    /// <summary>Formats the components with the supplied culture.</summary>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The numeric representation.</returns>
    public string ToString(IFormatProvider provider) => Format(null, provider);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "The WPF reference names the explicit IFormattable parameter provider.")]
    string IFormattable.ToString(string format, IFormatProvider provider) => Format(format, provider);

    /// <summary>Parses numeric components with a specified culture for type conversion.</summary>
    /// <param name="source">The numeric representation.</param>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The parsed vector.</returns>
    internal static Vector Parse(string source, IFormatProvider provider)
    {
        var separator = GetSeparator(provider);
        var index = 0;
        var first = double.Parse(ReadToken(source, ref index, separator), NumberStyles.Float | NumberStyles.AllowThousands, provider);
        var second = double.Parse(ReadToken(source, ref index, separator), NumberStyles.Float | NumberStyles.AllowThousands, provider);
        RequireEnd(source, index);
        return new(first, second);
    }

    /// <summary>Reads a required token and validates the separators that follow it.</summary>
    /// <param name="source">The complete input.</param>
    /// <param name="position">The token position.</param>
    /// <param name="separator">The numeric separator.</param>
    /// <returns>The token to parse.</returns>
    internal static ReadOnlySpan<char> ReadToken(string source, ref int position, char separator)
    {
        var text = source.AsSpan();
        SkipWhitespace(text, ref position);
        if (position >= text.Length)
        {
            throw new InvalidOperationException($"Premature string termination encountered while parsing '{source}'.");
        }

        var start = position;
        while (position < text.Length && text[position] != separator && !char.IsWhiteSpace(text[position]))
        {
            position++;
        }

        var end = position;
        SkipSeparators(source, text, ref position, separator);
        if (end == start)
        {
            throw new InvalidOperationException($"Empty token encountered at position {position} while parsing '{source}'.");
        }

        return text[start..end];
    }

    /// <summary>Requires that every token in the input has been consumed.</summary>
    /// <param name="source">The complete input.</param>
    /// <param name="position">The next token position.</param>
    internal static void RequireEnd(string source, int position)
    {
        if (position == source.AsSpan().Length)
        {
            return;
        }

        throw new InvalidOperationException($"Extra data encountered at position {position} while parsing '{source}'.");
    }

    /// <summary>Skips whitespace and a single separator after a token.</summary>
    /// <param name="source">The complete input for diagnostic messages.</param>
    /// <param name="text">The complete input span.</param>
    /// <param name="position">The next token position.</param>
    /// <param name="separator">The numeric separator.</param>
    private static void SkipSeparators(string source, ReadOnlySpan<char> text, ref int position, char separator)
    {
        var separatorCount = 0;
        while (position < text.Length)
        {
            if (text[position] == separator)
            {
                position++;
                separatorCount++;
                if (separatorCount > 1)
                {
                    throw new InvalidOperationException($"Empty token encountered at position {position} while parsing '{source}'.");
                }
            }
            else if (char.IsWhiteSpace(text[position]))
            {
                position++;
            }
            else
            {
                break;
            }
        }

        if (separatorCount == 0 || position < text.Length)
        {
            return;
        }

        throw new InvalidOperationException($"Empty token encountered at position {position} while parsing '{source}'.");
    }

    /// <summary>Skips whitespace between numeric components.</summary>
    /// <param name="text">The complete input.</param>
    /// <param name="position">The token position.</param>
    private static void SkipWhitespace(ReadOnlySpan<char> text, ref int position)
    {
        while (position < text.Length && char.IsWhiteSpace(text[position]))
        {
            position++;
        }
    }

    /// <summary>Formats numeric components using an unambiguous separator.</summary>
    /// <param name="format">The numeric format.</param>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The numeric representation.</returns>
    private string Format(string format, IFormatProvider provider) =>
        string.Format(provider, string.Concat("{0:", format, "}{1}{2:", format, "}"), X, GetSeparator(provider), Y);

    /// <summary>Selects a separator distinct from the decimal separator.</summary>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The list separator.</returns>
    private static char GetSeparator(IFormatProvider provider) => NumberFormatInfo.GetInstance(provider).NumberDecimalSeparator.StartsWith(',') ? ';' : ',';
}
