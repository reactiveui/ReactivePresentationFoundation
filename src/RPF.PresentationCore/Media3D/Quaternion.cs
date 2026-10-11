// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from dotnet/wpf v10.0.0, copyright (c) .NET Foundation and Contributors.
// The .NET Foundation licenses those portions under the MIT license.

namespace System.Windows.Media.Media3D;

/// <summary>Represents quaternion components and axis-angle rotations in degrees.</summary>
[Serializable]
[System.Windows.Markup.ValueSerializer(typeof(Converters.QuaternionValueSerializer))]
[System.ComponentModel.TypeConverter(typeof(QuaternionConverter))]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
"Design",
"CA1066",
Justification = "WPF reference metadata implements only IFormattable; adding IEquatable would change the verified public surface.")]
public struct Quaternion : IFormattable
{
    /// <summary>Stores the NormalizationTolerance mathematical component or constant.</summary>
    private const double NormalizationTolerance = 2.2204460492503131e-15;

    /// <summary>Stores the SlerpLinearThreshold mathematical component or constant.</summary>
    private const double SlerpLinearThreshold = 1 - 1e-6;

    /// <summary>The WPF threshold for the fixed perpendicular fallback.</summary>
    private const double SlerpOppositeThreshold = 1e-10 - 1;

    /// <summary>The scalar component of two distinguished identities added together.</summary>
    private const double IdentitySum = 2;

    /// <summary>Stores the x mathematical component or constant.</summary>
    private double _x;

    /// <summary>Stores the y mathematical component or constant.</summary>
    private double _y;

    /// <summary>Stores the z mathematical component or constant.</summary>
    private double _z;

    /// <summary>Stores the w mathematical component or constant.</summary>
    private double _w;

    /// <summary>Indicates whether default identity storage has been materialized.</summary>
    private bool _explicit;

    /// <summary>Initializes a new instance of the Quaternion structure.</summary>
    /// <param name="x">The x value.</param>
    /// <param name="y">The y value.</param>
    /// <param name="z">The z value.</param>
    /// <param name="w">The w value.</param>
    public Quaternion(double x, double y, double z, double w)
    {
        _x = x;
        _y = y;
        _z = z;
        _w = w;
        _explicit = true;
    }

    /// <summary>Initializes a new instance of the Quaternion structure.</summary>
    /// <param name="axisOfRotation">The axisOfRotation value.</param>
    /// <param name="angleInDegrees">The angleInDegrees value.</param>
    public Quaternion(Vector3D axisOfRotation, double angleInDegrees)
    {
        var angleInRadians = (angleInDegrees % Media3DNumbers.DegreesPerTurn) * (Math.PI / Media3DNumbers.DegreesPerHalfTurn);
        var length = axisOfRotation.Length;
        if (length == 0)
        {
            throw new InvalidOperationException("A rotation axis cannot be zero.");
        }

        var halfAngle = angleInRadians / Media3DNumbers.DoubleAngleFactor;
        var vector = (axisOfRotation / length) * Math.Sin(halfAngle);
        _x = vector.X;
        _y = vector.Y;
        _z = vector.Z;
        _w = Math.Cos(halfAngle);
        _explicit = true;
    }

    /// <summary>Gets the Identity component or mathematical property.</summary>
    public static Quaternion Identity => default;

    /// <summary>Gets the Angle component or mathematical property.</summary>
    public readonly double Angle
    {
        get
        {
            if (!_explicit)
            {
                return 0;
            }

            var sine = Math.Sqrt((_x * _x) + (_y * _y) + (_z * _z));
            var cosine = _w;
            if (!(sine <= double.MaxValue))
            {
                var scale = Math.Max(Math.Abs(_x), Math.Max(Math.Abs(_y), Math.Abs(_z)));
                var x = _x / scale;
                var y = _y / scale;
                var z = _z / scale;
                sine = Math.Sqrt((x * x) + (y * y) + (z * z));
                cosine = _w / scale;
            }

            return Math.Atan2(sine, cosine) * (Media3DNumbers.DegreesPerTurn / Math.PI);
        }
    }

    /// <summary>Gets the Axis component or mathematical property.</summary>
    public readonly Vector3D Axis
    {
        get
        {
            var axis = new Vector3D(X, Y, Z);

            if (axis.X == 0 && axis.Y == 0 && axis.Z == 0)
            {
                return new(0, 1, 0);
            }

            axis.Normalize();
            return axis;
        }
    }

    /// <summary>Gets the IsIdentity component or mathematical property.</summary>
    public readonly bool IsIdentity => Media3DNumbers.Exact(X, 0) && Media3DNumbers.Exact(Y, 0) && Media3DNumbers.Exact(Z, 0) && Media3DNumbers.Exact(W, 1);

    /// <summary>Gets the IsNormalized component or mathematical property.</summary>
    public readonly bool IsNormalized => Math.Abs(((X * X) + (Y * Y) + (Z * Z) + (W * W)) - 1) < NormalizationTolerance;

    /// <summary>Gets or sets the W component or mathematical property.</summary>
    public double W
    {
        readonly get => _explicit ? _w : 1;
        set
        {
            Materialize();
            _w = value;
        }
    }

    /// <summary>Gets or sets the X component or mathematical property.</summary>
    public double X
    {
        readonly get => _x;
        set
        {
            Materialize();
            _x = value;
        }
    }

    /// <summary>Gets or sets the Y component or mathematical property.</summary>
    public double Y
    {
        readonly get => _y;
        set
        {
            Materialize();
            _y = value;
        }
    }

    /// <summary>Gets or sets the Z component or mathematical property.</summary>
    public double Z
    {
        readonly get => _z;
        set
        {
            Materialize();
            _z = value;
        }
    }

    /// <summary>Gets the Magnitude component or mathematical property.</summary>
    internal readonly double Magnitude
    {
        get
        {
            var scale = Math.Max(Math.Abs(W), Math.Max(Math.Abs(X), Math.Max(Math.Abs(Y), Math.Abs(Z))));

            if (scale == 0)
            {
                return 0;
            }

            var x = X / scale;
            var y = Y / scale;
            var z = Z / scale;
            var w = W / scale;

            return scale * Math.Sqrt((x * x) + (y * y) + (z * z) + (w * w));
        }
    }

    /// <summary>Performs the Add operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Quaternion Add(Quaternion a, Quaternion b)
    {
        if (!a._explicit && !b._explicit)
        {
            return new(0, 0, 0, IdentitySum);
        }

        if (!a._explicit || !b._explicit)
        {
            var value = !a._explicit ? b : a;
            value._w++;
            return value;
        }

        return new(a._x + b._x, a._y + b._y, a._z + b._z, a._w + b._w);
    }

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool Equals(Quaternion a, Quaternion b) => a.Equals(b);

    /// <summary>Performs the Multiply operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Quaternion Multiply(Quaternion a, Quaternion b)
    {
        if (!a._explicit || !b._explicit)
        {
            return !a._explicit ? b : a;
        }

        return new(
            ((a.W * b.X) + (a.X * b.W) + (a.Y * b.Z)) - (a.Z * b.Y),
            ((a.W * b.Y) + (a.Y * b.W) + (a.Z * b.X)) - (a.X * b.Z),
            ((a.W * b.Z) + (a.Z * b.W) + (a.X * b.Y)) - (a.Y * b.X),
            (a.W * b.W) - (a.X * b.X) - (a.Y * b.Y) - (a.Z * b.Z));
    }

    /// <summary>Parses an invariant numeric representation.</summary>
    /// <param name="source">The source value.</param>
    /// <returns>The operation result.</returns>
    public static Quaternion Parse(string source)
    {
        if (Media3DText.IsKeyword(source, "Identity"))
        {
            return Identity;
        }

        var v = Media3DText.Parse(source, Media3DNumbers.HomogeneousComponentCount, System.Globalization.CultureInfo.InvariantCulture);
        return new(v[0], v[1], v[2], v[3]);
    }

    /// <summary>Interpolates quaternion orientations along a spherical arc.</summary>
    /// <param name="from">The from value.</param>
    /// <param name="to">The to value.</param>
    /// <param name="t">The t value.</param>
    /// <returns>The operation result.</returns>
    public static Quaternion Slerp(Quaternion from, Quaternion to, double t) => Slerp(from, to, t, true);

    /// <summary>Interpolates quaternion orientations along a spherical arc.</summary>
    /// <param name="from">The from value.</param>
    /// <param name="to">The to value.</param>
    /// <param name="t">The t value.</param>
    /// <param name="useShortestPath">The useShortestPath value.</param>
    /// <returns>The operation result.</returns>
    public static Quaternion Slerp(Quaternion from, Quaternion to, double t, bool useShortestPath)
    {
        var fromMagnitude = SlerpLength(from);
        var toMagnitude = SlerpLength(to);
        var fromScale = 1 / fromMagnitude;
        var toScale = 1 / toMagnitude;
        from = new(from.X * fromScale, from.Y * fromScale, from.Z * fromScale, from.W * fromScale);
        to = new(to.X * toScale, to.Y * toScale, to.Z * toScale, to.W * toScale);

        var dot = (from.X * to.X) + (from.Y * to.Y) + (from.Z * to.Z) + (from.W * to.W);

        if (useShortestPath && dot < 0)
        {
            to = new(-to.X, -to.Y, -to.Z, -to.W);
            dot = -dot;
        }

        dot = Math.Clamp(dot, -1, 1);

        double scaleFrom;
        double scaleTo;
        if (dot > SlerpLinearThreshold)
        {
            scaleFrom = 1 - t;
            scaleTo = t;
        }
        else if (dot < SlerpOppositeThreshold)
        {
            to = new(-from.Y, from.X, -from.W, from.Z);
            var angle = t * Math.PI;
            scaleFrom = Math.Cos(angle);
            scaleTo = Math.Sin(angle);
        }
        else
        {
            var angle = Math.Acos(dot);
            var sine = Math.Sqrt(1 - (dot * dot));
            scaleFrom = Math.Sin((1 - t) * angle) / sine;
            scaleTo = Math.Sin(t * angle) / sine;
        }

        var magnitude = fromMagnitude * Math.Pow(toMagnitude / fromMagnitude, t);
        scaleFrom *= magnitude;
        scaleTo *= magnitude;
        return new(
            (scaleFrom * from.X) + (scaleTo * to.X),
            (scaleFrom * from.Y) + (scaleTo * to.Y),
            (scaleFrom * from.Z) + (scaleTo * to.Z),
            (scaleFrom * from.W) + (scaleTo * to.W));
    }

    /// <summary>Performs the Subtract operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Quaternion Subtract(Quaternion a, Quaternion b)
    {
        if (!a._explicit && !b._explicit)
        {
            return new(0, 0, 0, 0);
        }

        if (!b._explicit)
        {
            a._w--;
            return a;
        }

        return !a._explicit
            ? new(-b._x, -b._y, -b._z, 1 - b._w)
            : new(a._x - b._x, a._y - b._y, a._z - b._z, a._w - b._w);
    }

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Quaternion operator +(Quaternion a, Quaternion b) => Add(a, b);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Quaternion operator -(Quaternion a, Quaternion b) => Subtract(a, b);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Quaternion operator *(Quaternion a, Quaternion b) => Multiply(a, b);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool operator ==(Quaternion a, Quaternion b) => Media3DNumbers.Exact(a.X, b.X)
    && Media3DNumbers.Exact(a.Y, b.Y)
    && Media3DNumbers.Exact(a.Z, b.Z)
    && Media3DNumbers.Exact(a.W, b.W);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool operator !=(Quaternion a, Quaternion b) => !Media3DNumbers.Exact(a.X, b.X)
    || !Media3DNumbers.Exact(a.Y, b.Y)
    || !Media3DNumbers.Exact(a.Z, b.Z)
    || !Media3DNumbers.Exact(a.W, b.W);

    /// <summary>Performs the Conjugate operation.</summary>
    public void Conjugate()
    {
        if (!_explicit)
        {
            return;
        }

        _x = -_x;
        _y = -_y;
        _z = -_z;
    }

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="obj">The obj value.</param>
    /// <returns>The operation result.</returns>
    public override readonly bool Equals(object? obj) => obj is Quaternion other && Equals(other);

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="other">The other value.</param>
    /// <returns>The operation result.</returns>
    public readonly bool Equals(Quaternion other) => Media3DNumbers.EqualValues(X, other.X)
    && Media3DNumbers.EqualValues(Y, other.Y)
    && Media3DNumbers.EqualValues(Z, other.Z)
    && Media3DNumbers.EqualValues(W, other.W);

    /// <summary>Performs the GetHashCode operation.</summary>
    /// <returns>The operation result.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "SST1482",
    Justification = "WPF defines mutable value structs with component hashes; preserve hash consistency with exact value equality.")]
    public override readonly int GetHashCode() => X.GetHashCode() ^ Y.GetHashCode() ^ Z.GetHashCode() ^ W.GetHashCode();

    /// <summary>Replaces this value with its inverse.</summary>
    public void Invert()
    {
        if (!_explicit)
        {
            return;
        }

        _x = -_x;
        _y = -_y;
        _z = -_z;
        var squared = (_x * _x) + (_y * _y) + (_z * _z) + (_w * _w);
        _x /= squared;
        _y /= squared;
        _z /= squared;
        _w /= squared;
    }

    /// <summary>Normalizes this value, scaling first only if the squared magnitude overflows.</summary>
    public void Normalize()
    {
        if (!_explicit)
        {
            return;
        }

        var squared = (_x * _x) + (_y * _y) + (_z * _z) + (_w * _w);
        if (squared > double.MaxValue)
        {
            var scale = 1 / Math.Max(Math.Abs(_x), Math.Max(Math.Abs(_y), Math.Max(Math.Abs(_z), Math.Abs(_w))));
            _x *= scale;
            _y *= scale;
            _z *= scale;
            _w *= scale;
            squared = (_x * _x) + (_y * _y) + (_z * _z) + (_w * _w);
        }

        var inverse = 1 / Math.Sqrt(squared);
        _x *= inverse;
        _y *= inverse;
        _z *= inverse;
        _w *= inverse;
    }

    /// <summary>Formats this value using the specified numeric culture.</summary>
    /// <returns>The operation result.</returns>
    public override readonly string ToString() => ToString(null);

    /// <summary>Formats this value using the specified numeric culture.</summary>
    /// <param name="provider">The provider value.</param>
    /// <returns>The operation result.</returns>
    public readonly string ToString(IFormatProvider? provider) => ((IFormattable)this).ToString(null, provider);

    /// <summary>Measures length with WPF's ordinary-first overflow fallback.</summary>
    /// <param name="value">The quaternion.</param>
    /// <returns>The component length.</returns>
    private static double SlerpLength(Quaternion value)
    {
        var squared = (value.X * value.X) + (value.Y * value.Y) + (value.Z * value.Z) + (value.W * value.W);
        return squared <= double.MaxValue ? Math.Sqrt(squared) : value.Magnitude;
    }

    /// <summary>Expands default identity storage before a component mutation.</summary>
    private void Materialize()
    {
        if (_explicit)
        {
            return;
        }

        _w = 1;
        _explicit = true;
    }

    /// <summary>Evaluates the ToString mathematical operation.</summary>
    /// <param name="format">The input format.</param>
    /// <param name="formatProvider">The input formatProvider.</param>
    /// <returns>The computed mathematical result.</returns>
    readonly string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => IsIdentity ? "Identity" : Media3DText.Format(format, formatProvider, X, Y, Z, W);
}
