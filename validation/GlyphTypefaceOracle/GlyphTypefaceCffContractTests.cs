// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Exercises the public metrics and outline of standalone CFF1 faces.</summary>
public sealed class GlyphTypefaceCffContractTests
{
    /// <summary>The independently selected fixture glyph.</summary>
    private const ushort TestGlyph = 1;

    /// <summary>The Type 2 operand encoding of zero.</summary>
    private const int Zero = 139;

    /// <summary>The Type 2 endchar operator.</summary>
    private const int EndChar = 14;

    /// <summary>The Type 2 rmoveto operator.</summary>
    private const int RelativeMove = 21;

    /// <summary>The Type 2 rlineto operator.</summary>
    private const int RelativeLine = 5;

    /// <summary>The Type 2 rrcurveto operator.</summary>
    private const int RelativeCurve = 8;

    /// <summary>The Type 2 operand encoding of 50.</summary>
    private const int EncodedFifty = 189;

    /// <summary>The Type 2 operand encoding of 100.</summary>
    private const int EncodedHundred = 239;

    /// <summary>The width delta that exercises half-up rounding.</summary>
    private const double HalfWidthDelta = 42.5;

    /// <summary>The number of ticks in one signed Type 2 16.16 design unit.</summary>
    private const int FixedOne = 65_536;

    /// <summary>The Type 2 escape prefix.</summary>
    private const byte Type2Escape = 12;

    /// <summary>The escaped Type 2 transient array write opcode.</summary>
    private const byte Put = 20;

    /// <summary>The escaped Type 2 transient array read opcode.</summary>
    private const byte Get = 21;

    /// <summary>The escaped Type 2 random opcode.</summary>
    private const byte Random = 23;

    /// <summary>The escaped Type 2 division opcode.</summary>
    private const byte Divide = 12;

    /// <summary>The escaped Type 2 multiplication opcode.</summary>
    private const byte Multiply = 24;

    /// <summary>The escaped Type 2 square-root opcode.</summary>
    private const byte SquareRoot = 26;

    /// <summary>The first distinct fractional value in the Type 2 stack fixtures.</summary>
    private const double StackFirst = 11.25;

    /// <summary>The second distinct fractional value in the Type 2 stack fixtures.</summary>
    private const double StackSecond = 22.5;

    /// <summary>The third distinct fractional value in the Type 2 stack fixtures.</summary>
    private const double StackThird = 33.75;

    /// <summary>The fourth distinct fractional value in the Type 2 stack fixtures.</summary>
    private const double StackFourth = 44.125;

    /// <summary>Empty-stack dotsection preserves the outline and width of the same drawing.</summary>
    /// <param name="program">The charstring containing dotsection or its subroutine call.</param>
    /// <param name="control">The equivalent drawing without dotsection or subroutine calls.</param>
    /// <param name="advance">The normalized width selected by the charstring.</param>
    /// <param name="local">The optional local subroutine body.</param>
    /// <param name="global">The optional global subroutine body.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("0C00A9B315EF8B8BEF050E", "A9B315EF8B8BEF050E", 0.5, null, null)] // Before default width selection.
    [Arguments("0C00F888A9B315EF8B8BEF050E", "F888A9B315EF8B8BEF050E", 0.9, null, null)] // Before explicit width selection.
    [Arguments("F888A9B3150C00EF8B8BEF050E", "F888A9B315EF8B8BEF050E", 0.9, null, null)] // After explicit width selection.
    [Arguments("9FB3010C00A9B315EF8B8BEF050E", "9FB301A9B315EF8B8BEF050E", 0.5, null, null)] // After hstem.
    [Arguments("A9B315EF8B8BEF050C000E", "A9B315EF8B8BEF050E", 0.5, null, null)] // After drawing.
    [Arguments("A9B315200AEF8B8BEF050E", "A9B315EF8B8BEF050E", 0.5, "0C000B", null)] // Local call.
    [Arguments("A9B315201DEF8B8BEF050E", "A9B315EF8B8BEF050E", 0.5, null, "0C000B")] // Global call.
    [Arguments("A9B315200AEF8B8BEF050E", "A9B315EF8B8BEF050E", 0.5, "201D0B", "0C000B")] // Local call into a global subroutine.
    public async Task EmptyStackDotSectionPreservesDrawingAndWidth(string program, string control, double advance, string? local, string? global)
    {
        var font = CreateCff(
            Convert.FromHexString(program),
            Widths(),
            local is null ? null : [Convert.FromHexString(local)],
            global is null ? null : [Convert.FromHexString(global)]);
        var baseline = CreateCff(Convert.FromHexString(control), Widths());

        foreach (var collection in new[] { false, true })
        {
            var actual = collection ? CreateFace(WrapCffInCollection(font), "1") : CreateFace(font);
            var expected = collection ? CreateFace(WrapCffInCollection(baseline), "1") : CreateFace(baseline);

            await AssertSameDrawnOutline(actual, expected);
            await Assert.That(actual.AdvanceWidths[TestGlyph]).IsEqualTo(advance);
            await Assert.That(actual.LeftSideBearings[TestGlyph]).IsEqualTo(expected.LeftSideBearings[TestGlyph]);
            await Assert.That(actual.RightSideBearings[TestGlyph]).IsEqualTo(expected.RightSideBearings[TestGlyph]);
        }
    }

    /// <summary>Empty-stack dotsection followed by endchar yields a valid glyph without any outline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyStackDotSectionBeforeEndCharUsesDefaultWidth()
    {
        const byte dotSection = 0;
        const double defaultAdvance = 0.5;
        var font = CreateCff([Type2Escape, dotSection, EndChar], Widths());

        foreach (var collection in new[] { false, true })
        {
            var face = collection ? CreateFace(WrapCffInCollection(font), "1") : CreateFace(font);

            await Assert.That(face.GetGlyphOutline(TestGlyph, UnitsPerEm, 0).IsEmpty()).IsTrue();
            await Assert.That(face.AdvanceWidths[TestGlyph]).IsEqualTo(defaultAdvance);
        }
    }

    /// <summary>Normalizes Type 2 outlines and metrics using the selected face's design units.</summary>
    /// <param name="unitsPerEm">The design units in the selected face's head table.</param>
    /// <param name="explicitMatrix">Whether to encode the exact reciprocal as a FontMatrix.</param>
    /// <param name="collection">Whether to select the second face of a TTC v2.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(16, false, false)]
    [Arguments(16, true, false)]
    [Arguments(17, false, false)]
    [Arguments(17, true, false)]
    [Arguments(777, false, false)]
    [Arguments(777, true, false)]
    [Arguments(1000, false, false)]
    [Arguments(1000, true, false)]
    [Arguments(2000, false, false)]
    [Arguments(2000, true, false)]
    [Arguments(2048, false, false)]
    [Arguments(2048, true, false)]
    [Arguments(12_000, false, false)]
    [Arguments(12_000, true, false)]
    [Arguments(13_107, false, false)]
    [Arguments(13_107, true, false)]
    [Arguments(777, false, true)]
    [Arguments(777, true, true)]
    [Arguments(13_107, false, true)]
    [Arguments(13_107, true, true)]
    public async Task DesignUnitsScaleFractionalOutlineAndMetrics(int unitsPerEm, bool explicitMatrix, bool collection)
    {
        const double size = 37.253;
        const float startX = 50.25F;
        const float startY = -10.5F;
        const float controlX = 151.5F;
        const float controlY = -110.75F;
        const double advance = 450;
        const double left = 50;
        const double right = 298;
        const double top = 689;
        const double bottom = 189;
        const double baselineToBottom = 11;
        var reciprocal = 1D / unitsPerEm;
        var topDictionary = explicitMatrix ? CffFontMatrix(reciprocal, reciprocal) : [];
        var program = MixedOutline();
        var face = collection
            ? CreateFace(CreateCffDesignScaleCollection(program, unitsPerEm, topDictionary), "#1")
            : CreateFace(CreateCff(program, topDictionary: topDictionary, unitsPerEm: unitsPerEm));
        var path = (await Assert.That(face.GetGlyphOutline(TestGlyph, size, 0)).IsTypeOf<PathGeometry>())!;
        var scale = (float)size / unitsPerEm;

        await Assert.That(path.Figures.Count).IsEqualTo(1);
        var figure = path.Figures[0];
        await Assert.That(figure.StartPoint).IsEqualTo(new(startX * scale, startY * scale));
        var curve = (await Assert.That(figure.Segments[0]).IsTypeOf<BezierSegment>())!;
        await Assert.That(curve.Point2).IsEqualTo(new(controlX * scale, controlY * scale));
        await Assert.That(face.AdvanceWidths[TestGlyph]).IsEqualTo(advance / unitsPerEm);
        await Assert.That(face.LeftSideBearings[TestGlyph]).IsEqualTo(left / unitsPerEm);
        await Assert.That(face.RightSideBearings[TestGlyph]).IsEqualTo(right / unitsPerEm);
        await Assert.That(face.TopSideBearings[TestGlyph]).IsEqualTo(top / unitsPerEm);
        await Assert.That(face.BottomSideBearings[TestGlyph]).IsEqualTo(bottom / unitsPerEm);
        await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[TestGlyph]).IsEqualTo(baselineToBottom / unitsPerEm);
    }

    /// <summary>Widths and bearings come from the charstring and its complete control envelope.</summary>
    /// <param name="hasVerticalMetrics">Whether vertical metrics are independently supplied.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MetricsUseCharStringWidthAndControlEnvelope(bool hasVerticalMetrics)
    {
        const double advance = 0.45;
        const double left = 0.05;
        const double right = 0.298;
        const double topWithVerticalMetrics = 0.1;
        const double topWithoutVerticalMetrics = 0.689;
        const double bottomWithVerticalMetrics = 0.778;
        const double bottomWithoutVerticalMetrics = 0.189;
        const double baselineToBottom = 0.011;
        var face = CreateFace(CreateCff(MixedOutline(), verticalMetrics: hasVerticalMetrics));

        await Assert.That(face.AdvanceWidths[TestGlyph]).IsEqualTo(advance);
        await Assert.That(face.LeftSideBearings[TestGlyph]).IsEqualTo(left);
        await Assert.That(face.RightSideBearings[TestGlyph]).IsEqualTo(right);
        await Assert.That(face.AdvanceHeights[TestGlyph]).IsEqualTo(1D);
        await Assert.That(face.TopSideBearings[TestGlyph]).IsEqualTo(hasVerticalMetrics ? topWithVerticalMetrics : topWithoutVerticalMetrics);
        await Assert.That(face.BottomSideBearings[TestGlyph]).IsEqualTo(hasVerticalMetrics ? bottomWithVerticalMetrics : bottomWithoutVerticalMetrics);
        await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[TestGlyph]).IsEqualTo(baselineToBottom);
    }

    /// <summary>Outline commands preserve fractional points, native segment shape and fresh mutable geometry.</summary>
    /// <param name="size">The requested rendering em size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1000D)]
    [Arguments(11.003D)]
    [Arguments(64.013D)]
    [Arguments(17000.325D)]
    [Arguments(0.1D)]
    public async Task OutlinePreservesFractionalCubicAndClosingLines(double size)
    {
        const float startX = 50.25F;
        const float startY = -10.5F;
        const float controlY = -110.75F;
        const float curveEndX = 151.5F;
        const float firstLineEndX = 101.25F;
        const float firstLineEndY = 10.25F;
        const int mixedSegments = 2;
        const int lineEndpoints = 2;
        var face = CreateFace(CreateCff(MixedOutline()));
        var path = (await Assert.That(face.GetGlyphOutline(TestGlyph, size, double.NaN)).IsTypeOf<PathGeometry>())!;
        var scale = (float)size / UnitsPerEm;
        Point Scaled(float x, float y) => new(x * scale, y * scale);

        await Assert.That(path.IsFrozen).IsFalse();
        await Assert.That(path.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        var figure = path.Figures[0];
        await Assert.That(figure.IsClosed).IsTrue();
        await Assert.That(figure.IsFilled).IsTrue();
        await Assert.That(figure.StartPoint).IsEqualTo(Scaled(startX, startY));
        await Assert.That(figure.Segments.Count).IsEqualTo(mixedSegments);

        var curve = (await Assert.That(figure.Segments[0]).IsTypeOf<BezierSegment>())!;
        await Assert.That(curve.Point1).IsEqualTo(Scaled(startX, controlY));
        await Assert.That(curve.Point2).IsEqualTo(Scaled(curveEndX, controlY));
        await Assert.That(curve.Point3).IsEqualTo(Scaled(curveEndX, startY));
        await Assert.That(curve.IsStroked).IsTrue();
        await Assert.That(curve.IsSmoothJoin).IsFalse();
        var lines = (await Assert.That(figure.Segments[1]).IsTypeOf<PolyLineSegment>())!;
        await Assert.That(lines.Points.Count).IsEqualTo(lineEndpoints);
        await Assert.That(lines.Points[0]).IsEqualTo(Scaled(firstLineEndX, firstLineEndY));
        await Assert.That(lines.Points[1]).IsEqualTo(figure.StartPoint);
        await Assert.That(lines.IsStroked).IsTrue();
        await Assert.That(lines.IsSmoothJoin).IsFalse();

        lines.Points.Clear();
        var fresh = (await Assert.That(face.GetGlyphOutline(TestGlyph, size, double.PositiveInfinity)).IsTypeOf<PathGeometry>())!;
        await Assert.That(ReferenceEquals(path, fresh)).IsFalse();
        var freshLines = (await Assert.That(fresh.Figures[0].Segments[1]).IsTypeOf<PolyLineSegment>())!;
        await Assert.That(freshLines.Points.Count).IsEqualTo(lineEndpoints);
    }

    /// <summary>Metrics for empty glyphs retain their default width or a rounded nominal-width delta.</summary>
    /// <param name="explicitWidth">Whether endchar supplies a width delta.</param>
    /// <param name="advance">The expected rounded charstring width in design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 500)]
    [Arguments(true, 443)]
    public async Task EmptyOutlineRetainsPrivateDefaultOrExplicitWidth(bool explicitWidth, int advance)
    {
        byte[] program = explicitWidth ? [.. CffFixed(HalfWidthDelta), EndChar] : [EndChar];
        var face = CreateFace(CreateCff(program, Widths()));
        var path = (await Assert.That(face.GetGlyphOutline(TestGlyph, UnitsPerEm, 0)).IsTypeOf<PathGeometry>())!;
        var missing = (await Assert.That(face.GetGlyphOutline(ushort.MaxValue, UnitsPerEm, 0)).IsTypeOf<PathGeometry>())!;

        await Assert.That(path.Figures.Count).IsEqualTo(0);
        await Assert.That(path.Bounds.IsEmpty).IsTrue();
        await Assert.That(path.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(missing.Figures.Count).IsEqualTo(0);
        await Assert.That(ReferenceEquals(path, missing)).IsFalse();
        await Assert.That(face.AdvanceWidths[TestGlyph]).IsEqualTo((double)advance / UnitsPerEm);
        await Assert.That(face.LeftSideBearings[TestGlyph]).IsEqualTo(0D);
        await Assert.That(face.RightSideBearings[TestGlyph]).IsEqualTo((double)advance / UnitsPerEm);
    }

    /// <summary>Fractional Private DICT widths are parsed before the Type 2 width is rounded.</summary>
    /// <param name="explicitWidth">Whether endchar supplies a width delta.</param>
    /// <param name="advance">The expected rounded charstring width in design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 501)]
    [Arguments(true, 443)]
    public async Task MetricsRoundFractionalPrivateWidthsAfterAddingDelta(bool explicitWidth, int advance)
    {
        const double widthDelta = 42.25;
        byte[] privateDictionary = [30, 0x50, 0x0A, 0x75, 0xFF, 20, 30, 0x40, 0x0A, 0x25, 0xFF, 21];
        byte[] program = explicitWidth ? [.. CffFixed(widthDelta), EndChar] : [EndChar];
        var face = CreateFace(CreateCff(program, privateDictionary));

        await Assert.That(face.AdvanceWidths[TestGlyph]).IsEqualTo((double)advance / UnitsPerEm);
    }

    /// <summary>Normalization uses division and an explicitly drawn zero-length line survives.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetricsDivideDirectlyAndOutlineRetainsZeroLengthLine()
    {
        const double advance = 18;
        const double coordinate = 9;
        var face = CreateFace(CreateCff([.. CffFixed(advance), .. CffFixed(coordinate), .. CffFixed(-coordinate), RelativeMove, Zero, Zero, RelativeLine, EndChar]));
        var path = (await Assert.That(face.GetGlyphOutline(TestGlyph, UnitsPerEm, 0)).IsTypeOf<PathGeometry>())!;
        var figure = path.Figures[0];
        var line = (await Assert.That(figure.Segments[0]).IsTypeOf<LineSegment>())!;

        await Assert.That(figure.StartPoint).IsEqualTo(new(coordinate, coordinate));
        await Assert.That(line.Point).IsEqualTo(figure.StartPoint);
        await Assert.That(face.AdvanceWidths[TestGlyph]).IsEqualTo(advance / UnitsPerEm);
        await Assert.That(face.LeftSideBearings[TestGlyph]).IsEqualTo(coordinate / UnitsPerEm);
        await Assert.That(face.RightSideBearings[TestGlyph]).IsEqualTo(coordinate / UnitsPerEm);
        await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[TestGlyph]).IsEqualTo(coordinate / UnitsPerEm);
    }

    /// <summary>Subroutine calls preserve operands, hint state and consecutive segment grouping.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutlineSharesOperandsAcrossSubroutinesAndSkipsBothMultiByteMasks()
    {
        const double advance = 0.443;
        const double left = 0.05;
        const double right = 0.293;
        const int startX = 50;
        const int endX = 150;
        const int endY = -100;
        const int lineEndpoints = 2;
        const int hstemhm = 18;
        const int cntrmask = 20;
        const int hintmask = 19;
        const int firstSubroutine = 32; // Type 2 encoding of -107.
        const int callsubr = 10;
        const int callgsubr = 29;
        const int returnOperator = 11;
        byte[] program =
        [
            .. CffFixed(HalfWidthDelta),
            Zero, 149, 149, 149, 149, 149, 149, 149, hstemhm,
            Zero, 149, 149, 149, 149, 149, 149, 149, 149, 149, cntrmask, 0xAA, 0x80,
            hintmask, 0x55, 0x00,
            EncodedFifty, Zero, RelativeMove,
            EncodedHundred, Zero, firstSubroutine, callsubr,
            Zero, EncodedHundred, firstSubroutine, callgsubr,
            EndChar,
        ];
        var face = CreateFace(CreateCff(program, Widths(), [[RelativeLine, returnOperator]], [[firstSubroutine, callsubr, returnOperator]]));
        var path = (await Assert.That(face.GetGlyphOutline(TestGlyph, UnitsPerEm, 0)).IsTypeOf<PathGeometry>())!;
        var figure = path.Figures[0];

        await Assert.That(face.AdvanceWidths[TestGlyph]).IsEqualTo(advance);
        await Assert.That(face.LeftSideBearings[TestGlyph]).IsEqualTo(left);
        await Assert.That(face.RightSideBearings[TestGlyph]).IsEqualTo(right);
        await Assert.That(figure.StartPoint).IsEqualTo(new(startX, 0));
        await Assert.That(figure.Segments.Count).IsEqualTo(1);
        var lines = (await Assert.That(figure.Segments[0]).IsTypeOf<PolyLineSegment>())!;
        await Assert.That(lines.Points.Count).IsEqualTo(lineEndpoints);
        await Assert.That(lines.Points[0]).IsEqualTo(new(endX, 0));
        await Assert.That(lines.Points[1]).IsEqualTo(new(endX, endY));
    }

    /// <summary>A move-only contour contributes no figure or bounds but does change the relative origin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutlineOmitsMoveOnlyContoursAndPreservesNextRelativeOrigin()
    {
        const double startX = 200;
        const double startY = -200;
        const int lineLength = 100;
        var face = CreateFace(CreateCff([EncodedHundred, EncodedHundred, RelativeMove, EncodedHundred, EncodedHundred, RelativeMove, EncodedHundred, Zero, RelativeLine, EndChar]));
        var path = (await Assert.That(face.GetGlyphOutline(TestGlyph, UnitsPerEm, 0)).IsTypeOf<PathGeometry>())!;

        await Assert.That(path.Figures.Count).IsEqualTo(1);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(startX, startY));
        await Assert.That(path.Bounds).IsEqualTo(new(startX, startY, lineLength, 0));
        await Assert.That(face.LeftSideBearings[TestGlyph]).IsEqualTo(startX / UnitsPerEm);
    }

    /// <summary>Compact and flex operators draw the same curves as explicit relative commands.</summary>
    /// <param name="operatorName">The Type 2 operator under test.</param>
    /// <param name="compactHex">The compact Type 2 program after the initial move.</param>
    /// <param name="explicitHex">The equivalent explicit relative program.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("vvcurveto", "959FA9B3BD1A", "959FA9B38BBD08")]
    [Arguments("hhcurveto", "959FA9B3BD1B", "9F95A9B3BD8B08")]
    [Arguments("hvcurveto", "9FA9B3BDC7D1DBE5EF1F", "9F8BA9B38BBD8BC7D1DBE5EF08")]
    [Arguments("vhcurveto", "9FA9B3BDC7D1DBE5EF1E", "8B9FA9B3BD8BC78BD1DBEFE508")]
    [Arguments("rcurveline", "959FA9B38BBDB3C718", "959FA9B38BBD08B3C705")]
    [Arguments("rlinecurve", "B3C7959FA9B38BBD19", "B3C705959FA9B38BBD08")]
    [Arguments("hflex", "959F8CA9B3BDC70C22", "958B9F8CA98BB38BBD8AC78B08")]
    [Arguments("flex", "958B9F8CA98BB38BBD8AC78BBD0C23", "958B9F8CA98BB38BBD8AC78B08")]
    [Arguments("hflex1", "958D9F8EA9B3BD89C70C24", "958D9F8EA98BB38BBD89C78808")]
    [Arguments("flex1 x", "958D9F8EA98FB390BD91C70C25", "958D9F8EA98FB390BD91C77708")]
    [Arguments("flex1 y", "8D958E9F8FA990B391BDC70C25", "8D958E9F8FA990B391BD77C708")]
    public async Task CompactCurveOperatorsMatchExplicitRelativeCommands(string operatorName, string compactHex, string explicitHex)
    {
        var compact = CreateFace(CreateCff([EncodedFifty, Zero, RelativeMove, .. Convert.FromHexString(compactHex), EndChar]));
        var expanded = CreateFace(CreateCff([EncodedFifty, Zero, RelativeMove, .. Convert.FromHexString(explicitHex), EndChar]));
        var compactPath = compact.GetGlyphOutline(TestGlyph, UnitsPerEm, 0);
        var expandedPath = expanded.GetGlyphOutline(TestGlyph, UnitsPerEm, 0);

        await Assert.That(compactPath.ToString(CultureInfo.InvariantCulture))
            .IsEqualTo(expandedPath.ToString(CultureInfo.InvariantCulture))
            .Because(operatorName);
        await Assert.That(compact.LeftSideBearings[TestGlyph]).IsEqualTo(expanded.LeftSideBearings[TestGlyph]);
        await Assert.That(compact.RightSideBearings[TestGlyph]).IsEqualTo(expanded.RightSideBearings[TestGlyph]);
        await Assert.That(compact.TopSideBearings[TestGlyph]).IsEqualTo(expanded.TopSideBearings[TestGlyph]);
    }

    /// <summary>Escaped arithmetic and stack operators leave the expected relative move operands.</summary>
    /// <param name="hex">The Type 2 operands and escaped operator before rmoveto.</param>
    /// <param name="x">The resulting x coordinate.</param>
    /// <param name="y">The resulting y coordinate in outline space.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("6D0C09B3", 30, -40)] // abs(-30), 40.
    [Arguments("959F0C0AB3", 30, -40)] // add(10, 20), 40.
    [Arguments("BD9F0C0BB3", 30, -40)] // sub(50, 20), 40.
    [Arguments("6D0C0EB3", 30, -40)] // neg(-30), 40.
    [Arguments("A9B3D10C12", 30, -40)] // Drop 70 above 30 and 40.
    [Arguments("A90C1B", 30, -30)] // Duplicate 30.
    [Arguments("B3A90C1C", 30, -40)] // Exchange 40 and 30.
    [Arguments("FF7FFF00008E0C0AB3", -32_766, -40)] // 32767 + 3 wraps.
    [Arguments("FF800000008E0C0BB3", 32_765, -40)] // -32768 - 3 wraps.
    [Arguments("FF800000000C0EB3", -32_768, -40)] // Negating the fixed minimum wraps.
    [Arguments("FF800000000C09B3", -32_768, -40)] // The fixed minimum remains negative after abs.
    public async Task EscapedOperatorsSupplyRelativeMoveOperands(string hex, int x, int y)
    {
        var face = CreateFace(CreateCff(OutlineAfterMoveOperands(Convert.FromHexString(hex))));

        await AssertOutlineStart(face, new(x, y));
    }

    /// <summary>Type 2 logic tests nonzero raw operands and produces a fixed-point zero or one.</summary>
    /// <param name="hex">The Type 2 operands and escaped logical operator before rmoveto.</param>
    /// <param name="x">The resulting x coordinate.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("8B8B0C03B3", 0)] // and(0, 0).
    [Arguments("FF00000001FFFFFFFFFF0C03B3", 1)] // and(+1 tick, -1 tick).
    [Arguments("8BFF000000010C03B3", 0)] // and(0, +1 tick).
    [Arguments("FFFFFFFFFF8B0C03B3", 0)] // and(-1 tick, 0).
    [Arguments("8B8B0C04B3", 0)] // or(0, 0).
    [Arguments("8BFFFFFFFFFF0C04B3", 1)] // or(0, -1 tick).
    [Arguments("FF000000018B0C04B3", 1)] // or(+1 tick, 0).
    [Arguments("FF00000001FFFFFFFFFF0C04B3", 1)] // or(+1 tick, -1 tick).
    [Arguments("8B0C05B3", 1)] // not(0).
    [Arguments("FF000000010C05B3", 0)] // not(+1 tick).
    [Arguments("FFFFFFFFFF0C05B3", 0)] // not(-1 tick).
    [Arguments("FFFFFFFFFFFFFFFFFFFF0C0FB3", 1)] // eq(-1 tick, -1 tick).
    [Arguments("FF00000001FFFFFFFFFF0C0FB3", 0)] // eq(+1 tick, -1 tick).
    [Arguments("8BFF000000010C0FB3", 0)] // eq(0, +1 tick).
    [Arguments("8CFF000100000C0FB3", 1)] // eq(1, fixed-point 1).
    public async Task EscapedLogicSuppliesBooleanMoveOperand(string hex, int x)
    {
        const int expectedY = -40;
        var face = CreateFace(CreateCff(OutlineAfterMoveOperands(Convert.FromHexString(hex))));

        await AssertOutlineStart(face, new(x, expectedY));
    }

    /// <summary>Type 2 ifelse selects one raw operand using signed fixed-point comparison.</summary>
    /// <param name="hex">The two values to compare.</param>
    /// <param name="x">The resulting x coordinate.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("FFFFFFFFFF8B", -30.5)] // -1 tick < 0.
    [Arguments("8BFFFFFFFFFF", 50.25)] // 0 > -1 tick.
    [Arguments("FF00000001FF00000001", -30.5)] // +1 tick == +1 tick.
    [Arguments("FF7FFFFFFFFF80000000", 50.25)] // The maximum is greater than the minimum.
    public async Task EscapedIfElseSuppliesSelectedFixedPointMoveOperand(string hex, double x)
    {
        const double firstChoice = -30.5;
        const double secondChoice = 50.25;
        const int expectedY = -40;
        const int escape = 12;
        const int ifElse = 22;
        var face = CreateFace(CreateCff(OutlineAfterMoveOperands(
            [.. CffFixed(firstChoice), .. CffFixed(secondChoice), .. Convert.FromHexString(hex), escape, ifElse, Zero - expectedY])));

        await AssertOutlineStart(face, new(x, expectedY));
    }

    /// <summary>Index duplicates a raw operand at a floored depth from the top, with negative depths selecting the top.</summary>
    /// <param name="depth">The signed 16.16 operand depth.</param>
    /// <param name="expected">The operand to append in the explicit baseline.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-32_768D, StackThird)]
    [Arguments(-1D / 65_536, StackThird)]
    [Arguments(0D, StackThird)]
    [Arguments(0.75, StackThird)]
    [Arguments(1.75, StackSecond)]
    [Arguments(2.75, StackFirst)]
    public async Task Type2IndexDuplicatesOperandAtFlooredDepth(double depth, double expected)
    {
        const byte escape = 12;
        const byte index = 29;
        byte[] operands = [.. CffFixed(StackFirst), .. CffFixed(StackSecond), .. CffFixed(StackThird)];
        var baseline = CreateFace(CreateCff(LinesAfterMove([.. operands, .. CffFixed(expected)])));
        var indexed = CreateFace(CreateCff(LinesAfterMove([.. operands, .. CffFixed(depth), escape, index])));

        await AssertSameDrawnOutline(indexed, baseline);
    }

    /// <summary>Roll rotates only the top operands using floored signed arguments and a shift modulo the count.</summary>
    /// <param name="count">The signed 16.16 operand count.</param>
    /// <param name="shift">The signed 16.16 rotation distance.</param>
    /// <param name="first">The expected first operand of the resulting stack.</param>
    /// <param name="second">The expected second operand of the resulting stack.</param>
    /// <param name="third">The expected third operand of the resulting stack.</param>
    /// <param name="fourth">The expected fourth operand of the resulting stack.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.75, 32_767D, StackFirst, StackSecond, StackThird, StackFourth)]
    [Arguments(1D, -32_768D, StackFirst, StackSecond, StackThird, StackFourth)]
    [Arguments(2.75, 1D, StackFirst, StackSecond, StackFourth, StackThird)]
    [Arguments(3D, -1D / 65_536, StackFirst, StackThird, StackFourth, StackSecond)]
    [Arguments(3D, -1.25, StackFirst, StackFourth, StackSecond, StackThird)]
    [Arguments(3D, 0.75, StackFirst, StackSecond, StackThird, StackFourth)]
    [Arguments(3D, 4.75, StackFirst, StackFourth, StackSecond, StackThird)]
    [Arguments(3D, -4D, StackFirst, StackThird, StackFourth, StackSecond)]
    [Arguments(4D, 1D, StackFourth, StackFirst, StackSecond, StackThird)]
    public async Task Type2RollRotatesTopOperands(double count, double shift, double first, double second, double third, double fourth)
    {
        const byte escape = 12;
        const byte roll = 30;
        var baseline = CreateFace(CreateCff(LinesAfterMove([.. CffFixed(first), .. CffFixed(second), .. CffFixed(third), .. CffFixed(fourth)])));
        var rolled = CreateFace(CreateCff(LinesAfterMove(
            [.. CffFixed(StackFirst), .. CffFixed(StackSecond), .. CffFixed(StackThird), .. CffFixed(StackFourth), .. CffFixed(count), .. CffFixed(shift), escape, roll])));

        await AssertSameDrawnOutline(rolled, baseline);
    }

    /// <summary>Index and roll operate on the caller's operands through both local and global subroutines.</summary>
    /// <param name="useIndex">Whether to exercise index or roll.</param>
    /// <param name="collection">Whether to load the CFF face from a collection.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(true, true)]
    [Arguments(false, false)]
    [Arguments(false, true)]
    public async Task Type2IndexAndRollShareStackAcrossSubroutines(bool useIndex, bool collection)
    {
        const byte escape = 12;
        const byte index = 29;
        const byte roll = 30;
        const byte returnOperator = 11;
        const byte callLocal = 10;
        const byte callGlobal = 29;
        const byte firstSubroutine = 32;
        const byte subtract = 11;
        const byte negate = 14;
        const int rollCount = 3;
        const double depthMinuend = 2.25;
        const double depthSubtrahend = 0.75;
        byte[] lower = [.. CffFixed(StackFirst), .. CffFixed(StackSecond), .. CffFixed(StackThird)];
        var program = useIndex
            ? LinesAfterMove([.. lower, firstSubroutine, callGlobal])
            : LinesAfterMove([.. lower, .. CffFixed(StackFourth), Zero + rollCount, firstSubroutine, callLocal]);
        byte[][] local = useIndex
            ? [[escape, index, returnOperator]]
            : [[Zero - 1, escape, negate, firstSubroutine, callGlobal, returnOperator]];
        byte[][] global = useIndex
            ? [[.. CffFixed(depthMinuend), .. CffFixed(depthSubtrahend), escape, subtract, firstSubroutine, callLocal, returnOperator]]
            : [[escape, roll, returnOperator]];
        var expanded = useIndex
            ? LinesAfterMove([.. lower, .. CffFixed(StackSecond)])
            : LinesAfterMove([.. CffFixed(StackFirst), .. CffFixed(StackFourth), .. CffFixed(StackSecond), .. CffFixed(StackThird)]);
        var actualFont = CreateCff(program, localSubroutines: local, globalSubroutines: global);
        var expectedFont = CreateCff(expanded);
        var actual = collection ? CreateFace(WrapCffInCollection(actualFont), "1") : CreateFace(actualFont);
        var expected = collection ? CreateFace(WrapCffInCollection(expectedFont), "1") : CreateFace(expectedFont);

        await AssertSameDrawnOutline(actual, expected);
    }

    /// <summary>Both operators work when their arguments fill the 48-entry operand stack.</summary>
    /// <param name="useIndex">Whether to exercise index or roll.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Type2IndexAndRollAcceptFullOperandStack(bool useIndex)
    {
        const int operandLimit = 48;
        const byte twenty = Zero + 20;
        const byte escape = 12;
        const byte index = 29;
        const byte roll = 30;
        const int indexArgumentsAndMarker = 2;
        const int rollArguments = 2;
        const int rollArgumentsAndMarker = rollArguments + 1;
        var indexPrefix = Enumerable.Repeat((byte)Zero, operandLimit - indexArgumentsAndMarker);
        var rollPrefix = Enumerable.Repeat((byte)Zero, operandLimit - rollArgumentsAndMarker);
        var program = useIndex
            ? LinesAfterMove([.. indexPrefix, twenty, Zero, escape, index])
            : LinesAfterMove([twenty, .. rollPrefix, Zero + operandLimit - rollArguments, Zero - 1, escape, roll]);
        var expanded = useIndex ? LinesAfterMove([.. indexPrefix, twenty, twenty]) : LinesAfterMove([.. rollPrefix, twenty]);

        await AssertSameDrawnOutline(CreateFace(CreateCff(program)), CreateFace(CreateCff(expanded)));
    }

    /// <summary>Storage floors both indices, preserves raw signed operands, and returns the most recent value on repeated reads.</summary>
    /// <param name="writeIndex">The write index in signed 16.16 design units.</param>
    /// <param name="readIndex">A different encoding of the same slot for the read.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.75, 0D)]
    [Arguments(31D, 31.75)]
    public async Task Type2TransientStorageOverwritesAndReadsFlooredSlots(double writeIndex, double readIndex)
    {
        const int equal = 15;
        const int one = Zero + 1;
        const double value = -30.5 - (1D / FixedOne);
        var write = CffFixed(writeIndex);
        var read = CffFixed(readIndex);
        var expectedValue = CffFixed(value);
        var program = LinesAfterMove([
            .. CffFixed(StackFirst), .. write, Type2Escape, Put,
            .. expectedValue, .. write, Type2Escape, Put,
            .. read, Type2Escape, Get, .. expectedValue, Type2Escape, equal,
            .. read, Type2Escape, Get, .. expectedValue, Type2Escape, equal,
            EncodedHundred, Zero]);
        var explicitProgram = LinesAfterMove([one, one, EncodedHundred, Zero]);

        await AssertSameDrawnOutline(CreateFace(CreateCff(program)), CreateFace(CreateCff(explicitProgram)));
    }

    /// <summary>Every unwritten slot starts at zero, including after another glyph stores values in the same slots.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Type2TransientStorageStartsAtZeroForEveryGlyph()
    {
        const int slotCount = 32;
        var writes = new List<byte>();
        var reads = new List<byte>();
        var explicitValues = new byte[slotCount];
        for (var slot = 0; slot < slotCount; slot++)
        {
            explicitValues[slot] = (byte)(Zero + slot + 1);
            writes.AddRange([explicitValues[slot], (byte)(Zero + slot), Type2Escape, Put]);
            reads.AddRange([(byte)(Zero + slot), Type2Escape, Get]);
        }

        byte[] visibleLine = [EncodedHundred, Zero];
        var writer = LinesAfterMove([.. writes, .. reads, .. visibleLine]);
        var reader = LinesAfterMove([.. reads, .. visibleLine]);
        var explicitWriter = LinesAfterMove([.. explicitValues, .. visibleLine]);
        var explicitReader = LinesAfterMove([.. Enumerable.Repeat((byte)Zero, slotCount), .. visibleLine]);
        var actual = CreateFace(CreateCffWithControlProgram(writer, reader));
        var expected = CreateFace(CreateCffWithControlProgram(explicitWriter, explicitReader));

        await AssertSameDrawnOutline(actual, expected);
        await AssertSameDrawnOutline(actual, expected, glyph: 2);
    }

    /// <summary>The caller and nested local and global subroutines use the same transient array.</summary>
    /// <param name="localFirst">Whether the caller enters the local or global subroutine first.</param>
    /// <param name="collection">Whether to load the CFF face from a collection.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(true, true)]
    [Arguments(false, false)]
    [Arguments(false, true)]
    public async Task Type2TransientStorageFlowsThroughNestedSubroutines(bool localFirst, bool collection)
    {
        const byte returnOperator = 11;
        const byte callLocal = 10;
        const byte callGlobal = 29;
        const byte firstSubroutine = 32;
        const int lastSlot = Zero + 31;
        const double x = -30.5;
        const double y = 44.125;
        var firstCall = localFirst ? callLocal : callGlobal;
        var secondCall = localFirst ? callGlobal : callLocal;
        byte[][] outer = [[Zero, Type2Escape, Get, firstSubroutine, secondCall, returnOperator]];
        byte[][] inner = [[.. CffFixed(y), lastSlot, Type2Escape, Put, returnOperator]];
        var program = LinesAfterMove([
            .. CffFixed(x), Zero, Type2Escape, Put, firstSubroutine, firstCall,
            lastSlot, Type2Escape, Get]);
        var actualFont = CreateCff(program, localSubroutines: localFirst ? outer : inner, globalSubroutines: localFirst ? inner : outer);
        var expectedFont = CreateCff(LinesAfterMove([.. CffFixed(x), .. CffFixed(y)]));
        var actual = collection ? CreateFace(WrapCffInCollection(actualFont), "1") : CreateFace(actualFont);
        var expected = collection ? CreateFace(WrapCffInCollection(expectedFont), "1") : CreateFace(expectedFont);

        await AssertSameDrawnOutline(actual, expected);
    }

    /// <summary>Both transient array operators accept a full stack and leave the lower operands intact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Type2TransientStorageAcceptsFullOperandStack()
    {
        const int operandLimit = 48;
        const int storageArguments = 2;
        const int twenty = Zero + 20;
        var prefix = Enumerable.Repeat((byte)Zero, operandLimit - storageArguments);
        var program = LinesAfterMove([.. prefix, twenty, Zero, Type2Escape, Put, EncodedHundred, Zero, Type2Escape, Get]);
        var expanded = LinesAfterMove([.. prefix, EncodedHundred, twenty]);

        await AssertSameDrawnOutline(CreateFace(CreateCff(program)), CreateFace(CreateCff(expanded)));
    }

    /// <summary>Checks the first three native random results in raw 16.16 ticks.</summary>
    /// <param name="privateDictionary">The hex encoding of the Private DICT or null to omit it.</param>
    /// <param name="first">The first generated value.</param>
    /// <param name="second">The second generated value.</param>
    /// <param name="third">The third generated value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(null, 1, 54_237, 42_757)] // Missing Private DICT.
    [Arguments("", 1, 54_237, 42_757)] // Empty Private DICT.
    [Arguments("8B0C13", 1, 54_237, 42_757)] // 0
    [Arguments("8C0C13", 20_078, 28_230, 25_530)] // 1
    [Arguments("1CFFFF0C13", 45_460, 14_708, 59_984)] // -1
    [Arguments("1C149B0C13", FixedOne, 34_160, 3_228)] // 5275 first generates the inclusive upper endpoint.
    [Arguments("1D000100010C13", 20_078, 28_230, 25_530)] // 65537 wraps to 1.
    [Arguments("1D800000000C13", 1, 54_237, 42_757)] // int.MinValue wraps to 0.
    [Arguments("1E1A5F0C13", 30_116, 47_994, 16_916)] // 1.5
    [Arguments("1EE0A5FF0C13", 55_498, 34_472, 51_370)] // -0.5
    [Arguments("1E0A00000762FF0C13", 1, 54_237, 42_757)] // Just below half a tick.
    [Arguments("1E0A00000762939453125F0C13", 16_839, 38_527, 10_114)] // Exactly half a tick.
    [Arguments("1E0A00000763FF0C13", 16_839, 38_527, 10_114)] // Just above half a tick.
    [Arguments("1EE0A00000762F0C13", 1, 54_237, 42_757)] // Just above negative half a tick.
    [Arguments("1EE0A00000762939453125FF0C13", 48_698, 4_410, 9_863)] // Exactly negative half a tick.
    [Arguments("1EE0A00000763F0C13", 48_698, 4_410, 9_863)] // Just below negative half a tick.
    [Arguments("8C0C138D0C13", 40_155, 2_223, 8_303)] // 1 then 2.
    [Arguments("8C0C138B0C13", 1, 54_237, 42_757)] // 1 then 0.
    [Arguments("1E100000A0FF0C13", 32_769, 21_469, 9_989)] // 100000.0 saturates.
    [Arguments("1EE32768A1FF0C13", 32_769, 21_469, 9_989)] // -32768.1 saturates.
    public async Task Type2RandomUsesPrivateDictionarySeed(string? privateDictionary, int first, int second, int third)
    {
        const byte one = Zero + 1;
        var program = LinesAfterMove([.. MatchRandom(first), .. MatchRandom(second), .. MatchRandom(third)]);
        var dictionary = privateDictionary is null ? null : Convert.FromHexString(privateDictionary);
        var face = CreateFace(CreateCffWithControlProgram(program, [EndChar], dictionary, includePrivateDictionary: dictionary is not null));
        var expected = CreateFace(CreateCff(LinesAfterMove([one, one, one, one, one, one])));

        await AssertSameDrawnOutline(face, expected);
    }

    /// <summary>Local and global subroutines advance the caller's sequence in call order.</summary>
    /// <param name="localFirst">Whether the caller enters the local or global subroutine first.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Type2RandomSharesStateWithNestedSubroutines(bool localFirst)
    {
        const byte callLocal = 10;
        const byte callGlobal = 29;
        const byte returnOperator = 11;
        const byte firstSubroutine = 32;
        const byte one = Zero + 1;
        const int first = 1;
        const int second = 54_237;
        const int third = 42_757;
        const int fourth = 54_886;
        var firstCall = localFirst ? callLocal : callGlobal;
        var secondCall = localFirst ? callGlobal : callLocal;
        byte[][] outer = [[.. MatchRandom(second), firstSubroutine, secondCall, returnOperator]];
        byte[][] inner = [[.. MatchRandom(third), returnOperator]];
        var program = LinesAfterMove(
            [.. MatchRandom(first), firstSubroutine, firstCall, .. MatchRandom(fourth)]);
        var actual = CreateFace(CreateCff(program, localSubroutines: localFirst ? outer : inner, globalSubroutines: localFirst ? inner : outer));
        var expected = CreateFace(CreateCff(LinesAfterMove([one, one, one, one, one, one, one, one])));

        await AssertSameDrawnOutline(actual, expected);
    }

    /// <summary>Each glyph starts from the face seed after other glyphs advance their own sequences.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Type2RandomRestartsForEveryGlyph()
    {
        const byte one = Zero + 1;
        const ushort secondGlyph = 2;
        const int firstValue = 20_078;
        const int secondValue = 28_230;
        var first = MatchRandom(firstValue);
        var longProgram = LinesAfterMove([.. first, .. MatchRandom(secondValue)]);
        var shortProgram = LinesAfterMove(first);
        var actual = CreateFace(CreateCffWithControlProgram(longProgram, shortProgram, Convert.FromHexString("8C0C13")));
        var expected = CreateFace(CreateCffWithControlProgram(LinesAfterMove([one, one, one, one]), LinesAfterMove([one, one])));

        await AssertSameDrawnOutline(actual, expected);
        await AssertSameDrawnOutline(actual, expected, secondGlyph);
        await AssertSameDrawnOutline(actual, expected);
        await AssertSameDrawnOutline(actual, expected, secondGlyph);
    }

    /// <summary>A random operand can supply a fractional glyph width with the normal Type 2 rounding.</summary>
    /// <param name="privateDictionary">The hex encoding of the seed and nominal width.</param>
    /// <param name="advance">The rounded glyph advance in design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("8C0C13F82415", 400)] // Seed 1 generates less than half a design unit.
    [Arguments("8A0C13F82415", 401)] // Seed -1 generates more than half a design unit.
    public async Task Type2RandomSuppliesFractionalWidth(string privateDictionary, int advance)
    {
        const int startX = 30;
        const int startY = 40;
        var program = OutlineAfterMoveOperands([Type2Escape, Random, Zero + startX, Zero + startY]);
        var face = CreateFace(CreateCff(program, Convert.FromHexString(privateDictionary)));

        await Assert.That(face.AdvanceWidths[TestGlyph]).IsEqualTo((double)advance / UnitsPerEm);
        await AssertOutlineStart(face, new(startX, -startY));
    }

    /// <summary>Roll with a zero count consumes both arguments even when there are no other operands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Type2ZeroRollConsumesArgumentsOnOtherwiseEmptyStack()
    {
        const byte escape = 12;
        const byte roll = 30;
        const double shift = 32_767;
        byte[] lineOperands = [EncodedHundred, Zero, Zero, EncodedHundred];
        var actual = CreateFace(CreateCff(LinesAfterMove([.. lineOperands, RelativeLine, Zero, .. CffFixed(shift), escape, roll, .. lineOperands])));
        var expected = CreateFace(CreateCff(LinesAfterMove([.. lineOperands, RelativeLine, .. lineOperands])));

        await AssertSameDrawnOutline(actual, expected);
    }

    /// <summary>Checks the exact signed 16.16 result before the outline renderer rounds coordinates.</summary>
    /// <param name="operation">The escaped Type 2 binary arithmetic operator.</param>
    /// <param name="left">The left operand in raw 16.16 ticks.</param>
    /// <param name="right">The right operand in raw 16.16 ticks.</param>
    /// <param name="expected">The native result in raw 16.16 ticks.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Multiply, 1, 32_767, 0)]
    [Arguments(Multiply, 1, 32_768, 1)]
    [Arguments(Multiply, -1, 32_768, -1)]
    [Arguments(Multiply, -1, -32_768, 1)]
    [Arguments(Multiply, int.MinValue, 1, -32_768)]
    [Arguments(Multiply, int.MinValue, 0, 0)]
    [Arguments(Multiply, int.MinValue, FixedOne, int.MinValue)]
    [Arguments(Multiply, int.MinValue, -FixedOne, int.MaxValue)]
    [Arguments(Multiply, int.MaxValue, -FixedOne, -int.MaxValue)]
    [Arguments(Multiply, int.MinValue, int.MinValue, int.MaxValue)]
    [Arguments(Multiply, int.MaxValue, -2 * FixedOne, int.MinValue)]
    [Arguments(Divide, 1, (2 * FixedOne) + 1, 0)]
    [Arguments(Divide, 1, 2 * FixedOne, 1)]
    [Arguments(Divide, -1, 2 * FixedOne, -1)]
    [Arguments(Divide, 1, -2 * FixedOne, -1)]
    [Arguments(Divide, -1, -2 * FixedOne, 1)]
    [Arguments(Divide, FixedOne, 3 * FixedOne, 21_845)]
    [Arguments(Divide, 2 * FixedOne, 3 * FixedOne, 43_691)]
    [Arguments(Divide, 1, int.MinValue, 0)]
    [Arguments(Divide, int.MinValue, int.MinValue, FixedOne)]
    [Arguments(Divide, int.MinValue, FixedOne, int.MinValue)]
    [Arguments(Divide, int.MinValue, -FixedOne, int.MaxValue)]
    [Arguments(Divide, int.MaxValue, -FixedOne, -int.MaxValue)]
    [Arguments(Divide, int.MinValue, 1, int.MinValue)]
    [Arguments(Divide, int.MaxValue, 1, int.MaxValue)]
    [Arguments(Divide, -FixedOne, 0, int.MinValue)]
    [Arguments(Divide, FixedOne, 0, int.MaxValue)]
    [Arguments(Divide, 0, 0, int.MaxValue)]
    public Task Type2BinaryArithmeticRoundsAndSaturates(int operation, int left, int right, int expected) =>
        AssertFixedArithmetic([.. EncodeFixedTicks(left), .. EncodeFixedTicks(right), Type2Escape, (byte)operation], expected);

    /// <summary>Checks WPF square-root rounding and the zero result for nonpositive inputs.</summary>
    /// <param name="operand">The operand in raw 16.16 ticks.</param>
    /// <param name="expected">The native result in raw 16.16 ticks.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(int.MinValue, 0)]
    [Arguments(-1, 0)]
    [Arguments(0, 0)]
    [Arguments(1, 256)]
    [Arguments(448, 5_419)] // The native result rounds up although the fraction is below 0.5.
    [Arguments(2 * FixedOne, 92_682)]
    [Arguments(1_246_946_033, 9_039_904)] // The square root rounds to the native threshold in double precision.
    [Arguments(int.MaxValue, 11_863_283)]
    public Task Type2SquareRootUsesNativeRounding(int operand, int expected) =>
        AssertFixedArithmetic([.. EncodeFixedTicks(operand), Type2Escape, SquareRoot], expected);

    /// <summary>Computes an explicit fractional width across nested local and global subroutines.</summary>
    /// <param name="operation">The escaped Type 2 arithmetic operator.</param>
    /// <param name="collection">Whether to select the CFF face from a TTC.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Multiply, false)]
    [Arguments(Multiply, true)]
    [Arguments(Divide, false)]
    [Arguments(Divide, true)]
    [Arguments(SquareRoot, false)]
    [Arguments(SquareRoot, true)]
    public async Task Type2ArithmeticSuppliesWidthThroughNestedSubroutines(int operation, bool collection)
    {
        const byte callLocal = 10;
        const byte callGlobal = 29;
        const byte returnOperator = 11;
        const byte firstSubroutine = 32;
        const int binaryFactor = 2;
        const double width = 156.5;
        const int roundedWidth = 157;
        const int startX = 30;
        const int startY = 40;
        const int side = 100;
        var first = operation switch
        {
            Multiply => width / binaryFactor,
            Divide => width * binaryFactor,
            _ => width * width,
        };
        byte[] second = operation == SquareRoot ? [] : [Zero + binaryFactor];
        byte[] program =
        [
            .. CffFixed(first), firstSubroutine, callLocal,
            Zero + startX, Zero + startY, RelativeMove,
            EncodedHundred, Zero, Zero, EncodedHundred, RelativeLine, EndChar,
        ];
        var font = CreateCff(
            program,
            localSubroutines: [[firstSubroutine, callGlobal, returnOperator]],
            globalSubroutines: [[.. second, Type2Escape, (byte)operation, returnOperator]]);
        var face = collection ? CreateFace(WrapCffInCollection(font), "1") : CreateFace(font);

        await AssertOutlineStart(face, new(startX, -startY));
        await Assert.That(face.GetGlyphOutline(TestGlyph, UnitsPerEm, 0).Bounds).IsEqualTo(new(startX, -startY - side, side, side));
        await Assert.That(face.AdvanceWidths[TestGlyph]).IsEqualTo((double)roundedWidth / UnitsPerEm);
        await Assert.That(face.LeftSideBearings[TestGlyph]).IsEqualTo((double)startX / UnitsPerEm);
        await Assert.That(face.RightSideBearings[TestGlyph]).IsEqualTo((double)(roundedWidth - startX - side) / UnitsPerEm);
    }

    /// <summary>Checks that arithmetic replaces its operands at the 48-entry stack limit.</summary>
    /// <param name="operation">The escaped Type 2 arithmetic operator.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Multiply)]
    [Arguments(Divide)]
    [Arguments(SquareRoot)]
    public async Task Type2ArithmeticAcceptsFullOperandStack(int operation)
    {
        const int operandLimit = 48;
        const int result = 30;
        const int binaryArity = 2;
        const int binaryFactor = 2;
        byte[] operands = operation switch
        {
            Multiply => [Zero + (result / binaryFactor), Zero + binaryFactor],
            Divide => [Zero + (result * binaryFactor), Zero + binaryFactor],
            _ => CffFixed(result * result),
        };
        var arity = operation == SquareRoot ? 1 : binaryArity;
        var prefix = Enumerable.Repeat((byte)Zero, operandLimit - arity);
        byte[] suffix = operation == SquareRoot ? [] : [Zero];
        var actual = CreateFace(CreateCff(LinesAfterMove([.. prefix, .. operands, Type2Escape, (byte)operation, .. suffix])));
        var expected = CreateFace(CreateCff(LinesAfterMove([.. prefix, Zero + result, .. suffix])));

        await AssertSameDrawnOutline(actual, expected);
    }

    /// <summary>Escaped operators can use operands across subroutine boundaries and select a subroutine.</summary>
    /// <param name="callOperator">The Type 2 local or global subroutine operator.</param>
    /// <param name="moveOperands">The Type 2 program before rmoveto.</param>
    /// <param name="subroutine">The body of the first subroutine in the selected index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(10, "95200AB3", "9F0C0A0B")] // Add 20 to the caller's 10 inside a local subroutine.
    [Arguments(29, "95201DB3", "9F0C0A0B")] // Add 20 to the caller's 10 inside a global subroutine.
    [Arguments(10, "27920C0B0AB3", "A90B")] // Use -100 - 7 as the biased local index.
    [Arguments(10, "A9D1B38C200A", "8B0C160B")] // If 1 > 0, preserve the caller's x and choose the second y.
    [Arguments(29, "A9B3BD8B201D", "0C05FF000000010C038C0C160B")] // Compute the comparison in a global subroutine.
    public async Task EscapedOperatorsShareOperandsWithSubroutines(int callOperator, string moveOperands, string subroutine)
    {
        const int callLocal = 10;
        const int expectedX = 30;
        const int expectedY = -40;
        byte[][] subroutines = [Convert.FromHexString(subroutine)];
        var face = CreateFace(CreateCff(
            OutlineAfterMoveOperands(Convert.FromHexString(moveOperands)),
            localSubroutines: callOperator == callLocal ? subroutines : null,
            globalSubroutines: callOperator == callLocal ? null : subroutines));

        await AssertOutlineStart(face, new(expectedX, expectedY));
    }

    /// <summary>A computed fractional width follows the usual Type 2 width rounding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EscapedAdditionSuppliesFractionalWidth()
    {
        const double widthFraction = 15.5;
        const double expectedAdvance = 116;
        const int escape = 12;
        const int add = 10;
        const int expectedX = 30;
        const int expectedY = -40;
        var face = CreateFace(CreateCff(OutlineAfterMoveOperands([EncodedHundred, .. CffFixed(widthFraction), escape, add, Zero + expectedX, Zero - expectedY])));

        await Assert.That(face.AdvanceWidths[TestGlyph]).IsEqualTo(expectedAdvance / UnitsPerEm);
        await AssertOutlineStart(face, new(expectedX, expectedY));
    }

    /// <summary>An accepted tiny scale retains a visible line and canonical positive zero on both axes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutlineAtMinimumNormalScalePreservesPositiveZeroCoordinates()
    {
        const int scaleExponent = -126;
        const float lineLength = 100;
        var scale = MathF.ScaleB(1, scaleExponent);
        var face = CreateFace(CreateCff([Zero, Zero, RelativeMove, EncodedHundred, Zero, RelativeLine, EndChar]));
        var path = (await Assert.That(face.GetGlyphOutline(TestGlyph, scale * UnitsPerEm, 0)).IsTypeOf<PathGeometry>())!;
        var figure = path.Figures[0];
        var line = (await Assert.That(figure.Segments[0]).IsTypeOf<LineSegment>())!;

        await Assert.That(BitConverter.DoubleToInt64Bits(figure.StartPoint.X)).IsEqualTo(0L);
        await Assert.That(BitConverter.DoubleToInt64Bits(figure.StartPoint.Y)).IsEqualTo(0L);
        await Assert.That(BitConverter.DoubleToInt64Bits(line.Point.Y)).IsEqualTo(0L);
        await Assert.That(line.Point.X).IsEqualTo((double)(lineLength * scale));
    }

    /// <summary>Tiny rendering sizes round the native scale for 16.16 coordinates before multiplication.</summary>
    /// <param name="unitsPerEm">The design units in the selected face.</param>
    /// <param name="incrementSize">Whether to use the next representable rendering size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(777, false)]
    [Arguments(777, true)]
    [Arguments(1000, false)]
    [Arguments(1000, true)]
    public async Task OutlineAtTinyScaleRoundsFixedPointCurveCoordinates(int unitsPerEm, bool incrementSize)
    {
        const int minimumNormalExponent = -126;
        const double fractionalUnit = 1D / 65_536;
        const double firstControlX = 0.5;
        const double secondControlX = 1.25;
        const double secondControlY = -0.25;
        var size = MathF.ScaleB(unitsPerEm, minimumNormalExponent);
        if (incrementSize)
        {
            size = MathF.BitIncrement(size);
        }

        var face = CreateFace(CreateCff(
            [
                Zero, Zero, RelativeMove,
                .. CffFixed(firstControlX), .. CffFixed(fractionalUnit),
                .. CffFixed(secondControlX - firstControlX), .. CffFixed(secondControlY - fractionalUnit),
                .. CffFixed(-secondControlX), .. CffFixed(-secondControlY),
                RelativeCurve, EndChar,
            ],
            unitsPerEm: unitsPerEm));
        var path = (await Assert.That(face.GetGlyphOutline(TestGlyph, size, 0)).IsTypeOf<PathGeometry>())!;
        var figure = path.Figures[0];
        var curve = (await Assert.That(figure.Segments[0]).IsTypeOf<BezierSegment>())!;

        await Assert.That(BitConverter.DoubleToUInt64Bits(figure.StartPoint.X)).IsEqualTo(0UL);
        await Assert.That(BitConverter.DoubleToUInt64Bits(figure.StartPoint.Y)).IsEqualTo(0UL);
        await Assert.That(BitConverter.DoubleToUInt64Bits(curve.Point1.X)).IsEqualTo(0x3800_0000_0000_0000UL);
        await Assert.That(BitConverter.DoubleToUInt64Bits(curve.Point1.Y)).IsEqualTo(0xB710_0000_0000_0000UL);
        await Assert.That(BitConverter.DoubleToUInt64Bits(curve.Point2.X)).IsEqualTo(0x3814_0000_0000_0000UL);
        await Assert.That(BitConverter.DoubleToUInt64Bits(curve.Point2.Y)).IsEqualTo(0x37F0_0000_0000_0000UL);
        await Assert.That(BitConverter.DoubleToUInt64Bits(curve.Point3.X)).IsEqualTo(0UL);
        await Assert.That(BitConverter.DoubleToUInt64Bits(curve.Point3.Y)).IsEqualTo(0UL);
    }

    /// <summary>The Private DICT real is rounded to native fixed precision before the glyph width is rounded.</summary>
    /// <param name="dictHex">The Private DICT width and operator.</param>
    /// <param name="glyphHex">The complete charstring.</param>
    /// <param name="advance">The WPF design-unit advance.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("1E500A49999F14", "0E", 501)] // defaultWidthX 500.49999
    [Arguments("1E500A499984FF15", "FF000000010E", 500)] // nominalWidthX 500.499984 + 1/65536
    [Arguments("1EE0A5000076FF15", "8C0E", 0)] // nominalWidthX -0.5000076 + 1.0
    public async Task MetricsUseNativeFixedPrecisionForPrivateRealWidths(string dictHex, string glyphHex, int advance)
    {
        var face = CreateFace(CreateCff(Convert.FromHexString(glyphHex), Convert.FromHexString(dictHex)));

        await Assert.That(face.AdvanceWidths[TestGlyph]).IsEqualTo((double)advance / UnitsPerEm);
    }

    /// <summary>The right bearing narrows to a signed design word after subtracting the maximum X coordinate.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetricsNarrowLargeRightBearingToSignedWord()
    {
        const double left = -32.76;
        const double right = -31.777;
        var face = CreateFace(CreateCff(Convert.FromHexString("FA7C1C80088B158C8B050E"))); // Width 1000, move (-32760, 0), line (+1, 0).

        await Assert.That(face.AdvanceWidths[TestGlyph]).IsEqualTo(1D);
        await Assert.That(face.LeftSideBearings[TestGlyph]).IsEqualTo(left);
        await Assert.That(face.RightSideBearings[TestGlyph]).IsEqualTo(right);
    }

    /// <summary>Valid optional metadata preserves the glyph's advance and unhinted outline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutlineAcceptsExplicitDefaultMatrixAndHintMetadata()
    {
        // CharstringType 2, default FontMatrix, FontBBox [0 0 300 300], and isFixedPitch false.
        var top = Convert.FromHexString("8D0C061E0A001F8B8B1E0A001F8B8B0C078B8BF7C0F7C0058B0C01");

        // BlueValues [0 20] and StemSnapH [20 30], each delta-encoded.
        var privateDictionary = Convert.FromHexString("8B9F069F950C0C");
        var face = CreateFace(CreateCff(MixedOutline(), privateDictionary, topDictionary: top));
        var control = CreateFace(CreateCff(MixedOutline()));

        await Assert.That(face.AdvanceWidths[TestGlyph]).IsEqualTo(control.AdvanceWidths[TestGlyph]);
        await Assert.That(face.RightSideBearings[TestGlyph]).IsEqualTo(control.RightSideBearings[TestGlyph]);
        await Assert.That(face.GetGlyphOutline(TestGlyph, UnitsPerEm, 0).ToString(CultureInfo.InvariantCulture))
            .IsEqualTo(control.GetGlyphOutline(TestGlyph, UnitsPerEm, 0).ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Creates an isolated font file that remains available to the native font cache.</summary>
    /// <param name="font">The complete SFNT bytes.</param>
    /// <param name="fragment">The collection face fragment, when the source is a TTC.</param>
    /// <returns>The initialized glyph face.</returns>
    internal static GlyphTypeface CreateFace(byte[] font, string fragment = "")
    {
        var directory = Directory.CreateTempSubdirectory("rpf-cff-contract-");
        var path = Path.Combine(directory.FullName, fragment.Length == 0 ? "Controlled.otf" : "Controlled.ttc");
        File.WriteAllBytes(path, font);
        FixtureFileLifetime.CreatedPaths.Add(path);
        return new(new UriBuilder(new Uri(path)) { Fragment = fragment }.Uri);
    }

    /// <summary>Encodes a fractional width, a relative move, one cubic and two explicit lines.</summary>
    /// <returns>The complete Type 2 program.</returns>
    internal static byte[] MixedOutline() => Convert.FromHexString("FF01C1C000FF00324000FF000A8000158BFF00644000FF006540008B8BFFFF9BC00008FFFFCDC000FFFFEB4000FFFFCD0000FF0014C000050E");

    /// <summary>Encodes defaultWidthX 500 and nominalWidthX 400.</summary>
    /// <returns>The complete Private DICT payload.</returns>
    internal static byte[] Widths() => Convert.FromHexString("F88814F82415");

    /// <summary>Draws a visible contour without exceeding the signed coordinate range at any tested start.</summary>
    /// <param name="moveOperands">The Type 2 program before the relative move.</param>
    /// <returns>The complete Type 2 program.</returns>
    private static byte[] OutlineAfterMoveOperands(byte[] moveOperands) =>
        [.. moveOperands, RelativeMove, Zero, EncodedHundred, Zero + 1, Zero, RelativeLine, EndChar];

    /// <summary>Starts a contour at (30, 40) and draws lines with the supplied operands.</summary>
    /// <param name="lineOperands">The Type 2 program that supplies the relative line operands.</param>
    /// <returns>The complete Type 2 program.</returns>
    private static byte[] LinesAfterMove(byte[] lineOperands)
    {
        const int startX = 30;
        const int startY = 40;
        return [Zero + startX, Zero + startY, RelativeMove, .. lineOperands, RelativeLine, EndChar];
    }

    /// <summary>Encodes an operand in raw 16.16 ticks.</summary>
    /// <param name="ticks">The signed number of ticks.</param>
    /// <returns>The encoded Type 2 operand.</returns>
    private static byte[] EncodeFixedTicks(int ticks) => ticks == 0 ? [Zero] : CffFixed((double)ticks / FixedOne);

    /// <summary>Uses Type 2 eq to draw one diagonal step for an exact random result.</summary>
    /// <param name="expected">The native result in raw 16.16 ticks.</param>
    /// <returns>The program that leaves one and the comparison result on the stack.</returns>
    private static byte[] MatchRandom(int expected)
    {
        const byte equal = 15;
        return [Zero + 1, Type2Escape, Random, .. EncodeFixedTicks(expected), Type2Escape, equal];
    }

    /// <summary>Uses Type 2 eq to expose an exact arithmetic result as a one-unit outline change.</summary>
    /// <param name="arithmetic">The program that leaves the arithmetic result on the stack.</param>
    /// <param name="expected">The expected result in raw 16.16 ticks.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertFixedArithmetic(byte[] arithmetic, int expected)
    {
        const byte equal = 15;
        const byte one = Zero + 1;
        byte[] secondLine = [Zero, EncodedHundred];
        var actual = CreateFace(CreateCff(LinesAfterMove([one, .. arithmetic, .. EncodeFixedTicks(expected), Type2Escape, equal, .. secondLine])));
        var explicitResult = CreateFace(CreateCff(LinesAfterMove([one, one, .. secondLine])));

        await AssertSameDrawnOutline(actual, explicitResult);
    }

    /// <summary>Compares a visible outline to the same drawing with explicitly supplied operands.</summary>
    /// <param name="actual">The face using Type 2 operators.</param>
    /// <param name="expected">The face using explicit operands.</param>
    /// <param name="glyph">The glyph to compare on both faces.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertSameDrawnOutline(GlyphTypeface actual, GlyphTypeface expected, ushort glyph = TestGlyph)
    {
        var path = actual.GetGlyphOutline(glyph, UnitsPerEm, 0);
        var baseline = expected.GetGlyphOutline(glyph, UnitsPerEm, 0);

        await Assert.That(baseline.Bounds.IsEmpty).IsFalse();
        await Assert.That(path.ToString(CultureInfo.InvariantCulture)).IsEqualTo(baseline.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Asserts the starting point of the fixture's single contour.</summary>
    /// <param name="face">The initialized glyph face.</param>
    /// <param name="expected">The expected point in outline space.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertOutlineStart(GlyphTypeface face, Point expected)
    {
        var path = (await Assert.That(face.GetGlyphOutline(TestGlyph, UnitsPerEm, 0)).IsTypeOf<PathGeometry>())!;

        await Assert.That(path.Figures.Count).IsEqualTo(1);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(expected);
    }
}
