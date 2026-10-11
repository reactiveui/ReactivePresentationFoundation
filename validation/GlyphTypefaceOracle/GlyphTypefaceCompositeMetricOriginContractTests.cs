// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks the independent public metrics and outline origin of a metric-inheriting composite.</summary>
public sealed class GlyphTypefaceCompositeMetricOriginContractTests
{
    /// <summary>The composite requested through the public API.</summary>
    private const ushort RootGlyph = 3;

    /// <summary>Clears the outline for a present zero-contour component and retains the independent raw root metrics.</summary>
    /// <param name="reverse">Whether the zero-contour component precedes the polygon.</param>
    /// <param name="metricFlags">The component slots that inherit metrics.</param>
    /// <param name="instructions">Whether the zero-contour glyph carries a benign instruction.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 1, false)]
    [Arguments(false, 2, true)]
    [Arguments(false, 3, false)]
    [Arguments(true, 1, false)]
    [Arguments(true, 2, false)]
    [Arguments(true, 3, true)]
    public async Task GetGlyphOutlineClearsDirectMetricCompositeWithPresentZeroContour(bool reverse, int metricFlags, bool instructions)
    {
        const int visibleFigureCount = 2;
        var face = Open(MetricZeroDirectFixture(reverse, metricFlags, instructions));
        var control = Open(MetricZeroDirectFixture(reverse, metricFlags, instructions, visibleControl: true));

        await AssertMetricZeroOutline(face, UnitsPerEm);
        await AssertMetricZeroOutline(face, float.MaxValue);
        var visible = await Assert.That(control.GetGlyphOutline(RootGlyph, UnitsPerEm, double.NaN)).IsTypeOf<PathGeometry>();
        await Assert.That(visible!.Figures.Count).IsEqualTo(visibleFigureCount);
        await Assert.That(face.AdvanceWidths[RootGlyph]).IsEqualTo((double)MetricZeroRootAdvance / UnitsPerEm);
        await Assert.That(face.LeftSideBearings[RootGlyph]).IsEqualTo((double)MetricZeroRootBearing / UnitsPerEm);
        await Assert.That(face.RightSideBearings[RootGlyph]).IsEqualTo((double)(MetricZeroRootAdvance - MetricZeroRootBearing - MetricZeroRootWidth) / UnitsPerEm);
    }

    /// <summary>Clears after aligning ordinary real points even when the nested branch contains a zero-contour glyph.</summary>
    /// <param name="innerIsChild">Whether the branch supplies the child point instead of the parent point.</param>
    /// <param name="wordIndices">Whether the attachment indices use words.</param>
    /// <param name="rootFlags">The root component slots that inherit metrics.</param>
    /// <param name="innerFlags">The inner component slots that inherit metrics.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, 1, 2)]
    [Arguments(false, true, 2, 0)]
    [Arguments(true, true, 2, 3)]
    [Arguments(true, false, 1, 2)]
    public Task GetGlyphOutlineClearsNestedMetricAttachmentsWithPresentZeroContour(bool innerIsChild, bool wordIndices, int rootFlags, int innerFlags)
        => AssertMetricZeroOutline(Open(MetricZeroAttachmentFixture(innerIsChild, wordIndices, rootFlags, innerFlags)), UnitsPerEm);

    /// <summary>Clears even when the only metric flag is behind an unflagged root edge.</summary>
    /// <param name="flagOnZeroBranch">Whether the metric flag is in the zero-contour branch.</param>
    /// <param name="reverse">Whether the visible branch precedes the zero-contour branch.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public Task GetGlyphOutlineClearsWithMetricFlagsOnlyUnderUnflaggedRootEdges(bool flagOnZeroBranch, bool reverse)
        => AssertMetricZeroOutline(Open(MetricZeroHiddenFlagFixture(flagOnZeroBranch, reverse)), UnitsPerEm);

    /// <summary>Returns an empty path when every component has zero contours.</summary>
    /// <param name="metricFlags">The component slots that inherit metrics.</param>
    /// <param name="singleComponent">Whether only one component is declared.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, true)]
    [Arguments(1, false)]
    [Arguments(2, false)]
    [Arguments(3, false)]
    public Task GetGlyphOutlineClearsMetricCompositeWithOnlyZeroContours(int metricFlags, bool singleComponent)
        => AssertMetricZeroOutline(Open(MetricZeroOnlyFixture(metricFlags, singleComponent)), UnitsPerEm);

    /// <summary>Aligns real points through nested placements and uses the unplaced origin of the last selected source.</summary>
    /// <param name="rootFlags">The root declarations selecting metrics.</param>
    /// <param name="innerSelectsMetrics">Whether the middle glyph selects its attached child.</param>
    /// <param name="deepSelectsAttached">Whether the deepest glyph selects its attached curve.</param>
    /// <param name="rotateSibling">Whether the final unflagged curve is rotated before attachment.</param>
    /// <param name="wordIndices">Whether the real point indices use words.</param>
    /// <param name="origin">The expected unplaced origin in design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, true, true, false, false, -289)]
    [Arguments(1, false, true, false, true, -198)]
    [Arguments(1, true, false, true, false, -76)]
    [Arguments(1, true, true, true, true, 8)]
    [Arguments(2, true, false, false, false, 8)]
    [Arguments(3, true, false, false, true, 8)]
    public async Task GetGlyphOutlineAlignsNestedMetricAttachments(int rootFlags, bool innerSelectsMetrics, bool deepSelectsAttached, bool rotateSibling, bool wordIndices, int origin)
    {
        const int advance = 777;
        const int declaredWidth = 2_298;
        const int firstStartX = 119;
        const int firstStartY = 79;
        const double fractionalSize = 17.25D;
        var (attached, control) = MetricAttachmentFixtures(rootFlags, innerSelectsMetrics, deepSelectsAttached, rotateSibling, wordIndices, origin);
        var face = Open(attached);
        var equivalent = Open(control);

        foreach (var size in new[] { 1D, fractionalSize, UnitsPerEm })
        {
            var path = await Assert.That(face.GetGlyphOutline(RootGlyph, size, double.NaN)).IsTypeOf<PathGeometry>();
            var expected = equivalent.GetGlyphOutline(RootGlyph, size, 0);
            var scale = (float)size / UnitsPerEm;
            await Assert.That(path!.Figures.Count).IsEqualTo(MetricAttachmentFigureCount);
            await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new((firstStartX - origin) * scale, -firstStartY * scale));
            await Assert.That(path.ToString(CultureInfo.InvariantCulture)).IsEqualTo(expected.ToString(CultureInfo.InvariantCulture));
        }

        await Assert.That(face.AdvanceWidths[RootGlyph]).IsEqualTo((double)advance / UnitsPerEm);
        await Assert.That(face.LeftSideBearings[RootGlyph]).IsEqualTo((double)MetricAttachmentRootBearing / UnitsPerEm);
        await Assert.That(face.RightSideBearings[RootGlyph]).IsEqualTo((double)(advance - MetricAttachmentRootBearing - declaredWidth) / UnitsPerEm);
    }

    /// <summary>Changes the origin of the entire outline according to the selected component's unplaced metrics.</summary>
    /// <param name="units">The font design scale.</param>
    /// <param name="size">The requested rendering size.</param>
    /// <param name="metricSource">The glyph providing the outline origin.</param>
    /// <param name="matrixWords">The encoding of the identity transform.</param>
    /// <param name="longMetrics">The count of full horizontal metrics.</param>
    /// <param name="rootAdvance">The expected root advance in design units.</param>
    /// <param name="rotateSibling">Whether the unflagged curve sibling is rotated.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1_000, 1D, 1, 0, 7, 615, false)]
    [Arguments(16, 13D, 2, 1, 3, 575, false)]
    [Arguments(1_000, 17.25D, 1, 2, 2, 555, false)]
    [Arguments(16_384, 13D, 2, 4, 1, 777, false)]
    [Arguments(1_000, 1_000D, 1, 4, 1, 777, true)]
    public async Task GetGlyphOutlineUsesComponentOriginWithIndependentRootMetrics(int units, double size, int metricSource, int matrixWords, int longMetrics, int rootAdvance, bool rotateSibling)
    {
        const int rootBearing = 39;
        const int polygonBearing = 117;
        const int curveBearing = -20;
        const int rootMinimum = -1_200;
        const ushort polygonGlyph = 1;
        const ushort curveGlyph = 2;
        const ushort wordOffsets = 3;
        const ushort inheritMetrics = 0x0200;
        const int simpleMinimum = 50;
        const int polygonX = -100;
        const int polygonY = 20;
        const int curveX = 81;
        const int curveY = -3;
        const int bound = 1_000;
        var identity = EncodeIdentity(matrixWords);
        short[] curveMatrix = metricSource == curveGlyph ? identity : [];
        if (rotateSibling)
        {
            curveMatrix = [0, 0x4000, -0x4000, 0];
        }

        CompositeComponent polygon = new(wordOffsets, polygonGlyph, polygonX, polygonY, metricSource == polygonGlyph ? identity : []);
        CompositeComponent curve = new(wordOffsets, curveGlyph, curveX, curveY, curveMatrix);
        CompositeBounds bounds = new(rootMinimum, -bound, bound, bound);
        CompositeGlyph root = new(bounds, [polygon, curve]);
        var origin = simpleMinimum - (metricSource == polygonGlyph ? polygonBearing : curveBearing);
        var fixture = BuildFixture(root, units, longMetrics);
        var flaggedComponents = metricSource == polygonGlyph
            ? new CompositeComponent[] { polygon with { Flags = wordOffsets | inheritMetrics }, curve }
            : [polygon, curve with { Flags = wordOffsets | inheritMetrics }];
        var inherited = Open(fixture with
        {
            Glyphs = new Dictionary<int, CompositeGlyph> { [RootGlyph] = root with { Components = flaggedComponents } },
            Bearings = new Dictionary<int, short> { [polygonGlyph] = polygonBearing, [curveGlyph] = curveBearing, [RootGlyph] = rootBearing },
        });
        var equivalent = Open(fixture with
        {
            Bearings = new Dictionary<int, short> { [RootGlyph] = (short)(rootMinimum - origin) },
        });

        var path = await Assert.That(inherited.GetGlyphOutline(RootGlyph, size, double.NaN)).IsTypeOf<PathGeometry>();
        var equivalentPath = equivalent.GetGlyphOutline(RootGlyph, size, 0);
        var scale = (float)size / units;
        await Assert.That(path!.Figures.Count).IsEqualTo(root.Components.Length);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new((simpleMinimum + polygonX - origin) * scale, -polygonY * scale));
        var curveStartX = rotateSibling ? curveX : curveX + simpleMinimum;
        var curveStartY = rotateSibling ? curveY + simpleMinimum : curveY;
        await Assert.That(path.Figures[1].StartPoint).IsEqualTo(new((curveStartX - origin) * scale, -curveStartY * scale));
        await Assert.That(path.ToString(CultureInfo.InvariantCulture)).IsEqualTo(equivalentPath.ToString(CultureInfo.InvariantCulture));
        await Assert.That(inherited.LeftSideBearings[RootGlyph]).IsEqualTo((double)rootBearing / units);
        await Assert.That(inherited.AdvanceWidths[RootGlyph]).IsEqualTo((double)rootAdvance / units);
    }

    /// <summary>Uses the last declared metric source for every figure while keeping the public root metrics.</summary>
    /// <param name="reverse">Whether the polygon follows the curve in the composite declaration.</param>
    /// <param name="polygonMatrixWords">The encoding of the polygon's identity transform.</param>
    /// <param name="curveMatrixWords">The encoding of the curve's identity transform.</param>
    /// <param name="longMetrics">The count of full horizontal metrics.</param>
    /// <param name="rootAdvance">The expected root advance in design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 0, 1, 7, 615)]
    [Arguments(true, 0, 1, 7, 615)]
    [Arguments(false, 2, 4, 2, 555)]
    [Arguments(true, 2, 4, 1, 777)]
    public async Task GetGlyphOutlineUsesLastDeclaredMetricSource(bool reverse, int polygonMatrixWords, int curveMatrixWords, int longMetrics, int rootAdvance)
    {
        const ushort polygonGlyph = 1;
        const ushort curveGlyph = 2;
        const ushort wordOffsets = 3;
        const ushort metricWordOffsets = 0x0203;
        const int polygonMinimum = 41;
        const int curveMinimum = -12;
        const int polygonBearing = 117;
        const int curveBearing = -20;
        const int rootMinimum = -1_200;
        const int rootMaximum = 1_000;
        const int rootBearing = 39;
        const int firstPointX = 50;
        const int polygonX = -100;
        const int polygonY = 20;
        const int curveX = 81;
        const int curveY = -3;
        const double fractionalSize = 17.25D;
        CompositeComponent polygon = new(wordOffsets, polygonGlyph, polygonX, polygonY, EncodeIdentity(polygonMatrixWords));
        CompositeComponent curve = new(wordOffsets, curveGlyph, curveX, curveY, EncodeIdentity(curveMatrixWords));
        CompositeGlyph root = new(new(rootMinimum, -rootMaximum, rootMaximum, rootMaximum), reverse ? [curve, polygon] : [polygon, curve]);
        var fixture = BuildFixture(root, UnitsPerEm, longMetrics) with
        {
            LeafHeaderMinimumX = polygonMinimum,
            CurveHeaderMinimumX = curveMinimum,
        };
        var origin = reverse ? polygonMinimum - polygonBearing : curveMinimum - curveBearing;
        CompositeComponent[] flagged = [root.Components[0] with { Flags = metricWordOffsets }, root.Components[1] with { Flags = metricWordOffsets }];
        var inherited = Open(fixture with
        {
            Glyphs = new Dictionary<int, CompositeGlyph> { [RootGlyph] = root with { Components = flagged } },
            Bearings = new Dictionary<int, short> { [polygonGlyph] = polygonBearing, [curveGlyph] = curveBearing, [RootGlyph] = rootBearing },
        });
        var equivalent = Open(fixture with
        {
            Bearings = new Dictionary<int, short> { [RootGlyph] = (short)(rootMinimum - origin) },
        });

        foreach (var size in new[] { 1D, fractionalSize, UnitsPerEm })
        {
            var path = await Assert.That(inherited.GetGlyphOutline(RootGlyph, size, double.NaN)).IsTypeOf<PathGeometry>();
            var equivalentPath = equivalent.GetGlyphOutline(RootGlyph, size, 0);
            var scale = (float)size / UnitsPerEm;
            await Assert.That(path!.Figures.Count).IsEqualTo(root.Components.Length);
            await Assert.That(path.Figures[reverse ? 1 : 0].StartPoint).IsEqualTo(new((firstPointX + polygonX - origin) * scale, -polygonY * scale));
            await Assert.That(path.Figures[reverse ? 0 : 1].StartPoint).IsEqualTo(new((firstPointX + curveX - origin) * scale, -curveY * scale));
            await Assert.That(path.ToString(CultureInfo.InvariantCulture)).IsEqualTo(equivalentPath.ToString(CultureInfo.InvariantCulture));
        }

        await Assert.That(inherited.LeftSideBearings[RootGlyph]).IsEqualTo((double)rootBearing / UnitsPerEm);
        await Assert.That(inherited.AdvanceWidths[RootGlyph]).IsEqualTo((double)rootAdvance / UnitsPerEm);
        await Assert.That(inherited.RightSideBearings[RootGlyph]).IsEqualTo((double)(rootAdvance - rootBearing - (rootMaximum - rootMinimum)) / UnitsPerEm);
    }

    /// <summary>Follows the last direct metric source at each selected composite and applies its raw origin to every figure.</summary>
    /// <param name="rootFlags">The root components with the metric flag.</param>
    /// <param name="firstChildFlags">The first child's components with the metric flag.</param>
    /// <param name="secondChildFlags">The second child's components with the metric flag.</param>
    /// <param name="matrixWords">The encoding of the identity transform on the nested edge.</param>
    /// <param name="longMetrics">The number of full horizontal metrics before the bearing-only tail.</param>
    /// <param name="origin">The expected unplaced origin in design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 3, 1, 0, 7, -289)]
    [Arguments(1, 0, 3, 1, 7, -198)]
    [Arguments(3, 3, 0, 2, 1, -199)]
    [Arguments(3, 3, 1, 4, 2, 8)]
    [Arguments(3, 3, 3, 1, 1, -76)]
    [Arguments(1, 3, 3, 2, 2, 8)]
    public async Task GetGlyphOutlineResolvesNestedMetricSources(int rootFlags, int firstChildFlags, int secondChildFlags, int matrixWords, int longMetrics, int origin)
    {
        const int rootMinimum = -250;
        const int rootMaximum = 700;
        const int rootBearing = 39;
        var root = new CompositeGlyph(new(rootMinimum, -0xC8, rootMaximum, 0x2D0), [new(0x03, 0x04, 0x1E, 0x13, []), new(0x03, 0x06, -0x59, 0x22, [])]);
        var firstChild = new CompositeGlyph(new(-0xAF, -0x64, 0x258, 0x2A8), [new(0x03, 1, -0x65, 0x14, []), new(0x03, 0x02, 0x49, -0x07, [])]);
        var secondChild = new CompositeGlyph(new(-0xE6, -0x96, 0x28A, 0x2C6), [new(0x02, 0x04, -0x30, 0x21, EncodeIdentity(matrixWords)), new(0x03, 1, 0x24, -0x0B, [])]);
        var advances = new Dictionary<int, ushort> { [0] = 0x309, [1] = 0x22B, [RootGlyph] = 0x267 };
        var bearings = new Dictionary<int, short> { [1] = 0x75, [0x02] = -0x14, [RootGlyph] = rootBearing, [0x04] = 0x17, [0x06] = -0x1F };
        var fixture = new CompositeFixture(new Dictionary<int, CompositeGlyph> { [RootGlyph] = root, [0x04] = firstChild, [0x06] = secondChild })
        {
            Advances = advances,
            Bearings = new Dictionary<int, short>(bearings) { [RootGlyph] = (short)(rootMinimum - origin) },
            LeafHeaderMinimumX = 0x29,
            CurveHeaderMinimumX = -0x0C,
            LongHorizontalMetricCount = longMetrics,
        };
        var equivalent = Open(fixture);
        var inherited = Open(fixture with
        {
            Glyphs = new Dictionary<int, CompositeGlyph>
            {
                [RootGlyph] = SetMetricFlags(root, rootFlags),
                [0x04] = SetMetricFlags(firstChild, firstChildFlags),
                [0x06] = SetMetricFlags(secondChild, secondChildFlags),
            },
            Bearings = bearings,
        });

        (int X, int Y)[] starts = [(-0x15, 0x27), (0x99, 0x0C), (-0xBC, 0x57), (-0x0E, 0x3C), (-0x03, 0x17)];
        const double fractionalSize = 17.25D;
        foreach (var size in new[] { 1D, fractionalSize, UnitsPerEm })
        {
            var path = await Assert.That(inherited.GetGlyphOutline(RootGlyph, size, double.NaN)).IsTypeOf<PathGeometry>();
            var control = equivalent.GetGlyphOutline(RootGlyph, size, 0D);
            var scale = (float)size / UnitsPerEm;
            await Assert.That(path!.Figures.Count).IsEqualTo(starts.Length);
            for (var index = 0; index < starts.Length; index++)
            {
                var start = starts[index];
                await Assert.That(path.Figures[index].StartPoint).IsEqualTo(new((start.X - origin) * scale, -start.Y * scale));
            }

            await Assert.That(path.ToString(CultureInfo.InvariantCulture)).IsEqualTo(control.ToString(CultureInfo.InvariantCulture));
        }

        var rootAdvance = advances[Math.Min(RootGlyph, longMetrics - 1)];
        await Assert.That(inherited.AdvanceWidths[RootGlyph]).IsEqualTo((double)rootAdvance / UnitsPerEm);
        await Assert.That(inherited.LeftSideBearings[RootGlyph]).IsEqualTo((double)rootBearing / UnitsPerEm);
        await Assert.That(inherited.RightSideBearings[RootGlyph]).IsEqualTo((double)(rootAdvance - rootBearing - (rootMaximum - rootMinimum)) / UnitsPerEm);
    }

    /// <summary>Uses the declared metric source minimum even when it differs from the raw points.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetGlyphOutlineUsesDeclaredMetricSourceMinimum()
    {
        CompositeGlyph root = new(new(-0x32, 0x14, 0x15E, 0x26C), [new(0x0203, 1, -0x64, 0x14, [])]);
        var face = Open(new(new Dictionary<int, CompositeGlyph> { [RootGlyph] = root }, LeafBearing: 0x75)
        {
            LeafHeaderMinimumX = 0x29,
        });

        var path = await Assert.That(face.GetGlyphOutline(RootGlyph, UnitsPerEm, 0)).IsTypeOf<PathGeometry>();
        await Assert.That(path!.Figures.Count).IsEqualTo(1);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(0x1A, -0x14));
    }

    /// <summary>Accepts a wide origin when every corrected coordinate still fits a signed word.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetGlyphOutlineAcceptsWideMetricOriginWithInRangeCoordinates()
    {
        const int offset = 1_000;
        CompositeGlyph root = new(new(0x32 + offset, 0, 0x1C2 + offset, 0x258), [new(0x0203, 1, offset, 0, [])]);
        var face = Open(new(new Dictionary<int, CompositeGlyph> { [RootGlyph] = root }, LeafBearing: short.MinValue));

        var path = await Assert.That(face.GetGlyphOutline(RootGlyph, UnitsPerEm, 0)).IsTypeOf<PathGeometry>();
        await Assert.That(path!.Figures.Count).IsEqualTo(1);
        var figure = path.Figures[0];
        await Assert.That(figure.StartPoint).IsEqualTo(new(short.MinValue + offset, 0));
    }

    /// <summary>Checks the public outline type, empty figure collection and empty bounds.</summary>
    /// <param name="face">The face with a present zero-contour component.</param>
    /// <param name="size">The requested rendering size.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertMetricZeroOutline(GlyphTypeface face, double size)
    {
        var path = await Assert.That(face.GetGlyphOutline(RootGlyph, size, double.NaN)).IsTypeOf<PathGeometry>();
        await Assert.That(path!.Figures.Count).IsEqualTo(0);
        await Assert.That(path.Bounds.IsEmpty).IsTrue();
    }

    /// <summary>Sets metric flags on the specified declarations without changing geometry.</summary>
    /// <param name="glyph">The two-component glyph.</param>
    /// <param name="mask">The bits corresponding to the component declarations.</param>
    /// <returns>The glyph with the selected flags.</returns>
    private static CompositeGlyph SetMetricFlags(CompositeGlyph glyph, int mask)
    {
        const ushort useMyMetrics = 0x0200;
        var components = (CompositeComponent[])glyph.Components.Clone();
        for (var index = 0; index < components.Length; index++)
        {
            if ((mask & (1 << index)) != 0)
            {
                components[index] = components[index] with { Flags = (ushort)(components[index].Flags | useMyMetrics) };
            }
        }

        return glyph with { Components = components };
    }

    /// <summary>Creates the two-component control with independent advances.</summary>
    /// <param name="root">The root glyph and its component declarations.</param>
    /// <param name="units">The font design scale.</param>
    /// <param name="longMetrics">The number of full horizontal metrics before the tail.</param>
    /// <returns>The authored fixture settings.</returns>
    private static CompositeFixture BuildFixture(CompositeGlyph root, int units, int longMetrics)
        => new(new Dictionary<int, CompositeGlyph> { [RootGlyph] = root }, Units: units)
        {
            Advances = new Dictionary<int, ushort> { [0] = 0x0309, [1] = 0x022B, [0x02] = 0x023F, [RootGlyph] = 0x0267 },
            LongHorizontalMetricCount = longMetrics,
        };

    /// <summary>Encodes the identity matrix with the selected TrueType component layout.</summary>
    /// <param name="words">The number of F2DOT14 coefficient words.</param>
    /// <returns>The raw coefficients.</returns>
    private static short[] EncodeIdentity(int words) => words switch
    {
        1 => [0x4000],
        0x02 => [0x4000, 0x4000],
        0x04 => [0x4000, 0, 0, 0x4000],
        _ => [],
    };

    /// <summary>Creates an isolated font source for the native and portable public APIs.</summary>
    /// <param name="fixture">The independently authored font controls.</param>
    /// <returns>The initialized face.</returns>
    private static GlyphTypeface Open(CompositeFixture fixture)
    {
        var bytes = CreateComposite(fixture with { Identity = Guid.NewGuid().ToString("N") });
        return new(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
    }
}
