// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Represents a point with double-precision X, Y and Z coordinates.</summary>
/// <param name="x">The X coordinate.</param>
/// <param name="y">The Y coordinate.</param>
/// <param name="z">The Z coordinate.</param>
[Serializable]
[System.Windows.Markup.ValueSerializer(typeof(Converters.Point3DValueSerializer))]
[System.ComponentModel.TypeConverter(typeof(Point3DConverter))]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
"Design",
"CA1066",
Justification = "WPF reference metadata implements only IFormattable; adding IEquatable would change the verified public surface.")]
public struct Point3D(double x, double y, double z) : IFormattable
{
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
    /// <param name="point">The point value.</param>
    /// <param name="vector">The vector value.</param>
    /// <returns>The operation result.</returns>
    public static Point3D Add(Point3D point, Vector3D vector) => new(point.X + vector.X, point.Y + vector.Y, point.Z + vector.Z);

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool Equals(Point3D a, Point3D b) => a.Equals(b);

    /// <summary>Performs the Multiply operation.</summary>
    /// <param name="value">The input value.</param>
    /// <param name="matrix">The matrix value.</param>
    /// <returns>The operation result.</returns>
    public static Point3D Multiply(Point3D value, Matrix3D matrix) => matrix.Transform(value);

    /// <summary>Parses an invariant numeric representation.</summary>
    /// <param name="source">The source value.</param>
    /// <returns>The operation result.</returns>
    public static Point3D Parse(string source)
    {
        var v = Media3DText.Parse(source, Media3DNumbers.SpatialComponentCount, System.Globalization.CultureInfo.InvariantCulture);
        return new(v[0], v[1], v[2]);
    }

    /// <summary>Performs the Subtract operation.</summary>
    /// <param name="point">The point value.</param>
    /// <param name="vector">The vector value.</param>
    /// <returns>The operation result.</returns>
    public static Point3D Subtract(Point3D point, Vector3D vector) => new(point.X - vector.X, point.Y - vector.Y, point.Z - vector.Z);

    /// <summary>Performs the Subtract operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D Subtract(Point3D a, Point3D b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="value">The input value.</param>
    /// <returns>The operation result.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "CA2225",
    Justification = "WPF reference metadata supplies only this conversion operator; a named alternate would change the public surface.")]
    public static explicit operator Vector3D(Point3D value) => new(value.X, value.Y, value.Z);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="value">The input value.</param>
    /// <returns>The operation result.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "CA2225",
    Justification = "WPF reference metadata supplies only this conversion operator; a named alternate would change the public surface.")]
    public static explicit operator Point4D(Point3D value) => new(value.X, value.Y, value.Z, 1);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool operator ==(Point3D a, Point3D b) => Media3DNumbers.Exact(a.X, b.X) && Media3DNumbers.Exact(a.Y, b.Y) && Media3DNumbers.Exact(a.Z, b.Z);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool operator !=(Point3D a, Point3D b) => !Media3DNumbers.Exact(a.X, b.X) || !Media3DNumbers.Exact(a.Y, b.Y) || !Media3DNumbers.Exact(a.Z, b.Z);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="value">The input value.</param>
    /// <param name="matrix">The matrix value.</param>
    /// <returns>The operation result.</returns>
    public static Point3D operator *(Point3D value, Matrix3D matrix) => Multiply(value, matrix);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="point">The point value.</param>
    /// <param name="vector">The vector value.</param>
    /// <returns>The operation result.</returns>
    public static Point3D operator +(Point3D point, Vector3D vector) => Add(point, vector);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="point">The point value.</param>
    /// <param name="vector">The vector value.</param>
    /// <returns>The operation result.</returns>
    public static Point3D operator -(Point3D point, Vector3D vector) => Subtract(point, vector);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Vector3D operator -(Point3D a, Point3D b) => Subtract(a, b);

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="obj">The obj value.</param>
    /// <returns>The operation result.</returns>
    public override readonly bool Equals(object? obj) => obj is Point3D other && Equals(other);

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="other">The other value.</param>
    /// <returns>The operation result.</returns>
    public readonly bool Equals(Point3D other) => Media3DNumbers.EqualValues(X, other.X) && Media3DNumbers.EqualValues(Y, other.Y) && Media3DNumbers.EqualValues(Z, other.Z);

    /// <summary>Performs the GetHashCode operation.</summary>
    /// <returns>The operation result.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "SST1482",
    Justification = "WPF defines mutable value structs with component hashes; preserve hash consistency with exact value equality.")]
    public override readonly int GetHashCode() => X.GetHashCode() ^ Y.GetHashCode() ^ Z.GetHashCode();

    /// <summary>Performs the Offset operation.</summary>
    /// <param name="x">The x value.</param>
    /// <param name="y">The y value.</param>
    /// <param name="z">The z value.</param>
    public void Offset(double x, double y, double z)
    {
        X += x;
        Y += y;
        Z += z;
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
