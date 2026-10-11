// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks the geometry returned directly by native WPF GlyphTypeface.</summary>
public sealed class GlyphTypefaceOutlineContractTests
{
    /// <summary>The fixture glyph containing two explicit straight edges.</summary>
    private const ushort PolygonGlyph = 1;

    /// <summary>The fixture glyph containing one quadratic curve.</summary>
    private const ushort CurveGlyph = 2;

    /// <summary>The fixture glyph used for custom composite outlines.</summary>
    private const ushort CompositeGlyph = 3;

    /// <summary>The units per em used to measure the smallest normal float scale.</summary>
    private const int FloorUnitsPerEm = 16;

    /// <summary>The binary exponent of the smallest normal float.</summary>
    private const int MinimumScaleExponent = -126;

    /// <summary>The number of segments in a contour with a curve followed by a straight edge.</summary>
    private const int CurveAndLineSegmentCount = 2;

    /// <summary>The default fixture's glyph with an absent location interval.</summary>
    private const ushort EmptyGlyph = 5;

    /// <summary>The number of explicit endpoints in the triangular glyph.</summary>
    private const int LinePointCount = 2;

    /// <summary>The native horizontal origin set by the polygon's left bearing.</summary>
    private const int PolygonOrigin = 120;

    /// <summary>The native horizontal endpoint after applying the left bearing.</summary>
    private const int PolygonRight = 520;

    /// <summary>The polygon's native vertical endpoint in downwards coordinates.</summary>
    private const int PolygonTop = -600;

    /// <summary>The first x coordinate in the native cubic figure.</summary>
    private const int CurveOrigin = 50;

    /// <summary>The x coordinate of the native cubic's first control point.</summary>
    private const int FirstControlX = 184;

    /// <summary>The x coordinate of the native cubic's second control point.</summary>
    private const double SecondControlX = 317.66668701171875;

    /// <summary>The shared y coordinate of the native cubic controls after float rounding.</summary>
    private const double ControlY = -333.999969482421875;

    /// <summary>The last x coordinate in the native cubic figure.</summary>
    private const int CurveEnd = 451;

    /// <summary>The public outline method is explicitly marked as not CLS-compliant.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetGlyphOutlineIsNotClsCompliant()
    {
        var method = typeof(GlyphTypeface).GetMethod(nameof(GlyphTypeface.GetGlyphOutline), [typeof(ushort), typeof(double), typeof(double)]);
        await Assert.That(method).IsNotNull();
        var attribute = method!.GetCustomAttribute<CLSCompliantAttribute>();
        await Assert.That(attribute).IsNotNull();
        await Assert.That(attribute!.IsCompliant).IsFalse();
    }

    /// <summary>Outline access requires completed initialization, even after a font URI is set.</summary>
    /// <param name="begin">Whether to begin initialization and assign a font.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GetGlyphOutlineRequiresCompletedInitialization(bool begin)
    {
        var face = new GlyphTypeface();
        if (begin)
        {
            ((ISupportInitialize)face).BeginInit();
            face.FontUri = new GlyphTypefaceContractTests.FontFixture().Uri;
        }

        var error = await Assert.That(() => face.GetGlyphOutline(PolygonGlyph, 0, 1)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(error!.Message).IsEqualTo("The operation fails because the object is not fully initialized.");
    }

    /// <summary>Invalid rendering sizes fail with the native argument exception.</summary>
    /// <param name="renderingEmSize">The rendering size before native float conversion.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0D)]
    [Arguments(-0D)]
    [Arguments(-1D)]
    [Arguments(double.NaN)]
    [Arguments(double.NegativeInfinity)]
    [Arguments(double.Epsilon)]
    public async Task GetGlyphOutlineRejectsInvalidRenderingSize(double renderingEmSize)
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture().Uri);
        var error = await Assert.That(() => face.GetGlyphOutline(PolygonGlyph, renderingEmSize, 0)).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsNull();
        await Assert.That(error.Message).IsEqualTo("Value does not fall within the expected range.");
    }

    /// <summary>Native WPF returns a mutable nonzero geometry with float-scaled polygon points.</summary>
    /// <param name="renderingEmSize">The rendering size before native float conversion.</param>
    /// <param name="hintingEmSize">The ignored hinting size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1D, 0D)]
    [Arguments(17.25D, 8D)]
    [Arguments(17.25D, -8D)]
    [Arguments(17.25D, double.NaN)]
    [Arguments(17.25D, double.PositiveInfinity)]
    [Arguments(1000D, 0D)]
    public async Task GetGlyphOutlineScalesPolygonIndependentlyOfHinting(double renderingEmSize, double hintingEmSize)
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture().Uri);
        var path = await GetPathGeometry(face, PolygonGlyph, renderingEmSize, hintingEmSize);
        var figure = await GetSingleFigure(path);
        var scale = (float)renderingEmSize / ControlledTrueTypeFont.UnitsPerEm;
        await Assert.That(figure.StartPoint).IsEqualTo(new(PolygonOrigin * scale, 0));
        var lines = await GetSegment<PolyLineSegment>(figure);
        await Assert.That(lines.IsFrozen).IsFalse();
        await Assert.That(lines.IsStroked).IsTrue();
        await Assert.That(lines.IsSmoothJoin).IsFalse();
        await Assert.That(lines.Points.Count).IsEqualTo(LinePointCount);
        await Assert.That(lines.Points[0]).IsEqualTo(new(PolygonRight * scale, 0));
        await Assert.That(lines.Points[1]).IsEqualTo(new(PolygonOrigin * scale, PolygonTop * scale));
        lines.Points.Clear();
        var fresh = await GetPathGeometry(face, PolygonGlyph, renderingEmSize, hintingEmSize);
        var freshLines = await GetSegment<PolyLineSegment>(fresh.Figures[0]);
        await Assert.That(ReferenceEquals(path, fresh)).IsFalse();
        await Assert.That(freshLines.Points.Count).IsEqualTo(LinePointCount);
    }

    /// <summary>Fractional component coefficients preserve independently integral coordinate products.</summary>
    /// <param name="form">The uniform, separate-axis, or full matrix encoding.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task GetGlyphOutlineAppliesExactFractionalComponentProducts(int form)
    {
        const ushort compositeGlyph = 3;
        const ushort unscaledWordOffsetsWithRounding = 0x1007;
        ControlledTrueTypeFont.FontPoint[] points = [new(0x40, -0x40, true), new(0xC0, -0x40, true), new(0x40, 0xC0, true)];
        short[] matrix = form switch
        {
            0 => [0x2000],
            1 => [-0x2000, 0x6000],
            _ => [0x2000, -0x1000, 0x1800, 0x3000],
        };
        ControlledTrueTypeFont.CompositeBounds bounds = form switch
        {
            0 => new(0x15, -0x0D, 0x55, 0x73),
            1 => new(-0x6B, -0x4D, -0x2B, 0x133),
            _ => new(-0x03, -0x4D, 0x5D, 0x93),
        };
        var glyphs = new Dictionary<int, ControlledTrueTypeFont.CompositeGlyph>
        {
            [compositeGlyph] = new(bounds, [new(unscaledWordOffsetsWithRounding, PolygonGlyph, -0x0B, 0x13, matrix)]),
        };
        var bearings = new Dictionary<int, short> { [compositeGlyph] = bounds.MinimumX };
        var bytes = ControlledTrueTypeFont.CreateComposite(new(glyphs, Identity: Guid.NewGuid().ToString("N"), LeafPoints: points, Bearings: bearings));
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
        var figure = await GetSingleFigure(await GetPathGeometry(face, compositeGlyph, ControlledTrueTypeFont.UnitsPerEm, 0));
        var lines = await GetSegment<PolyLineSegment>(figure);
        await Assert.That(lines.Points.Count).IsEqualTo(LinePointCount);
        Point[] expected = form switch
        {
            0 => [new(0x15, 0x0D), new(0x55, 0x0D), new(0x15, -0x73)],
            1 => [new(-0x2B, 0x4D), new(-0x6B, 0x4D), new(-0x2B, -0x133)],
            _ => [new(-0x03, 0x2D), new(0x3D, 0x4D), new(0x5D, -0x93)],
        };
        await AssertPointBits(figure.StartPoint, expected[0]);
        await AssertPointBits(lines.Points[0], expected[1]);
        await AssertPointBits(lines.Points[1], expected[2]);
    }

    /// <summary>Rounds each fractional component product even when the exact sum is integral.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetGlyphOutlineRoundsFractionalComponentProductsBeforeSumming()
    {
        const double step = 1D / 0x40;
        var fixture = ControlledTrueTypeFont.FractionalSumFixture(cancel: false) with { Identity = Guid.NewGuid().ToString("N") };
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateComposite(fixture)).Uri);
        var figure = await GetSingleFigure(await GetPathGeometry(face, CompositeGlyph, ControlledTrueTypeFont.UnitsPerEm, 0));
        var lines = await GetSegment<PolyLineSegment>(figure);
        await Assert.That(lines.Points.Count).IsEqualTo(LinePointCount);
        await AssertPointBits(figure.StartPoint, new(1 + step, -0x7F));
        await AssertPointBits(lines.Points[0], new(0x02 + step, -0xFD));
        await AssertPointBits(lines.Points[1], new(0x03 + step, -0x17B));
    }

    /// <summary>Native WPF stores the quadratic as one cubic segment with float-rounded control points.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetGlyphOutlineConvertsQuadraticToCubic()
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture().Uri);
        var path = await GetPathGeometry(face, CurveGlyph, ControlledTrueTypeFont.UnitsPerEm, 0);
        var figure = await GetSingleFigure(path);
        await AssertPointBits(figure.StartPoint, new(CurveOrigin, 0));
        var curve = await GetSegment<BezierSegment>(figure);
        await Assert.That(curve.IsFrozen).IsFalse();
        await Assert.That(curve.IsStroked).IsTrue();
        await Assert.That(curve.IsSmoothJoin).IsFalse();
        await Assert.That(curve.Point1).IsEqualTo(new(FirstControlX, ControlY));
        await Assert.That(curve.Point2).IsEqualTo(new(SecondControlX, ControlY));
        await AssertPointBits(curve.Point3, new(CurveEnd, 0));
    }

    /// <summary>Native outlines emit positive zero at the baseline and at translated zero coordinates.</summary>
    /// <param name="translated">Whether to translate the cubic's endpoint and straight edge to the vertical axis.</param>
    /// <param name="scaleExponent">The binary exponent of the coordinate scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 0)]
    [Arguments(true, 0)]
    [Arguments(false, MinimumScaleExponent)]
    public async Task GetGlyphOutlineEmitsPositiveZeroCoordinates(bool translated, int scaleExponent)
    {
        const ushort wordOffsets = 3;
        const short quadraticControl = 3;
        const short curveEnd = 6;
        const short lineHeight = 2;
        var offset = translated ? -curveEnd : 0;
        ControlledTrueTypeFont.FontPoint[] points = [new(0, 0, true), new(quadraticControl, 0, false), new(curveEnd, 0, true), new(curveEnd, lineHeight, true)];
        var glyphs = new Dictionary<int, ControlledTrueTypeFont.CompositeGlyph>
        {
            [CompositeGlyph] = new(new((short)offset, 0, (short)(curveEnd + offset), lineHeight), [new(wordOffsets, PolygonGlyph, offset, 0, [])]),
        };
        var bearings = new Dictionary<int, short> { [CompositeGlyph] = (short)offset };
        var bytes = ControlledTrueTypeFont.CreateComposite(new(glyphs, Units: FloorUnitsPerEm, LeafBearing: 0, Identity: Guid.NewGuid().ToString("N"), LeafPoints: points, Bearings: bearings));
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
        var scale = Math.ScaleB(1, scaleExponent);
        var path = await GetPathGeometry(face, translated ? CompositeGlyph : PolygonGlyph, FloorUnitsPerEm * scale, 0);
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        var figure = path.Figures[0];
        await Assert.That(figure.Segments.Count).IsEqualTo(CurveAndLineSegmentCount);
        var curve = await Assert.That(figure.Segments[0]).IsTypeOf<BezierSegment>();
        var line = await Assert.That(figure.Segments[1]).IsTypeOf<LineSegment>();

        const double roundedControl = 1.9999998807907104;
        const int integralControl = 4;
        await AssertPointBits(figure.StartPoint, new(offset * scale, 0));
        await AssertPointBits(curve!.Point1, new((translated ? -integralControl : roundedControl) * scale, 0));
        await AssertPointBits(curve.Point2, new((translated ? -roundedControl : integralControl) * scale, 0));
        await AssertPointBits(curve.Point3, new((curveEnd + offset) * scale, 0));
        await AssertPointBits(line!.Point, new((curveEnd + offset) * scale, -lineHeight * scale));
    }

    /// <summary>Cubic controls preserve the smallest signed nonzero floats at the minimum normal scale.</summary>
    /// <param name="direction">The sign of the two cubic control coordinates.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(1)]
    public async Task GetGlyphOutlinePreservesSubnormalCubicControls(int direction)
    {
        const short extent = 2;
        const ushort wordOffsets = 3;
        var end = direction * extent;
        ControlledTrueTypeFont.FontPoint[] points = [new(end, -end, true), new(-direction, direction, false), new(end, -end, true), new(-end, end, true)];
        var glyphs = new Dictionary<int, ControlledTrueTypeFont.CompositeGlyph>
        {
            [CompositeGlyph] = new(new(-extent, -extent, extent, extent), [new(wordOffsets, PolygonGlyph, 0, 0, [])]),
        };
        var bearings = new Dictionary<int, short> { [CompositeGlyph] = -extent };
        var bytes = ControlledTrueTypeFont.CreateComposite(new(glyphs, Units: FloorUnitsPerEm, LeafBearing: -extent, Identity: Guid.NewGuid().ToString("N"), LeafPoints: points, Bearings: bearings));
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
        var scale = Math.ScaleB(1, MinimumScaleExponent);
        var path = await GetPathGeometry(face, CompositeGlyph, FloorUnitsPerEm * scale, 0);
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        var figure = path.Figures[0];
        await Assert.That(figure.Segments.Count).IsEqualTo(CurveAndLineSegmentCount);
        var curve = await Assert.That(figure.Segments[0]).IsTypeOf<BezierSegment>();
        var line = await Assert.That(figure.Segments[1]).IsTypeOf<LineSegment>();

        var endpoint = end * scale;
        var control = direction * (double)float.Epsilon;
        await AssertPointBits(figure.StartPoint, new(endpoint, endpoint));
        await AssertPointBits(curve!.Point1, new(control, control));
        await AssertPointBits(curve.Point2, new(control, control));
        await AssertPointBits(curve.Point3, new(endpoint, endpoint));
        await AssertPointBits(line!.Point, new(-endpoint, -endpoint));
    }

    /// <summary>Adjacent tiny sizes cross a native fixed-point em-scale step before storing the path.</summary>
    /// <param name="sizeBits">The rendering size in IEEE 754 binary32.</param>
    /// <param name="endpointBits">The observed float endpoint on both axes.</param>
    /// <param name="controlBits">The observed float control on both axes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x057AFA40, 0x01000000, 1)]
    [Arguments(0x057AFA41, 0x01010000, 0)]
    public async Task GetGlyphOutlinePreservesAdjacentTinyEmScaleBits(int sizeBits, int endpointBits, int controlBits)
    {
        var bytes = ControlledTrueTypeFont.CreateEmScaling(ControlledTrueTypeFont.UnitsPerEm, 1);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
        var size = BitConverter.Int32BitsToSingle(sizeBits);
        var path = await GetPathGeometry(face, PolygonGlyph, size, double.NaN);
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        var figure = path.Figures[0];
        await Assert.That(figure.Segments.Count).IsEqualTo(CurveAndLineSegmentCount);
        var curve = await Assert.That(figure.Segments[0]).IsTypeOf<BezierSegment>();
        var line = await Assert.That(figure.Segments[1]).IsTypeOf<LineSegment>();

        var endpoint = BitConverter.Int32BitsToSingle(endpointBits);
        var control = BitConverter.Int32BitsToSingle(controlBits);
        await AssertPointBits(figure.StartPoint, new(endpoint, endpoint));
        await AssertPointBits(curve!.Point1, new(control, control));
        await AssertPointBits(curve.Point2, new(control, control));
        await AssertPointBits(curve.Point3, new(endpoint, endpoint));
        await AssertPointBits(line!.Point, new(-endpoint, -endpoint));
    }

    /// <summary>Empty and out-of-range glyphs in the default fixture produce fresh mutable empty paths.</summary>
    /// <param name="glyph">The requested glyph index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments((ushort)0)]
    [Arguments(EmptyGlyph)]
    [Arguments((ushort)ControlledTrueTypeFont.GlyphCount)]
    [Arguments(ushort.MaxValue)]
    public async Task GetGlyphOutlineReturnsIndependentEmptyGeometries(ushort glyph)
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture().Uri);
        var first = await GetPathGeometry(face, glyph, 1, 0);
        var second = await GetPathGeometry(face, glyph, 1, 0);
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(first.Figures.Count).IsEqualTo(0);
        await Assert.That(first.Bounds.IsEmpty).IsTrue();
        first.Figures.Add(new());
        await Assert.That(first.Figures.Count).IsEqualTo(1);
        await Assert.That(second.Figures.Count).IsEqualTo(0);
    }

    /// <summary>Out-of-range glyphs resolve to a nonempty glyph-zero outline when present.</summary>
    /// <param name="glyph">The out-of-range glyph index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments((ushort)ControlledTrueTypeFont.GlyphCount)]
    [Arguments(ushort.MaxValue)]
    public async Task GetGlyphOutlineUsesGlyphZeroForOutOfRangeIndex(ushort glyph)
    {
        const short rawLeft = 50;
        const short rawRight = 450;
        const ushort wordOffsets = 3;
        var glyphs = new Dictionary<int, ControlledTrueTypeFont.CompositeGlyph>
        {
            [0] = new(new(rawLeft, 0, rawRight, -PolygonTop), [new(wordOffsets, PolygonGlyph, 0, 0, [])]),
        };
        var bytes = ControlledTrueTypeFont.CreateComposite(new(glyphs, Identity: Guid.NewGuid().ToString("N")));
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
        var path = await GetPathGeometry(face, glyph, ControlledTrueTypeFont.UnitsPerEm, 0);
        var figure = await GetSingleFigure(path);
        await Assert.That(figure.StartPoint).IsEqualTo(new(0, 0));
        var lines = await GetSegment<PolyLineSegment>(figure);
        await Assert.That(lines.Points.Count).IsEqualTo(LinePointCount);
        await Assert.That(lines.Points[0]).IsEqualTo(new(PolygonRight - PolygonOrigin, 0));
        await Assert.That(lines.Points[1]).IsEqualTo(new(0, PolygonTop));
    }

    /// <summary>Checks the exact stored coordinates, including the signs of zeros.</summary>
    /// <param name="actual">The point stored in the outline.</param>
    /// <param name="expected">The native point.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertPointBits(Point actual, Point expected)
    {
        await Assert.That(BitConverter.DoubleToInt64Bits(actual.X)).IsEqualTo(BitConverter.DoubleToInt64Bits(expected.X));
        await Assert.That(BitConverter.DoubleToInt64Bits(actual.Y)).IsEqualTo(BitConverter.DoubleToInt64Bits(expected.Y));
    }

    /// <summary>Checks the concrete geometry and metadata exposed by the public method.</summary>
    /// <param name="face">The initialized font face.</param>
    /// <param name="glyph">The requested glyph index.</param>
    /// <param name="renderingEmSize">The rendering size.</param>
    /// <param name="hintingEmSize">The hinting size.</param>
    /// <returns>The checked path geometry.</returns>
    private static async Task<PathGeometry> GetPathGeometry(GlyphTypeface face, ushort glyph, double renderingEmSize, double hintingEmSize)
    {
        var geometry = face.GetGlyphOutline(glyph, renderingEmSize, hintingEmSize);
        await Assert.That(geometry).IsTypeOf<PathGeometry>();
        var path = (PathGeometry)geometry;
        await Assert.That(path.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(path.Transform!.Value.IsIdentity).IsTrue();
        await Assert.That(path.IsFrozen).IsFalse();
        return path;
    }

    /// <summary>Checks the figure and segment layout shared by the simple fixture glyphs.</summary>
    /// <param name="path">The outline geometry returned from WPF.</param>
    /// <returns>The checked path figure.</returns>
    private static async Task<PathFigure> GetSingleFigure(PathGeometry path)
    {
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        var figure = path.Figures[0];
        await Assert.That(figure.IsClosed).IsTrue();
        await Assert.That(figure.IsFilled).IsTrue();
        await Assert.That(figure.IsFrozen).IsFalse();
        await Assert.That(figure.Segments.Count).IsEqualTo(1);
        return figure;
    }

    /// <summary>Checks the exact segment type before returning it to the caller.</summary>
    /// <typeparam name="TSegment">The expected concrete segment type.</typeparam>
    /// <param name="figure">The figure containing the segment.</param>
    /// <returns>The checked segment.</returns>
    private static async Task<TSegment> GetSegment<TSegment>(PathFigure figure)
        where TSegment : PathSegment
    {
        var segment = figure.Segments[0];
        await Assert.That(segment).IsTypeOf<TSegment>();
        return (TSegment)segment;
    }
}
