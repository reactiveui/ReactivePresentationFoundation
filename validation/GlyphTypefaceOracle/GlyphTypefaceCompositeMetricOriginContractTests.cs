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
