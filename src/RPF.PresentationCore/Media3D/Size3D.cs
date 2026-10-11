// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Represents nonnegative three-dimensional extents or the empty size.</summary>
[Serializable]
[System.Windows.Markup.ValueSerializer(typeof(Converters.Size3DValueSerializer))]
[System.ComponentModel.TypeConverter(typeof(Size3DConverter))]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
"Design",
"CA1066",
Justification = "WPF reference metadata implements only IFormattable; adding IEquatable would change the verified public surface.")]
public struct Size3D : IFormattable
{
    /// <summary>Stores the x mathematical component or constant.</summary>
    private double _x;

    /// <summary>Stores the y mathematical component or constant.</summary>
    private double _y;

    /// <summary>Stores the z mathematical component or constant.</summary>
    private double _z;

    /// <summary>Initializes a new instance of the Size3D structure.</summary>
    /// <param name="x">The x value.</param>
    /// <param name="y">The y value.</param>
    /// <param name="z">The z value.</param>
    public Size3D(double x, double y, double z)
    {
        Validate(x);
        Validate(y);
        Validate(z);

        _x = x;
        _y = y;
        _z = z;
    }

    /// <summary>Gets the Empty component or mathematical property.</summary>
    public static Size3D Empty => new()
    {
        _x = double.NegativeInfinity, _y = double.NegativeInfinity, _z = double.NegativeInfinity
    }
    ;

    /// <summary>Gets the IsEmpty component or mathematical property.</summary>
    public readonly bool IsEmpty => _x < 0;

    /// <summary>Gets or sets the X component or mathematical property.</summary>
    public double X
    {
        readonly get => _x;
        set
        {
            CheckMutable();
            Validate(value);
            _x = value;
        }
    }

    /// <summary>Gets or sets the Y component or mathematical property.</summary>
    public double Y
    {
        readonly get => _y;
        set
        {
            CheckMutable();
            Validate(value);
            _y = value;
        }
    }

    /// <summary>Gets or sets the Z component or mathematical property.</summary>
    public double Z
    {
        readonly get => _z;
        set
        {
            CheckMutable();
            Validate(value);
            _z = value;
        }
    }

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool Equals(Size3D a, Size3D b) => a.Equals(b);

    /// <summary>Parses an invariant numeric representation.</summary>
    /// <param name="source">The source value.</param>
    /// <returns>The operation result.</returns>
    public static Size3D Parse(string source)
    {
        if (Media3DText.IsKeyword(source, "Empty"))
        {
            return Empty;
        }

        var values = Media3DText.Parse(source, Media3DNumbers.SpatialComponentCount, System.Globalization.CultureInfo.InvariantCulture);
        return new(values[0], values[1], values[2]);
    }

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="value">The input value.</param>
    /// <returns>The operation result.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "CA2225",
    Justification = "WPF reference metadata supplies only this conversion operator; a named alternate would change the public surface.")]
    public static explicit operator Point3D(Size3D value) => new(value.X, value.Y, value.Z);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="value">The input value.</param>
    /// <returns>The operation result.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "CA2225",
    Justification = "WPF reference metadata supplies only this conversion operator; a named alternate would change the public surface.")]
    public static explicit operator Vector3D(Size3D value) => new(value.X, value.Y, value.Z);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool operator ==(Size3D a, Size3D b) => Media3DNumbers.Exact(a.X, b.X) && Media3DNumbers.Exact(a.Y, b.Y) && Media3DNumbers.Exact(a.Z, b.Z);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool operator !=(Size3D a, Size3D b) => !Media3DNumbers.Exact(a.X, b.X) || !Media3DNumbers.Exact(a.Y, b.Y) || !Media3DNumbers.Exact(a.Z, b.Z);

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="obj">The obj value.</param>
    /// <returns>The operation result.</returns>
    public override readonly bool Equals(object? obj) => obj is Size3D other && Equals(other);

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="other">The other value.</param>
    /// <returns>The operation result.</returns>
    public readonly bool Equals(Size3D other) => (IsEmpty
    && other.IsEmpty)
    || (Media3DNumbers.EqualValues(X, other.X)
    && Media3DNumbers.EqualValues(Y, other.Y)
    && Media3DNumbers.EqualValues(Z, other.Z));

    /// <summary>Performs the GetHashCode operation.</summary>
    /// <returns>The operation result.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "SST1482",
    Justification = "WPF defines mutable value structs with component hashes; preserve hash consistency with exact value equality.")]
    public override readonly int GetHashCode() => IsEmpty ? 0 : X.GetHashCode() ^ Y.GetHashCode() ^ Z.GetHashCode();

    /// <summary>Formats this value using the specified numeric culture.</summary>
    /// <returns>The operation result.</returns>
    public override readonly string ToString() => ToString(null);

    /// <summary>Formats this value using the specified numeric culture.</summary>
    /// <param name="provider">The provider value.</param>
    /// <returns>The operation result.</returns>
    public readonly string ToString(IFormatProvider? provider) => ((IFormattable)this).ToString(null, provider);

    /// <summary>Rejects negative mathematical extents.</summary>
    /// <param name="value">The input value.</param>
    internal static void Validate(double value)
    {
        if (double.IsNaN(value) || (value >= 0))
        {
            return;
        }

        throw new ArgumentException("A size cannot be negative.");
    }

    /// <summary>Rejects component mutation on an empty value.</summary>
    private readonly void CheckMutable()
    {
        if (!IsEmpty)
        {
            return;
        }

        throw new InvalidOperationException("An empty Size3D cannot be modified.");
    }

    /// <summary>Evaluates the ToString mathematical operation.</summary>
    /// <param name="format">The input format.</param>
    /// <param name="formatProvider">The input formatProvider.</param>
    /// <returns>The computed mathematical result.</returns>
    readonly string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => IsEmpty ? "Empty" : Media3DText.Format(format, formatProvider, X, Y, Z);
}
