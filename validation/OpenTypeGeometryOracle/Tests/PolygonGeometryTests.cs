// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks the same internal adapter against genuine and portable geometry objects.</summary>
public sealed class PolygonGeometryTests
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
        var geometry = OpenTypePolygonGeometry.Read(ControlledTrueTypeFont.Create(units, horizontal, vertical, bearing), 1, em, Limits);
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
        var geometry = OpenTypePolygonGeometry.Read(ControlledTrueTypeFont.Create(), 0x05, 1, Limits);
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
        var geometry = OpenTypePolygonGeometry.Read(ControlledTrueTypeFont.Create(polygonVariant: variant), 1, ControlledTrueTypeFont.UnitsPerEm, Limits);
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

    /// <summary>Checks unsupported outline policies fail explicitly before publication.</summary>
    /// <param name="glyph">The curve or composite glyph index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(6)]
    public async Task RejectsCurvesAndComposites(int glyph)
    {
        var bytes = ControlledTrueTypeFont.Create();
        await Assert.That(() => OpenTypePolygonGeometry.Read(bytes, glyph, 1, Limits)).Throws<NotSupportedException>();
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
        await Assert.That(() => OpenTypePolygonGeometry.Read([], 1, size, Limits)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks a representable size whose em scale underflows is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsUnderflowedScale()
    {
        var bytes = ControlledTrueTypeFont.Create();
        await Assert.That(() => OpenTypePolygonGeometry.Read(bytes, 1, float.Epsilon, Limits)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks no nonfinite coordinate is published even with a finite float size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsCoordinateOverflow()
    {
        var bytes = ControlledTrueTypeFont.Create(0x10);
        await Assert.That(() => OpenTypePolygonGeometry.Read(bytes, 1, float.MaxValue, Limits)).Throws<InvalidDataException>();
    }

    /// <summary>Checks accumulated raw integers cannot wrap during origin subtraction or y inversion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WidensAccumulatedCoordinateArithmetic()
    {
        const int pointCount = 0x10000;
        var bytes = ControlledTrueTypeFont.Create(bearing: short.MinValue, accumulatedPointCount: pointCount);
        var limits = Limits with { MaximumPoints = pointCount };
        var geometry = OpenTypePolygonGeometry.Read(bytes, 1, ControlledTrueTypeFont.UnitsPerEm, limits);
        var figure = PathGeometry.CreateFromGeometry(geometry).Figures[0];
        var endpoint = LinePoints(figure)[^1];
        await Assert.That(endpoint.X).IsEqualTo((double)(float)((long)int.MinValue - 0x8000));
        await Assert.That(endpoint.Y).IsEqualTo((double)(float)-(long)int.MinValue);
        await Assert.That(endpoint.X).IsLessThan(0);
        await Assert.That(endpoint.Y).IsGreaterThan(0);
    }

    /// <summary>Checks input validation and bounded decoding are preserved by integration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesMalformedIndexAndBudgetFailures()
    {
        var bytes = ControlledTrueTypeFont.Create();
        await Assert.That(static () => OpenTypePolygonGeometry.Read([], 1, 1, Limits)).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypePolygonGeometry.Read(bytes, -1, 1, Limits)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => OpenTypePolygonGeometry.Read(bytes, ControlledTrueTypeFont.GlyphCount, 1, Limits)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => OpenTypePolygonGeometry.Read(bytes, 1, 1, Limits with { MaximumPoints = 0x02 })).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypePolygonGeometry.Read(bytes, 1, 1, Limits with { MaximumGlyphs = 0 })).Throws<ArgumentOutOfRangeException>();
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
