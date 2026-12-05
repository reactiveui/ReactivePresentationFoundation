// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>
/// Checks that an instance of a TrueType variable font keeps the fractional results of 'gvar', 'HVAR', 'VVAR' and a version 2 'avar' table:
/// outlines, advances, side bearings, advance heights and the vertical phantom points. The Semi instance has weight 650, normalized to 0.5,
/// so every tuple scalar is 0.5.
/// </summary>
public sealed class GlyphTypefaceFractionalInstanceTests
{
    /// <summary>The design units per em as a double.</summary>
    private const double Em = FractionalVariableFont.UnitsPerEm;

    /// <summary>The tolerance of a result; the expected values are sums of multiples of 1/16 and are exact in binary floating point.</summary>
    private const double Precision = 1e-9;

    /// <summary>The glyph of the square.</summary>
    private const int Square = FractionalVariableFont.SquareGlyph;

    /// <summary>The width at the Semi instance: the right corners move by 3 * 0.5 = 1.5, so xMax = 500 + 1.5 = 501.5 and the width is 501.5 - 1 = 500.5.</summary>
    private const double SemiWidth = 500.5;

    /// <summary>The height at the Semi instance: the top corners move up by 1 * 0.5 = 0.5, so yMax = 700.5 and yMin = 0.</summary>
    private const double SemiHeight = 700.5;

    /// <summary>
    /// The advance at the Semi instance without HVAR: the left phantom point moves by 1 * 0.5 = 0.5 to 0.5, the right one by 4 * 0.5 = 2 from 600 to 602,
    /// so the advance is 602 - 0.5 = 601.5.
    /// </summary>
    private const double SemiAdvance = 601.5;

    /// <summary>The left side bearing at the Semi instance: xMin - left phantom point = 1 - 0.5 = 0.5.</summary>
    private const double SemiBearing = 0.5;

    /// <summary>The right side bearing at the Semi instance without HVAR: 601.5 - 0.5 - 500.5 = 100.5.</summary>
    private const double SemiRightBearing = 100.5;

    /// <summary>The advance at the Semi instance with HVAR: 600 + 10 * 0.5 = 605.</summary>
    private const double HvarAdvance = 605;

    /// <summary>The right side bearing with HVAR: 605 - 0.5 - 500.5 = 104.</summary>
    private const double HvarRightBearing = 104;

    /// <summary>
    /// The advance height at the Semi instance from the vertical phantom points: the top one is at 700 + 100 = 800 and moves by 6 * 0.5 = 3 to 803,
    /// the bottom one is at 800 - 1000 = -200 and moves by -4 * 0.5 = -2 to -202, so the advance height is 803 + 202 = 1005.
    /// </summary>
    private const double SemiAdvanceHeight = 1005;

    /// <summary>The top side bearing at the Semi instance: the vertical origin 803 minus yMax 700.5 = 102.5.</summary>
    private const double SemiTopBearing = 102.5;

    /// <summary>The bottom side bearing at the Semi instance: 1005 - 102.5 - 700.5 = 202.</summary>
    private const double SemiBottomBearing = 202;

    /// <summary>The advance height with VVAR: 1000 + 11 * 0.5 = 1005.5.</summary>
    private const double VvarAdvanceHeight = 1005.5;

    /// <summary>The top side bearing with a VVAR mapping: 100 + 3 * 0.5 = 101.5.</summary>
    private const double VvarTopBearing = 101.5;

    /// <summary>The bottom side bearing with a VVAR mapping: 1005.5 - 101.5 - 700.5 = 203.5.</summary>
    private const double VvarBottomBearing = 203.5;

    /// <summary>The bottom side bearing with VVAR advance heights but without a top side bearing mapping: 1005.5 - 102.5 - 700.5 = 202.5.</summary>
    private const double VvarUnmappedBottomBearing = 202.5;

    /// <summary>
    /// The coordinate after the version 2 'avar' table: the item delta -2048 has the region scalar 0.5 at the coordinate 0.5 and moves it by
    /// -1024 / 16384 = -0.0625 to 0.4375.
    /// </summary>
    private const double MappedScalar = 0.4375;

    /// <summary>The left of the square at the mapped coordinate: 2 * 0.4375 = 0.875.</summary>
    private const double MappedLeft = 0.875;

    /// <summary>The width at the mapped coordinate: xMax = 500 + 3 * 0.4375 = 501.3125, so 501.3125 - 0.875 = 500.4375.</summary>
    private const double MappedWidth = 500.4375;

    /// <summary>The height at the mapped coordinate: 700 + 0.4375 = 700.4375.</summary>
    private const double MappedHeight = 700.4375;

    /// <summary>The advance at the mapped coordinate: left phantom 0.4375, right phantom 600 + 4 * 0.4375 = 601.75, advance 601.3125.</summary>
    private const double MappedAdvance = 601.3125;

    /// <summary>The top side bearing at the mapped coordinate: origin 800 + 6 * 0.4375 = 802.625, minus yMax 700.4375 = 102.1875.</summary>
    private const double MappedTopBearing = 102.1875;

    /// <summary>The advance height at the mapped coordinate: 802.625 - (-200 - 4 * 0.4375) = 802.625 + 201.75 = 1004.375.</summary>
    private const double MappedAdvanceHeight = 1004.375;

    /// <summary>The bottom side bearing at the mapped coordinate: 1004.375 - 102.1875 - 700.4375 = 201.75.</summary>
    private const double MappedBottomBearing = 201.75;

    /// <summary>The outline, the advance and the side bearings of the Semi instance are not rounded; the vertical metrics come from the phantom points.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SemiInstanceKeepsFractionalOutlineAndPhantomMetrics()
    {
        var scope = new FontScope(FractionalVariableFont.Create("Rpf Fractional Plain"));
        var face = scope.Open();

        await AssertOutline(face, SemiBearing, SemiWidth, SemiHeight);
        await AssertHorizontal(face, SemiAdvance, SemiBearing, SemiRightBearing);
        await AssertVertical(face, SemiAdvanceHeight, SemiTopBearing, SemiBottomBearing);
    }

    /// <summary>HVAR remains the source of the advance when the font has it; the left side bearing still follows the outline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HvarGivesTheAdvance()
    {
        var scope = new FontScope(FractionalVariableFont.Create("Rpf Fractional Hvar", withHvar: true));
        var face = scope.Open();

        await AssertHorizontal(face, HvarAdvance, SemiBearing, HvarRightBearing);
        await AssertVertical(face, SemiAdvanceHeight, SemiTopBearing, SemiBottomBearing);
    }

    /// <summary>VVAR gives the advance height and, through its mapping, the top side bearing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VvarGivesTheAdvanceHeightAndTheTopBearing()
    {
        var scope = new FontScope(FractionalVariableFont.Create("Rpf Fractional Vvar", withVvar: true, withTopBearings: true));
        var face = scope.Open();

        await AssertVertical(face, VvarAdvanceHeight, VvarTopBearing, VvarBottomBearing);
        await AssertHorizontal(face, SemiAdvance, SemiBearing, SemiRightBearing);
    }

    /// <summary>VVAR without a top side bearing mapping gives the advance height only; the top side bearing follows the vertical phantom point.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VvarWithoutTopBearingMappingKeepsThePhantomBearing()
    {
        var scope = new FontScope(FractionalVariableFont.Create("Rpf Fractional Vvar Plain", withVvar: true));
        var face = scope.Open();

        await AssertVertical(face, VvarAdvanceHeight, SemiTopBearing, VvarUnmappedBottomBearing);
    }

    /// <summary>A version 2 'avar' table moves the normalized coordinate after the segment maps, and every result follows the new coordinate.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VersionTwoAvarMovesTheCoordinate()
    {
        var scope = new FontScope(FractionalVariableFont.Create("Rpf Fractional Avar2", withAvar2: true));
        var face = scope.Open();

        await AssertOutline(face, MappedLeft - MappedScalar, MappedWidth, MappedHeight);
        await AssertHorizontal(face, MappedAdvance, MappedLeft - MappedScalar, MappedAdvance - (MappedLeft - MappedScalar) - MappedWidth);
        await AssertVertical(face, MappedAdvanceHeight, MappedTopBearing, MappedBottomBearing);
    }

    /// <summary>Control value deltas have no effect: RPF runs no instructions, and a well-formed or a cut-off 'cvar' table changes nothing.</summary>
    /// <param name="valid">Whether the 'cvar' table is well formed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CvarTableIsIgnored(bool valid)
    {
        var scope = new FontScope(FractionalVariableFont.Create("Rpf Fractional Cvar", cvar: valid ? FractionalVariableFont.CvarKind.Valid : FractionalVariableFont.CvarKind.Malformed));
        var face = scope.Open();

        await AssertOutline(face, SemiBearing, SemiWidth, SemiHeight);
        await AssertHorizontal(face, SemiAdvance, SemiBearing, SemiRightBearing);
        await AssertVertical(face, SemiAdvanceHeight, SemiTopBearing, SemiBottomBearing);
    }

    /// <summary>The font stream of an instance is the font file as it is, with its variation tables.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontStreamOfAnInstanceIsTheFileAsIs()
    {
        var bytes = FractionalVariableFont.Create("Rpf Fractional Stream", withHvar: true, withVvar: true, cvar: FractionalVariableFont.CvarKind.Valid);
        var scope = new FontScope(bytes);
        var face = scope.Open();

        await using var stream = face.GetFontStream();
        await using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        await Assert.That(copy.ToArray().AsSpan().SequenceEqual(bytes)).IsTrue();
    }

    /// <summary>Checks the bounds of the outline of the square.</summary>
    /// <param name="face">The glyph typeface.</param>
    /// <param name="left">The expected left of the outline in design units; the outline starts at the left phantom point, so this is the left side bearing.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertOutline(GlyphTypeface face, double left, double width, double height)
    {
        var bounds = face.GetGlyphOutline(Square, Em, 0).Bounds;
        await Assert.That(bounds.X).IsEqualTo(left).Within(Precision);
        await Assert.That(bounds.Width).IsEqualTo(width).Within(Precision);
        await Assert.That(bounds.Height).IsEqualTo(height).Within(Precision);
    }

    /// <summary>Checks the horizontal metrics of the square.</summary>
    /// <param name="face">The glyph typeface.</param>
    /// <param name="advance">The expected advance, in design units.</param>
    /// <param name="left">The expected left side bearing.</param>
    /// <param name="right">The expected right side bearing.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertHorizontal(GlyphTypeface face, double advance, double left, double right)
    {
        await Assert.That(face.AdvanceWidths[Square] * Em).IsEqualTo(advance).Within(Precision);
        await Assert.That(face.LeftSideBearings[Square] * Em).IsEqualTo(left).Within(Precision);
        await Assert.That(face.RightSideBearings[Square] * Em).IsEqualTo(right).Within(Precision);
    }

    /// <summary>Checks the vertical metrics of the square.</summary>
    /// <param name="face">The glyph typeface.</param>
    /// <param name="advance">The expected advance height, in design units.</param>
    /// <param name="top">The expected top side bearing.</param>
    /// <param name="bottom">The expected bottom side bearing.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertVertical(GlyphTypeface face, double advance, double top, double bottom)
    {
        await Assert.That(face.AdvanceHeights[Square] * Em).IsEqualTo(advance).Within(Precision);
        await Assert.That(face.TopSideBearings[Square] * Em).IsEqualTo(top).Within(Precision);
        await Assert.That(face.BottomSideBearings[Square] * Em).IsEqualTo(bottom).Within(Precision);
    }

    /// <summary>Keeps a font file alive and opens its Semi instance.</summary>
    /// <param name="font">The font bytes.</param>
    private sealed class FontScope(byte[] font)
    {
        /// <summary>The fixture that owns the file.</summary>
        private readonly GlyphTypefaceContractTests.FontFixture _fixture = new(font);

        /// <summary>Opens the Semi instance.</summary>
        /// <returns>The glyph typeface.</returns>
        public GlyphTypeface Open() => new(new Uri($"{_fixture.Uri.AbsoluteUri}#{FractionalVariableFont.InstanceFaceIndex(FractionalVariableFont.Semi)}"));
    }
}
