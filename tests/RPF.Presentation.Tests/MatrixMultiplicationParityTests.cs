// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks source-derived WindowsBase Matrix arithmetic paths and their observable history.</summary>
public sealed class MatrixMultiplicationParityTests
{
    /// <summary>The horizontal scale used by the finite fixtures.</summary>
    private const double HorizontalScale = 2;

    /// <summary>The vertical scale used by the finite fixtures.</summary>
    private const double VerticalScale = 3;

    /// <summary>The horizontal displacement used by the fixtures.</summary>
    private const double HorizontalOffset = 5;

    /// <summary>The vertical displacement used by the fixtures.</summary>
    private const double VerticalOffset = 7;

    /// <summary>The general matrix's second diagonal coefficient.</summary>
    private const double GeneralDiagonal = 11;

    /// <summary>All five source type paths compose in the public row-vector order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FiniteTypePairsComposePointsInRowVectorOrder()
    {
        Matrix[] paths = [Matrix.Identity, new(1, 0, 0, 1, HorizontalOffset, VerticalOffset),
            new(HorizontalScale, 0, 0, VerticalScale, 0, 0),
            new(HorizontalScale, 0, 0, VerticalScale, HorizontalOffset, VerticalOffset),
            new(HorizontalScale, VerticalScale, HorizontalOffset, GeneralDiagonal, HorizontalOffset, VerticalOffset)];
        foreach (var first in paths)
        {
            foreach (var second in paths)
            {
                var expectedOrigin = second.Transform(first.Transform(new Point(0, 0)));
                var expectedX = second.Transform(first.Transform(new Point(1, 0)));
                var expectedY = second.Transform(first.Transform(new Point(0, 1)));
                var value = Matrix.Multiply(first, second);
                await Coefficients(
                    value,
                    expectedX.X - expectedOrigin.X,
                    expectedX.Y - expectedOrigin.Y,
                    expectedY.X - expectedOrigin.X,
                    expectedY.Y - expectedOrigin.Y,
                    expectedOrigin.X,
                    expectedOrigin.Y);
                var appended = first;
                appended.Append(second);
                var prepended = second;
                prepended.Prepend(first);
                await Assert.That(appended).IsEqualTo(value);
                await Assert.That(prepended).IsEqualTo(value);
                await Assert.That(first * second).IsEqualTo(value);
            }
        }
    }

    /// <summary>Translation dispatch copies the linear part without spreading a skew NaN.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SkewTransformRetainsFiniteLinearCoefficientsAndVerticalOffset()
    {
        foreach (var angle in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            await Coefficients(new SkewTransform(angle, 0, 1, 0).Value, 1, 0, double.NaN, 1, double.NaN, 0);
            await Coefficients(new SkewTransform(angle, 0).Value, 1, 0, double.NaN, 1, 0, 0);
        }

        var skew = Matrix.Identity;
        skew.Skew(double.NaN, 0);
        await Coefficients(Matrix.Multiply(skew, new(1, 0, 0, 1, HorizontalOffset, VerticalOffset)), 1, 0, double.NaN, 1, HorizontalOffset, VerticalOffset);
        await Coefficients(Matrix.Multiply(new(1, 0, 0, 1, 1, 0), skew), 1, 0, double.NaN, 1, double.NaN, 0);
    }

    /// <summary>Scaling-only paths omit absent offsets, whereas retained translation evaluates them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScalingAndTranslationHistoryControlNonfiniteProducts()
    {
        var scaling = new Matrix(HorizontalScale, 0, 0, VerticalScale, 0, 0);
        var infinite = new Matrix(double.PositiveInfinity, 0, 0, double.NegativeInfinity, 0, 0);
        await Coefficients(Matrix.Multiply(scaling, infinite), double.PositiveInfinity, 0, 0, double.NegativeInfinity, 0, 0);
        scaling.Translate(0, 0);
        await Coefficients(Matrix.Multiply(scaling, infinite), double.PositiveInfinity, 0, 0, double.NegativeInfinity, double.NaN, double.NaN);
        var translation = Matrix.Identity;
        translation.Translate(0, 0);
        await Coefficients(Matrix.Multiply(translation, infinite), double.PositiveInfinity, 0, 0, double.NegativeInfinity, double.NaN, double.NaN);
        await Coefficients(Matrix.Multiply(infinite, translation), double.PositiveInfinity, 0, 0, double.NegativeInfinity, 0, 0);
    }

    /// <summary>Identity-valued setter and factory histories retain source arithmetic dispatch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IdentityValuedOperationsRetainTheirArithmeticHistory()
    {
        var infinite = new Matrix(double.PositiveInfinity, 0, 0, 1, 0, 0);
        var explicitIdentity = new Matrix(1, -0.0, -0.0, 1, -0.0, -0.0);
        await Coefficients(Matrix.Multiply(explicitIdentity, infinite), double.PositiveInfinity, 0, 0, 1, 0, 0);
        var general = Matrix.Identity;
        general.M12 = 0;
        await Coefficients(Matrix.Multiply(general, infinite), double.PositiveInfinity, 0, double.NaN, 1, double.NaN, 0);
        general.SetIdentity();
        await Coefficients(Matrix.Multiply(general, infinite), double.PositiveInfinity, 0, 0, 1, 0, 0);
        general.Rotate(0);
        await Coefficients(Matrix.Multiply(general, infinite), double.PositiveInfinity, 0, double.NaN, 1, double.NaN, 0);
        general.SetIdentity();
        general.Skew(0, 0);
        await Coefficients(Matrix.Multiply(general, infinite), double.PositiveInfinity, 0, double.NaN, 1, double.NaN, 0);
        var scaling = Matrix.Identity;
        scaling.Scale(1, 1);
        await Coefficients(Matrix.Multiply(scaling, infinite), double.PositiveInfinity, 0, 0, 1, 0, 0);
        scaling.ScaleAt(1, 1, 0, 0);
        await Coefficients(Matrix.Multiply(scaling, infinite), double.PositiveInfinity, 0, 0, 1, double.NaN, 0);
    }

    /// <summary>Each coefficient setter retains its source specialization even when assigning identity values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IdentityCoefficientSettersRetainTheirSourcePaths()
    {
        var infinite = new Matrix(double.PositiveInfinity, 0, 0, 1, 0, 0);
        foreach (var value in new Matrix[] { new() { M11 = 1 }, new() { M22 = 1 } })
        {
            await Coefficients(value * infinite, double.PositiveInfinity, 0, 0, 1, 0, 0);
        }

        foreach (var value in new Matrix[] { new() { OffsetX = 0 }, new() { OffsetY = 0 } })
        {
            await Coefficients(value * infinite, double.PositiveInfinity, 0, 0, 1, double.NaN, 0);
        }

        foreach (var value in new Matrix[] { new() { M12 = 0 }, new() { M21 = 0 } })
        {
            await Coefficients(value * infinite, double.PositiveInfinity, 0, double.NaN, 1, double.NaN, 0);
        }
    }

    /// <summary>Specialized products retain stored negative zeros and avoid adding absent positive zeros.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SignedZerosFollowScalingAndIdentityShortcuts()
    {
        var negative = new Matrix(-0.0, -0.0, -0.0, VerticalScale, -0.0, -0.0);
        var scaling = new Matrix(HorizontalScale, 0, 0, VerticalScale, 0, 0);
        await Coefficients(Matrix.Multiply(negative, scaling), -0.0, -0.0, -0.0, VerticalScale * VerticalScale, -0.0, -0.0);
        await Coefficients(Matrix.Multiply(negative, Matrix.Identity), -0.0, -0.0, -0.0, VerticalScale, -0.0, -0.0);
        var reset = negative;
        reset.SetIdentity();
        reset.OffsetX = -0.0;
        await Coefficients(reset, 1, 0, 0, 1, -0.0, 0);
        reset.Invert();
        await Coefficients(reset, 1, 0, 0, 1, 0, -0.0);
    }

    /// <summary>Checks every coefficient, including the sign of zero; NaN payloads are intentionally ignored.</summary>
    /// <param name="value">The actual matrix.</param>
    /// <param name="m11">The first diagonal expectation.</param>
    /// <param name="m12">The first cross-axis expectation.</param>
    /// <param name="m21">The second cross-axis expectation.</param>
    /// <param name="m22">The second diagonal expectation.</param>
    /// <param name="offsetX">The horizontal displacement expectation.</param>
    /// <param name="offsetY">The vertical displacement expectation.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task Coefficients(Matrix value, double m11, double m12, double m21, double m22, double offsetX, double offsetY)
    {
        double[] actual = [value.M11, value.M12, value.M21, value.M22, value.OffsetX, value.OffsetY];
        double[] expected = [m11, m12, m21, m22, offsetX, offsetY];
        for (var index = 0; index < actual.Length; index++)
        {
            if (double.IsNaN(expected[index]))
            {
                await Assert.That(double.IsNaN(actual[index])).IsTrue();
            }
            else
            {
                await Assert.That(BitConverter.DoubleToInt64Bits(actual[index])).IsEqualTo(BitConverter.DoubleToInt64Bits(expected[index]));
            }
        }
    }
}
