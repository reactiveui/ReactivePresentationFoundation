// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Media;

/// <summary>Combines the Top DICT and Font DICT matrices of a CFF font into the design-unit transform of its glyphs.</summary>
internal sealed partial class OpenTypeCffFont
{
    /// <summary>The CFF default font matrix, a thousandth of an em per unit.</summary>
    private const double DefaultMatrixScale = 0.001;

    /// <summary>Reads the six operands of a FontMatrix entry.</summary>
    /// <param name="values">The decoded operands.</param>
    /// <returns>The matrix, which maps charstring units to the em square.</returns>
    private static EmMatrix ReadEmMatrix(ReadOnlySpan<double> values)
    {
        const int matrixOperands = 6;
        Require(values.Length == matrixOperands, "Invalid CFF FontMatrix entry.");
        var matrix = new EmMatrix(values[0], values[1], values[2], values[3], values[4], values[5]);
        Require(double.IsFinite(matrix.Determinant) && !IsZero(matrix.Determinant), "Singular or nonfinite CFF FontMatrix.");
        return matrix;
    }

    /// <summary>Combines the matrices of a glyph's Top DICT and Font DICT and expresses the result in design units.</summary>
    /// <param name="top">The Top DICT matrix, or null when omitted.</param>
    /// <param name="fontDictionary">The Font DICT matrix, or null when omitted.</param>
    /// <param name="unitsPerEm">The units per em from the OpenType head table.</param>
    /// <param name="omittedIsDesignUnits">Whether the absence of both matrices means that charstring units are design units (CFF1) rather than thousandths of an em (CFF2).</param>
    /// <returns>A uniform scale when the combined matrix is a plain scale, or else the full matrix.</returns>
    /// <remarks>
    /// The CFF specification concatenates a Font DICT matrix with the Top DICT matrix, the Font DICT matrix applied first.
    /// A matrix that is the reciprocal of the units per em, exactly or written with four to nine significant digits, is the identity.
    /// </remarks>
    private static (double Scale, DesignMatrix? Matrix) ResolveDesign(EmMatrix? top, EmMatrix? fontDictionary, ushort unitsPerEm, bool omittedIsDesignUnits)
    {
        EmMatrix combined;
        if (top is { } topMatrix && fontDictionary is { } fontMatrix)
        {
            combined = fontMatrix.Then(topMatrix);
        }
        else if ((top ?? fontDictionary) is { } single)
        {
            combined = single;
        }
        else if (omittedIsDesignUnits)
        {
            return (1, null);
        }
        else
        {
            combined = new(DefaultMatrixScale, 0, 0, DefaultMatrixScale, 0, 0);
        }

        return combined.IsUniformScale
            ? (GetUniformDesignScale(combined.A, unitsPerEm), null)
            : (1, new(combined.A * unitsPerEm, combined.B * unitsPerEm, combined.C * unitsPerEm, combined.D * unitsPerEm, combined.E * unitsPerEm, combined.F * unitsPerEm));
    }

    /// <summary>Converts the diagonal of a uniform matrix to the scale from charstring units to design units.</summary>
    /// <param name="diagonal">The matrix diagonal.</param>
    /// <param name="unitsPerEm">The units per em from the OpenType head table.</param>
    /// <returns>The scale; one for the reciprocal of the units per em.</returns>
    private static double GetUniformDesignScale(double diagonal, ushort unitsPerEm)
    {
        var reciprocal = 1D / unitsPerEm;
        if (SameValue(diagonal, reciprocal) || IsRoundedReciprocal(diagonal, unitsPerEm))
        {
            return 1;
        }

        foreach (var scale in SupportedCustomDesignScales)
        {
            if (SameValue(diagonal, scale / unitsPerEm))
            {
                return scale;
            }
        }

        return diagonal * unitsPerEm;
    }

    /// <summary>Checks whether two values are the same double, bit for bit.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>Whether the values are identical.</returns>
    private static bool SameValue(double left, double right) => BitConverter.DoubleToInt64Bits(left) == BitConverter.DoubleToInt64Bits(right);

    /// <summary>Checks whether a value is zero of either sign.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether the value is zero.</returns>
    private static bool IsZero(double value) => (BitConverter.DoubleToInt64Bits(value) & long.MaxValue) == 0;

    /// <summary>Checks whether a diagonal is the reciprocal of the units per em written as a decimal with a limited number of significant digits.</summary>
    /// <param name="diagonal">The matrix diagonal.</param>
    /// <param name="unitsPerEm">The units per em from the OpenType head table.</param>
    /// <returns>Whether the diagonal is exactly the reciprocal rounded to four to nine significant digits.</returns>
    private static bool IsRoundedReciprocal(double diagonal, ushort unitsPerEm)
    {
        const int minimumDigits = 4;
        const int maximumDigits = 9;
        var reciprocal = 1D / unitsPerEm;
        for (var digits = minimumDigits; digits <= maximumDigits; digits++)
        {
            var rounded = double.Parse(reciprocal.ToString($"G{digits}", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
            if (SameValue(diagonal, rounded))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A font matrix that maps charstring units to the em square.</summary>
    /// <param name="A">The horizontal scale.</param>
    /// <param name="B">The vertical shear of the x axis.</param>
    /// <param name="C">The horizontal shear of the y axis.</param>
    /// <param name="D">The vertical scale.</param>
    /// <param name="E">The horizontal translation.</param>
    /// <param name="F">The vertical translation.</param>
    private readonly record struct EmMatrix(double A, double B, double C, double D, double E, double F)
    {
        /// <summary>Gets the determinant of the linear part.</summary>
        internal double Determinant => (A * D) - (B * C);

        /// <summary>Gets whether the matrix scales both axes by the same value and neither shears nor translates.</summary>
        internal bool IsUniformScale => SameValue(A, D) && IsZero(B) && IsZero(C) && IsZero(E) && IsZero(F) && !IsZero(A);

        /// <summary>Concatenates this matrix with a matrix applied after it, as PostScript does.</summary>
        /// <param name="next">The matrix applied to the result of this one.</param>
        /// <returns>The combined matrix.</returns>
        internal EmMatrix Then(in EmMatrix next) => new(
            (A * next.A) + (B * next.C),
            (A * next.B) + (B * next.D),
            (C * next.A) + (D * next.C),
            (C * next.B) + (D * next.D),
            (E * next.A) + (F * next.C) + next.E,
            (E * next.B) + (F * next.D) + next.F);
    }

    /// <summary>A transform of glyph coordinates that is not a uniform scale, in design units.</summary>
    /// <param name="A">The horizontal scale.</param>
    /// <param name="B">The vertical shear of the x axis.</param>
    /// <param name="C">The horizontal shear of the y axis.</param>
    /// <param name="D">The vertical scale.</param>
    /// <param name="E">The horizontal translation.</param>
    /// <param name="F">The vertical translation.</param>
    private readonly record struct DesignMatrix(double A, double B, double C, double D, double E, double F);
}
