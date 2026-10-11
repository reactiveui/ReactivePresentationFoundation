// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
// Adapted from dotnet/wpf v10.0.13 Matrix.cs and MatrixUtil.cs.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Represents an affine transformation of two-dimensional points and vectors.</summary>
[Serializable]
[TypeConverter(typeof(MatrixConverter))]
[ValueSerializer(typeof(Converters.MatrixValueSerializer))]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1066", Justification = "The canonical WPF Matrix implements IFormattable only.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "Canonical WPF value-type members do not carry readonly metadata.")]
public struct Matrix : IFormattable
{
    /// <summary>The conversion divisor for degrees.</summary>
    private const double HalfTurnDegrees = 180;

    /// <summary>The number of degrees in a full turn.</summary>
    private const double FullTurnDegrees = 360;

    /// <summary>The absolute near-zero threshold used for invertibility.</summary>
    private const double InversionThreshold = 2.2204460492503131e-15;

    /// <summary>The first diagonal coefficient.</summary>
    private double _m11;

    /// <summary>The first row's second coefficient.</summary>
    private double _m12;

    /// <summary>The second row's first coefficient.</summary>
    private double _m21;

    /// <summary>The second diagonal coefficient.</summary>
    private double _m22;

    /// <summary>The horizontal displacement.</summary>
    private double _offsetX;

    /// <summary>The vertical displacement.</summary>
    private double _offsetY;

    /// <summary>The arithmetic paths retained by construction and mutation history.</summary>
    private MatrixTypes _type;

    /// <summary>Initializes a new instance of the <see cref="Matrix"/> struct.</summary>
    /// <param name="m11">The first diagonal coefficient.</param>
    /// <param name="m12">The first row's second coefficient.</param>
    /// <param name="m21">The second row's first coefficient.</param>
    /// <param name="m22">The second diagonal coefficient.</param>
    /// <param name="offsetX">The horizontal displacement.</param>
    /// <param name="offsetY">The vertical displacement.</param>
    public Matrix(double m11, double m12, double m21, double m22, double offsetX, double offsetY)
    {
        _type = MatrixTypes.Identity;
        _m11 = m11;
        _m12 = m12;
        _m21 = m21;
        _m22 = m22;
        _offsetX = offsetX;
        _offsetY = offsetY;
        DeriveMatrixTypes();
    }

    /// <summary>Identifies the WPF arithmetic paths; values are retained through mutations.</summary>
    [Flags]
    private enum MatrixTypes
    {
        /// <summary>The distinguished identity, whose storage may be stale.</summary>
        Identity = 0,

        /// <summary>A displacement without scaling.</summary>
        Translation = 1,

        /// <summary>A diagonal linear transform.</summary>
        Scaling = 2,

        /// <summary>A general transform without specialized arithmetic.</summary>
        Unknown = 4,
    }

    /// <summary>Gets the identity transformation.</summary>
    public static Matrix Identity => default;

    /// <summary>Gets or sets the first diagonal coefficient.</summary>
    public double M11
    {
        get => _type == MatrixTypes.Identity ? 1 : _m11;
        set
        {
            Initialize();
            _m11 = value;
            AddType(MatrixTypes.Scaling);
        }
    }

    /// <summary>Gets or sets the first row's second coefficient.</summary>
    public double M12
    {
        get => _type == MatrixTypes.Identity ? 0 : _m12;
        set
        {
            Initialize();
            _m12 = value;
            _type = MatrixTypes.Unknown;
        }
    }

    /// <summary>Gets or sets the second row's first coefficient.</summary>
    public double M21
    {
        get => _type == MatrixTypes.Identity ? 0 : _m21;
        set
        {
            Initialize();
            _m21 = value;
            _type = MatrixTypes.Unknown;
        }
    }

    /// <summary>Gets or sets the second diagonal coefficient.</summary>
    public double M22
    {
        get => _type == MatrixTypes.Identity ? 1 : _m22;
        set
        {
            Initialize();
            _m22 = value;
            AddType(MatrixTypes.Scaling);
        }
    }

    /// <summary>Gets or sets the horizontal displacement.</summary>
    public double OffsetX
    {
        get => _type == MatrixTypes.Identity ? 0 : _offsetX;
        set
        {
            Initialize();
            _offsetX = value;
            AddType(MatrixTypes.Translation);
        }
    }

    /// <summary>Gets or sets the vertical displacement.</summary>
    public double OffsetY
    {
        get => _type == MatrixTypes.Identity ? 0 : _offsetY;
        set
        {
            Initialize();
            _offsetY = value;
            AddType(MatrixTypes.Translation);
        }
    }

    /// <summary>Gets whether the transformation leaves every point unchanged.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1473", Justification = "Identity requires exact canonical coefficients.")]
    public bool IsIdentity => M11 == 1 && M12 == 0 && M21 == 0 && M22 == 1 && OffsetX == 0 && OffsetY == 0;

    /// <summary>Gets the signed area multiplier.</summary>
    public double Determinant => _type switch
    {
        MatrixTypes.Identity or MatrixTypes.Translation => 1,
        MatrixTypes.Scaling or (MatrixTypes.Scaling | MatrixTypes.Translation) => _m11 * _m22,
        _ => (_m11 * _m22) - (_m12 * _m21),
    };

    /// <summary>Gets whether the matrix has an inverse under the WPF near-zero threshold.</summary>
    public bool HasInverse => !(Math.Abs(Determinant) < InversionThreshold);

    /// <summary>Compares exact coefficients using numeric equality.</summary>
    /// <param name="matrix1">The first matrix.</param>
    /// <param name="matrix2">The second matrix.</param>
    /// <returns>Whether all coefficients compare equal.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1473", Justification = "WPF operators compare exact floating-point coefficients.")]
    public static bool operator ==(Matrix matrix1, Matrix matrix2) => matrix1.M11 == matrix2.M11 && matrix1.M12 == matrix2.M12 && matrix1.M21 == matrix2.M21
        && matrix1.M22 == matrix2.M22 && matrix1.OffsetX == matrix2.OffsetX && matrix1.OffsetY == matrix2.OffsetY;

    /// <summary>Compares exact coefficients using numeric inequality.</summary>
    /// <param name="matrix1">The first matrix.</param>
    /// <param name="matrix2">The second matrix.</param>
    /// <returns>Whether any coefficient differs.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1473", Justification = "WPF operators compare exact floating-point coefficients.")]
    public static bool operator !=(Matrix matrix1, Matrix matrix2) => matrix1.M11 != matrix2.M11 || matrix1.M12 != matrix2.M12 || matrix1.M21 != matrix2.M21
        || matrix1.M22 != matrix2.M22 || matrix1.OffsetX != matrix2.OffsetX || matrix1.OffsetY != matrix2.OffsetY;

    /// <summary>Composes the first transformation followed by the second.</summary>
    /// <param name="trans1">The first matrix.</param>
    /// <param name="trans2">The second matrix.</param>
    /// <returns>The composite transformation.</returns>
    public static Matrix operator *(Matrix trans1, Matrix trans2) => Multiply(trans1, trans2);

    /// <summary>Compares values, treating matching NaNs as equal.</summary>
    /// <param name="matrix1">The first matrix.</param>
    /// <param name="matrix2">The second matrix.</param>
    /// <returns>Whether all coefficients match.</returns>
    public static bool Equals(Matrix matrix1, Matrix matrix2) => matrix1.Equals(matrix2);

    /// <summary>Composes the first transformation followed by the second.</summary>
    /// <param name="trans1">The first matrix.</param>
    /// <param name="trans2">The second matrix.</param>
    /// <returns>The composite transformation.</returns>
    public static Matrix Multiply(Matrix trans1, Matrix trans2)
    {
        if (trans2._type == MatrixTypes.Identity)
        {
            return trans1;
        }

        if (trans1._type == MatrixTypes.Identity)
        {
            return trans2;
        }

        if (trans2._type == MatrixTypes.Translation)
        {
            trans1._offsetX += trans2._offsetX;
            trans1._offsetY += trans2._offsetY;
            trans1.AddType(MatrixTypes.Translation);
            return trans1;
        }

        return trans1._type == MatrixTypes.Translation ? MultiplyTranslation(trans1, trans2) : MultiplyLinear(trans1, trans2);
    }

    /// <summary>Parses invariant coefficients or the Identity token.</summary>
    /// <param name="source">The text.</param>
    /// <returns>The transformation.</returns>
    public static Matrix Parse(string source)
    {
        var provider = CultureInfo.InvariantCulture;
        var position = 0;
        var first = Vector.ReadToken(source, ref position, ',');
        if (first.SequenceEqual("Identity"))
        {
            Vector.RequireEnd(source, position);
            return Identity;
        }

        var m11 = double.Parse(first, provider);
        var m12 = double.Parse(Vector.ReadToken(source, ref position, ','), provider);
        var m21 = double.Parse(Vector.ReadToken(source, ref position, ','), provider);
        var m22 = double.Parse(Vector.ReadToken(source, ref position, ','), provider);
        var offsetX = double.Parse(Vector.ReadToken(source, ref position, ','), provider);
        var offsetY = double.Parse(Vector.ReadToken(source, ref position, ','), provider);
        Vector.RequireEnd(source, position);
        return new(m11, m12, m21, m22, offsetX, offsetY);
    }

    /// <summary>Appends a transformation.</summary>
    /// <param name="matrix">The following transformation.</param>
    public void Append(Matrix matrix) => this = Multiply(this, matrix);

    /// <summary>Prepends a transformation.</summary>
    /// <param name="matrix">The preceding transformation.</param>
    public void Prepend(Matrix matrix) => this = Multiply(matrix, this);

    /// <summary>Replaces the transformation with its inverse.</summary>
    public void Invert()
    {
        var determinant = Determinant;
        if (Math.Abs(determinant) < InversionThreshold)
        {
            throw new InvalidOperationException("The matrix does not have an inverse.");
        }

        if (_type == MatrixTypes.Identity)
        {
            return;
        }

        if (_type == MatrixTypes.Translation)
        {
            _offsetX = -_offsetX;
            _offsetY = -_offsetY;
            return;
        }

        if (_type == MatrixTypes.Scaling)
        {
            _m11 = 1 / _m11;
            _m22 = 1 / _m22;
            return;
        }

        if (_type == (MatrixTypes.Scaling | MatrixTypes.Translation))
        {
            _m11 = 1 / _m11;
            _m22 = 1 / _m22;
            _offsetX = -_offsetX * _m11;
            _offsetY = -_offsetY * _m22;
            return;
        }

        InvertUnknown(determinant);
    }

    /// <summary>Replaces the transformation with identity.</summary>
    public void SetIdentity() => _type = MatrixTypes.Identity;

    /// <summary>Appends a rotation, measured in degrees.</summary>
    /// <param name="angle">The rotation angle.</param>
    public void Rotate(double angle) => Append(CreateRotation(angle));

    /// <summary>Prepends a rotation, measured in degrees.</summary>
    /// <param name="angle">The rotation angle.</param>
    public void RotatePrepend(double angle) => Prepend(CreateRotation(angle));

    /// <summary>Appends a rotation about a center.</summary>
    /// <param name="angle">The rotation angle in degrees.</param>
    /// <param name="centerX">The horizontal center.</param>
    /// <param name="centerY">The vertical center.</param>
    public void RotateAt(double angle, double centerX, double centerY) => Append(CreateRotation(angle, centerX, centerY));

    /// <summary>Prepends a rotation about a center.</summary>
    /// <param name="angle">The rotation angle in degrees.</param>
    /// <param name="centerX">The horizontal center.</param>
    /// <param name="centerY">The vertical center.</param>
    public void RotateAtPrepend(double angle, double centerX, double centerY) => Prepend(CreateRotation(angle, centerX, centerY));

    /// <summary>Appends scaling about the origin.</summary>
    /// <param name="scaleX">The horizontal factor.</param>
    /// <param name="scaleY">The vertical factor.</param>
    public void Scale(double scaleX, double scaleY) => Append(CreateScale(scaleX, scaleY));

    /// <summary>Prepends scaling about the origin.</summary>
    /// <param name="scaleX">The horizontal factor.</param>
    /// <param name="scaleY">The vertical factor.</param>
    public void ScalePrepend(double scaleX, double scaleY) => Prepend(CreateScale(scaleX, scaleY));

    /// <summary>Appends scaling about a center.</summary>
    /// <param name="scaleX">The horizontal factor.</param>
    /// <param name="scaleY">The vertical factor.</param>
    /// <param name="centerX">The horizontal center.</param>
    /// <param name="centerY">The vertical center.</param>
    public void ScaleAt(double scaleX, double scaleY, double centerX, double centerY) => Append(CreateScale(scaleX, scaleY, centerX, centerY));

    /// <summary>Prepends scaling about a center.</summary>
    /// <param name="scaleX">The horizontal factor.</param>
    /// <param name="scaleY">The vertical factor.</param>
    /// <param name="centerX">The horizontal center.</param>
    /// <param name="centerY">The vertical center.</param>
    public void ScaleAtPrepend(double scaleX, double scaleY, double centerX, double centerY) => Prepend(CreateScale(scaleX, scaleY, centerX, centerY));

    /// <summary>Appends skew angles measured in degrees.</summary>
    /// <param name="skewX">The horizontal angle.</param>
    /// <param name="skewY">The vertical angle.</param>
    public void Skew(double skewX, double skewY) => Append(CreateSkew(skewX, skewY));

    /// <summary>Prepends skew angles measured in degrees.</summary>
    /// <param name="skewX">The horizontal angle.</param>
    /// <param name="skewY">The vertical angle.</param>
    public void SkewPrepend(double skewX, double skewY) => Prepend(CreateSkew(skewX, skewY));

    /// <summary>Appends a displacement.</summary>
    /// <param name="offsetX">The horizontal displacement.</param>
    /// <param name="offsetY">The vertical displacement.</param>
    public void Translate(double offsetX, double offsetY)
    {
        if (_type == MatrixTypes.Identity)
        {
            this = CreateTranslation(offsetX, offsetY);
            return;
        }

        _offsetX += offsetX;
        _offsetY += offsetY;
        AddType(MatrixTypes.Translation);
    }

    /// <summary>Prepends a displacement.</summary>
    /// <param name="offsetX">The horizontal displacement.</param>
    /// <param name="offsetY">The vertical displacement.</param>
    public void TranslatePrepend(double offsetX, double offsetY) => Prepend(CreateTranslation(offsetX, offsetY));

    /// <summary>Transforms a point, including translation.</summary>
    /// <param name="point">The point.</param>
    /// <returns>The transformed point.</returns>
    public Point Transform(Point point)
    {
        return _type switch
        {
            MatrixTypes.Identity => point,
            MatrixTypes.Translation => new(point.X + _offsetX, point.Y + _offsetY),
            MatrixTypes.Scaling => new(point.X * _m11, point.Y * _m22),
            MatrixTypes.Scaling | MatrixTypes.Translation => new((point.X * _m11) + _offsetX, (point.Y * _m22) + _offsetY),
            _ => new((point.X * _m11) + ((point.Y * _m21) + _offsetX), (point.Y * _m22) + ((point.X * _m12) + _offsetY)),
        };
    }

    /// <summary>Transforms a vector without translation.</summary>
    /// <param name="vector">The vector.</param>
    /// <returns>The transformed vector.</returns>
    public Vector Transform(Vector vector)
    {
        return _type switch
        {
            MatrixTypes.Identity or MatrixTypes.Translation => vector,
            MatrixTypes.Scaling or (MatrixTypes.Scaling | MatrixTypes.Translation) => new(vector.X * _m11, vector.Y * _m22),
            _ => new((vector.X * _m11) + (vector.Y * _m21), (vector.Y * _m22) + (vector.X * _m12)),
        };
    }

    /// <summary>Transforms an array of points in place.</summary>
    /// <param name="points">The points, or null.</param>
    public void Transform(Point[] points)
    {
        if (points is null)
        {
            return;
        }

        for (var index = 0; index < points.Length; index++)
        {
            points[index] = Transform(points[index]);
        }
    }

    /// <summary>Transforms an array of vectors in place.</summary>
    /// <param name="vectors">The vectors, or null.</param>
    public void Transform(Vector[] vectors)
    {
        if (vectors is null)
        {
            return;
        }

        for (var index = 0; index < vectors.Length; index++)
        {
            vectors[index] = Transform(vectors[index]);
        }
    }

    /// <summary>Compares values, treating matching NaNs as equal.</summary>
    /// <param name="value">The other transformation.</param>
    /// <returns>Whether all coefficients match.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1473", Justification = "Value equality must preserve exact coefficient and NaN semantics.")]
    public bool Equals(Matrix value) => M11.Equals(value.M11) && M12.Equals(value.M12) && M21.Equals(value.M21)
        && M22.Equals(value.M22) && OffsetX.Equals(value.OffsetX) && OffsetY.Equals(value.OffsetY);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "WPF names this argument o.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "WPF names this argument o.")]
    public override bool Equals(object o) => o is Matrix matrix && Equals(matrix);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1482", Justification = "A mutable value type is copied into keyed collections; its hash represents the copied coefficients.")]
    public override int GetHashCode() => M11.GetHashCode() ^ M12.GetHashCode() ^ M21.GetHashCode() ^ M22.GetHashCode() ^ OffsetX.GetHashCode() ^ OffsetY.GetHashCode();

    /// <inheritdoc/>
    public override string ToString() => ToString(CultureInfo.CurrentCulture);

    /// <summary>Formats coefficients using the requested numeric culture.</summary>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The coefficients, or Identity.</returns>
    public string ToString(IFormatProvider provider) => ((IFormattable)this).ToString(null, provider);

    /// <summary>Transforms visual bounds using WPF's retained matrix classification and arithmetic order.</summary>
    /// <param name="bounds">The bounds in the visual's local coordinates.</param>
    /// <returns>The transformed axis-aligned bounds.</returns>
    internal Rect TransformVisualBounds(Rect bounds)
    {
        if (bounds.IsEmpty || _type == MatrixTypes.Identity)
        {
            return bounds;
        }

        // Off-diagonal setters retain the general path even when both coefficients are zero.
        if (_type == MatrixTypes.Unknown)
        {
            var topLeft = Transform(bounds.TopLeft);
            var topRight = Transform(bounds.TopRight);
            var bottomRight = Transform(bounds.BottomRight);
            var bottomLeft = Transform(bounds.BottomLeft);
            var left = Math.Min(Math.Min(topLeft.X, topRight.X), Math.Min(bottomRight.X, bottomLeft.X));
            var top = Math.Min(Math.Min(topLeft.Y, topRight.Y), Math.Min(bottomRight.Y, bottomLeft.Y));
            var right = Math.Max(Math.Max(topLeft.X, topRight.X), Math.Max(bottomRight.X, bottomLeft.X));
            var bottom = Math.Max(Math.Max(topLeft.Y, topRight.Y), Math.Max(bottomRight.Y, bottomLeft.Y));
            return new(left, top, right - left, bottom - top);
        }

        var (x, y, width, height) = bounds;
        if ((_type & MatrixTypes.Scaling) != 0)
        {
            x *= _m11;
            y *= _m22;
            width *= _m11;
            height *= _m22;
            if (width < 0)
            {
                x += width;
                width = -width;
            }

            if (height < 0)
            {
                y += height;
                height = -height;
            }
        }

        if ((_type & MatrixTypes.Translation) != 0)
        {
            x += _offsetX;
            y += _offsetY;
        }

        return new(x, y, width, height);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "WPF declares this explicit formatting parameter as provider.")]
    string IFormattable.ToString(string format, IFormatProvider provider)
    {
        if (IsIdentity)
        {
            return "Identity";
        }

        var separator = NumberFormatInfo.GetInstance(provider).NumberDecimalSeparator.StartsWith(',') ? ';' : ',';
        var template = string.Concat("{0:", format, "}{1}{2:", format, "}{1}{3:", format, "}{1}{4:", format, "}{1}{5:", format, "}{1}{6:", format, "}");
        return string.Format(provider, template, M11, separator, M12, M21, M22, OffsetX, OffsetY);
    }

    /// <summary>Composes a leading translation using WPF's general offset arithmetic.</summary>
    /// <param name="first">The translation.</param>
    /// <param name="second">The following transform.</param>
    /// <returns>The composite transformation.</returns>
    private static Matrix MultiplyTranslation(Matrix first, Matrix second)
    {
        second._offsetX = (first._offsetX * second._m11) + (first._offsetY * second._m21) + second._offsetX;
        second._offsetY = (first._offsetX * second._m12) + (first._offsetY * second._m22) + second._offsetY;
        second.AddType(MatrixTypes.Scaling | MatrixTypes.Translation);
        return second;
    }

    /// <summary>Composes the remaining specialized scaling and general arithmetic paths.</summary>
    /// <param name="first">The preceding transform.</param>
    /// <param name="second">The following transform.</param>
    /// <returns>The composite transformation.</returns>
    private static Matrix MultiplyLinear(Matrix first, Matrix second)
    {
        if (first._type == MatrixTypes.Unknown || second._type == MatrixTypes.Unknown)
        {
            return MultiplyUnknown(first, second);
        }

        first._m11 *= second._m11;
        first._m22 *= second._m22;
        if (first._type == MatrixTypes.Scaling)
        {
            if (second._type != MatrixTypes.Scaling)
            {
                first._offsetX = second._offsetX;
                first._offsetY = second._offsetY;
                first._type = MatrixTypes.Scaling | MatrixTypes.Translation;
            }
        }
        else if (second._type == MatrixTypes.Scaling)
        {
            first._offsetX *= second._m11;
            first._offsetY *= second._m22;
        }
        else
        {
            first._offsetX = (second._m11 * first._offsetX) + second._offsetX;
            first._offsetY = (second._m22 * first._offsetY) + second._offsetY;
        }

        return first;
    }

    /// <summary>Composes general matrices and reclassifies the resulting coefficients as WPF does.</summary>
    /// <param name="first">The preceding transform.</param>
    /// <param name="second">The following transform.</param>
    /// <returns>The composite transformation.</returns>
    private static Matrix MultiplyUnknown(Matrix first, Matrix second) => new(
        (first._m11 * second._m11) + (first._m12 * second._m21),
        (first._m11 * second._m12) + (first._m12 * second._m22),
        (first._m21 * second._m11) + (first._m22 * second._m21),
        (first._m21 * second._m12) + (first._m22 * second._m22),
        (first._offsetX * second._m11) + (first._offsetY * second._m21) + second._offsetX,
        (first._offsetX * second._m12) + (first._offsetY * second._m22) + second._offsetY);

    /// <summary>Creates a rotation about the origin with the general arithmetic path.</summary>
    /// <param name="angle">The angle in degrees.</param>
    /// <returns>The rotation.</returns>
    private static Matrix CreateRotation(double angle) => CreateRotation(angle, 0, 0);

    /// <summary>Creates a rotation about a center with the general arithmetic path.</summary>
    /// <param name="angle">The angle in degrees.</param>
    /// <param name="centerX">The horizontal center.</param>
    /// <param name="centerY">The vertical center.</param>
    /// <returns>The rotation.</returns>
    private static Matrix CreateRotation(double angle, double centerX, double centerY)
    {
        var radians = (angle % FullTurnDegrees) * (Math.PI / HalfTurnDegrees);
        var cosine = Math.Cos(radians);
        var sine = Math.Sin(radians);
        return new(
            cosine,
            sine,
            -sine,
            cosine,
            (centerX * (1 - cosine)) + (centerY * sine),
            (centerY * (1 - cosine)) - (centerX * sine))
        {
            _type = MatrixTypes.Unknown,
        };
    }

    /// <summary>Creates scaling about the origin, retaining scaling even for unit factors.</summary>
    /// <param name="scaleX">The horizontal factor.</param>
    /// <param name="scaleY">The vertical factor.</param>
    /// <returns>The scaling transformation.</returns>
    private static Matrix CreateScale(double scaleX, double scaleY) => new(scaleX, 0, 0, scaleY, 0, 0)
    {
        _type = MatrixTypes.Scaling,
    };

    /// <summary>Creates scaling about a center, retaining both scaling and translation.</summary>
    /// <param name="scaleX">The horizontal factor.</param>
    /// <param name="scaleY">The vertical factor.</param>
    /// <param name="centerX">The horizontal center.</param>
    /// <param name="centerY">The vertical center.</param>
    /// <returns>The scaling transformation.</returns>
    private static Matrix CreateScale(double scaleX, double scaleY, double centerX, double centerY) =>
        new(scaleX, 0, 0, scaleY, centerX - (scaleX * centerX), centerY - (scaleY * centerY))
        {
            _type = MatrixTypes.Scaling | MatrixTypes.Translation,
        };

    /// <summary>Creates a skew retaining the general arithmetic path even for zero angles.</summary>
    /// <param name="skewX">The horizontal angle in degrees.</param>
    /// <param name="skewY">The vertical angle in degrees.</param>
    /// <returns>The skew transformation.</returns>
    private static Matrix CreateSkew(double skewX, double skewY) =>
        new(1, Math.Tan((skewY % FullTurnDegrees) * (Math.PI / HalfTurnDegrees)), Math.Tan((skewX % FullTurnDegrees) * (Math.PI / HalfTurnDegrees)), 1, 0, 0)
        {
            _type = MatrixTypes.Unknown,
        };

    /// <summary>Creates a translation retaining its arithmetic path even for zero offsets.</summary>
    /// <param name="offsetX">The horizontal displacement.</param>
    /// <param name="offsetY">The vertical displacement.</param>
    /// <returns>The translation.</returns>
    private static Matrix CreateTranslation(double offsetX, double offsetY) => new(1, 0, 0, 1, offsetX, offsetY)
    {
        _type = MatrixTypes.Translation,
    };

    /// <summary>Materializes the distinguished identity before component mutation.</summary>
    private void Initialize()
    {
        if (_type != MatrixTypes.Identity)
        {
            return;
        }

        this = new(1, 0, 0, 1, 0, 0);
    }

    /// <summary>Adds a specialization without changing an unknown matrix's history.</summary>
    /// <param name="type">The specialization to add.</param>
    private void AddType(MatrixTypes type)
    {
        if (_type == MatrixTypes.Unknown)
        {
            return;
        }

        _type |= type;
    }

    /// <summary>Classifies coefficients only when the public coefficient constructor is used.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1473", Justification = "WPF classifies exact zero and unit coefficients.")]
    private void DeriveMatrixTypes()
    {
        if (_m12 != 0 || _m21 != 0)
        {
            _type = MatrixTypes.Unknown;
            return;
        }

        _type = _m11 == 1 && _m22 == 1 ? MatrixTypes.Identity : MatrixTypes.Scaling;
        if (_offsetX == 0 && _offsetY == 0)
        {
            return;
        }

        _type |= MatrixTypes.Translation;
    }

    /// <summary>Inverts a general matrix while retaining its general arithmetic path.</summary>
    /// <param name="determinant">The previously computed determinant.</param>
    private void InvertUnknown(double determinant)
    {
        var inverse = 1 / determinant;
        this = new(
            _m22 * inverse,
            -_m12 * inverse,
            -_m21 * inverse,
            _m11 * inverse,
            ((_m21 * _offsetY) - (_offsetX * _m22)) * inverse,
            ((_offsetX * _m12) - (_m11 * _offsetY)) * inverse)
        {
            _type = MatrixTypes.Unknown,
        };
    }
}
