// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Represents an affine transformation of two-dimensional points and vectors.</summary>
[TypeConverter(typeof(MatrixConverter))]
[ValueSerializer(typeof(Converters.MatrixValueSerializer))]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1066", Justification = "The canonical WPF Matrix implements IFormattable only.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "Canonical WPF value-type members do not carry readonly metadata.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1204", Justification = "Internal parsing helpers follow the public contract.")]
public struct Matrix : IFormattable
{
    /// <summary>The conversion divisor for degrees.</summary>
    private const double HalfTurnDegrees = 180;

    /// <summary>The number of degrees in a full turn.</summary>
    private const double FullTurnDegrees = 360;

    /// <summary>The absolute near-zero threshold used for invertibility.</summary>
    private const double InversionThreshold = 2.2204460492503131e-15;

    /// <summary>Whether storage has been initialized from the implicit identity.</summary>
    private bool _initialized;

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

    /// <summary>Initializes a new instance of the <see cref="Matrix"/> struct.</summary>
    /// <param name="m11">The first diagonal coefficient.</param>
    /// <param name="m12">The first row's second coefficient.</param>
    /// <param name="m21">The second row's first coefficient.</param>
    /// <param name="m22">The second diagonal coefficient.</param>
    /// <param name="offsetX">The horizontal displacement.</param>
    /// <param name="offsetY">The vertical displacement.</param>
    public Matrix(double m11, double m12, double m21, double m22, double offsetX, double offsetY)
    {
        _initialized = true;
        _m11 = m11;
        _m12 = m12;
        _m21 = m21;
        _m22 = m22;
        _offsetX = offsetX;
        _offsetY = offsetY;
    }

    /// <summary>Gets the identity transformation.</summary>
    public static Matrix Identity => default;

    /// <summary>Gets or sets the first diagonal coefficient.</summary>
    public double M11
    {
        get => _initialized ? _m11 : 1;
        set
        {
            Initialize();
            _m11 = value;
        }
    }

    /// <summary>Gets or sets the first row's second coefficient.</summary>
    public double M12
    {
        get => _m12;
        set
        {
            Initialize();
            _m12 = value;
        }
    }

    /// <summary>Gets or sets the second row's first coefficient.</summary>
    public double M21
    {
        get => _m21;
        set
        {
            Initialize();
            _m21 = value;
        }
    }

    /// <summary>Gets or sets the second diagonal coefficient.</summary>
    public double M22
    {
        get => _initialized ? _m22 : 1;
        set
        {
            Initialize();
            _m22 = value;
        }
    }

    /// <summary>Gets or sets the horizontal displacement.</summary>
    public double OffsetX
    {
        get => _offsetX;
        set
        {
            Initialize();
            _offsetX = value;
        }
    }

    /// <summary>Gets or sets the vertical displacement.</summary>
    public double OffsetY
    {
        get => _offsetY;
        set
        {
            Initialize();
            _offsetY = value;
        }
    }

    /// <summary>Gets whether the transformation leaves every point unchanged.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1473", Justification = "Identity requires exact canonical coefficients.")]
    public bool IsIdentity => M11 == 1 && M12 == 0 && M21 == 0 && M22 == 1 && OffsetX == 0 && OffsetY == 0;

    /// <summary>Gets the signed area multiplier.</summary>
    public double Determinant => IsDiagonal ? M11 * M22 : (M11 * M22) - (M12 * M21);

    /// <summary>Gets whether the matrix has an inverse under the WPF near-zero threshold.</summary>
    public bool HasInverse => !(Math.Abs(Determinant) < InversionThreshold);

    /// <summary>Gets whether the linear part has no cross-axis terms.</summary>
    private bool IsDiagonal => M12 == 0 && M21 == 0;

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
        if (trans1.IsIdentity)
        {
            return trans2;
        }

        if (trans2.IsIdentity)
        {
            return trans1;
        }

        return trans1.IsDiagonal && trans2.IsDiagonal
            ? new(
                trans1.M11 * trans2.M11,
                0,
                0,
                trans1.M22 * trans2.M22,
                (trans1.OffsetX * trans2.M11) + trans2.OffsetX,
                (trans1.OffsetY * trans2.M22) + trans2.OffsetY)
            : new(
                (trans1.M11 * trans2.M11) + (trans1.M12 * trans2.M21),
                (trans1.M11 * trans2.M12) + (trans1.M12 * trans2.M22),
                (trans1.M21 * trans2.M11) + (trans1.M22 * trans2.M21),
                (trans1.M21 * trans2.M12) + (trans1.M22 * trans2.M22),
                (trans1.OffsetX * trans2.M11) + (trans1.OffsetY * trans2.M21) + trans2.OffsetX,
                (trans1.OffsetX * trans2.M12) + (trans1.OffsetY * trans2.M22) + trans2.OffsetY);
    }

    /// <summary>Parses invariant coefficients or the Identity token.</summary>
    /// <param name="source">The text.</param>
    /// <returns>The transformation.</returns>
    public static Matrix Parse(string source) => Parse(source, CultureInfo.InvariantCulture);

    /// <summary>Appends a transformation.</summary>
    /// <param name="matrix">The following transformation.</param>
    public void Append(Matrix matrix) => this = Multiply(this, matrix);

    /// <summary>Prepends a transformation.</summary>
    /// <param name="matrix">The preceding transformation.</param>
    public void Prepend(Matrix matrix) => this = Multiply(matrix, this);

    /// <summary>Replaces the transformation with its inverse.</summary>
    public void Invert()
    {
        if (!HasInverse)
        {
            throw new InvalidOperationException("The matrix does not have an inverse.");
        }

        if (IsIdentity)
        {
            return;
        }

        if (IsDiagonal)
        {
            this = new(1 / M11, 0, 0, 1 / M22, -OffsetX / M11, -OffsetY / M22);
            return;
        }

        var determinant = Determinant;
        this = new(
            M22 / determinant,
            -M12 / determinant,
            -M21 / determinant,
            M11 / determinant,
            ((M21 * OffsetY) - (M22 * OffsetX)) / determinant,
            ((M12 * OffsetX) - (M11 * OffsetY)) / determinant);
    }

    /// <summary>Replaces the transformation with identity.</summary>
    public void SetIdentity() => this = default;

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
    public void Scale(double scaleX, double scaleY) => Append(new(scaleX, 0, 0, scaleY, 0, 0));

    /// <summary>Prepends scaling about the origin.</summary>
    /// <param name="scaleX">The horizontal factor.</param>
    /// <param name="scaleY">The vertical factor.</param>
    public void ScalePrepend(double scaleX, double scaleY) => Prepend(new(scaleX, 0, 0, scaleY, 0, 0));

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
    public void Translate(double offsetX, double offsetY) => Append(new(1, 0, 0, 1, offsetX, offsetY));

    /// <summary>Prepends a displacement.</summary>
    /// <param name="offsetX">The horizontal displacement.</param>
    /// <param name="offsetY">The vertical displacement.</param>
    public void TranslatePrepend(double offsetX, double offsetY) => Prepend(new(1, 0, 0, 1, offsetX, offsetY));

    /// <summary>Transforms a point, including translation.</summary>
    /// <param name="point">The point.</param>
    /// <returns>The transformed point.</returns>
    public Point Transform(Point point)
    {
        if (IsIdentity)
        {
            return point;
        }

        return IsDiagonal
            ? new((point.X * M11) + OffsetX, (point.Y * M22) + OffsetY)
            : new((point.X * M11) + OffsetX + (point.Y * M21), (point.X * M12) + OffsetY + (point.Y * M22));
    }

    /// <summary>Transforms a vector without translation.</summary>
    /// <param name="vector">The vector.</param>
    /// <returns>The transformed vector.</returns>
    public Vector Transform(Vector vector)
    {
        if (IsIdentity)
        {
            return vector;
        }

        return IsDiagonal
            ? new(vector.X * M11, vector.Y * M22)
            : new((vector.X * M11) + (vector.Y * M21), (vector.X * M12) + (vector.Y * M22));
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

    /// <summary>Parses coefficients for text conversion.</summary>
    /// <param name="source">The text.</param>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The transformation.</returns>
    internal static Matrix Parse(string source, IFormatProvider provider)
    {
        var remaining = source.AsSpan().Trim();
        if (remaining.SequenceEqual("Identity"))
        {
            return Identity;
        }

        var separator = NumberFormatInfo.GetInstance(provider).NumberDecimalSeparator.StartsWith(',') ? ';' : ',';
        Span<double> values = stackalloc double[6];
        for (var index = 0; index < values.Length; index++)
        {
            values[index] = ReadNumber(ref remaining, separator, provider);
            if (index < values.Length - 1 && !remaining.IsEmpty && remaining[0] == separator)
            {
                remaining = remaining[1..].TrimStart();
            }
        }

        if (!remaining.IsEmpty)
        {
            throw new InvalidOperationException("Unexpected matrix content.");
        }

        return new(values[0], values[1], values[2], values[3], values[4], values[5]);
    }

    /// <inheritdoc/>
    string IFormattable.ToString(string format, IFormatProvider formatProvider)
    {
        if (IsIdentity)
        {
            return "Identity";
        }

        var separator = NumberFormatInfo.GetInstance(formatProvider).NumberDecimalSeparator.StartsWith(',') ? ';' : ',';
        var template = string.Concat("{0:", format, "}{6}{1:", format, "}{6}{2:", format, "}{6}{3:", format, "}{6}{4:", format, "}{6}{5:", format, "}");
        return string.Format(formatProvider, template, M11, M12, M21, M22, OffsetX, OffsetY, separator);
    }

    /// <summary>Creates a rotation around the origin.</summary>
    /// <param name="angle">The angle in degrees.</param>
    /// <returns>The rotation.</returns>
    private static Matrix CreateRotation(double angle)
    {
        var radians = (angle % FullTurnDegrees) * (Math.PI / HalfTurnDegrees);
        var cosine = Math.Cos(radians);
        var sine = Math.Sin(radians);
        return new(cosine, sine, -sine, cosine, 0, 0);
    }

    /// <summary>Creates a rotation around a center.</summary>
    /// <param name="angle">The angle in degrees.</param>
    /// <param name="centerX">The horizontal center.</param>
    /// <param name="centerY">The vertical center.</param>
    /// <returns>The rotation.</returns>
    private static Matrix CreateRotation(double angle, double centerX, double centerY)
    {
        var rotation = CreateRotation(angle);
        rotation.OffsetX = (centerX * (1 - rotation.M11)) + (centerY * rotation.M12);
        rotation.OffsetY = (centerY * (1 - rotation.M22)) - (centerX * rotation.M12);
        return rotation;
    }

    /// <summary>Creates scaling around a center.</summary>
    /// <param name="scaleX">The horizontal factor.</param>
    /// <param name="scaleY">The vertical factor.</param>
    /// <param name="centerX">The horizontal center.</param>
    /// <param name="centerY">The vertical center.</param>
    /// <returns>The scaling transformation.</returns>
    private static Matrix CreateScale(double scaleX, double scaleY, double centerX, double centerY) =>
        new(scaleX, 0, 0, scaleY, centerX - (centerX * scaleX), centerY - (centerY * scaleY));

    /// <summary>Creates skew angles measured in degrees.</summary>
    /// <param name="skewX">The horizontal angle.</param>
    /// <param name="skewY">The vertical angle.</param>
    /// <returns>The skew transformation.</returns>
    private static Matrix CreateSkew(double skewX, double skewY) =>
        new(1, Math.Tan((skewY % FullTurnDegrees) * (Math.PI / HalfTurnDegrees)), Math.Tan((skewX % FullTurnDegrees) * (Math.PI / HalfTurnDegrees)), 1, 0, 0);

    /// <summary>Consumes one numeric coefficient.</summary>
    /// <param name="remaining">The unconsumed text.</param>
    /// <param name="separator">The list separator.</param>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The numeric coefficient.</returns>
    private static double ReadNumber(ref ReadOnlySpan<char> remaining, char separator, IFormatProvider provider)
    {
        var end = 0;
        while (end < remaining.Length && remaining[end] != separator && !char.IsWhiteSpace(remaining[end]))
        {
            end++;
        }

        if (end == 0)
        {
            throw new InvalidOperationException("A matrix requires six numbers.");
        }

        var value = double.Parse(remaining[..end], NumberStyles.Float, provider);
        remaining = remaining[end..].TrimStart();
        return value;
    }

    /// <summary>Materializes the default identity before component mutation.</summary>
    private void Initialize()
    {
        if (_initialized)
        {
            return;
        }

        _m11 = 1;
        _m22 = 1;
        _initialized = true;
    }
}
