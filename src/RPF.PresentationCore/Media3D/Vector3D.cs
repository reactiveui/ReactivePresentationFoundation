// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from dotnet/wpf v10.0.0, copyright (c) .NET Foundation and Contributors.
// The .NET Foundation licenses those portions under the MIT license.

namespace System.Windows.Media.Media3D;

/// <summary>Represents a three-dimensional displacement with double-precision components.</summary>
/// <param name="x">The X coordinate.</param>
/// <param name="y">The Y coordinate.</param>
/// <param name="z">The Z coordinate.</param>
[Serializable]
[System.Windows.Markup.ValueSerializer(typeof(Converters.Vector3DValueSerializer))]
[System.ComponentModel.TypeConverter(typeof(Vector3DConverter))]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
"Design",
"CA1066",
Justification = "WPF reference metadata implements only IFormattable; adding IEquatable would change the verified public surface.")]
public struct Vector3D(double x, double y, double z) : IFormattable
{
    /// <summary>The factor relating a half angle to the full angle.</summary>
    private const double AngleFactor = 2;

    /// <summary>Gets the Length component or mathematical property.</summary>
    public readonly double Length => Math.Sqrt(LengthSquared);

    /// <summary>Gets the LengthSquared component or mathematical property.</summary>
    public readonly double LengthSquared => (X * X) + (Y * Y) + (Z * Z);

    /// <summary>Gets or sets the X component or mathematical property.</summary>
    public double X
    {
        readonly get;
        set;
    } = x;

    /// <summary>Gets or sets the Y component or mathematical property.</summary>
    public double Y
    {
        readonly get;
        set;
    } = y;

    /// <summary>Gets or sets the Z component or mathematical property.</summary>
    public double Z
    {
        readonly get;
        set;
    } = z;

    /// <summary>Performs the Add operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D Add(Vector3D a, Vector3D b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    /// <summary>Performs the Add operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Point3D Add(Vector3D a, Point3D b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    /// <summary>Performs the AngleBetween operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static double AngleBetween(Vector3D a, Vector3D b)
    {
        a.Normalize();
        b.Normalize();

        var theta = DotProduct(a, b) < 0
            ? Math.PI - (AngleFactor * Math.Asin((-a - b).Length / AngleFactor))
            : AngleFactor * Math.Asin((a - b).Length / AngleFactor);
        return theta * (Media3DNumbers.DegreesPerHalfTurn / Math.PI);
    }

    /// <summary>Performs the CrossProduct operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D CrossProduct(Vector3D a, Vector3D b) => new((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));

    /// <summary>Performs the Divide operation.</summary>
    /// <param name="value">The input value.</param>
    /// <param name="scalar">The scalar value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D Divide(Vector3D value, double scalar) => value * (1.0 / scalar);

    /// <summary>Performs the DotProduct operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static double DotProduct(Vector3D a, Vector3D b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool Equals(Vector3D a, Vector3D b) => a.Equals(b);

    /// <summary>Performs the Multiply operation.</summary>
    /// <param name="value">The input value.</param>
    /// <param name="matrix">The matrix value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D Multiply(Vector3D value, Matrix3D matrix) => matrix.Transform(value);

    /// <summary>Performs the Multiply operation.</summary>
    /// <param name="value">The input value.</param>
    /// <param name="scalar">The scalar value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D Multiply(Vector3D value, double scalar) => new(value.X * scalar, value.Y * scalar, value.Z * scalar);

    /// <summary>Performs the Multiply operation.</summary>
    /// <param name="scalar">The scalar value.</param>
    /// <param name="value">The input value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D Multiply(double scalar, Vector3D value) => Multiply(value, scalar);

    /// <summary>Parses an invariant numeric representation.</summary>
    /// <param name="source">The source value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D Parse(string source)
    {
        var v = Media3DText.Parse(source, Media3DNumbers.SpatialComponentCount, System.Globalization.CultureInfo.InvariantCulture);
        return new(v[0], v[1], v[2]);
    }

    /// <summary>Performs the Subtract operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D Subtract(Vector3D a, Vector3D b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    /// <summary>Performs the Subtract operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Point3D Subtract(Vector3D a, Point3D b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="value">The input value.</param>
    /// <returns>The operation result.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "CA2225",
    Justification = "WPF reference metadata supplies only this conversion operator; a named alternate would change the public surface.")]
    public static explicit operator Point3D(Vector3D value) => new(value.X, value.Y, value.Z);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="value">The input value.</param>
    /// <returns>The operation result.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "CA2225",
    Justification = "WPF reference metadata supplies only this conversion operator; a named alternate would change the public surface.")]
    public static explicit operator Size3D(Vector3D value) => new(Math.Abs(value.X), Math.Abs(value.Y), Math.Abs(value.Z));

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool operator ==(Vector3D a, Vector3D b) => Media3DNumbers.Exact(a.X, b.X) && Media3DNumbers.Exact(a.Y, b.Y) && Media3DNumbers.Exact(a.Z, b.Z);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool operator !=(Vector3D a, Vector3D b) => !Media3DNumbers.Exact(a.X, b.X) || !Media3DNumbers.Exact(a.Y, b.Y) || !Media3DNumbers.Exact(a.Z, b.Z);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="value">The input value.</param>
    /// <param name="matrix">The matrix value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D operator *(Vector3D value, Matrix3D matrix) => Multiply(value, matrix);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="value">The input value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D operator -(Vector3D value) => new(-value.X, -value.Y, -value.Z);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="value">The input value.</param>
    /// <param name="scalar">The scalar value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D operator *(Vector3D value, double scalar) => Multiply(value, scalar);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="scalar">The scalar value.</param>
    /// <param name="value">The input value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D operator *(double scalar, Vector3D value) => Multiply(value, scalar);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="value">The input value.</param>
    /// <param name="scalar">The scalar value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D operator /(Vector3D value, double scalar) => Divide(value, scalar);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D operator +(Vector3D a, Vector3D b) => Add(a, b);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Point3D operator +(Vector3D a, Point3D b) => Add(a, b);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D operator -(Vector3D a, Vector3D b) => Subtract(a, b);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Point3D operator -(Vector3D a, Point3D b) => Subtract(a, b);

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="obj">The obj value.</param>
    /// <returns>The operation result.</returns>
    public override readonly bool Equals(object? obj) => obj is Vector3D other && Equals(other);

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="other">The other value.</param>
    /// <returns>The operation result.</returns>
    public readonly bool Equals(Vector3D other) => Media3DNumbers.EqualValues(X, other.X) && Media3DNumbers.EqualValues(Y, other.Y) && Media3DNumbers.EqualValues(Z, other.Z);

    /// <summary>Performs the GetHashCode operation.</summary>
    /// <returns>The operation result.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "SST1482",
    Justification = "WPF defines mutable value structs with component hashes; preserve hash consistency with exact value equality.")]
    public override readonly int GetHashCode() => X.GetHashCode() ^ Y.GetHashCode() ^ Z.GetHashCode();

    /// <summary>Performs the Negate operation.</summary>
    public void Negate()
    {
        X = -X;
        Y = -Y;
        Z = -Z;
    }

    /// <summary>Normalizes this value using scaled finite arithmetic.</summary>
    public void Normalize()
    {
        var scale = Math.Max(Math.Abs(X), Math.Max(Math.Abs(Y), Math.Abs(Z)));

        X /= scale;
        Y /= scale;
        Z /= scale;

        var length = Math.Sqrt(LengthSquared);

        this /= length;
    }

    /// <summary>Formats this value using the specified numeric culture.</summary>
    /// <returns>The operation result.</returns>
    public override readonly string ToString() => ToString(null);

    /// <summary>Formats this value using the specified numeric culture.</summary>
    /// <param name="provider">The provider value.</param>
    /// <returns>The operation result.</returns>
    public readonly string ToString(IFormatProvider? provider) => ((IFormattable)this).ToString(null, provider);

    /// <summary>Evaluates the ToString mathematical operation.</summary>
    /// <param name="format">The input format.</param>
    /// <param name="formatProvider">The input formatProvider.</param>
    /// <returns>The computed mathematical result.</returns>
    readonly string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => Media3DText.Format(format, formatProvider, X, Y, Z);
}
