// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Represents inclusive three-dimensional axis-aligned bounds or empty bounds.</summary>
[System.Windows.Markup.ValueSerializer(typeof(Converters.Rect3DValueSerializer))]
[System.ComponentModel.TypeConverter(typeof(Rect3DConverter))]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
"Design",
"CA1066",
Justification = "WPF reference metadata implements only IFormattable; adding IEquatable would change the verified public surface.")]
public struct Rect3D : IFormattable
{
    /// <summary>Stores the x mathematical component or constant.</summary>
    private double _x;

    /// <summary>Stores the y mathematical component or constant.</summary>
    private double _y;

    /// <summary>Stores the z mathematical component or constant.</summary>
    private double _z;

    /// <summary>Stores the sizeX mathematical component or constant.</summary>
    private double _sizeX;

    /// <summary>Stores the sizeY mathematical component or constant.</summary>
    private double _sizeY;

    /// <summary>Stores the sizeZ mathematical component or constant.</summary>
    private double _sizeZ;

    /// <summary>Initializes a new instance of the Rect3D structure.</summary>
    /// <param name="x">The x value.</param>
    /// <param name="y">The y value.</param>
    /// <param name="z">The z value.</param>
    /// <param name="sizeX">The sizeX value.</param>
    /// <param name="sizeY">The sizeY value.</param>
    /// <param name="sizeZ">The sizeZ value.</param>
    public Rect3D(double x, double y, double z, double sizeX, double sizeY, double sizeZ)
    {
        Size3D.Validate(sizeX);
        Size3D.Validate(sizeY);
        Size3D.Validate(sizeZ);

        _x = x;
        _y = y;
        _z = z;
        _sizeX = sizeX;
        _sizeY = sizeY;
        _sizeZ = sizeZ;
    }

    /// <summary>Initializes a new instance of the Rect3D structure.</summary>
    /// <param name="location">The location value.</param>
    /// <param name="size">The size value.</param>
    public Rect3D(Point3D location, Size3D size)
    {
        if (size.IsEmpty)
        {
            this = Empty;
            return;
        }

        _x = location.X;
        _y = location.Y;
        _z = location.Z;

        _sizeX = size.X;
        _sizeY = size.Y;
        _sizeZ = size.Z;
    }

    /// <summary>Gets the Empty component or mathematical property.</summary>
    public static Rect3D Empty => new()
    {
        _x = double.PositiveInfinity, _y = double.PositiveInfinity, _z = double.PositiveInfinity,
        _sizeX = double.NegativeInfinity, _sizeY = double.NegativeInfinity, _sizeZ = double.NegativeInfinity
    }
    ;

    /// <summary>Gets the IsEmpty component or mathematical property.</summary>
    public readonly bool IsEmpty => _sizeX < 0;

    /// <summary>Gets or sets the Location component or mathematical property.</summary>
    public Point3D Location
    {
        readonly get => new(X, Y, Z);
        set
        {
            CheckMutable();
            _x = value.X;
            _y = value.Y;
            _z = value.Z;
        }
    }

    /// <summary>Gets or sets the Size component or mathematical property.</summary>
    public Size3D Size
    {
        readonly get => IsEmpty ? Size3D.Empty : new(SizeX, SizeY, SizeZ);

        set
        {
            if (value.IsEmpty)
            {
                this = Empty;
                return;
            }

            CheckMutable();
            _sizeX = value.X;
            _sizeY = value.Y;
            _sizeZ = value.Z;
        }
    }

    /// <summary>Gets or sets the SizeX component or mathematical property.</summary>
    public double SizeX
    {
        readonly get => _sizeX;
        set
        {
            CheckMutable();
            Size3D.Validate(value);
            _sizeX = value;
        }
    }

    /// <summary>Gets or sets the SizeY component or mathematical property.</summary>
    public double SizeY
    {
        readonly get => _sizeY;
        set
        {
            CheckMutable();
            Size3D.Validate(value);
            _sizeY = value;
        }
    }

    /// <summary>Gets or sets the SizeZ component or mathematical property.</summary>
    public double SizeZ
    {
        readonly get => _sizeZ;
        set
        {
            CheckMutable();
            Size3D.Validate(value);
            _sizeZ = value;
        }
    }

    /// <summary>Gets or sets the X component or mathematical property.</summary>
    public double X
    {
        readonly get => _x;
        set
        {
            CheckMutable();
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
            _z = value;
        }
    }

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool Equals(Rect3D a, Rect3D b) => a.Equals(b);

    /// <summary>Computes the intersection of three-dimensional bounds.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Rect3D Intersect(Rect3D a, Rect3D b)
    {
        a.Intersect(b);
        return a;
    }

    /// <summary>Performs the Offset operation.</summary>
    /// <param name="rect">The rect value.</param>
    /// <param name="x">The x value.</param>
    /// <param name="y">The y value.</param>
    /// <param name="z">The z value.</param>
    /// <returns>The operation result.</returns>
    public static Rect3D Offset(Rect3D rect, double x, double y, double z)
    {
        rect.Offset(x, y, z);
        return rect;
    }

    /// <summary>Performs the Offset operation.</summary>
    /// <param name="rect">The rect value.</param>
    /// <param name="offset">The offset value.</param>
    /// <returns>The operation result.</returns>
    public static Rect3D Offset(Rect3D rect, Vector3D offset)
    {
        rect.Offset(offset);
        return rect;
    }

    /// <summary>Parses an invariant numeric representation.</summary>
    /// <param name="source">The source value.</param>
    /// <returns>The operation result.</returns>
    public static Rect3D Parse(string source)
    {
        if (Media3DText.IsKeyword(source, "Empty"))
        {
            return Empty;
        }

        var v = Media3DText.Parse(source, Media3DNumbers.BoundsComponentCount, System.Globalization.CultureInfo.InvariantCulture);
        return new(v[0], v[1], v[2], v[3], v[4], v[5]);
    }

    /// <summary>Computes the union of three-dimensional bounds.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Rect3D Union(Rect3D a, Rect3D b)
    {
        a.Union(b);
        return a;
    }

    /// <summary>Computes the union of three-dimensional bounds.</summary>
    /// <param name="rect">The rect value.</param>
    /// <param name="point">The point value.</param>
    /// <returns>The operation result.</returns>
    public static Rect3D Union(Rect3D rect, Point3D point)
    {
        rect.Union(point);
        return rect;
    }

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool operator ==(Rect3D a, Rect3D b) => Media3DNumbers.Exact(a.X, b.X)
    && Media3DNumbers.Exact(a.Y, b.Y)
    && Media3DNumbers.Exact(a.Z, b.Z)
    && Media3DNumbers.Exact(a.SizeX, b.SizeX)
    && Media3DNumbers.Exact(a.SizeY, b.SizeY)
    && Media3DNumbers.Exact(a.SizeZ, b.SizeZ);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool operator !=(Rect3D a, Rect3D b) => !Media3DNumbers.Exact(a.X, b.X)
    || !Media3DNumbers.Exact(a.Y, b.Y)
    || !Media3DNumbers.Exact(a.Z, b.Z)
    || !Media3DNumbers.Exact(a.SizeX, b.SizeX)
    || !Media3DNumbers.Exact(a.SizeY, b.SizeY)
    || !Media3DNumbers.Exact(a.SizeZ, b.SizeZ);

    /// <summary>Tests inclusive membership in these bounds.</summary>
    /// <param name="x">The x value.</param>
    /// <param name="y">The y value.</param>
    /// <param name="z">The z value.</param>
    /// <returns>The operation result.</returns>
    public readonly bool Contains(double x, double y, double z) => !IsEmpty
        && x >= X && x <= X + SizeX
        && y >= Y && y <= Y + SizeY
        && z >= Z && z <= Z + SizeZ;

    /// <summary>Tests inclusive membership in these bounds.</summary>
    /// <param name="point">The point value.</param>
    /// <returns>The operation result.</returns>
    public readonly bool Contains(Point3D point) => Contains(point.X, point.Y, point.Z);

    /// <summary>Tests inclusive membership in these bounds.</summary>
    /// <param name="rect">The rect value.</param>
    /// <returns>The operation result.</returns>
    public readonly bool Contains(Rect3D rect) => !IsEmpty
    && !rect.IsEmpty
    && rect.X >= X
    && rect.Y >= Y
    && rect.Z >= Z
    && rect.X + rect.SizeX <= X + SizeX
    && rect.Y + rect.SizeY <= Y + SizeY
    && rect.Z + rect.SizeZ <= Z + SizeZ;

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="obj">The obj value.</param>
    /// <returns>The operation result.</returns>
    public override readonly bool Equals(object? obj) => obj is Rect3D other && Equals(other);

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="other">The other value.</param>
    /// <returns>The operation result.</returns>
    public readonly bool Equals(Rect3D other) => (IsEmpty
    && other.IsEmpty)
    || (Media3DNumbers.EqualValues(X, other.X)
    && Media3DNumbers.EqualValues(Y, other.Y)
    && Media3DNumbers.EqualValues(Z, other.Z)
    && Media3DNumbers.EqualValues(SizeX, other.SizeX)
    && Media3DNumbers.EqualValues(SizeY, other.SizeY)
    && Media3DNumbers.EqualValues(SizeZ, other.SizeZ));

    /// <summary>Performs the GetHashCode operation.</summary>
    /// <returns>The operation result.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "SST1482",
    Justification = "WPF defines mutable value structs with component hashes; preserve hash consistency with exact value equality.")]
    public override readonly int GetHashCode() => IsEmpty ? 0 : X.GetHashCode() ^ Y.GetHashCode() ^ Z.GetHashCode() ^ SizeX.GetHashCode() ^ SizeY.GetHashCode() ^ SizeZ.GetHashCode();

    /// <summary>Computes the intersection of three-dimensional bounds.</summary>
    /// <param name="rect">The rect value.</param>
    public void Intersect(Rect3D rect)
    {
        if (!IntersectsWith(rect))
        {
            this = Empty;
            return;
        }

        var x = Math.Max(X, rect.X);
        var y = Math.Max(Y, rect.Y);
        var z = Math.Max(Z, rect.Z);

        var ex = Math.Min(X + SizeX, rect.X + rect.SizeX);
        var ey = Math.Min(Y + SizeY, rect.Y + rect.SizeY);
        var ez = Math.Min(Z + SizeZ, rect.Z + rect.SizeZ);

        this = new(x, y, z, Math.Max(0, ex - x), Math.Max(0, ey - y), Math.Max(0, ez - z));
    }

    /// <summary>Performs the IntersectsWith operation.</summary>
    /// <param name="rect">The rect value.</param>
    /// <returns>The operation result.</returns>
    public readonly bool IntersectsWith(Rect3D rect) => !IsEmpty
    && !rect.IsEmpty
    && rect.X <= X + SizeX
    && rect.X + rect.SizeX >= X
    && rect.Y <= Y + SizeY
    && rect.Y + rect.SizeY >= Y
    && rect.Z <= Z + SizeZ
    && rect.Z + rect.SizeZ >= Z;

    /// <summary>Performs the Offset operation.</summary>
    /// <param name="x">The x value.</param>
    /// <param name="y">The y value.</param>
    /// <param name="z">The z value.</param>
    public void Offset(double x, double y, double z)
    {
        CheckMutable();
        _x += x;
        _y += y;
        _z += z;
    }

    /// <summary>Performs the Offset operation.</summary>
    /// <param name="offset">The offset value.</param>
    public void Offset(Vector3D offset) => Offset(offset.X, offset.Y, offset.Z);

    /// <summary>Formats this value using the specified numeric culture.</summary>
    /// <returns>The operation result.</returns>
    public override readonly string ToString() => ToString(null);

    /// <summary>Formats this value using the specified numeric culture.</summary>
    /// <param name="provider">The provider value.</param>
    /// <returns>The operation result.</returns>
    public readonly string ToString(IFormatProvider? provider) => ((IFormattable)this).ToString(null, provider);

    /// <summary>Computes the union of three-dimensional bounds.</summary>
    /// <param name="rect">The rect value.</param>
    public void Union(Rect3D rect)
    {
        if (rect.IsEmpty)
        {
            return;
        }

        if (IsEmpty)
        {
            this = rect;
            return;
        }

        var x = Math.Min(X, rect.X);
        var y = Math.Min(Y, rect.Y);
        var z = Math.Min(Z, rect.Z);

        var ex = Math.Max(X + SizeX, rect.X + rect.SizeX);
        var ey = Math.Max(Y + SizeY, rect.Y + rect.SizeY);
        var ez = Math.Max(Z + SizeZ, rect.Z + rect.SizeZ);

        this = new(
        x,
        y,
        z,
        ex - x,
        ey - y,
        ez - z);
    }

    /// <summary>Computes the union of three-dimensional bounds.</summary>
    /// <param name="point">The point value.</param>
    public void Union(Point3D point) => Union(BoundsFromPoints(point, point));

    /// <summary>Creates bounds using the rounded endpoints of two points.</summary>
    /// <param name="first">The first point.</param>
    /// <param name="second">The second point.</param>
    /// <returns>The enclosing bounds.</returns>
    private static Rect3D BoundsFromPoints(Point3D first, Point3D second)
    {
        var x = Math.Min(first.X, second.X);
        var y = Math.Min(first.Y, second.Y);
        var z = Math.Min(first.Z, second.Z);
        return new(x, y, z, Math.Max(first.X, second.X) - x, Math.Max(first.Y, second.Y) - y, Math.Max(first.Z, second.Z) - z);
    }

    /// <summary>Rejects component mutation on an empty value.</summary>
    private readonly void CheckMutable()
    {
        if (!IsEmpty)
        {
            return;
        }

        throw new InvalidOperationException("An empty Rect3D cannot be modified.");
    }

    /// <summary>Evaluates the ToString mathematical operation.</summary>
    /// <param name="format">The input format.</param>
    /// <param name="formatProvider">The input formatProvider.</param>
    /// <returns>The computed mathematical result.</returns>
    readonly string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => IsEmpty ? "Empty" : Media3DText.Format(format, formatProvider, X, Y, Z, SizeX, SizeY, SizeZ);
}
