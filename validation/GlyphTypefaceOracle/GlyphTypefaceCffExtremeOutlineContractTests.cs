// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks the path returned when a drawable CFF1 face is projected at extreme sizes.</summary>
public sealed class GlyphTypefaceCffExtremeOutlineContractTests
{
    /// <summary>The glyph whose Type 2 program is supplied by the test.</summary>
    private const ushort TestGlyph = 1;

    /// <summary>The last design scale before the default-matrix fallback.</summary>
    private const int LastDefaultDesignScale = 13_107;

    /// <summary>The first design scale that needs an explicit shrink matrix for these outlines.</summary>
    private const int FirstHighDesignScale = 13_108;

    /// <summary>A move to (3000, -3000) and a relative line back to the origin.</summary>
    private const string LargeLinePrefix = "1C0BB81CF448151CF4481C0BB805";

    /// <summary>A move to the origin followed by a relative line by (100, -100).</summary>
    private const string OriginLine = "8B8B15EF27050E";

    /// <summary>The smallest double that rounds up from the largest finite float to infinity.</summary>
    private static readonly double SingleOverflowThreshold = (double)float.MaxValue + Math.ScaleB(1D, 103);

    /// <summary>Preserves a line whose zero start projects to NaN and positive endpoint projects to infinity.</summary>
    /// <param name="unitsPerEm">The selected face's design units.</param>
    /// <param name="collection">Whether to read the second face of a TTC.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1000, false)]
    [Arguments(1000, true)]
    [Arguments(LastDefaultDesignScale, false)]
    [Arguments(LastDefaultDesignScale, true)]
    public async Task InfiniteSinglePrecisionSizePreservesLineWithNaNStart(int unitsPerEm, bool collection)
    {
        var face = CreateFace(Convert.FromHexString(OriginLine), unitsPerEm, collection);

        foreach (var size in new[] { SingleOverflowThreshold, double.MaxValue, double.PositiveInfinity })
        {
            var path = (await Assert.That(face.GetGlyphOutline(TestGlyph, size, double.NaN)).IsTypeOf<PathGeometry>())!;
            await AssertLineWithNaNStart(path);
        }
    }

    /// <summary>Projects the drawable .notdef outline for both the missing glyph and out-of-range requests.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InfiniteSinglePrecisionSizeUsesNotdefForOutOfRangeGlyphs()
    {
        const byte endChar = 14;
        byte[][] programs = [Convert.FromHexString(OriginLine), [endChar], [endChar], [endChar], [endChar], [endChar], [endChar]];
        var font = CreateCffWithCharset(programs, ([], 0), [], 0, null, null);
        var face = GlyphTypefaceCffContractTests.CreateFace(font);
        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);

        foreach (var size in new[] { SingleOverflowThreshold, double.PositiveInfinity })
        {
            foreach (var glyph in new ushort[] { 0, GlyphCount, ushort.MaxValue })
            {
                var path = (await Assert.That(face.GetGlyphOutline(glyph, size, double.NaN)).IsTypeOf<PathGeometry>())!;
                await AssertLineWithNaNStart(path);
            }
        }
    }

    /// <summary>Preserves the signed infinities and NaNs of a projected cubic's control points and endpoint.</summary>
    /// <param name="collection">Whether to read the second face of a TTC.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InfiniteSinglePrecisionSizePreservesCubicWithNaNControls(bool collection)
    {
        // Move to (-100, 100), then draw a cubic through (0, 0), (100, -100) and (200, 0).
        var face = CreateFace(Convert.FromHexString("27EF15EF27EF27EFEF080E"), LastDefaultDesignScale, collection);

        foreach (var size in new[] { SingleOverflowThreshold, double.MaxValue, double.PositiveInfinity })
        {
            var path = (await Assert.That(face.GetGlyphOutline(TestGlyph, size, double.NaN)).IsTypeOf<PathGeometry>())!;
            var figure = await AssertDrawnFigure(path);
            await AssertPoint(figure.StartPoint, double.NegativeInfinity, double.NegativeInfinity);
            var cubic = (await Assert.That(figure.Segments[0]).IsTypeOf<BezierSegment>())!;
            await AssertSegmentFlags(cubic);
            await AssertPoint(cubic.Point1, double.NaN, double.NaN);
            await AssertPoint(cubic.Point2, double.PositiveInfinity, double.PositiveInfinity);
            await AssertPoint(cubic.Point3, double.PositiveInfinity, double.NaN);
            await AssertNoBoundsOrFlattenedFigures(path);
        }
    }

    /// <summary>Retains zero coordinates when only the coordinates of the start point overflow.</summary>
    /// <param name="collection">Whether to read the second face of a TTC.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FiniteSinglePrecisionSizePreservesCoordinateOverflowAndZero(bool collection)
    {
        const int unitsPerEm = 1000;
        var face = CreateFace(Convert.FromHexString($"{LargeLinePrefix}0E"), unitsPerEm, collection);

        // Both values round to the largest finite float. The projection still overflows at the start point.
        foreach (var size in new[] { (double)float.MaxValue, Math.BitDecrement(SingleOverflowThreshold) })
        {
            var path = (await Assert.That(face.GetGlyphOutline(TestGlyph, size, double.NaN)).IsTypeOf<PathGeometry>())!;
            await AssertInfiniteLine(path, double.PositiveInfinity, 0, 0);
        }
    }

    /// <summary>Projects a fractional line through a high-design-scale shrink matrix and preserves infinite line bounds.</summary>
    /// <param name="collection">Whether to read the second face of a TTC.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HighDesignScaleShrinkMatrixPreservesInfiniteLine(bool collection)
    {
        const double matrixFactor = .5;
        const byte relativeMove = 21;
        const byte relativeLine = 5;
        const byte endChar = 14;
        const double startX = -.5;
        const double startY = .25;
        const double deltaX = 1.25;
        const double deltaY = -.5;
        const double diagonal = matrixFactor / FirstHighDesignScale;
        byte[] program = [.. CffFixed(startX), .. CffFixed(startY), relativeMove, .. CffFixed(deltaX), .. CffFixed(deltaY), relativeLine, endChar];
        var face = CreateFace(program, FirstHighDesignScale, collection, CffFontMatrix(diagonal, diagonal));

        var finite = (await Assert.That(face.GetGlyphOutline(TestGlyph, FirstHighDesignScale, double.NaN)).IsTypeOf<PathGeometry>())!;
        var figure = await AssertDrawnFigure(finite);
        await AssertPoint(figure.StartPoint, startX * matrixFactor, -startY * matrixFactor);
        var line = (await Assert.That(figure.Segments[0]).IsTypeOf<LineSegment>())!;
        await AssertPoint(line.Point, (startX + deltaX) * matrixFactor, -(startY + deltaY) * matrixFactor);

        foreach (var size in new[] { SingleOverflowThreshold, double.MaxValue, double.PositiveInfinity })
        {
            var path = (await Assert.That(face.GetGlyphOutline(TestGlyph, size, double.NaN)).IsTypeOf<PathGeometry>())!;
            await AssertInfiniteLine(path, double.NegativeInfinity, double.PositiveInfinity, double.NegativeInfinity);
        }
    }

    /// <summary>Discards a drawable prefix when a following relative-line instruction has too few operands.</summary>
    /// <param name="collection">Whether to read the second face of a TTC.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MalformedSuffixDiscardsOverflowingOutlinePrefix(bool collection)
    {
        const int unitsPerEm = 1000;
        var face = CreateFace(Convert.FromHexString($"{LargeLinePrefix}EF050E"), unitsPerEm, collection);

        foreach (var size in new[] { (double)float.MaxValue, SingleOverflowThreshold, double.PositiveInfinity })
        {
            var path = (await Assert.That(face.GetGlyphOutline(TestGlyph, size, double.NaN)).IsTypeOf<PathGeometry>())!;
            await Assert.That(path.FillRule).IsEqualTo(FillRule.Nonzero);
            await Assert.That(path.IsFrozen).IsFalse();
            await Assert.That(path.IsEmpty()).IsTrue();
            await Assert.That(path.Figures.Count).IsEqualTo(0);
            await AssertNoBoundsOrFlattenedFigures(path);
        }
    }

    /// <summary>Builds an isolated CFF1 face or selects it as the second face in a collection.</summary>
    /// <param name="program">The tested glyph's Type 2 program.</param>
    /// <param name="unitsPerEm">The face's design units.</param>
    /// <param name="collection">Whether to wrap the font in a TTC.</param>
    /// <param name="topDictionary">The additional Top DICT entries.</param>
    /// <returns>The selected face.</returns>
    private static GlyphTypeface CreateFace(byte[] program, int unitsPerEm, bool collection, byte[]? topDictionary = null) =>
        collection
            ? GlyphTypefaceCffContractTests.CreateFace(CreateCffDesignScaleCollection(program, unitsPerEm, topDictionary ?? []), "#1")
            : GlyphTypefaceCffContractTests.CreateFace(CreateCff(program, topDictionary: topDictionary, unitsPerEm: unitsPerEm));

    /// <summary>Checks the flags of a nonempty glyph path and returns its single figure.</summary>
    /// <param name="path">The glyph outline.</param>
    /// <returns>The checked figure.</returns>
    private static async Task<PathFigure> AssertDrawnFigure(PathGeometry path)
    {
        await Assert.That(path.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(path.IsFrozen).IsFalse();
        await Assert.That(path.IsEmpty()).IsFalse();
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        var figure = path.Figures[0];
        await Assert.That(figure.IsClosed).IsTrue();
        await Assert.That(figure.IsFilled).IsTrue();
        await Assert.That(figure.Segments.Count).IsEqualTo(1);
        return figure;
    }

    /// <summary>Checks the flags emitted for a Type 2 drawing command.</summary>
    /// <param name="segment">The emitted path segment.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task AssertSegmentFlags(PathSegment segment)
    {
        await Assert.That(segment.IsStroked).IsTrue();
        await Assert.That(segment.IsSmoothJoin).IsFalse();
    }

    /// <summary>Checks both coordinates without depending on the machine's NaN payload.</summary>
    /// <param name="actual">The projected path point.</param>
    /// <param name="x">The expected horizontal coordinate.</param>
    /// <param name="y">The expected vertical coordinate.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task AssertPoint(Point actual, double x, double y)
    {
        if (double.IsNaN(x))
        {
            await Assert.That(double.IsNaN(actual.X)).IsTrue();
        }
        else
        {
            await Assert.That(actual.X).IsEqualTo(x);
        }

        if (double.IsNaN(y))
        {
            await Assert.That(double.IsNaN(actual.Y)).IsTrue();
        }
        else
        {
            await Assert.That(actual.Y).IsEqualTo(y);
        }
    }

    /// <summary>Checks line coordinates, unbounded dimensions and the retained flattened figure.</summary>
    /// <param name="path">The glyph outline.</param>
    /// <param name="start">The coordinate shared by the start point's two axes.</param>
    /// <param name="end">The coordinate shared by the endpoint's two axes.</param>
    /// <param name="min">The lowest coordinate of the unbounded rectangle.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task AssertInfiniteLine(PathGeometry path, double start, double end, double min)
    {
        var figure = await AssertDrawnFigure(path);
        await AssertPoint(figure.StartPoint, start, start);
        var line = (await Assert.That(figure.Segments[0]).IsTypeOf<LineSegment>())!;
        await AssertSegmentFlags(line);
        await AssertPoint(line.Point, end, end);
        var bounds = new Rect(min, min, double.PositiveInfinity, double.PositiveInfinity);
        await Assert.That(path.Bounds).IsEqualTo(bounds);
        await Assert.That(path.GetRenderBounds(null!)).IsEqualTo(bounds);
        var flattened = path.GetFlattenedPathGeometry();
        await Assert.That(flattened.Figures.Count).IsEqualTo(1);
        await Assert.That(flattened.Figures[0].Segments.Count).IsEqualTo(1);
    }

    /// <summary>Checks the empty geometry queries returned for invalid coordinates or an empty path.</summary>
    /// <param name="path">The glyph outline.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task AssertNoBoundsOrFlattenedFigures(PathGeometry path)
    {
        await Assert.That(path.Bounds.IsEmpty).IsTrue();
        await Assert.That(path.GetRenderBounds(null!).IsEmpty).IsTrue();
        await Assert.That(path.GetFlattenedPathGeometry().Figures.Count).IsEqualTo(0);
    }

    /// <summary>Checks the line from a NaN start to a positive infinite endpoint.</summary>
    /// <param name="path">The glyph outline.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task AssertLineWithNaNStart(PathGeometry path)
    {
        var figure = await AssertDrawnFigure(path);
        await AssertPoint(figure.StartPoint, double.NaN, double.NaN);
        var line = (await Assert.That(figure.Segments[0]).IsTypeOf<LineSegment>())!;
        await AssertSegmentFlags(line);
        await AssertPoint(line.Point, double.PositiveInfinity, double.PositiveInfinity);
        await AssertNoBoundsOrFlattenedFigures(path);
    }
}
