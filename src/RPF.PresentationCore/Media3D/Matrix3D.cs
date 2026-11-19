// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Represents a double-precision four-by-four row-vector transformation matrix.</summary>
[Serializable]
[System.Windows.Markup.ValueSerializer(typeof(Converters.Matrix3DValueSerializer))]
[System.ComponentModel.TypeConverter(typeof(Matrix3DConverter))]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
"Design",
"CA1066",
Justification = "WPF reference metadata implements only IFormattable; adding IEquatable would change the verified public surface.")]
public struct Matrix3D : IFormattable
{
    /// <summary>Indicates whether default identity storage has been materialized.</summary>
    private bool _explicit;

    /// <summary>Stores the m11 mathematical component or constant.</summary>
    private double _m11;

    /// <summary>Stores the m13 mathematical component or constant.</summary>
    private double _m13;

    /// <summary>Stores the m14 mathematical component or constant.</summary>
    private double _m14;

    /// <summary>Stores the m21 mathematical component or constant.</summary>
    private double _m21;

    /// <summary>Stores the m22 mathematical component or constant.</summary>
    private double _m22;

    /// <summary>Stores the m23 mathematical component or constant.</summary>
    private double _m23;

    /// <summary>Stores the m24 mathematical component or constant.</summary>
    private double _m24;

    /// <summary>Stores the m31 mathematical component or constant.</summary>
    private double _m31;

    /// <summary>Stores the m32 mathematical component or constant.</summary>
    private double _m32;

    /// <summary>Stores the m33 mathematical component or constant.</summary>
    private double _m33;

    /// <summary>Stores the m34 mathematical component or constant.</summary>
    private double _m34;

    /// <summary>Stores the offsetx mathematical component or constant.</summary>
    private double _offsetx;

    /// <summary>Stores the offsety mathematical component or constant.</summary>
    private double _offsety;

    /// <summary>Stores the offsetz mathematical component or constant.</summary>
    private double _offsetz;

    /// <summary>Stores the m44 mathematical component or constant.</summary>
    private double _m44;

    /// <summary>Stores the m12 mathematical component or constant.</summary>
    private double _m12;

    /// <summary>Initializes a new instance of the Matrix3D structure.</summary>
    /// <param name="m11">The m11 value.</param>
    /// <param name="m12">The m12 value.</param>
    /// <param name="m13">The m13 value.</param>
    /// <param name="m14">The m14 value.</param>
    /// <param name="m21">The m21 value.</param>
    /// <param name="m22">The m22 value.</param>
    /// <param name="m23">The m23 value.</param>
    /// <param name="m24">The m24 value.</param>
    /// <param name="m31">The m31 value.</param>
    /// <param name="m32">The m32 value.</param>
    /// <param name="m33">The m33 value.</param>
    /// <param name="m34">The m34 value.</param>
    /// <param name="offsetx">The offsetx value.</param>
    /// <param name="offsety">The offsety value.</param>
    /// <param name="offsetz">The offsetz value.</param>
    /// <param name="m44">The m44 value.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1472", Justification = "The verified WPF Matrix3D constructor requires sixteen scalar parameters.")]
    public Matrix3D(
    double m11,
    double m12,
    double m13,
    double m14,
    double m21,
    double m22,
    double m23,
    double m24,
    double m31,
    double m32,
    double m33,
    double m34,
    double offsetx,
    double offsety,
    double offsetz,
    double m44)
    {
        _explicit = true;

        _m11 = m11;

        _m12 = m12;

        _m13 = m13;

        _m14 = m14;

        _m21 = m21;

        _m22 = m22;

        _m23 = m23;

        _m24 = m24;

        _m31 = m31;

        _m32 = m32;

        _m33 = m33;

        _m34 = m34;

        _offsetx = offsetx;

        _offsety = offsety;

        _offsetz = offsetz;

        _m44 = m44;
    }

    /// <summary>Gets the Identity component or mathematical property.</summary>
    public static Matrix3D Identity => default;

    /// <summary>Gets the Determinant component or mathematical property.</summary>
    public readonly double Determinant
    {
        get
        {
            var a = (M11 * M22) - (M12 * M21);
            var b = (M11 * M23) - (M13 * M21);
            var c = (M11 * M24) - (M14 * M21);
            var d = (M12 * M23) - (M13 * M22);
            var e = (M12 * M24) - (M14 * M22);
            var f = (M13 * M24) - (M14 * M23);

            return ((((a * ((M33 * M44) - (M34 * OffsetZ))) - (b * ((M32 * M44) - (M34 * OffsetY))))
            + (c * ((M32 * OffsetZ) - (M33 * OffsetY))) + (d * ((M31 * M44) - (M34 * OffsetX))))
            - (e * ((M31 * OffsetZ) - (M33 * OffsetX)))) + (f * ((M31 * OffsetY) - (M32 * OffsetX)));
        }
    }

    /// <summary>Gets the HasInverse component or mathematical property.</summary>
    public readonly bool HasInverse => TryInvert(out _);

    /// <summary>Gets the IsAffine component or mathematical property.</summary>
    public readonly bool IsAffine => Media3DNumbers.Exact(M14, 0) && Media3DNumbers.Exact(M24, 0) && Media3DNumbers.Exact(M34, 0) && Media3DNumbers.Exact(M44, 1);

    /// <summary>Gets the IsIdentity component or mathematical property.</summary>
    public bool IsIdentity
    {
        get
        {
            if (!_explicit)
            {
                return true;
            }

            _explicit = !(IsIdentityRowOne() && IsIdentityRowTwo() && IsIdentityRowThree() && IsIdentityRowFour());
            return !_explicit;
        }
    }

    /// <summary>Gets or sets the M11 component or mathematical property.</summary>
    public double M11
    {
        readonly get => _explicit ? _m11 : 1;
        set
        {
            Materialize();
            _m11 = value;
        }
    }

    /// <summary>Gets or sets the M12 component or mathematical property.</summary>
    public double M12
    {
        readonly get => _m12;
        set
        {
            Materialize();
            _m12 = value;
        }
    }

    /// <summary>Gets or sets the M13 component or mathematical property.</summary>
    public double M13
    {
        readonly get => _m13;
        set
        {
            Materialize();
            _m13 = value;
        }
    }

    /// <summary>Gets or sets the M14 component or mathematical property.</summary>
    public double M14
    {
        readonly get => _m14;
        set
        {
            Materialize();
            _m14 = value;
        }
    }

    /// <summary>Gets or sets the M21 component or mathematical property.</summary>
    public double M21
    {
        readonly get => _m21;
        set
        {
            Materialize();
            _m21 = value;
        }
    }

    /// <summary>Gets or sets the M22 component or mathematical property.</summary>
    public double M22
    {
        readonly get => _explicit ? _m22 : 1;
        set
        {
            Materialize();
            _m22 = value;
        }
    }

    /// <summary>Gets or sets the M23 component or mathematical property.</summary>
    public double M23
    {
        readonly get => _m23;
        set
        {
            Materialize();
            _m23 = value;
        }
    }

    /// <summary>Gets or sets the M24 component or mathematical property.</summary>
    public double M24
    {
        readonly get => _m24;
        set
        {
            Materialize();
            _m24 = value;
        }
    }

    /// <summary>Gets or sets the M31 component or mathematical property.</summary>
    public double M31
    {
        readonly get => _m31;
        set
        {
            Materialize();
            _m31 = value;
        }
    }

    /// <summary>Gets or sets the M32 component or mathematical property.</summary>
    public double M32
    {
        readonly get => _m32;
        set
        {
            Materialize();
            _m32 = value;
        }
    }

    /// <summary>Gets or sets the M33 component or mathematical property.</summary>
    public double M33
    {
        readonly get => _explicit ? _m33 : 1;
        set
        {
            Materialize();
            _m33 = value;
        }
    }

    /// <summary>Gets or sets the M34 component or mathematical property.</summary>
    public double M34
    {
        readonly get => _m34;
        set
        {
            Materialize();
            _m34 = value;
        }
    }

    /// <summary>Gets or sets the M44 component or mathematical property.</summary>
    public double M44
    {
        readonly get => _explicit ? _m44 : 1;
        set
        {
            Materialize();
            _m44 = value;
        }
    }

    /// <summary>Gets or sets the OffsetX component or mathematical property.</summary>
    public double OffsetX
    {
        readonly get => _offsetx;
        set
        {
            Materialize();
            _offsetx = value;
        }
    }

    /// <summary>Gets or sets the OffsetY component or mathematical property.</summary>
    public double OffsetY
    {
        readonly get => _offsety;
        set
        {
            Materialize();
            _offsety = value;
        }
    }

    /// <summary>Gets or sets the OffsetZ component or mathematical property.</summary>
    public double OffsetZ
    {
        readonly get => _offsetz;
        set
        {
            Materialize();
            _offsetz = value;
        }
    }

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool Equals(Matrix3D a, Matrix3D b) => a.Equals(b);

    /// <summary>Performs the Multiply operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Matrix3D Multiply(Matrix3D a, Matrix3D b)
    {
        if (!a._explicit)
        {
            return b;
        }

        return !b._explicit ? a : new(
        (a.M11 * b.M11) + (a.M12 * b.M21) + (a.M13 * b.M31) + (a.M14 * b.OffsetX),
        (a.M11 * b.M12) + (a.M12 * b.M22) + (a.M13 * b.M32) + (a.M14 * b.OffsetY),
        (a.M11 * b.M13) + (a.M12 * b.M23) + (a.M13 * b.M33) + (a.M14 * b.OffsetZ),
        (a.M11 * b.M14) + (a.M12 * b.M24) + (a.M13 * b.M34) + (a.M14 * b.M44),
        (a.M21 * b.M11) + (a.M22 * b.M21) + (a.M23 * b.M31) + (a.M24 * b.OffsetX),
        (a.M21 * b.M12) + (a.M22 * b.M22) + (a.M23 * b.M32) + (a.M24 * b.OffsetY),
        (a.M21 * b.M13) + (a.M22 * b.M23) + (a.M23 * b.M33) + (a.M24 * b.OffsetZ),
        (a.M21 * b.M14) + (a.M22 * b.M24) + (a.M23 * b.M34) + (a.M24 * b.M44),
        (a.M31 * b.M11) + (a.M32 * b.M21) + (a.M33 * b.M31) + (a.M34 * b.OffsetX),
        (a.M31 * b.M12) + (a.M32 * b.M22) + (a.M33 * b.M32) + (a.M34 * b.OffsetY),
        (a.M31 * b.M13) + (a.M32 * b.M23) + (a.M33 * b.M33) + (a.M34 * b.OffsetZ),
        (a.M31 * b.M14) + (a.M32 * b.M24) + (a.M33 * b.M34) + (a.M34 * b.M44),
        (a.OffsetX * b.M11) + (a.OffsetY * b.M21) + (a.OffsetZ * b.M31) + (a.M44 * b.OffsetX),
        (a.OffsetX * b.M12) + (a.OffsetY * b.M22) + (a.OffsetZ * b.M32) + (a.M44 * b.OffsetY),
        (a.OffsetX * b.M13) + (a.OffsetY * b.M23) + (a.OffsetZ * b.M33) + (a.M44 * b.OffsetZ),
        (a.OffsetX * b.M14) + (a.OffsetY * b.M24) + (a.OffsetZ * b.M34) + (a.M44 * b.M44));
    }

    /// <summary>Parses an invariant numeric representation.</summary>
    /// <param name="source">The source value.</param>
    /// <returns>The operation result.</returns>
    public static Matrix3D Parse(string source)
    {
        return Media3DText.IsKeyword(source, "Identity") ? Identity : FromValues(Media3DText.Parse(source, Media3DNumbers.MatrixComponentCount, System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Matrix3D operator *(Matrix3D a, Matrix3D b) => Multiply(a, b);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool operator ==(Matrix3D a, Matrix3D b) => EqualOperatorRowOne(a, b) && EqualOperatorRowTwo(a, b) && EqualOperatorRowThree(a, b) && EqualOperatorRowFour(a, b);

    /// <summary>Applies the documented arithmetic or conversion operation.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static bool operator !=(Matrix3D a, Matrix3D b) => !EqualOperatorRowOne(a, b) || !EqualOperatorRowTwo(a, b) || !EqualOperatorRowThree(a, b) || !EqualOperatorRowFour(a, b);

    /// <summary>Performs the Append operation.</summary>
    /// <param name="matrix">The matrix value.</param>
    public void Append(Matrix3D matrix) => this = Multiply(this, matrix);

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="obj">The obj value.</param>
    /// <returns>The operation result.</returns>
    public override readonly bool Equals(object? obj) => obj is Matrix3D other && Equals(other);

    /// <summary>Performs the Equals operation.</summary>
    /// <param name="other">The other value.</param>
    /// <returns>The operation result.</returns>
    public readonly bool Equals(Matrix3D other) => EqualValueRowOne(this, other) && EqualValueRowTwo(this, other) && EqualValueRowThree(this, other) && EqualValueRowFour(this, other);

    /// <summary>Performs the GetHashCode operation.</summary>
    /// <returns>The operation result.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "SST1482",
    Justification = "WPF defines mutable value structs with component hashes; preserve hash consistency with exact value equality.")]
    public override readonly int GetHashCode() => !_explicit ? 0 : M11.GetHashCode()
    ^ M12.GetHashCode()
    ^ M13.GetHashCode()
    ^ M14.GetHashCode()
    ^ M21.GetHashCode()
    ^ M22.GetHashCode()
    ^ M23.GetHashCode()
    ^ M24.GetHashCode()
    ^ M31.GetHashCode()
    ^ M32.GetHashCode()
    ^ M33.GetHashCode()
    ^ M34.GetHashCode()
    ^ OffsetX.GetHashCode()
    ^ OffsetY.GetHashCode()
    ^ OffsetZ.GetHashCode()
    ^ M44.GetHashCode();

    /// <summary>Replaces this value with its inverse.</summary>
    public void Invert()
    {
        if (!TryInvert(out Matrix3D inverse))
        {
            throw new InvalidOperationException("The matrix cannot be inverted.");
        }

        this = inverse;
    }

    /// <summary>Performs the Prepend operation.</summary>
    /// <param name="matrix">The matrix value.</param>
    public void Prepend(Matrix3D matrix) => this = Multiply(matrix, this);

    /// <summary>Performs the Rotate operation.</summary>
    /// <param name="rotation">The rotation value.</param>
    public void Rotate(Quaternion rotation) => Append(Rotation(rotation, default));

    /// <summary>Performs the RotateAt operation.</summary>
    /// <param name="rotation">The rotation value.</param>
    /// <param name="center">The center value.</param>
    public void RotateAt(Quaternion rotation, Point3D center) => Append(Rotation(rotation, center));

    /// <summary>Performs the RotateAtPrepend operation.</summary>
    /// <param name="rotation">The rotation value.</param>
    /// <param name="center">The center value.</param>
    public void RotateAtPrepend(Quaternion rotation, Point3D center) => Prepend(Rotation(rotation, center));

    /// <summary>Performs the RotatePrepend operation.</summary>
    /// <param name="rotation">The rotation value.</param>
    public void RotatePrepend(Quaternion rotation) => Prepend(Rotation(rotation, default));

    /// <summary>Performs the Scale operation.</summary>
    /// <param name="scale">The scale value.</param>
    public void Scale(Vector3D scale) => Append(Scaling(scale, default));

    /// <summary>Performs the ScaleAt operation.</summary>
    /// <param name="scale">The scale value.</param>
    /// <param name="center">The center value.</param>
    public void ScaleAt(Vector3D scale, Point3D center) => Append(Scaling(scale, center));

    /// <summary>Performs the ScaleAtPrepend operation.</summary>
    /// <param name="scale">The scale value.</param>
    /// <param name="center">The center value.</param>
    public void ScaleAtPrepend(Vector3D scale, Point3D center) => Prepend(Scaling(scale, center));

    /// <summary>Performs the ScalePrepend operation.</summary>
    /// <param name="scale">The scale value.</param>
    public void ScalePrepend(Vector3D scale) => Prepend(Scaling(scale, default));

    /// <summary>Performs the SetIdentity operation.</summary>
    public void SetIdentity() => this = default;

    /// <summary>Formats this value using the specified numeric culture.</summary>
    /// <returns>The operation result.</returns>
    public override string ToString() => ConvertToString(null, null);

    /// <summary>Formats this value using the specified numeric culture.</summary>
    /// <param name="provider">The provider value.</param>
    /// <returns>The operation result.</returns>
    public string ToString(IFormatProvider? provider) => ConvertToString(null, provider);

    /// <summary>Transforms a value using row-vector matrix composition.</summary>
    /// <param name="point">The point value.</param>
    /// <returns>The operation result.</returns>
    public readonly Point3D Transform(Point3D point)
    {
        if (!_explicit)
        {
            return point;
        }

        var x = (point.X * M11) + (point.Y * M21) + (point.Z * M31) + OffsetX;
        var y = (point.X * M12) + (point.Y * M22) + (point.Z * M32) + OffsetY;
        var z = (point.X * M13) + (point.Y * M23) + (point.Z * M33) + OffsetZ;
        if (!IsAffine)
        {
            var w = (point.X * M14) + (point.Y * M24) + (point.Z * M34) + M44;
            x /= w;
            y /= w;
            z /= w;
        }

        return new(x, y, z);
    }

    /// <summary>Transforms a value using row-vector matrix composition.</summary>
    /// <param name="point">The point value.</param>
    /// <returns>The operation result.</returns>
    public readonly Point4D Transform(Point4D point)
    {
        return !_explicit ? point : new(
        (point.X * M11) + (point.Y * M21) + (point.Z * M31) + (point.W * OffsetX),
        (point.X * M12) + (point.Y * M22) + (point.Z * M32) + (point.W * OffsetY),
        (point.X * M13) + (point.Y * M23) + (point.Z * M33) + (point.W * OffsetZ),
        (point.X * M14) + (point.Y * M24) + (point.Z * M34) + (point.W * M44));
    }

    /// <summary>Transforms a value using row-vector matrix composition.</summary>
    /// <param name="vector">The vector value.</param>
    /// <returns>The operation result.</returns>
    public readonly Vector3D Transform(Vector3D vector)
    {
        return !_explicit ? vector : new(
        (vector.X * M11) + (vector.Y * M21) + (vector.Z * M31),
        (vector.X * M12) + (vector.Y * M22) + (vector.Z * M32),
        (vector.X * M13) + (vector.Y * M23) + (vector.Z * M33));
    }

    /// <summary>Transforms a value using row-vector matrix composition.</summary>
    /// <param name="points">The points value.</param>
    public readonly void Transform(Point3D[]? points)
    {
        if (points is null)
        {
            return;
        }

        for (int i = 0; i < points.Length; i++)
        {
            points[i] = Transform(points[i]);
        }
    }

    /// <summary>Transforms a value using row-vector matrix composition.</summary>
    /// <param name="points">The points value.</param>
    public readonly void Transform(Point4D[]? points)
    {
        if (points is null)
        {
            return;
        }

        for (int i = 0; i < points.Length; i++)
        {
            points[i] = Transform(points[i]);
        }
    }

    /// <summary>Transforms a value using row-vector matrix composition.</summary>
    /// <param name="vectors">The vectors value.</param>
    public readonly void Transform(Vector3D[]? vectors)
    {
        if (vectors is null)
        {
            return;
        }

        for (int i = 0; i < vectors.Length; i++)
        {
            vectors[i] = Transform(vectors[i]);
        }
    }

    /// <summary>Performs the Translate operation.</summary>
    /// <param name="offset">The offset value.</param>
    public void Translate(Vector3D offset) => Append(Translation(offset));

    /// <summary>Performs the TranslatePrepend operation.</summary>
    /// <param name="offset">The offset value.</param>
    public void TranslatePrepend(Vector3D offset) => Prepend(Translation(offset));

    /// <summary>Eliminates four matrix columns using pivoted row operations.</summary>
    /// <param name="work">The input work.</param>
    /// <returns>The computed mathematical result.</returns>
    private static bool EliminateInverse(Span<double> work)
    {
        for (var column = 0; column < Media3DNumbers.HomogeneousComponentCount; column++)
        {
            var pivotRow = SelectPivotRow(work, column);
            var pivot = work[(pivotRow * Media3DNumbers.AugmentedRowLength) + column];
            if ((pivot == 0) || !double.IsFinite(pivot))
            {
                return false;
            }

            SwapInverseRows(work, column, pivotRow);
            NormalizeInverseRow(work, column, pivot);
            EliminateInverseColumn(work, column);
        }

        return true;
    }

    /// <summary>Removes one pivot column from the other augmented rows.</summary>
    /// <param name="work">The input work.</param>
    /// <param name="pivotColumn">The input pivotColumn.</param>
    private static void EliminateInverseColumn(Span<double> work, int pivotColumn)
    {
        for (var row = 0; row < Media3DNumbers.HomogeneousComponentCount; row++)
        {
            if (row == pivotColumn)
            {
                continue;
            }

            var factor = work[(row * Media3DNumbers.AugmentedRowLength) + pivotColumn];
            for (var column = 0; column < Media3DNumbers.AugmentedRowLength; column++)
            {
                work[(row * Media3DNumbers.AugmentedRowLength) + column] -= factor * work[(pivotColumn * Media3DNumbers.AugmentedRowLength) + column];
            }
        }
    }

    /// <summary>Compares the four components of matrix row four with documented operator equality semantics.</summary>
    /// <param name="left">The first matrix.</param>
    /// <param name="right">The second matrix.</param>
    /// <returns>Whether all four row components compare equally.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Every Matrix3D component getter is readonly; in parameters avoid matrix value copies without introducing defensive copies.")]
    private static bool EqualOperatorRowFour(in Matrix3D left, in Matrix3D right) => Media3DNumbers.Exact(left.OffsetX, right.OffsetX)
        && Media3DNumbers.Exact(left.OffsetY, right.OffsetY)
        && Media3DNumbers.Exact(left.OffsetZ, right.OffsetZ)
        && Media3DNumbers.Exact(left.M44, right.M44);

    /// <summary>Compares the four components of matrix row one with documented operator equality semantics.</summary>
    /// <param name="left">The first matrix.</param>
    /// <param name="right">The second matrix.</param>
    /// <returns>Whether all four row components compare equally.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Every Matrix3D component getter is readonly; in parameters avoid matrix value copies without introducing defensive copies.")]
    private static bool EqualOperatorRowOne(in Matrix3D left, in Matrix3D right) => Media3DNumbers.Exact(left.M11, right.M11)
        && Media3DNumbers.Exact(left.M12, right.M12)
        && Media3DNumbers.Exact(left.M13, right.M13)
        && Media3DNumbers.Exact(left.M14, right.M14);

    /// <summary>Compares the four components of matrix row three with documented operator equality semantics.</summary>
    /// <param name="left">The first matrix.</param>
    /// <param name="right">The second matrix.</param>
    /// <returns>Whether all four row components compare equally.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Every Matrix3D component getter is readonly; in parameters avoid matrix value copies without introducing defensive copies.")]
    private static bool EqualOperatorRowThree(in Matrix3D left, in Matrix3D right) => Media3DNumbers.Exact(left.M31, right.M31)
        && Media3DNumbers.Exact(left.M32, right.M32)
        && Media3DNumbers.Exact(left.M33, right.M33)
        && Media3DNumbers.Exact(left.M34, right.M34);

    /// <summary>Compares the four components of matrix row two with documented operator equality semantics.</summary>
    /// <param name="left">The first matrix.</param>
    /// <param name="right">The second matrix.</param>
    /// <returns>Whether all four row components compare equally.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Every Matrix3D component getter is readonly; in parameters avoid matrix value copies without introducing defensive copies.")]
    private static bool EqualOperatorRowTwo(in Matrix3D left, in Matrix3D right) => Media3DNumbers.Exact(left.M21, right.M21)
        && Media3DNumbers.Exact(left.M22, right.M22)
        && Media3DNumbers.Exact(left.M23, right.M23)
        && Media3DNumbers.Exact(left.M24, right.M24);

    /// <summary>Compares the four components of matrix row four with documented value equality semantics.</summary>
    /// <param name="left">The first matrix.</param>
    /// <param name="right">The second matrix.</param>
    /// <returns>Whether all four row components compare equally.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Every Matrix3D component getter is readonly; in parameters avoid matrix value copies without introducing defensive copies.")]
    private static bool EqualValueRowFour(in Matrix3D left, in Matrix3D right) => Media3DNumbers.EqualValues(left.OffsetX, right.OffsetX)
        && Media3DNumbers.EqualValues(left.OffsetY, right.OffsetY)
        && Media3DNumbers.EqualValues(left.OffsetZ, right.OffsetZ)
        && Media3DNumbers.EqualValues(left.M44, right.M44);

    /// <summary>Compares the four components of matrix row one with documented value equality semantics.</summary>
    /// <param name="left">The first matrix.</param>
    /// <param name="right">The second matrix.</param>
    /// <returns>Whether all four row components compare equally.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Every Matrix3D component getter is readonly; in parameters avoid matrix value copies without introducing defensive copies.")]
    private static bool EqualValueRowOne(in Matrix3D left, in Matrix3D right) => Media3DNumbers.EqualValues(left.M11, right.M11)
        && Media3DNumbers.EqualValues(left.M12, right.M12)
        && Media3DNumbers.EqualValues(left.M13, right.M13)
        && Media3DNumbers.EqualValues(left.M14, right.M14);

    /// <summary>Compares the four components of matrix row three with documented value equality semantics.</summary>
    /// <param name="left">The first matrix.</param>
    /// <param name="right">The second matrix.</param>
    /// <returns>Whether all four row components compare equally.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Every Matrix3D component getter is readonly; in parameters avoid matrix value copies without introducing defensive copies.")]
    private static bool EqualValueRowThree(in Matrix3D left, in Matrix3D right) => Media3DNumbers.EqualValues(left.M31, right.M31)
        && Media3DNumbers.EqualValues(left.M32, right.M32)
        && Media3DNumbers.EqualValues(left.M33, right.M33)
        && Media3DNumbers.EqualValues(left.M34, right.M34);

    /// <summary>Compares the four components of matrix row two with documented value equality semantics.</summary>
    /// <param name="left">The first matrix.</param>
    /// <param name="right">The second matrix.</param>
    /// <returns>Whether all four row components compare equally.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1003",
        Justification = "Every Matrix3D component getter is readonly; in parameters avoid matrix value copies without introducing defensive copies.")]
    private static bool EqualValueRowTwo(in Matrix3D left, in Matrix3D right) => Media3DNumbers.EqualValues(left.M21, right.M21)
        && Media3DNumbers.EqualValues(left.M22, right.M22)
        && Media3DNumbers.EqualValues(left.M23, right.M23)
        && Media3DNumbers.EqualValues(left.M24, right.M24);

    /// <summary>Constructs a matrix from row-major numeric components.</summary>
    /// <param name="v">The input v.</param>
    /// <returns>The computed mathematical result.</returns>
    private static Matrix3D FromValues(ReadOnlySpan<double> v) => new(
    v[0],
    v[1],
    v[2],
    v[3],
    v[Media3DNumbers.HomogeneousComponentCount],
    v[5],
    v[6],
    v[7],
    v[Media3DNumbers.AugmentedRowLength],
    v[9],
    v[10],
    v[11],
    v[12],
    v[13],
    v[14],
    v[15]);

    /// <summary>Initializes row-scaled augmented storage for matrix inversion.</summary>
    /// <param name="work">The input work.</param>
    /// <param name="source">The input source.</param>
    /// <returns>The computed mathematical result.</returns>
    private static bool InitializeInverse(Span<double> work, ReadOnlySpan<double> source)
    {
        for (int row = 0; row < Media3DNumbers.HomogeneousComponentCount; row++)
        {
            var scale = 0D;

            for (int col = 0; col < Media3DNumbers.HomogeneousComponentCount; col++)
            {
                var value = source[(row * Media3DNumbers.HomogeneousComponentCount) + col];

                if (!double.IsFinite(value))
                {
                    return false;
                }

                scale = Math.Max(scale, Math.Abs(value));
            }

            if (scale == 0)
            {
                return false;
            }

            for (int col = 0; col < Media3DNumbers.HomogeneousComponentCount; col++)
            {
                work[(row * Media3DNumbers.AugmentedRowLength) + col] = source[(row * Media3DNumbers.HomogeneousComponentCount) + col] / scale;

                work[(row * Media3DNumbers.AugmentedRowLength) + Media3DNumbers.HomogeneousComponentCount + col] = col == row ? 1 / scale : 0;
            }
        }

        return true;
    }

    /// <summary>Divides an augmented row by its selected pivot.</summary>
    /// <param name="work">The input work.</param>
    /// <param name="row">The input row.</param>
    /// <param name="pivot">The input pivot.</param>
    private static void NormalizeInverseRow(Span<double> work, int row, double pivot)
    {
        for (var column = 0; column < Media3DNumbers.AugmentedRowLength; column++)
        {
            work[(row * Media3DNumbers.AugmentedRowLength) + column] /= pivot;
        }
    }

    /// <summary>Constructs a centered affine row-vector quaternion rotation matrix.</summary>
    /// <param name="rotation">The input rotation.</param>
    /// <param name="center">The input center.</param>
    /// <returns>The computed mathematical result.</returns>
    private static Matrix3D Rotation(Quaternion rotation, Point3D center)
    {
        rotation.Normalize();

        var x = rotation.X;
        var y = rotation.Y;
        var z = rotation.Z;
        var w = rotation.W;

        Matrix3D result = new(
        1 - (Media3DNumbers.DoubleAngleFactor * ((y * y) + (z * z))),
        Media3DNumbers.DoubleAngleFactor * ((x * y) + (z * w)),
        Media3DNumbers.DoubleAngleFactor * ((x * z) - (y * w)),
        0,
        Media3DNumbers.DoubleAngleFactor * ((x * y) - (z * w)),
        1 - (Media3DNumbers.DoubleAngleFactor * ((x * x) + (z * z))),
        Media3DNumbers.DoubleAngleFactor * ((y * z) + (x * w)),
        0,
        Media3DNumbers.DoubleAngleFactor * ((x * z) + (y * w)),
        Media3DNumbers.DoubleAngleFactor * ((y * z) - (x * w)),
        1 - (Media3DNumbers.DoubleAngleFactor * ((x * x) + (y * y))),
        0,
        0,
        0,
        0,
        1);

        result.OffsetX = center.X - ((center.X * result.M11) + (center.Y * result.M21) + (center.Z * result.M31));

        result.OffsetY = center.Y - ((center.X * result.M12) + (center.Y * result.M22) + (center.Z * result.M32));

        result.OffsetZ = center.Z - ((center.X * result.M13) + (center.Y * result.M23) + (center.Z * result.M33));

        return result;
    }

    /// <summary>Constructs a centered affine row-vector scaling matrix.</summary>
    /// <param name="scale">The input scale.</param>
    /// <param name="center">The input center.</param>
    /// <returns>The computed mathematical result.</returns>
    private static Matrix3D Scaling(Vector3D scale, Point3D center) => new(
    scale.X,
    0,
    0,
    0,
    0,
    scale.Y,
    0,
    0,
    0,
    0,
    scale.Z,
    0,
    center.X * (1 - scale.X),
    center.Y * (1 - scale.Y),
    center.Z * (1 - scale.Z),
    1);

    /// <summary>Selects the row with the largest available pivot magnitude.</summary>
    /// <param name="work">The input work.</param>
    /// <param name="column">The input column.</param>
    /// <returns>The computed mathematical result.</returns>
    private static int SelectPivotRow(ReadOnlySpan<double> work, int column)
    {
        var pivotRow = column;
        for (var row = column + 1; row < Media3DNumbers.HomogeneousComponentCount; row++)
        {
            if (Math.Abs(work[(row * Media3DNumbers.AugmentedRowLength) + column]) > Math.Abs(work[(pivotRow * Media3DNumbers.AugmentedRowLength) + column]))
            {
                pivotRow = row;
            }
        }

        return pivotRow;
    }

    /// <summary>Swaps two complete augmented matrix rows.</summary>
    /// <param name="work">The input work.</param>
    /// <param name="first">The input first.</param>
    /// <param name="second">The input second.</param>
    private static void SwapInverseRows(Span<double> work, int first, int second)
    {
        if (first == second)
        {
            return;
        }

        for (var column = 0; column < Media3DNumbers.AugmentedRowLength; column++)
        {
            var firstIndex = (first * Media3DNumbers.AugmentedRowLength) + column;
            var secondIndex = (second * Media3DNumbers.AugmentedRowLength) + column;
            var firstValue = work[firstIndex];
            work[firstIndex] = work[secondIndex];
            work[secondIndex] = firstValue;
        }
    }

    /// <summary>Constructs an affine row-vector translation matrix.</summary>
    /// <param name="offset">The input offset.</param>
    /// <returns>The computed mathematical result.</returns>
    private static Matrix3D Translation(Vector3D offset) => new(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, offset.X, offset.Y, offset.Z, 1);

    /// <summary>Copies row-major component values into caller-owned storage.</summary>
    /// <param name="values">The input values.</param>
    private readonly void CopyTo(Span<double> values)
    {
        values[0] = M11;

        values[1] = M12;

        values[2] = M13;

        values[3] = M14;

        values[Media3DNumbers.HomogeneousComponentCount] = M21;

        values[5] = M22;

        values[6] = M23;

        values[7] = M24;

        values[Media3DNumbers.AugmentedRowLength] = M31;

        values[9] = M32;

        values[10] = M33;

        values[11] = M34;

        values[12] = OffsetX;

        values[13] = OffsetY;

        values[14] = OffsetZ;

        values[15] = M44;
    }

    /// <summary>Evaluates the IsIdentityRowFour mathematical operation.</summary>
    /// <returns>The computed mathematical result.</returns>
    private readonly bool IsIdentityRowFour() => Media3DNumbers.Exact(OffsetX, 0) && Media3DNumbers.Exact(OffsetY, 0) && Media3DNumbers.Exact(OffsetZ, 0) && Media3DNumbers.Exact(M44, 1);

    /// <summary>Evaluates the IsIdentityRowOne mathematical operation.</summary>
    /// <returns>The computed mathematical result.</returns>
    private readonly bool IsIdentityRowOne() => Media3DNumbers.Exact(M11, 1) && Media3DNumbers.Exact(M12, 0) && Media3DNumbers.Exact(M13, 0) && Media3DNumbers.Exact(M14, 0);

    /// <summary>Evaluates the IsIdentityRowThree mathematical operation.</summary>
    /// <returns>The computed mathematical result.</returns>
    private readonly bool IsIdentityRowThree() => Media3DNumbers.Exact(M31, 0) && Media3DNumbers.Exact(M32, 0) && Media3DNumbers.Exact(M33, 1) && Media3DNumbers.Exact(M34, 0);

    /// <summary>Evaluates the IsIdentityRowTwo mathematical operation.</summary>
    /// <returns>The computed mathematical result.</returns>
    private readonly bool IsIdentityRowTwo() => Media3DNumbers.Exact(M21, 0) && Media3DNumbers.Exact(M22, 1) && Media3DNumbers.Exact(M23, 0) && Media3DNumbers.Exact(M24, 0);

    /// <summary>Expands default identity storage before a component mutation.</summary>
    private void Materialize()
    {
        if (_explicit)
        {
            return;
        }

        this = default;
        _m11 = 1;
        _m22 = 1;
        _m33 = 1;
        _m44 = 1;
        _explicit = true;
    }

    /// <summary>Evaluates the ToString mathematical operation.</summary>
    /// <param name="format">The input format.</param>
    /// <param name="formatProvider">The input formatProvider.</param>
    /// <returns>The computed mathematical result.</returns>
    string IFormattable.ToString(
    string? format,
    IFormatProvider? formatProvider) => ConvertToString(format, formatProvider);

    /// <summary>Formats the matrix and caches identity as WPF does.</summary>
    /// <param name="format">The numeric format.</param>
    /// <param name="formatProvider">The formatting provider.</param>
    /// <returns>The formatted matrix.</returns>
    private string ConvertToString(string? format, IFormatProvider? formatProvider) => IsIdentity ? "Identity" : Media3DText.Format(
    format,
    formatProvider,
    M11,
    M12,
    M13,
    M14,
    M21,
    M22,
    M23,
    M24,
    M31,
    M32,
    M33,
    M34,
    OffsetX,
    OffsetY,
    OffsetZ,
    M44);

    /// <summary>Computes a finite inverse without changing the original matrix.</summary>
    /// <param name="inverse">The input inverse.</param>
    /// <returns>The computed mathematical result.</returns>
    private readonly bool TryInvert(out Matrix3D inverse)
    {
        inverse = default;

        if (!_explicit)
        {
            inverse = this;
            return true;
        }

        Span<double> work = stackalloc double[Media3DNumbers.AugmentedComponentCount];

        Span<double> source = stackalloc double[Media3DNumbers.MatrixComponentCount];

        CopyTo(source);

        if (!InitializeInverse(work, source) || !EliminateInverse(work))
        {
            return false;
        }

        for (int row = 0; row < Media3DNumbers.HomogeneousComponentCount; row++)
        {
            for (int col = 0; col < Media3DNumbers.HomogeneousComponentCount; col++)
            {
                var value = work[(row * Media3DNumbers.AugmentedRowLength) + Media3DNumbers.HomogeneousComponentCount + col];

                if (!double.IsFinite(value))
                {
                    return false;
                }

                source[(row * Media3DNumbers.HomogeneousComponentCount) + col] = value;
            }
        }

        inverse = FromValues(source);

        return true;
    }
}
