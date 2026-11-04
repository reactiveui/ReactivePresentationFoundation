// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows;
using System.Windows.Media;
using FontPoint = RPF.FontOracle.ControlledTrueTypeFont.FontPoint;

namespace RPF.FontOracle;

/// <summary>Checks the same internal adapter against genuine and portable geometry objects.</summary>
public sealed partial class SimpleGlyphGeometryTests
{
    /// <summary>Gets explicit bounds sufficient for the controlled complete font.</summary>
    private static OpenTypeGlyphGraph.ReadLimits Limits => new(0x10, 0x100, 0x10, 0x100, 0x10);

    /// <summary>Checks stored coordinates using native-observed single-precision arithmetic.</summary>
    /// <param name="units">The design scale.</param>
    /// <param name="horizontal">The independent glyph x translation.</param>
    /// <param name="vertical">The independent glyph y translation.</param>
    /// <param name="bearing">The independent metric origin.</param>
    /// <param name="em">The rendering em size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1000, 0, 0, 120, 1D)]
    [Arguments(1000, 0, 0, 120, 13D)]
    [Arguments(1000, 0, 0, 120, 17.25D)]
    [Arguments(1000, 0, 0, 120, 1000D)]
    [Arguments(1000, 0, 0, 120, 16777217D)]
    [Arguments(16, -200, -123, -70, 13D)]
    [Arguments(2048, -200, 123, -70, 17.25D)]
    [Arguments(16_384, 200, -123, 70, 0.1D)]
    [Arguments(2048, 200, 123, 70, 16777215D)]
    [Arguments(16_384, -200, -123, -70, 16777217D)]
    public async Task CreatesFrozenClosedPolygon(int units, int horizontal, int vertical, int bearing, double em)
    {
        var geometry = OpenTypeSimpleGlyphGeometry.Read(ControlledTrueTypeFont.Create(units, horizontal, vertical, bearing), 1, em, Limits);
        await Assert.That(geometry.IsFrozen).IsTrue();
        await Assert.That(geometry.FillRule).IsEqualTo(FillRule.Nonzero);
        var path = PathGeometry.CreateFromGeometry(geometry);
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        var figure = path.Figures[0];
        var scale = (float)em / units;
        await Assert.That(figure.StartPoint).IsEqualTo(new(bearing * scale, -vertical * scale));
        await Assert.That(figure.IsClosed).IsTrue();
        await Assert.That(figure.IsFilled).IsTrue();
        var points = LinePoints(figure);
        await Assert.That(points.Count).IsEqualTo(0x02);
        await Assert.That(points[0]).IsEqualTo(new((bearing + 0x190) * scale, -vertical * scale));
        await Assert.That(points[1]).IsEqualTo(new(bearing * scale, -(vertical + 0x258) * scale));
    }

    /// <summary>Checks absent glyph data yields immutable empty nonzero geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreatesEmptyGlyph()
    {
        var geometry = OpenTypeSimpleGlyphGeometry.Read(ControlledTrueTypeFont.Create(), 0x05, 1, Limits);
        await Assert.That(geometry.IsFrozen).IsTrue();
        await Assert.That(geometry.Bounds.IsEmpty).IsTrue();
        await Assert.That(geometry.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(0);
    }

    /// <summary>Checks native-observed zero, singleton, pair and multiple-contour rules.</summary>
    /// <param name="variant">The independent fixture variant.</param>
    /// <param name="figureCount">The expected retained figure count.</param>
    /// <param name="lineCount">The first figure's expected explicit line count.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, 0, 0)]
    [Arguments(2, 0, 0)]
    [Arguments(3, 1, 1)]
    [Arguments(4, 2, 2)]
    public async Task AppliesPolygonContourEdgeRules(int variant, int figureCount, int lineCount)
    {
        var geometry = OpenTypeSimpleGlyphGeometry.Read(ControlledTrueTypeFont.Create(polygonVariant: variant), 1, ControlledTrueTypeFont.UnitsPerEm, Limits);
        var path = PathGeometry.CreateFromGeometry(geometry);
        await Assert.That(path.Figures.Count).IsEqualTo(figureCount);
        if (figureCount == 0)
        {
            await Assert.That(geometry.Bounds.IsEmpty).IsTrue();
            return;
        }

        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(0x78, 0));
        await Assert.That(LinePoints(path.Figures[0]).Count).IsEqualTo(lineCount);
        if (figureCount == 1)
        {
            return;
        }

        var inner = path.Figures[1];
        await Assert.That(inner.StartPoint).IsEqualTo(new(0xAA, -0x64));
        await Assert.That(inner.IsClosed).IsTrue();
        var points = LinePoints(inner);
        await Assert.That(points[0]).IsEqualTo(new(0xAA, -0xC8));
        await Assert.That(points[1]).IsEqualTo(new(0x10E, -0x64));
    }

    /// <summary>Checks unsupported composite policies fail explicitly before publication.</summary>
    /// <param name="glyph">The composite glyph index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(6)]
    public async Task RejectsComposites(int glyph)
    {
        var bytes = ControlledTrueTypeFont.Create();
        await Assert.That(() => OpenTypeSimpleGlyphGeometry.Read(bytes, glyph, 1, Limits)).Throws<NotSupportedException>();
    }

    /// <summary>Checks unsupported sizes fail before reading a font.</summary>
    /// <param name="size">The invalid or unsupported em size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0D)]
    [Arguments(-1D)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity)]
    [Arguments(double.MaxValue)]
    [Arguments(double.Epsilon)]
    public async Task RejectsUnsupportedSize(double size)
    {
        await Assert.That(() => OpenTypeSimpleGlyphGeometry.Read([], 1, size, Limits)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks a representable size whose em scale underflows is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsUnderflowedScale()
    {
        var bytes = ControlledTrueTypeFont.Create();
        await Assert.That(() => OpenTypeSimpleGlyphGeometry.Read(bytes, 1, float.Epsilon, Limits)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks no nonfinite coordinate is published even with a finite float size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsCoordinateOverflow()
    {
        var bytes = ControlledTrueTypeFont.Create(0x10);
        await Assert.That(() => OpenTypeSimpleGlyphGeometry.Read(bytes, 1, float.MaxValue, Limits)).Throws<InvalidDataException>();
    }

    /// <summary>Checks accumulated raw integers outside the verified native range are rejected before output.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsAccumulatedCoordinatesOutsideVerifiedRange()
    {
        const int pointCount = 0x10000;
        var bytes = ControlledTrueTypeFont.Create(bearing: short.MinValue, accumulatedPointCount: pointCount);
        var limits = Limits with { MaximumPoints = pointCount };
        await Assert.That(() => OpenTypeSimpleGlyphGeometry.Read(bytes, 1, ControlledTrueTypeFont.UnitsPerEm, limits)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects an ordinary polygon whose origin correction would invoke native signed-word wrapping.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsCorrectedCoordinatesOutsideVerifiedRange()
    {
        var bytes = ControlledTrueTypeFont.Create(bearing: short.MaxValue);
        await Assert.That(() => OpenTypeSimpleGlyphGeometry.Read(bytes, 1, 1, Limits)).Throws<NotSupportedException>();
    }

    /// <summary>Checks inclusive raw and corrected signed-word limits remain supported.</summary>
    /// <param name="horizontal">The polygon translation.</param>
    /// <param name="vertical">The baseline translation.</param>
    /// <param name="bearing">The independently chosen corrected minimum x.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-32_818, 0, -32_768)]
    [Arguments(32_317, 0, 32_367)]
    [Arguments(0, -32_768, 120)]
    [Arguments(0, 32_167, 120)]
    public async Task AcceptsInclusiveCoordinateBoundaries(int horizontal, int vertical, int bearing)
    {
        var bytes = ControlledTrueTypeFont.Create(horizontalOffset: horizontal, verticalOffset: vertical, bearing: bearing);
        var geometry = OpenTypeSimpleGlyphGeometry.Read(bytes, 1, ControlledTrueTypeFont.UnitsPerEm, Limits);
        await Assert.That(geometry.IsFrozen).IsTrue();
        var figure = PathGeometry.CreateFromGeometry(geometry).Figures[0];
        await Assert.That(figure.StartPoint).IsEqualTo(new(bearing, -vertical));
    }

    /// <summary>Checks raw and corrected values just outside each verified domain fail before output.</summary>
    /// <param name="kind">The independent malformed-header stress arrangement.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    public async Task RejectsJustOutsideCoordinateBoundaries(int kind)
    {
        FontPoint[] points = kind switch
        {
            0 => [new(0, 0, true), new(0x7FFF, 0, true), new(0x8000, 0, true)],
            1 => [new(0, 0, true), new(-0x8000, 0, true), new(-0x8001, 0, true)],
            0x02 => [new(0, 0, true), new(0, 0x7FFF, true), new(0, 0x8000, true)],
            0x03 => [new(0, 0, true), new(0, -0x8000, true), new(0, -0x8001, true)],
            _ => [new(0, 0, true), new(-1, 0, true), new(1, 0, true)],
        };
        var bytes = ControlledTrueTypeFont.Create(bearing: kind == 0x04 ? short.MinValue : 0, curve: new(string.Empty, null, null, points, true));
        await Assert.That(() => OpenTypeSimpleGlyphGeometry.Read(bytes, 1, 1, Limits)).Throws<NotSupportedException>();
        var correctedOverflow = ControlledTrueTypeFont.Create(bearing: 0x7E70);
        await Assert.That(() => OpenTypeSimpleGlyphGeometry.Read(correctedOverflow, 1, 1, Limits)).Throws<NotSupportedException>();
    }

    /// <summary>Checks input validation and bounded decoding are preserved by integration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesMalformedIndexAndBudgetFailures()
    {
        var bytes = ControlledTrueTypeFont.Create();
        await Assert.That(static () => OpenTypeSimpleGlyphGeometry.Read([], 1, 1, Limits)).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeSimpleGlyphGeometry.Read(bytes, -1, 1, Limits)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => OpenTypeSimpleGlyphGeometry.Read(bytes, ControlledTrueTypeFont.GlyphCount, 1, Limits)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => OpenTypeSimpleGlyphGeometry.Read(bytes, 1, 1, Limits with { MaximumPoints = 0x02 })).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeSimpleGlyphGeometry.Read(bytes, 1, 1, Limits with { MaximumGlyphs = 0 })).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Reads explicit polygon endpoints from either geometry implementation.</summary>
    /// <param name="figure">The committed closed figure.</param>
    /// <returns>The stored endpoints without curve flattening.</returns>
    private static List<Point> LinePoints(PathFigure figure)
    {
        var points = new List<Point>();
        foreach (var segment in figure.Segments)
        {
            if (segment is LineSegment line)
            {
                points.Add(line.Point);
            }
            else if (segment is PolyLineSegment polyline)
            {
                points.AddRange(polyline.Points);
            }
            else
            {
                throw new InvalidOperationException("A controlled polygon unexpectedly contains a curve.");
            }
        }

        return points;
    }
}
