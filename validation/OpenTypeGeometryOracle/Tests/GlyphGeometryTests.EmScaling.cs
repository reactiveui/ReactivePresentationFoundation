// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Pins outline coordinate precision at the native em-scale rounding boundaries.</summary>
public sealed partial class GlyphGeometryTests
{
    /// <summary>Checks the exact endpoint and control coordinates after native em scaling.</summary>
    /// <param name="units">The font's design units per em.</param>
    /// <param name="sizeBits">The rendering size in IEEE 754 binary32.</param>
    /// <param name="direction">The sign of the start and end points.</param>
    /// <param name="endpointBits">The expected magnitude of the scaled curve endpoint.</param>
    /// <param name="controlBits">The expected magnitude of both cubic controls.</param>
    /// <returns>The asynchronous assertions.</returns>
    /// <remarks>Includes adjacent sizes on each side of the first fixed-point step above the minimum normal scale.</remarks>
    [Test]
    [Arguments(17, 0x0287FFFF, 1, 0x01000000, 1)]
    [Arguments(17, 0x02880000, -1, 0x01000000, 1)]
    [Arguments(17, 0x02888800, -1, 0x01000000, 1)]
    [Arguments(17, 0x02888801, -1, 0x01010000, 0)]
    [Arguments(1000, 0x057AFA40, 1, 0x01000000, 1)]
    [Arguments(1000, 0x057AFA41, 1, 0x01010000, 0)]
    [Arguments(17, 0x418A0000, 1, 0x4001E1E2, 0x33800000)]
    [Arguments(1000, 0x7F7FFFFF, -1, 0x7B03126E, 0x6E800000)]
    [Arguments(1000, 0x017A4001, -1, 0x00020000, 0)]
    public async Task PreservesNativeEmScaleCoordinateBits(int units, int sizeBits, int direction, int endpointBits, int controlBits)
    {
        var bytes = CreateEmScaling(units, direction);
        var size = BitConverter.Int32BitsToSingle(sizeBits);
        var geometry = OpenTypeGlyphGeometry.Read(bytes, 1, size, Limits);
        var path = PathGeometry.CreateFromGeometry(geometry);
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        var figure = path.Figures[0];
        await Assert.That(figure.Segments.Count).IsEqualTo(0x02);
        var curve = await Assert.That(figure.Segments[0]).IsTypeOf<BezierSegment>();
        var line = await Assert.That(figure.Segments[1]).IsTypeOf<LineSegment>();

        var endpoint = direction * (double)BitConverter.Int32BitsToSingle(endpointBits);
        var control = controlBits == 0 ? 0D : direction * (double)BitConverter.Int32BitsToSingle(controlBits);
        await AssertEmScalePointBits(figure.StartPoint, endpoint);
        await AssertEmScalePointBits(curve!.Point1, control);
        await AssertEmScalePointBits(curve.Point2, control);
        await AssertEmScalePointBits(curve.Point3, endpoint);
        await AssertEmScalePointBits(line!.Point, -endpoint);
    }

    /// <summary>Rejects the rendering size immediately below the first nonzero scale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsEmSizeThatRoundsToZeroScale()
    {
        const int lastZeroSizeBits = 0x017A4000;
        var bytes = CreateEmScaling(UnitsPerEm, 1);
        var size = BitConverter.Int32BitsToSingle(lastZeroSizeBits);
        var error = await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 1, size, Limits)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(error!.ParamName).IsEqualTo("renderingEmSize");
    }

    /// <summary>Checks both equal axes, including the sign of zero and the smallest subnormal float.</summary>
    /// <param name="actual">The stored point.</param>
    /// <param name="expected">The expected widened value on each axis.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertEmScalePointBits(Point actual, double expected)
    {
        var expectedBits = BitConverter.DoubleToInt64Bits(expected);
        await Assert.That(BitConverter.DoubleToInt64Bits(actual.X)).IsEqualTo(expectedBits);
        await Assert.That(BitConverter.DoubleToInt64Bits(actual.Y)).IsEqualTo(expectedBits);
    }
}
