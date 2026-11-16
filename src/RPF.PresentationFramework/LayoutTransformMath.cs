// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/FrameworkElement.cs.
using System.Windows.Media;

namespace System.Windows;

/// <summary>Finds the largest local space rectangle whose transformed bounding box fits into given bounds (FindMaximalAreaLocalSpaceRect).</summary>
internal static class LayoutTransformMath
{
    /// <summary>The factor that places the optimum halfway to each intercept of the constraint lines.</summary>
    private const double Half = 0.5;

    /// <summary>The relative tolerance of the layout comparisons, WPF's DBL_EPSILON.</summary>
    private const double Epsilon = 2.2204460492503131e-016;

    /// <summary>The offset added to the magnitudes in the relative comparison.</summary>
    private const double ToleranceOffset = 10.0;

    /// <summary>Gets whether a value is zero within WPF's tolerance.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether the value is close to zero.</returns>
    internal static bool IsZero(double value) => Math.Abs(value) < ToleranceOffset * Epsilon;

    /// <summary>Gets whether a value is less than another and not close to it.</summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns>Whether the first value is less.</returns>
    internal static bool LessThan(double value1, double value2) => value1 < value2 && !AreClose(value1, value2);

    /// <summary>Gets whether two values are close within WPF's relative tolerance.</summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns>Whether the values are close.</returns>
    internal static bool AreClose(double value1, double value2)
    {
        if (double.IsInfinity(value1) || double.IsInfinity(value2))
        {
            return value1.CompareTo(value2) == 0;
        }

        var eps = (Math.Abs(value1) + Math.Abs(value2) + ToleranceOffset) * Epsilon;
        var delta = value1 - value2;
        return -eps < delta && eps > delta;
    }

    /// <summary>Gets whether the first value is greater than or close to the second.</summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns>Whether the first value is greater or close.</returns>
    internal static bool GreaterThanOrClose(double value1, double value2) => value1 > value2 || AreClose(value1, value2);

    /// <summary>Gets whether the first value is less than or close to the second.</summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns>Whether the first value is less or close.</returns>
    internal static bool LessThanOrClose(double value1, double value2) => value1 < value2 || AreClose(value1, value2);

    /// <summary>Gets whether two layout dimensions differ by no more than the fixed layout tolerance.</summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns>Whether the first value is less and not close.</returns>
    internal static bool FixedLessThan(double value1, double value2)
    {
        const double FixedEpsilon = 0.00000153;
        return value1 < value2 && value2 - value1 >= FixedEpsilon;
    }

    /// <summary>Finds the largest local space rectangle that fits into the bounds after the transform.</summary>
    /// <param name="matrix">The layout transform.</param>
    /// <param name="transformSpaceBounds">The bounds in the destination space.</param>
    /// <returns>The dimensions in local space of the maximal area rectangle.</returns>
    internal static Size FindMaximalAreaLocalSpaceRect(Matrix matrix, Size transformSpaceBounds)
    {
        // If either of the sizes is 0, return 0,0 to avoid doing math on an empty rect.
        if (IsZero(transformSpaceBounds.Width) || IsZero(transformSpaceBounds.Height))
        {
            return new(0, 0);
        }

        var constraints = CreateConstraints(transformSpaceBounds);
        if (constraints.XInfinite && constraints.YInfinite)
        {
            return new(double.PositiveInfinity, double.PositiveInfinity);
        }

        // Only nonsingular matrices are dealt with.
        if (!matrix.HasInverse)
        {
            return new(0, 0);
        }

        if (IsZero(matrix.M12) || IsZero(matrix.M21))
        {
            return FindForSkewFreeAxis(matrix, constraints);
        }

        return IsZero(matrix.M11) || IsZero(matrix.M22) ? FindForQuarterTurn(matrix, constraints) : FindForGeneralMatrix(matrix, constraints);
    }

    /// <summary>Finds the rectangle when b or c is zero, so a and d are not.</summary>
    /// <param name="matrix">The transform.</param>
    /// <param name="constraints">The constraints.</param>
    /// <returns>The local size.</returns>
    private static Size FindForSkewFreeAxis(Matrix matrix, Constraints constraints)
    {
        var heightByD = constraints.YInfinite ? double.PositiveInfinity : Math.Abs(constraints.Y / matrix.M22);
        var widthByA = constraints.XInfinite ? double.PositiveInfinity : Math.Abs(constraints.X / matrix.M11);
        if (IsZero(matrix.M12))
        {
            if (IsZero(matrix.M21))
            {
                // No constraint relation; use maximal width and height.
                return new(widthByA, heightByD);
            }

            // Maximizing under line (hIntercept = xConstr / c, wIntercept = xConstr / a), with h <= yConstr / d.
            var height = Math.Min(Half * Math.Abs(constraints.X / matrix.M21), heightByD);
            return new(widthByA - ((matrix.M21 * height) / matrix.M11), height);
        }

        // Maximizing under line (hIntercept = yConstr / d, wIntercept = yConstr / b), with w <= xConstr / a.
        var width = Math.Min(Half * Math.Abs(constraints.Y / matrix.M12), widthByA);
        return new(width, heightByD - ((matrix.M12 * width) / matrix.M22));
    }

    /// <summary>Finds the rectangle when a or d is zero, so b and c are not.</summary>
    /// <param name="matrix">The transform.</param>
    /// <param name="constraints">The constraints.</param>
    /// <returns>The local size.</returns>
    private static Size FindForQuarterTurn(Matrix matrix, Constraints constraints)
    {
        var heightByB = Math.Abs(constraints.Y / matrix.M12);
        var widthByC = Math.Abs(constraints.X / matrix.M21);
        if (IsZero(matrix.M11))
        {
            if (IsZero(matrix.M22))
            {
                // No constraint relation; use maximal width and height.
                return new(heightByB, widthByC);
            }

            // Maximizing under line (hIntercept = yConstr / d, wIntercept = yConstr / b), with h <= xConstr / c.
            var height = Math.Min(Half * Math.Abs(constraints.Y / matrix.M22), widthByC);
            return new(heightByB - ((matrix.M22 * height) / matrix.M12), height);
        }

        // Maximizing under line (hIntercept = xConstr / c, wIntercept = xConstr / a), with w <= yConstr / b.
        var width = Math.Min(Half * Math.Abs(constraints.X / matrix.M11), heightByB);
        return new(width, widthByC - ((matrix.M11 * width) / matrix.M21));
    }

    /// <summary>Finds the rectangle when all four matrix entries are nonzero.</summary>
    /// <param name="matrix">The transform.</param>
    /// <param name="constraints">The constraints.</param>
    /// <returns>The local size.</returns>
    private static Size FindForGeneralMatrix(Matrix matrix, Constraints constraints)
    {
        var widthByA = Math.Abs(constraints.X / matrix.M11);
        var widthByC = Math.Abs(constraints.X / matrix.M21);
        var heightByB = Math.Abs(constraints.Y / matrix.M12);
        var heightByD = Math.Abs(constraints.Y / matrix.M22);

        // The tightest constraint governs; the optimum is halfway to each intercept.
        var w = Math.Min(heightByB, widthByA) * Half;
        var h = Math.Min(widthByC, heightByD) * Half;
        var linesCross = (GreaterThanOrClose(widthByA, heightByB) && LessThanOrClose(widthByC, heightByD)) ||
            (LessThanOrClose(widthByA, heightByB) && GreaterThanOrClose(widthByC, heightByD));
        if (!linesCross)
        {
            return new(w, h);
        }

        // The constraint lines cross, so scale the shape up until it uses all the available area in at least one dimension.
        var childBoundsTr = Rect.Transform(new(0, 0, w, h), matrix);
        var expandFactor = Math.Min(constraints.X / childBoundsTr.Width, constraints.Y / childBoundsTr.Height);
        return double.IsNaN(expandFactor) || double.IsInfinity(expandFactor) ? new(w, h) : new(w * expandFactor, h * expandFactor);
    }

    /// <summary>Creates the constraints of a destination space, assuming a square for a one-dimensional constraint.</summary>
    /// <param name="bounds">The bounds in the destination space.</param>
    /// <returns>The constraints.</returns>
    private static Constraints CreateConstraints(Size bounds)
    {
        var widthInfinite = double.IsInfinity(bounds.Width);
        var heightInfinite = double.IsInfinity(bounds.Height);
        return new(widthInfinite ? bounds.Height : bounds.Width, heightInfinite ? bounds.Width : bounds.Height, widthInfinite, heightInfinite);
    }

    /// <summary>Holds the constraints of the destination space.</summary>
    /// <param name="X">The width constraint.</param>
    /// <param name="Y">The height constraint.</param>
    /// <param name="XInfinite">Whether the width constraint was infinite.</param>
    /// <param name="YInfinite">Whether the height constraint was infinite.</param>
    private readonly record struct Constraints(double X, double Y, bool XInfinite, bool YInfinite);
}
