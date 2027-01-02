// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Exercises CFF1 outlines when a positive rendering size approaches the limits of binary32 precision.</summary>
public sealed class GlyphTypefaceCffSmallOutlineContractTests
{
    /// <summary>A Type 2 line from (0, 0) to (100, -100) in font coordinates.</summary>
    private const string LineProgram = "8B8B15EF27050E";

    /// <summary>A Type 2 cubic with signed coordinates and a control at the origin.</summary>
    private const string CubicProgram = "27EF15EF27EF27EFEF080E";

    /// <summary>A Type 2 program with a valid prefix followed by a line with a missing operand.</summary>
    private const string MalformedProgram = "BD8B15EFEF05EF050E";

    /// <summary>Glyph one holds the test program in the standalone CFF fixture.</summary>
    private const ushort TestGlyph = 1;

    /// <summary>The exponent for the least positive normal binary32 value.</summary>
    private const int MinimumNormalExponent = -126;

    /// <summary>The rendering-size bits for a 1000-UPEM face where the fixed-coordinate scale rounds to zero.</summary>
    private const uint FixedScaleTieBits = 0x017A_4000;

    /// <summary>The next size, where the fixed-coordinate scale rounds to the least positive subnormal.</summary>
    private const uint AboveFixedScaleTieBits = FixedScaleTieBits + 1;

    /// <summary>Preserves a drawable, mutable figure as the line collapses and as its scale becomes subnormal.</summary>
    /// <param name="unitsPerEm">The design units of the selected face.</param>
    /// <param name="collection">Whether to select the second face of a TTC.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(16, false)]
    [Arguments(999, false)]
    [Arguments(1000, false)]
    [Arguments(1000, true)]
    [Arguments(2048, true)]
    [Arguments(13_107, false)]
    [Arguments(13_107, true)]
    public async Task SmallRenderingSizesPreserveLineAndDegenerateBounds(int unitsPerEm, bool collection)
    {
        const double halfwayToEpsilon = (double)float.Epsilon / 2;
        var program = Convert.FromHexString(LineProgram);
        var face = collection
            ? GlyphTypefaceCffContractTests.CreateFace(CreateCffDesignScaleCollection(program, unitsPerEm, []), "#1")
            : GlyphTypefaceCffContractTests.CreateFace(CreateCff(program, unitsPerEm: unitsPerEm));
        var halfNormalScaleSize = MathF.ScaleB(unitsPerEm, MinimumNormalExponent - 1);
        var normalScaleSize = MathF.ScaleB(unitsPerEm, MinimumNormalExponent);
        (double Size, uint EndpointBits)[] cases =
        [
            (double.BitIncrement(halfwayToEpsilon), 0),
            (float.Epsilon, 0),
            (halfNormalScaleSize, 0x0348_0000),
            (normalScaleSize, 0x03C8_0000),
        ];

        foreach (var (size, endpointBits) in cases)
        {
            var path = await GetPath(face, TestGlyph, size, double.NaN);
            await AssertDiagonalLine(path, endpointBits);
            path.FillRule = FillRule.EvenOdd;
            path.Figures.Clear();

            var fresh = await GetPath(face, TestGlyph, size, double.PositiveInfinity);
            await Assert.That(ReferenceEquals(path, fresh)).IsFalse();
            await AssertDiagonalLine(fresh, endpointBits);
        }
    }

    /// <summary>Preserves the cubic controls and closing topology across the first nonzero fixed-coordinate scale.</summary>
    /// <param name="sizeBits">The rendering size in binary32.</param>
    /// <param name="pointMagnitudeBits">The binary32 magnitude of each coordinate at 100 design units.</param>
    /// <param name="endXBits">The binary32 value of the endpoint at 200 design units.</param>
    /// <param name="collection">Whether to select the second face of a TTC.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(FixedScaleTieBits, 0U, 0U, false)]
    [Arguments(AboveFixedScaleTieBits, 0x0064_0000U, 0x00C8_0000U, false)]
    [Arguments(FixedScaleTieBits, 0U, 0U, true)]
    [Arguments(AboveFixedScaleTieBits, 0x0064_0000U, 0x00C8_0000U, true)]
    public async Task AdjacentRenderingSizesCrossFixedScaleUnderflow(uint sizeBits, uint pointMagnitudeBits, uint endXBits, bool collection)
    {
        var face = CreateFace(CreateCff(Convert.FromHexString(CubicProgram)), collection);
        var path = await GetPath(face, TestGlyph, FloatFromBits(sizeBits), 0);
        var figure = await AssertDrawnFigure(path, 1);
        var negativeBits = pointMagnitudeBits == 0 ? 0 : pointMagnitudeBits | 0x8000_0000;
        var curve = await AssertSegment<BezierSegment>(figure, 0);

        await AssertPoint(figure.StartPoint, negativeBits, negativeBits);
        await AssertPoint(curve.Point1, 0, 0);
        await AssertPoint(curve.Point2, pointMagnitudeBits, pointMagnitudeBits);
        await AssertPoint(curve.Point3, endXBits, 0);
        await AssertPoint(path.Bounds.TopLeft, negativeBits, negativeBits);
    }

    /// <summary>Retains the supported uniform Top DICT transform at the first nonzero fixed-coordinate scale.</summary>
    /// <param name="collection">Whether to select the second face of a TTC.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TinyOutlineUsesTopDictionaryFontMatrix(bool collection)
    {
        const double diagonal = .5 / UnitsPerEm;
        const double startX = -.5;
        const double startY = .25;
        const double deltaX = 1.25;
        const double deltaY = -.5;
        byte[] program = [.. CffFixed(startX), .. CffFixed(startY), 21, .. CffFixed(deltaX), .. CffFixed(deltaY), 5, 14];
        var face = CreateFace(CreateCff(program, topDictionary: CffFontMatrix(diagonal, diagonal)), collection);
        var path = await GetPath(face, TestGlyph, FloatFromBits(AboveFixedScaleTieBits), 0);
        var figure = await AssertDrawnFigure(path, 1);
        var line = await AssertSegment<LineSegment>(figure, 0);

        await AssertPoint(figure.StartPoint, 0x8000_4000, 0x8000_2000);
        await AssertPoint(line.Point, 0x0000_6000, 0x0000_2000);
        await Assert.That(path.Bounds).IsEqualTo(new(FloatFromBits(0x8000_4000), FloatFromBits(0x8000_2000), FloatFromBits(0x0000_A000), FloatFromBits(0x0000_4000)));
    }

    /// <summary>Retains the selected CID font matrix and the separate closing line at the first nonzero scale.</summary>
    /// <param name="collection">Whether to select the second face of a TTC.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TinyOutlineUsesSelectedCidFontMatrix(bool collection)
    {
        const double firstDiagonal = .75 / UnitsPerEm;
        const double secondDiagonal = 1.5 / UnitsPerEm;
        const int segmentCount = 2;
        var font = CreateCffCid(
            useRanges: true,
            options: new(Matrices: (null, CffFontMatrix(firstDiagonal, firstDiagonal), CffFontMatrix(secondDiagonal, secondDiagonal)), CoordinateFactors: (1, 1)));
        var face = CreateFace(font, collection);
        var size = FloatFromBits(AboveFixedScaleTieBits);

        var first = await AssertDrawnFigure(await GetPath(face, TestGlyph, size, 0), segmentCount);
        var curve = await AssertSegment<BezierSegment>(first, 0);
        var line = await AssertSegment<LineSegment>(first, 1);
        await AssertPoint(first.StartPoint, 0x000F_3000, 0x8016_B000);
        await AssertPoint(curve.Point1, 0x000F_2FFF, 0x802D_2FFF);
        await AssertPoint(curve.Point2, 0x0025_AFFF, 0x8043_B001);
        await AssertPoint(curve.Point3, 0x0034_B001, 0x8025_B000);
        await AssertPoint(line.Point, 0x000F_2FFF, 0x8043_B001);

        const ushort secondGlyph = 2;
        var second = await AssertDrawnFigure(await GetPath(face, secondGlyph, size, 0), segmentCount);
        var secondCurve = await AssertSegment<BezierSegment>(second, 0);
        await AssertPoint(second.StartPoint, 0x001E_6000, 0x802D_6000);
        await AssertPoint(secondCurve.Point3, 0x00D2_C002, 0x804B_6000);
    }

    /// <summary>Uses a drawn .notdef for out-of-range glyphs and preserves the empty paths of empty and malformed glyphs.</summary>
    /// <param name="collection">Whether to select the second face of a TTC.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TinyOutlineDistinguishesNotdefFromEmptyOrMalformedGlyphs(bool collection)
    {
        const byte endChar = 14;
        const ushort malformed = 2;
        const ushort empty = 3;
        var font = CreateCffWithCharset(
            [Convert.FromHexString(LineProgram), Convert.FromHexString(CubicProgram), Convert.FromHexString(MalformedProgram), [endChar], [endChar], [endChar], [endChar]],
            ([], 0),
            [],
            0,
            null,
            null);
        var face = CreateFace(font, collection);

        foreach (var glyph in new ushort[] { 0, GlyphCount, ushort.MaxValue })
        {
            await AssertDiagonalLine(await GetPath(face, glyph, float.Epsilon, 0), 0);
        }

        foreach (var glyph in new[] { malformed, empty })
        {
            var path = await GetPath(face, glyph, float.Epsilon, 0);
            await Assert.That(path.IsEmpty()).IsTrue();
            await Assert.That(path.Bounds.IsEmpty).IsTrue();
            await Assert.That(path.Figures.Count).IsEqualTo(0);
            await Assert.That(path.IsFrozen).IsFalse();
            await Assert.That(path.FillRule).IsEqualTo(FillRule.Nonzero);
            path.Figures.Add(new());

            var fresh = await GetPath(face, glyph, float.Epsilon, 0);
            await Assert.That(ReferenceEquals(path, fresh)).IsFalse();
            await Assert.That(fresh.Figures.Count).IsEqualTo(0);
        }
    }

    /// <summary>Rejects rendering sizes that round to zero or are NaN.</summary>
    /// <param name="size">The rendering size supplied to the public API.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments((double)float.Epsilon / 2)]
    [Arguments(double.NaN)]
    public async Task TinyOutlineRejectsZeroAfterCastingAndNaN(double size)
    {
        var face = CreateFace(CreateCff(Convert.FromHexString(LineProgram)), false);
        var error = await Assert.That(() => face.GetGlyphOutline(TestGlyph, size, double.NaN)).ThrowsExactly<ArgumentException>();

        await Assert.That(error!.ParamName).IsNull();
    }

    /// <summary>Opens the fixture as an OTF or as the second face of a TTC.</summary>
    /// <param name="font">The OTF bytes.</param>
    /// <param name="collection">Whether to wrap the OTF in a collection.</param>
    /// <returns>The selected face.</returns>
    private static GlyphTypeface CreateFace(byte[] font, bool collection) =>
        collection ? GlyphTypefaceCffContractTests.CreateFace(WrapCffInCollection(font), "#1") : GlyphTypefaceCffContractTests.CreateFace(font);

    /// <summary>Interprets an unsigned integer as binary32 bits.</summary>
    /// <param name="bits">The stored bits.</param>
    /// <returns>The corresponding float.</returns>
    private static float FloatFromBits(uint bits) => BitConverter.UInt32BitsToSingle(bits);

    /// <summary>Reads the outline and asserts that the returned geometry is a path.</summary>
    /// <param name="face">The fixture face.</param>
    /// <param name="glyph">The requested glyph.</param>
    /// <param name="size">The rendering size.</param>
    /// <param name="hintingSize">The hinting size.</param>
    /// <returns>The path for the requested glyph.</returns>
    private static async Task<PathGeometry> GetPath(GlyphTypeface face, ushort glyph, double size, double hintingSize) =>
        (await Assert.That(face.GetGlyphOutline(glyph, size, hintingSize)).IsTypeOf<PathGeometry>())!;

    /// <summary>Checks the shape and flags of a one-figure outline.</summary>
    /// <param name="path">The outline.</param>
    /// <param name="segmentCount">The expected segment count.</param>
    /// <returns>The verified figure.</returns>
    private static async Task<PathFigure> AssertDrawnFigure(PathGeometry path, int segmentCount)
    {
        await Assert.That(path.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(path.IsFrozen).IsFalse();
        await Assert.That(path.IsEmpty()).IsFalse();
        await Assert.That(path.Bounds.IsEmpty).IsFalse();
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        var figure = path.Figures[0];
        await Assert.That(figure.IsClosed).IsTrue();
        await Assert.That(figure.IsFilled).IsTrue();
        await Assert.That(figure.Segments.Count).IsEqualTo(segmentCount);
        return figure;
    }

    /// <summary>Checks a segment's native shape and flags.</summary>
    /// <typeparam name="T">The expected segment type.</typeparam>
    /// <param name="figure">The outline figure.</param>
    /// <param name="index">The segment index.</param>
    /// <returns>The verified segment.</returns>
    private static async Task<T> AssertSegment<T>(PathFigure figure, int index)
        where T : PathSegment
    {
        var segment = (await Assert.That(figure.Segments[index]).IsTypeOf<T>())!;
        await Assert.That(segment.IsStroked).IsTrue();
        await Assert.That(segment.IsSmoothJoin).IsFalse();
        return segment;
    }

    /// <summary>Checks the exact coordinates and bounds of the diagonal line fixture.</summary>
    /// <param name="path">The outline.</param>
    /// <param name="endpointBits">The binary32 value on both endpoint axes.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertDiagonalLine(PathGeometry path, uint endpointBits)
    {
        var figure = await AssertDrawnFigure(path, 1);
        var line = await AssertSegment<LineSegment>(figure, 0);
        var endpoint = FloatFromBits(endpointBits);

        await AssertPoint(figure.StartPoint, 0, 0);
        await AssertPoint(line.Point, endpointBits, endpointBits);
        await Assert.That(path.Bounds).IsEqualTo(new(0, 0, endpoint, endpoint));
    }

    /// <summary>Checks exact public double values, including the sign of zero.</summary>
    /// <param name="point">The public outline coordinate.</param>
    /// <param name="x">The native binary32 X bits.</param>
    /// <param name="y">The native binary32 Y bits.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertPoint(Point point, uint x, uint y)
    {
        await Assert.That(BitConverter.DoubleToUInt64Bits(point.X)).IsEqualTo(BitConverter.DoubleToUInt64Bits(FloatFromBits(x)));
        await Assert.That(BitConverter.DoubleToUInt64Bits(point.Y)).IsEqualTo(BitConverter.DoubleToUInt64Bits(FloatFromBits(y)));
    }
}
