// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks the bit patterns of path coordinates and bounds observed on WPF 10.0.13.</summary>
public sealed class PathGeometrySignedZeroContractTests
{
    /// <summary>The bit pattern of positive zero.</summary>
    private const long PositiveZero = 0;

    /// <summary>The bit pattern of negative zero.</summary>
    private const long NegativeZero = long.MinValue;

    /// <summary>The bit pattern of positive infinity.</summary>
    private const long PositiveInfinity = 0x7FF0000000000000L;

    /// <summary>The bit pattern of negative infinity.</summary>
    private const long NegativeInfinity = unchecked((long)0xFFF0000000000000UL);

    /// <summary>The bit pattern of a negative quiet NaN.</summary>
    private const long NegativeQuietNaN = unchecked((long)0xFFF8000000000000UL);

    /// <summary>Line bounds retain the first zero's sign and produce a positive-zero extent.</summary>
    /// <param name="startBits">The starting coordinate's bit pattern.</param>
    /// <param name="endBits">The ending coordinate's bit pattern.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(PositiveZero, PositiveZero)]
    [Arguments(PositiveZero, NegativeZero)]
    [Arguments(NegativeZero, PositiveZero)]
    [Arguments(NegativeZero, NegativeZero)]
    public Task BoundsOfZeroLinesPreservesFirstCoordinateSign(long startBits, long endBits) =>
        AssertAxisBounds(startBits, endBits, startBits, PositiveZero);

    /// <summary>Infinite endpoints determine the bounds while a zero minimum keeps its sign.</summary>
    /// <param name="startBits">The starting coordinate's bit pattern.</param>
    /// <param name="endBits">The ending coordinate's bit pattern.</param>
    /// <param name="minimumBits">The expected minimum's bit pattern.</param>
    /// <param name="extentBits">The expected extent's bit pattern.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(PositiveZero, PositiveInfinity, PositiveZero, PositiveInfinity)]
    [Arguments(NegativeZero, PositiveInfinity, NegativeZero, PositiveInfinity)]
    [Arguments(PositiveInfinity, PositiveZero, PositiveZero, PositiveInfinity)]
    [Arguments(PositiveInfinity, NegativeZero, NegativeZero, PositiveInfinity)]
    [Arguments(PositiveZero, NegativeInfinity, NegativeInfinity, PositiveInfinity)]
    [Arguments(NegativeZero, NegativeInfinity, NegativeInfinity, PositiveInfinity)]
    [Arguments(NegativeInfinity, PositiveZero, NegativeInfinity, PositiveInfinity)]
    [Arguments(NegativeInfinity, NegativeZero, NegativeInfinity, PositiveInfinity)]
    [Arguments(PositiveInfinity, NegativeInfinity, NegativeInfinity, PositiveInfinity)]
    [Arguments(NegativeInfinity, PositiveInfinity, NegativeInfinity, PositiveInfinity)]
    [Arguments(PositiveInfinity, PositiveInfinity, PositiveInfinity, NegativeQuietNaN)]
    [Arguments(NegativeInfinity, NegativeInfinity, NegativeInfinity, NegativeQuietNaN)]
    public Task BoundsOfInfiniteLinesPreservesBoundaryBits(long startBits, long endBits, long minimumBits, long extentBits) =>
        AssertAxisBounds(startBits, endBits, minimumBits, extentBits);

    /// <summary>Move-only figures retain both signed-zero coordinates and have positive-zero extents.</summary>
    /// <param name="horizontalBits">The horizontal coordinate's bit pattern.</param>
    /// <param name="verticalBits">The vertical coordinate's bit pattern.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(PositiveZero, PositiveZero)]
    [Arguments(PositiveZero, NegativeZero)]
    [Arguments(NegativeZero, PositiveZero)]
    [Arguments(NegativeZero, NegativeZero)]
    public async Task BoundsOfMoveOnlyFigurePreservesZeroSigns(long horizontalBits, long verticalBits)
    {
        var path = new PathGeometry([new PathFigure { StartPoint = new(ToDouble(horizontalBits), ToDouble(verticalBits)) }]);
        await AssertBounds(path.Bounds, horizontalBits, verticalBits, PositiveZero, PositiveZero);
    }

    /// <summary>Path geometry retains manually supplied negative zeros in figures and segments.</summary>
    /// <param name="copy">Whether to copy the path before reading it.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PathCoordinatesPreserveNegativeZero(bool copy)
    {
        var zero = new Point(ToDouble(NegativeZero), ToDouble(NegativeZero));
        var path = new PathGeometry([new PathFigure(zero, [new LineSegment(zero, true), new BezierSegment(zero, zero, zero, true)], true)]);
        var result = copy ? PathGeometry.CreateFromGeometry(path) : path;
        var figure = result.Figures[0];
        var line = await Assert.That(figure.Segments[0]).IsTypeOf<LineSegment>();
        var curve = await Assert.That(figure.Segments[1]).IsTypeOf<BezierSegment>();

        foreach (var point in new[] { figure.StartPoint, line!.Point, curve!.Point1, curve.Point2, curve.Point3 })
        {
            await Assert.That(BitConverter.DoubleToInt64Bits(point.X)).IsEqualTo(NegativeZero);
            await Assert.That(BitConverter.DoubleToInt64Bits(point.Y)).IsEqualTo(NegativeZero);
        }
    }

    /// <summary>Converts a bit pattern to its double-precision value.</summary>
    /// <param name="bits">The double-precision bit pattern.</param>
    /// <returns>The corresponding value.</returns>
    private static double ToDouble(long bits) => BitConverter.Int64BitsToDouble(bits);

    /// <summary>Checks line bounds along both coordinate axes.</summary>
    /// <param name="startBits">The starting coordinate's bit pattern.</param>
    /// <param name="endBits">The ending coordinate's bit pattern.</param>
    /// <param name="minimumBits">The expected minimum's bit pattern.</param>
    /// <param name="extentBits">The expected extent's bit pattern.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertAxisBounds(long startBits, long endBits, long minimumBits, long extentBits)
    {
        var start = ToDouble(startBits);
        var end = ToDouble(endBits);
        var horizontal = new PathGeometry([new PathFigure(new(start, 0), [new LineSegment(new(end, 0), true)], false)]);
        var vertical = new PathGeometry([new PathFigure(new(0, start), [new LineSegment(new(0, end), true)], false)]);

        await AssertBounds(horizontal.Bounds, minimumBits, PositiveZero, extentBits, PositiveZero);
        await AssertBounds(vertical.Bounds, PositiveZero, minimumBits, PositiveZero, extentBits);
    }

    /// <summary>Checks the bit patterns of all bounds components.</summary>
    /// <param name="bounds">The bounds to check.</param>
    /// <param name="horizontalBits">The expected horizontal coordinate's bit pattern.</param>
    /// <param name="verticalBits">The expected vertical coordinate's bit pattern.</param>
    /// <param name="widthBits">The expected width's bit pattern.</param>
    /// <param name="heightBits">The expected height's bit pattern.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertBounds(Rect bounds, long horizontalBits, long verticalBits, long widthBits, long heightBits)
    {
        await Assert.That(bounds.IsEmpty).IsFalse();
        await Assert.That(BitConverter.DoubleToInt64Bits(bounds.X)).IsEqualTo(horizontalBits);
        await Assert.That(BitConverter.DoubleToInt64Bits(bounds.Y)).IsEqualTo(verticalBits);
        await Assert.That(BitConverter.DoubleToInt64Bits(bounds.Width)).IsEqualTo(widthBits);
        await Assert.That(BitConverter.DoubleToInt64Bits(bounds.Height)).IsEqualTo(heightBits);
    }
}
