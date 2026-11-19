// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Media;

namespace System.Windows;

#nullable disable annotations
/// <summary>Represents mutable coordinates in two-dimensional space.</summary>
/// <param name="x">The horizontal coordinate.</param>
/// <param name="y">The vertical coordinate.</param>
[Serializable]
[TypeConverter(typeof(PointConverter))]
[System.Windows.Markup.ValueSerializer(typeof(System.Windows.Converters.PointValueSerializer))]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1066", Justification = "WPF Point implements IFormattable only.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "Preserve WPF members without added readonly metadata.")]
public struct Point(double x, double y) : IFormattable
{
    /// <summary>The horizontal coordinate.</summary>
    private double _x = x;

    /// <summary>The vertical coordinate.</summary>
    private double _y = y;

    /// <summary>Gets or sets the horizontal coordinate.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "SST1420",
        Justification = "An explicit getter preserves canonical mutable accessor metadata without compiler-generated readonly attributes.")]
    public double X { get => _x; set => _x = value; }

    /// <summary>Gets or sets the vertical coordinate.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "SST1420",
        Justification = "An explicit getter preserves canonical mutable accessor metadata without compiler-generated readonly attributes.")]
    public double Y { get => _y; set => _y = value; }

    /// <summary>Translates a point by a displacement.</summary>
    /// <param name="point">The initial coordinates.</param>
    /// <param name="vector">The displacement.</param>
    /// <returns>The translated coordinates.</returns>
    public static Point Add(Point point, Vector vector) => new(point.X + vector.X, point.Y + vector.Y);

    /// <summary>Compares coordinates, treating corresponding NaN values as equal.</summary>
    /// <param name="point1">The first point.</param>
    /// <param name="point2">The second point.</param>
    /// <returns>Whether both coordinates match.</returns>
    public static bool Equals(Point point1, Point point2) => point1.Equals(point2);

    /// <summary>Transforms a point with an affine matrix.</summary>
    /// <param name="point">The coordinates to transform.</param>
    /// <param name="matrix">The affine transformation.</param>
    /// <returns>The transformed coordinates.</returns>
    public static Point Multiply(Point point, Matrix matrix) => matrix.Transform(point);

    /// <summary>Parses two invariant-culture numeric coordinates.</summary>
    /// <param name="source">The numeric representation.</param>
    /// <returns>The parsed coordinates.</returns>
    public static Point Parse(string source)
    {
        var vector = Vector.Parse(source, CultureInfo.InvariantCulture);
        return new(vector.X, vector.Y);
    }

    /// <summary>Subtracts a displacement from a point.</summary>
    /// <param name="point">The initial coordinates.</param>
    /// <param name="vector">The displacement to subtract.</param>
    /// <returns>The translated coordinates.</returns>
    public static Point Subtract(Point point, Vector vector) => new(point.X - vector.X, point.Y - vector.Y);

    /// <summary>Gets the displacement between two points.</summary>
    /// <param name="point1">The initial point.</param>
    /// <param name="point2">The point to subtract.</param>
    /// <returns>The coordinate difference.</returns>
    public static Vector Subtract(Point point1, Point point2) => new(point1.X - point2.X, point1.Y - point2.Y);

    /// <summary>Translates a point.</summary>
    /// <param name="point">The initial coordinates.</param>
    /// <param name="vector">The displacement.</param>
    /// <returns>The translated coordinates.</returns>
    public static Point operator +(Point point, Vector vector) => Add(point, vector);

    /// <summary>Subtracts a displacement.</summary>
    /// <param name="point">The initial coordinates.</param>
    /// <param name="vector">The displacement.</param>
    /// <returns>The translated coordinates.</returns>
    public static Point operator -(Point point, Vector vector) => Subtract(point, vector);

    /// <summary>Gets the displacement between points.</summary>
    /// <param name="point1">The initial point.</param>
    /// <param name="point2">The point to subtract.</param>
    /// <returns>The coordinate difference.</returns>
    public static Vector operator -(Point point1, Point point2) => Subtract(point1, point2);

    /// <summary>Transforms a point.</summary>
    /// <param name="point">The initial coordinates.</param>
    /// <param name="matrix">The affine transformation.</param>
    /// <returns>The transformed coordinates.</returns>
    public static Point operator *(Point point, Matrix matrix) => Multiply(point, matrix);

    /// <summary>Compares coordinates using IEEE equality.</summary>
    /// <param name="point1">The first point.</param>
    /// <param name="point2">The second point.</param>
    /// <returns>Whether both coordinates compare equal.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1473", Justification = "WPF operator equality uses exact IEEE comparison, including NaN inequality.")]
    public static bool operator ==(Point point1, Point point2) => point1.X == point2.X && point1.Y == point2.Y;

    /// <summary>Compares coordinates using IEEE inequality.</summary>
    /// <param name="point1">The first point.</param>
    /// <param name="point2">The second point.</param>
    /// <returns>Whether either coordinate differs.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1473", Justification = "WPF inequality uses exact IEEE comparison.")]
    public static bool operator !=(Point point1, Point point2) => point1.X != point2.X || point1.Y != point2.Y;

    /// <summary>Converts coordinates to displacement components.</summary>
    /// <param name="point">The coordinates.</param>
    /// <returns>The displacement components.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2225", Justification = "WPF exposes this conversion without another named method.")]
    public static explicit operator Vector(Point point) => new(point.X, point.Y);

    /// <summary>Converts absolute coordinate values to dimensions.</summary>
    /// <param name="point">The coordinates.</param>
    /// <returns>The nonnegative dimensions.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2225", Justification = "WPF exposes this conversion without another named method.")]
    public static explicit operator Size(Point point) => new(Math.Abs(point.X), Math.Abs(point.Y));

    /// <summary>Offsets both coordinates in place.</summary>
    /// <param name="offsetX">The horizontal displacement.</param>
    /// <param name="offsetY">The vertical displacement.</param>
    public void Offset(double offsetX, double offsetY)
    {
        X += offsetX;
        Y += offsetY;
    }

    /// <summary>Compares coordinates, treating corresponding NaN values as equal.</summary>
    /// <param name="value">The other point.</param>
    /// <returns>Whether both coordinates match.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1473", Justification = "WPF Equals uses exact Double.Equals including NaN equality.")]
    public bool Equals(Point value) => X.Equals(value.X) && Y.Equals(value.Y);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The canonical WPF parameter name is o.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "The canonical WPF parameter name is o.")]
    public override bool Equals(object o) => o is Point value && Equals(value);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1482", Justification = "WPF mutable point hashing uses its current coordinates.")]
    public override int GetHashCode() => X.GetHashCode() ^ Y.GetHashCode();

    /// <inheritdoc/>
    public override string ToString() => Format(null, CultureInfo.CurrentCulture);

    /// <summary>Formats coordinates using the supplied numeric culture.</summary>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The formatted coordinates.</returns>
    public string ToString(IFormatProvider provider) => Format(null, provider);

    /// <summary>Preserves coordinate deconstruction supported by earlier RPF releases.</summary>
    /// <param name="X">The horizontal coordinate.</param>
    /// <param name="Y">The vertical coordinate.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1313", Justification = "Retains the parameter names of the existing public RPF record Deconstruct method.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1484", Justification = "Retains the parameter names of the existing public RPF record Deconstruct method.")]
    public readonly void Deconstruct(out double X, out double Y) => (X, Y) = (_x, _y);

    /// <inheritdoc/>
    string IFormattable.ToString(string format, IFormatProvider formatProvider) => Format(format, formatProvider);

    /// <summary>Formats coordinates using a separator distinct from the decimal separator.</summary>
    /// <param name="format">The numeric format.</param>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The formatted coordinates.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1105",
        Justification = "Composite formatting is required to pass both coordinates and the separator through the caller's ICustomFormatter.")]
    private string Format(string format, IFormatProvider provider)
    {
        var separator = NumberFormatInfo.GetInstance(provider).NumberDecimalSeparator.StartsWith(',') ? ';' : ',';
        var pattern = format is null ? "{0}{1}{2}" : $"{{0:{format}}}{{1}}{{2:{format}}}";
        return string.Format(provider, pattern, X, separator, Y);
    }
}
