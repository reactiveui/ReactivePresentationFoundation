// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks the public metrics and geometry of faces opened with italic simulation.</summary>
public sealed class GlyphTypefaceItalicSimulationContractTests
{
    /// <summary>The independently controlled outline in both fixture formats.</summary>
    private const ushort TestGlyph = 1;

    /// <summary>The source flag selecting italic simulation.</summary>
    private const StyleSimulations Italic = StyleSimulations.ItalicSimulation;

    /// <summary>One least significant Type 2 coordinate step in design units.</summary>
    private const double CffTick = 1D / 65_536;

    /// <summary>The default TrueType glyph advance in design units.</summary>
    private const int DefaultAdvance = 600;

    /// <summary>The default descent used in the fixture metrics.</summary>
    private const int DefaultDescent = 200;

    /// <summary>The fixture polygon's left column.</summary>
    private const int LeftColumn = 50;

    /// <summary>The fixture polygon's right column.</summary>
    private const int RightColumn = 450;

    /// <summary>The bottom ordinate of the fixture polygon.</summary>
    private const int BottomRow = -2;

    /// <summary>The top ordinate of the fixture polygon.</summary>
    private const int TopRow = 598;

    /// <summary>An invalid simulation flag used to observe initialization recovery.</summary>
    private const StyleSimulations InvalidSimulation = (StyleSimulations)4;

    /// <summary>Repairs an invalid flag and opens the same simulated face as the constructor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EndInitRetryWithItalicMatchesConstructorAndPreservesIdentity()
    {
        var source = new GlyphTypefaceContractTests.FontFixture().Uri;
        var constructed = new GlyphTypeface(source, Italic);
        var initialized = new GlyphTypeface();
        var initialization = (ISupportInitialize)initialized;
        initialization.BeginInit();
        initialized.FontUri = source;
        initialized.StyleSimulations = InvalidSimulation;
        await Assert.That(initialization.EndInit).ThrowsExactly<InvalidEnumArgumentException>();
        initialized.StyleSimulations = Italic;
        await Assert.That(() => initialized.Style).ThrowsExactly<InvalidOperationException>();
        initialization.EndInit();

        await Assert.That(initialized.StyleSimulations).IsEqualTo(Italic);
        await Assert.That(ReferenceEquals(initialized.FontUri, source)).IsTrue();
        await Assert.That(initialized.Equals(constructed)).IsTrue();
        await Assert.That(initialized.GetHashCode()).IsEqualTo(constructed.GetHashCode());
        await Assert.That(initialized.Equals(new GlyphTypeface(source))).IsFalse();
        await Assert.That(() => initialized.StyleSimulations = StyleSimulations.None).ThrowsExactly<InvalidOperationException>();
        await AssertMetrics(initialized, TestGlyph, "600 120 -123 1000 200 200 -0");
    }

    /// <summary>Reports oblique style even for a font with intrinsic italic or oblique style.</summary>
    /// <param name="selection">The OS/2 selection bits.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x40)] // Regular
    [Arguments(1)] // Italic
    [Arguments(0x200)] // Oblique
    public async Task StyleItalicSimulationReportsObliqueAndRetainsOtherFaceTraits(int selection)
    {
        const int weight = 450;
        const int condensed = 3;
        var source = new GlyphTypefaceContractTests.FontFixture(CreateFaceTraits(weight: weight, width: condensed, selection: selection)).Uri;
        var plain = new GlyphTypeface(source);
        var simulated = new GlyphTypeface(source, Italic);

        await Assert.That(simulated.Style).IsEqualTo(FontStyles.Oblique);
        await Assert.That(simulated.Weight).IsEqualTo(plain.Weight);
        await Assert.That(simulated.Stretch).IsEqualTo(plain.Stretch);
        await Assert.That(simulated.Height).IsEqualTo(plain.Height);
        await Assert.That(simulated.Baseline).IsEqualTo(plain.Baseline);
        await Assert.That(simulated.CapsHeight).IsEqualTo(plain.CapsHeight);
        await Assert.That(simulated.XHeight).IsEqualTo(plain.XHeight);
        await Assert.That(simulated.CharacterToGlyphMap['A']).IsEqualTo(plain.CharacterToGlyphMap['A']);
    }

    /// <summary>Rounds signed shear ties independently of the bounds used for metrics.</summary>
    /// <param name="offset">The vertical design offset of the triangle.</param>
    /// <param name="left">The simulated leading bearing in design units.</param>
    /// <param name="right">The simulated trailing bearing in design units.</param>
    /// <param name="outline">The exact native path at one em.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-6, 117, -121, "F1M117.953125,6L517.953125,6 321.875,-594z")]
    [Arguments(-2, 119, -123, "F1M119.3125,2L519.3125,2 323.234375,-598z")]
    [Arguments(2, 120, -124, "F1M120.6875,-2L520.6875,-2 324.59375,-602z")]
    [Arguments(6, 122, -125, "F1M122.046875,-6L522.046875,-6 325.953125,-606z")]
    public async Task GetGlyphOutlineTrueTypeShearTiesRoundsToSixtyFourth(int offset, int left, int right, string outline)
    {
        var face = OpenSimulated(Create(verticalOffset: offset), ".ttf");

        await AssertMetrics(face, TestGlyph, string.Create(CultureInfo.InvariantCulture, $"600 {left} {right} 1000 {DefaultDescent - offset} {DefaultDescent + offset} {-offset}"));
        await AssertPath(face, TestGlyph, UnitsPerEm, outline);
    }

    /// <summary>Uses TrueType header bounds and metrics for the declared vertical layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GlyphMetricsTrueTypeHeadersAndVerticalMetricsDifferFromShearedPathBounds()
    {
        var vertical = OpenSimulated(CreateVerticalMetrics(), ".ttf");
        await AssertMetrics(vertical, TestGlyph, "600 120 -123 1200 75 525 -0");
        await AssertPath(vertical, TestGlyph, UnitsPerEm, "F1M120,0L520,0 323.90625,-600z");

        const ushort quadratic = 2;
        await AssertMetrics(vertical, quadratic, "600 -22222 22251 65535 32767 32267 65536");

        const int contradictoryBounds = 1;
        var different = OpenSimulated(CreateRightBearing(contradictoryBounds), ".ttf");
        await AssertMetrics(different, TestGlyph, "600 120 177 1000 200 200 -0");
        await AssertPath(different, TestGlyph, UnitsPerEm, "F1M170,0L570,0 373.90625,-600z");
    }

    /// <summary>Shears off-curve source points before building their implied points and cubic controls.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetGlyphOutlineTrueTypeImpliedPointsPreservesCubicOrder()
    {
        FontPoint[] offCurve = [new(LeftColumn, BottomRow, false), new(RightColumn, BottomRow, false), new(LeftColumn, TopRow, false)];
        var face = OpenSimulated(Create(curve: new(Guid.NewGuid().ToString("N"), null, null, offCurve)), ".ttf");

        await AssertMetrics(face, TestGlyph, "600 119 -123 1000 202 198 2");
        await AssertPath(
            face,
            TestGlyph,
            UnitsPerEm,
            "F1M221.2734375,-298C153.29946899414062,-98 185.97915649414062,2 319.3125,2 "
            + "452.64581298828125,2 486.6328125,-98 421.2734375,-298 355.9140625,-498 289.24737548828125,-498 221.2734375,-298z");
    }

    /// <summary>Shears a scaled component in a nested glyph before scaling the rendered path.</summary>
    /// <param name="size">The rendering em size.</param>
    /// <param name="outline">The exact native path at that size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1000D, "F1M25,0L57,0 46.75,-64z")]
    [Arguments(12.3D, "F1M0.3075000047683716,0L0.7011000514030457,0 0.5750250220298767,-0.7872000336647034z")]
    [Arguments(0.45D, "F1M0.011249999515712261,0L0.02565000019967556,0 0.021037500351667404,-0.02879999950528145z")]
    public async Task GetGlyphOutlineTrueTypeCompositeShearsPlacedPointsBeforeScaling(double size, string outline)
    {
        const ushort composite = 3;
        const int componentDepth = 3;
        var face = OpenSimulated(CreateFractionalDepthFont(componentDepth, fractionalAtRoot: true), ".ttf");

        await AssertMetrics(face, composite, "600 25 522 1000 736 200 -0");
        await AssertPath(face, composite, size, outline);
    }

    /// <summary>Uses the unsheared cubic control rectangle as the input to CFF metrics.</summary>
    /// <param name="size">The rendering em size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1000D)]
    [Arguments(12.3D)]
    public async Task GlyphMetricsCffCubicUsesUnshearedControlRectangle(double size)
    {
        const float startX = 43.59375F;
        const float startY = -40;
        const float firstControlX = 177.578125F;
        const float secondControlX = 311.5625F;
        const float secondControlY = -240;
        const float curveEndX = 377.578125F;
        const float curveEndY = -140;
        const float lineEndX = 477.578125F;
        const int segmentCount = 2;
        var face = OpenSimulated(CreateCff(Convert.FromHexString("A9B315EFEFEFEFEF2708EF8B050E")), ".otf");
        var scale = (float)size / UnitsPerEm;
        Point Scaled(float x, float y) => new(x * scale, y * scale);

        await AssertMetrics(face, TestGlyph, "0 43 -511 1000 560 240 -40");
        var path = await Assert.That(face.GetGlyphOutline(TestGlyph, size, double.NaN)).IsTypeOf<PathGeometry>();
        await Assert.That(path!.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        var figure = path.Figures[0];
        await Assert.That(figure.IsClosed).IsTrue();
        await Assert.That(figure.StartPoint).IsEqualTo(Scaled(startX, startY));
        await Assert.That(figure.Segments.Count).IsEqualTo(segmentCount);
        var curve = await Assert.That(figure.Segments[0]).IsTypeOf<BezierSegment>();
        var line = await Assert.That(figure.Segments[1]).IsTypeOf<LineSegment>();
        await Assert.That(curve!.Point1).IsEqualTo(Scaled(firstControlX, curveEndY));
        await Assert.That(curve.Point2).IsEqualTo(Scaled(secondControlX, secondControlY));
        await Assert.That(curve.Point3).IsEqualTo(Scaled(curveEndX, curveEndY));
        await Assert.That(line!.Point).IsEqualTo(Scaled(lineEndX, curveEndY));
    }

    /// <summary>Uses explicit vertical metrics and skips bearing changes when signed bounds reconstruct an inverted rectangle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GlyphMetricsCffExplicitVerticalWrapPreservesHorizontalBearings()
    {
        var program = Convert.FromHexString("8B8B15EF8B8BFF07D00000050E");
        var face = OpenSimulated(CreateCffWithVerticalMetrics(program, UnitsPerEm, short.MaxValue), ".otf");

        await AssertMetrics(face, TestGlyph, "0 0 -100 1000 32767 31769 -0");
        await AssertPath(face, TestGlyph, UnitsPerEm, "F1M0,0L100,0 779.6875,-2000z");
    }

    /// <summary>Retains unsheared bearings for zero-area glyphs while drawing the sheared lines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GlyphMetricsDegenerateAndEmptyGlyphsRetainsNativeBearings()
    {
        FontPoint[] verticalPoints = [new(LeftColumn, BottomRow, true), new(LeftColumn, TopRow, true)];
        var trueType = OpenSimulated(Create(curve: new(Guid.NewGuid().ToString("N"), null, null, verticalPoints)), ".ttf");
        await AssertMetrics(trueType, TestGlyph, "600 120 480 1000 202 198 2");
        await AssertPath(trueType, TestGlyph, UnitsPerEm, "F1M119.3125,2L323.234375,-598z");
        const ushort absentGlyph = 5;
        await AssertMetrics(trueType, absentGlyph, "300 0 300 1000 800 200 -0");
        await AssertPath(trueType, absentGlyph, UnitsPerEm, "F1");

        var cff = OpenSimulated(CreateCff(Convert.FromHexString("8B8B158BEF050E")), ".otf");
        await AssertMetrics(cff, TestGlyph, "0 0 0 1000 700 200 -0");
        await AssertPath(cff, TestGlyph, UnitsPerEm, "F1M0,0L33.984375,-100z");
        var emptyCff = OpenSimulated(CreateCff(Convert.FromHexString("0E")), ".otf");
        await AssertMetrics(emptyCff, TestGlyph, "0 0 0 1000 800 200 -0");
        await AssertPath(emptyCff, TestGlyph, UnitsPerEm, "F1");
    }

    /// <summary>Rounds the shear for fractional Type 2 coordinates while metrics floor their wide extrema.</summary>
    /// <param name="ticks">The signed initial ordinate in 16.16 steps.</param>
    /// <param name="outline">The exact native path at one em.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, "F1M0,-1.52587890625E-05L100,-1.52587890625E-05 133.984375,-100.00001525878906z")]
    [Arguments(-1, "F1M0,1.52587890625E-05L100,1.52587890625E-05 133.984375,-99.99998474121094z")]
    [Arguments(2, "F1M1.52587890625E-05,-3.0517578125E-05L100.00001525878906,-3.0517578125E-05 133.98439025878906,-100.00003051757812z")]
    [Arguments(-2, "F1M-1.52587890625E-05,3.0517578125E-05L99.99998474121094,3.0517578125E-05 133.98435974121094,-99.99996948242188z")]
    public async Task GetGlyphOutlineCffFractionalCoordinatesRoundsToFixedPoint(int ticks, string outline)
    {
        var face = OpenSimulated(CreateCff(CffTriangle(0, ticks * CffTick)), ".otf");

        await AssertMetrics(face, TestGlyph, ticks > 0 ? "0 0 -134 1000 699 200 -0" : "0 -1 -133 1000 700 199 1");
        await AssertPath(face, TestGlyph, UnitsPerEm, outline);
    }

    /// <summary>Uses the rounded public bearings and dimensions when deciding whether to shear CFF metrics.</summary>
    /// <param name="charString">The hex-encoded charstring drawing a triangle or degenerate line.</param>
    /// <param name="metrics">The native italic metrics in design units.</param>
    /// <param name="outline">The exact native path at one em.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(
        "FF27100000FF8AD00000FF012C000015EF8B8BEF050E",
        "10000 -29899 -25771 1000 400 500 -300",
        "F1M-29898.046875,-300L-29798.046875,-300 -29764.0625,-400z")] // The unsimulated trailing bearing has already wrapped.
    [Arguments(
        "FF27100000FF8AD00000FF012C0000158BEF050E",
        "10000 -29899 -25671 1000 400 500 -300",
        "F1M-29898.046875,-300L-29864.0625,-400z")] // A vertical line can have a nonzero reconstructed width.
    [Arguments(
        "8BFFFFFFFFFF15EF8B050E",
        "0 -1 -100 1000 800 199 1",
        "F1M0,1.52587890625E-05L100,1.52587890625E-05z")] // Fractional y rounds to a nonzero reconstructed height.
    [Arguments(
        "FF0000000127158BFF00C80000050E",
        "0 -34 -34 1000 700 100 100",
        "F1M-33.98435974121094,100L33.98439025878906,-100z")] // Fractional x rounds to a nonzero reconstructed width.
    public async Task GlyphMetricsCffDegenerateGateUsesRoundedNativeMetrics(string charString, string metrics, string outline)
    {
        var face = OpenSimulated(CreateCff(Convert.FromHexString(charString)), ".otf");

        await AssertMetrics(face, TestGlyph, metrics);
        await AssertPath(face, TestGlyph, UnitsPerEm, outline);
    }

    /// <summary>Applies simulation to the selected CFF matrix face in a collection.</summary>
    /// <param name="collection">Whether the source is a standalone OTF or the second face in a TTC.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GetGlyphOutlineCffFontMatrixShearsRoundedTransformedPoints(bool collection)
    {
        const double halfScale = 0.5 / UnitsPerEm;
        const double startOrdinate = 2 * CffTick;
        var program = CffTriangle(CffTick, startOrdinate);
        var matrix = CffFontMatrix(halfScale, halfScale);
        var font = collection ? CreateCffDesignScaleCollection(program, UnitsPerEm, matrix) : CreateCff(program, topDictionary: matrix);
        var face = OpenSimulated(font, collection ? ".ttc" : ".otf", collection ? "1" : string.Empty);

        await AssertMetrics(face, TestGlyph, "0 0 -68 1000 749 200 -0");
        await AssertPath(face, TestGlyph, UnitsPerEm, "F1M1.52587890625E-05,-1.52587890625E-05L50.00001525878906,-1.52587890625E-05 66.99220275878906,-50.00001525878906z");
    }

    /// <summary>Preserves wide design metrics while outlines wrap at the signed coordinate boundary.</summary>
    /// <param name="cff">Whether to use CFF instead of TrueType.</param>
    /// <param name="origin">The common source x and y design coordinate.</param>
    /// <param name="left">The simulated leading bearing.</param>
    /// <param name="right">The simulated trailing bearing.</param>
    /// <param name="top">The vertical top bearing.</param>
    /// <param name="outline">The exact native path at one em.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 30_000, 40_195, -40_199, -29_800, "F1M-25340.6875,-30000L-24940.6875,-30000 -25136.78125,-30600z")]
    [Arguments(false, -30_000, -40_196, 40_192, 30_200, "F1M25340.6875,30000L25740.6875,30000 25544.59375,29400z")]
    [Arguments(true, 30_000, 40_195, -40_329, -29_300, "F1M-25340.6875,-30000L-25240.6875,-30000 -25206.703125,-30100z")]
    [Arguments(true, -30_000, -40_196, 40_062, 30_700, "F1M25340.6875,30000L25440.6875,30000 25474.671875,29900z")]
    public async Task GetGlyphOutlineShearedCoordinateOverflowWrapsOnlyRenderedPath(bool cff, int origin, int left, int right, int top, string outline)
    {
        var face = cff
            ? OpenSimulated(CreateCff(CffTriangle(origin, origin)), ".otf")
            : OpenSimulated(Create(horizontalOffset: origin, verticalOffset: origin, bearing: origin), ".ttf");

        await AssertMetrics(face, TestGlyph, string.Create(CultureInfo.InvariantCulture, $"{(cff ? 0 : DefaultAdvance)} {left} {right} 1000 {top} {DefaultDescent + origin} {-origin}"));
        await AssertPath(face, TestGlyph, UnitsPerEm, outline);
    }

    /// <summary>Writes an isolated native fixture and opens its italic simulation.</summary>
    /// <param name="font">The complete font bytes.</param>
    /// <param name="extension">The source file extension.</param>
    /// <param name="fragment">The optional collection face selector.</param>
    /// <returns>The initialized simulated face.</returns>
    private static GlyphTypeface OpenSimulated(byte[] font, string extension, string fragment = "")
    {
        var directory = Directory.CreateTempSubdirectory("rpf-glyph-italic-");
        var path = Path.Combine(directory.FullName, $"Controlled{extension}");
        File.WriteAllBytes(path, font);
        FixtureFileLifetime.CreatedPaths.Add(path);
        return new(new UriBuilder(new Uri(path)) { Fragment = fragment }.Uri, Italic);
    }

    /// <summary>Builds a Type 2 right triangle with an independently selected starting point.</summary>
    /// <param name="x">The start abscissa.</param>
    /// <param name="y">The start ordinate.</param>
    /// <returns>The complete Type 2 charstring.</returns>
    private static byte[] CffTriangle(double x, double y) =>
        [.. CffFixed(x), .. CffFixed(y), .. Convert.FromHexString("15EF8B8BEF050E")];

    /// <summary>Checks all seven public glyph metrics using the observed design-unit values.</summary>
    /// <param name="face">The initialized simulated face.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="designMetrics">The native design advance, left and right bearings, height, top and bottom bearings, and baseline distance.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertMetrics(GlyphTypeface face, ushort glyph, string designMetrics)
    {
        const double em = UnitsPerEm;
        const double scale = 1D / em;
        var units = Array.ConvertAll(designMetrics.Split(' '), static value => double.Parse(value, CultureInfo.InvariantCulture));
        if (units is not [var advance, var left, var right, var height, var top, var bottom, var baseline])
        {
            throw new ArgumentException("Expected all seven glyph metrics.", nameof(designMetrics));
        }

        await Assert.That(face.AdvanceWidths[glyph]).IsEqualTo(advance / em);
        await Assert.That(face.LeftSideBearings[glyph]).IsEqualTo(left / em);
        await Assert.That(face.RightSideBearings[glyph]).IsEqualTo(right / em);
        await Assert.That(face.AdvanceHeights[glyph]).IsEqualTo(height * scale);
        await Assert.That(face.TopSideBearings[glyph]).IsEqualTo(top / em);
        await Assert.That(face.BottomSideBearings[glyph]).IsEqualTo(bottom / em);
        await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).IsEqualTo(baseline / em);
    }

    /// <summary>Checks the ordered path commands and their round-trip coordinate values.</summary>
    /// <param name="face">The initialized simulated face.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="size">The rendering em size.</param>
    /// <param name="expected">The native nonzero-fill path.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertPath(GlyphTypeface face, ushort glyph, double size, string expected)
    {
        var geometry = await Assert.That(face.GetGlyphOutline(glyph, size, double.NaN)).IsTypeOf<PathGeometry>();
        await Assert.That(geometry!.ToString(CultureInfo.InvariantCulture)).IsEqualTo(expected);
    }
}
