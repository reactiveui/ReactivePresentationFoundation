// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Software;

/// <summary>Row-major 4x4 matrix math in the WPF convention: row vectors multiply matrices on the right.</summary>
internal static class ViewportMath
{
    /// <summary>The number of rows and columns.</summary>
    internal const int Dimension = 4;

    /// <summary>The number of matrix elements.</summary>
    internal const int Elements = 16;

    /// <summary>The element index of the translation x component.</summary>
    internal const int TranslationX = 12;

    /// <summary>The element index of the translation y component.</summary>
    internal const int TranslationY = 13;

    /// <summary>The element index of the translation z component.</summary>
    internal const int TranslationZ = 14;

    /// <summary>The width of a matrix augmented with the identity.</summary>
    private const int AugmentedWidth = Dimension + Dimension;

    /// <summary>The linear-light threshold below which the sRGB curve is a straight line.</summary>
    private const double LinearThreshold = 0.0031308;

    /// <summary>The slope of the straight part of the sRGB curve.</summary>
    private const double LinearSlope = 12.92;

    /// <summary>The scale of the curved part of the sRGB curve.</summary>
    private const double CurveScale = 1.055;

    /// <summary>The offset of the curved part of the sRGB curve.</summary>
    private const double CurveOffset = 0.055;

    /// <summary>The exponent denominator of the sRGB curve.</summary>
    private const double CurveGamma = 2.4;

    /// <summary>The offset of the second column within a row.</summary>
    private const int Column1 = 1;

    /// <summary>The offset of the third column within a row.</summary>
    private const int Column2 = 2;

    /// <summary>The element index of the start of the second row.</summary>
    private const int Row1 = 4;

    /// <summary>The element index of the start of the third row.</summary>
    private const int Row2 = 8;

    /// <summary>Gets the identity matrix.</summary>
    /// <returns>A new identity matrix.</returns>
    internal static double[] Identity() =>
    [
        1, 0, 0, 0,
        0, 1, 0, 0,
        0, 0, 1, 0,
        0, 0, 0, 1,
    ];

    /// <summary>Multiplies two matrices: the result applies <paramref name="first"/> then <paramref name="second"/> to a row vector.</summary>
    /// <param name="first">The matrix applied first.</param>
    /// <param name="second">The matrix applied second.</param>
    /// <returns>The product.</returns>
    internal static double[] Multiply(double[] first, double[] second)
    {
        var product = new double[Elements];
        for (var row = 0; row < Dimension; row++)
        {
            for (var column = 0; column < Dimension; column++)
            {
                var sum = 0D;
                for (var k = 0; k < Dimension; k++)
                {
                    sum += first[(row * Dimension) + k] * second[(k * Dimension) + column];
                }

                product[(row * Dimension) + column] = sum;
            }
        }

        return product;
    }

    /// <summary>Computes the determinant of the upper-left 3x3 block, whose sign says whether the matrix mirrors.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <returns>The determinant.</returns>
    internal static double Determinant3(double[] matrix) =>
        (matrix[0] * ((matrix[Row1 + Column1] * matrix[Row2 + Column2]) - (matrix[Row1 + Column2] * matrix[Row2 + Column1])))
        - (matrix[Column1] * ((matrix[Row1] * matrix[Row2 + Column2]) - (matrix[Row1 + Column2] * matrix[Row2])))
        + (matrix[Column2] * ((matrix[Row1] * matrix[Row2 + Column1]) - (matrix[Row1 + Column1] * matrix[Row2])));

    /// <summary>Requires every element to be finite after narrowing to single precision.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <exception cref="ViewportStatusException">An element is not finite.</exception>
    internal static void RequireNarrowable(double[] matrix)
    {
        foreach (var value in matrix)
        {
            ViewportStatusException.Require(double.IsFinite(value) && float.IsFinite((float)value), ViewportStatus.InvalidArgument);
        }
    }

    /// <summary>Inverts an affine matrix (last column 0, 0, 0, 1) by Gauss-Jordan elimination.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <returns>The inverse.</returns>
    /// <exception cref="ViewportStatusException">The matrix is projective, singular or not finite.</exception>
    internal static double[] AffineInverse(double[] matrix)
    {
        RequireNarrowable(matrix);
        ViewportStatusException.Require(matrix[3] is 0 && matrix[7] is 0 && matrix[11] is 0 && matrix[15] is 1, ViewportStatus.Unsupported);
        var augmented = new double[Dimension][];
        for (var row = 0; row < Dimension; row++)
        {
            augmented[row] = new double[AugmentedWidth];
            Array.Copy(matrix, row * Dimension, augmented[row], 0, Dimension);
            augmented[row][row + Dimension] = 1;
        }

        for (var column = 0; column < Dimension; column++)
        {
            EliminateColumn(augmented, column);
        }

        var inverse = new double[Elements];
        for (var row = 0; row < Dimension; row++)
        {
            Array.Copy(augmented[row], Dimension, inverse, row * Dimension, Dimension);
        }

        RequireNarrowable(inverse);
        return inverse;
    }

    /// <summary>Encodes a linear-light value with the sRGB transfer curve.</summary>
    /// <param name="value">The linear value; clamped to zero through one.</param>
    /// <returns>The encoded value.</returns>
    internal static double SrgbEncode(double value)
    {
        return SrgbLighting(Math.Clamp(value, 0, 1));
    }

    /// <summary>Encodes nonnegative linear light without clipping intensities above one.</summary>
    /// <param name="value">The nonnegative linear-light value.</param>
    /// <returns>The sRGB lighting value.</returns>
    internal static double SrgbLighting(double value) =>
        value <= LinearThreshold ? LinearSlope * value : (CurveScale * Math.Pow(value, 1 / CurveGamma)) - CurveOffset;

    /// <summary>Eliminates one column of the augmented matrix with partial pivoting.</summary>
    /// <param name="augmented">The matrix and the identity side by side, one array per row.</param>
    /// <param name="column">The pivot column.</param>
    private static void EliminateColumn(double[][] augmented, int column)
    {
        var pivot = column;
        for (var row = column + 1; row < Dimension; row++)
        {
            if (Math.Abs(augmented[row][column]) > Math.Abs(augmented[pivot][column]))
            {
                pivot = row;
            }
        }

        ViewportStatusException.Require(augmented[pivot][column] is not 0, ViewportStatus.Unsupported);
        (augmented[column], augmented[pivot]) = (augmented[pivot], augmented[column]);
        var divisor = augmented[column][column];
        for (var index = 0; index < AugmentedWidth; index++)
        {
            augmented[column][index] /= divisor;
        }

        for (var row = 0; row < Dimension; row++)
        {
            if (row != column)
            {
                SubtractRow(augmented[row], augmented[column], augmented[row][column]);
            }
        }
    }

    /// <summary>Subtracts a multiple of one row from another.</summary>
    /// <param name="target">The row to change.</param>
    /// <param name="source">The row to subtract.</param>
    /// <param name="factor">The multiple.</param>
    private static void SubtractRow(double[] target, double[] source, double factor)
    {
        for (var index = 0; index < AugmentedWidth; index++)
        {
            target[index] -= factor * source[index];
        }
    }
}
