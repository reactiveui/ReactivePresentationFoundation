// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks managed validation and resource limits when a metric composite contains an omitted singleton.</summary>
public sealed partial class GlyphGeometryTests
{
    /// <summary>The root glyph of the authored metric singleton fixtures.</summary>
    private const ushort MetricSingletonRootGlyph = 3;

    /// <summary>The inner visible composite in fixtures with a present zero-contour leaf.</summary>
    private const ushort MetricSingletonInnerGlyph = 4;

    /// <summary>The present zero-contour leaf.</summary>
    private const ushort MetricSingletonZeroGlyph = 5;

    /// <summary>The wide fixture bounds, independent of its particular placements.</summary>
    private static readonly CompositeBounds MetricSingletonBounds = new(-0x12C, -0x1F4, 0x800, 0x800);

    /// <summary>Applies the raw point and contour declarations even when a singleton and a zero-contour leaf both emit no figure.</summary>
    /// <param name="offset">The maximum-profile word offset.</param>
    /// <param name="exact">The independently determined declaration for the profile.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(6, 4)]
    [Arguments(8, 2)]
    [Arguments(10, 7)]
    [Arguments(12, 3)]
    [Arguments(30, 2)]
    public async Task MetricSingletonZeroContourEnforcesProfile(int offset, int exact)
    {
        var profile = SingletonProfileFixture();
        var root = profile.Glyphs[MetricSingletonRootGlyph];
        var inner = profile.Glyphs[MetricSingletonInnerGlyph];
        var fixture = profile with
        {
            Glyphs = new Dictionary<int, CompositeGlyph>
            {
                [MetricSingletonRootGlyph] = root with { Components = [root.Components[0] with { Flags = 0x0203 }, new(0x03, MetricSingletonZeroGlyph, 0, 0, [])] },
                [MetricSingletonInnerGlyph] = inner with { Components = [inner.Components[0] with { Flags = 0x0203 }, inner.Components[1]] },
            },
            EmptyGlyphHasHeader = true,
        };

        await AssertClearedMetricGeometry(CreateComposite(fixture with { MaxpOverride = (offset, exact) }));
        var underdeclared = CreateComposite(fixture with { MaxpOverride = (offset, exact - 1) });
        await Assert.That(() => OpenTypeGlyphGeometry.Read(underdeclared, MetricSingletonRootGlyph, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Counts singleton points toward the metric point limit while allowing two large contour placements.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetricSingletonEnforcesExpandedRootPointBoundary()
    {
        const int boundary = 32_758;
        const int assemblyPointBudget = 131_072;
        const int visibleFigures = 2;
        var raw = Limits with { MaximumPoints = boundary + 1 };
        var expanded = Expansion with { MaximumStoredPoints = assemblyPointBudget, MaximumSegments = boundary + 1 };
        var accepted = CreateComposite(MetricSingletonPointLimitFixture(overLimit: false));
        var rejected = CreateComposite(MetricSingletonPointLimitFixture(overLimit: true));

        var geometry = OpenTypeGlyphGeometry.Read(accepted, MetricSingletonRootGlyph, UnitsPerEm, raw, expanded);
        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(visibleFigures);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(rejected, MetricSingletonRootGlyph, UnitsPerEm, raw, expanded)).Throws<NotSupportedException>();
    }

    /// <summary>Charges the off-curve singleton's internal quadratic before dropping the figure.</summary>
    /// <param name="clearsOutline">Whether a reachable zero-contour leaf clears the result after assembly.</param>
    /// <param name="onCurve">Whether the singleton omits the degenerate quadratic during contour assembly.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task MetricSingletonPreservesExactOffCurveSegmentBudget(bool clearsOutline, bool onCurve)
    {
        const int singletonLeafQuadratics = 2;
        const int curveLeafQuadratics = 1;
        const int pointsPerCubic = 3;
        const int visibleFigures = 2;
        var exactSegments = singletonLeafQuadratics + curveLeafQuadratics + (onCurve ? 0 : 1);
        var fixture = MetricSingletonFixture(clearsOutline, new(-0x96, -0x32, onCurve));
        fixture = fixture with
        {
            LeafPoints = [fixture.LeafPoints![0], new(0x32, 0x64, false), new(0xFA, 0x12C, false)],
            LeafEnds = [0, 0x02],
        };
        var bytes = CreateComposite(fixture);
        var exact = Expansion with { MaximumSegments = exactSegments };

        var geometry = OpenTypeGlyphGeometry.Read(bytes, MetricSingletonRootGlyph, UnitsPerEm, Limits, exact);
        var path = PathGeometry.CreateFromGeometry(geometry);
        await Assert.That(path.Figures.Count).IsEqualTo(clearsOutline ? 0 : visibleFigures);
        if (!clearsOutline)
        {
            await Assert.That(CubicPoints(path.Figures[0]).Count).IsEqualTo(singletonLeafQuadratics * pointsPerCubic);
            await Assert.That(CubicPoints(path.Figures[1]).Count).IsEqualTo(curveLeafQuadratics * pointsPerCubic);
        }

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, MetricSingletonRootGlyph, UnitsPerEm, Limits, exact with { MaximumSegments = exactSegments - 1 })).Throws<InvalidDataException>();
    }

    /// <summary>Checks raw placement and selected-origin correction before omission or zero-contour clearing.</summary>
    /// <param name="pointX">The singleton's design x coordinate.</param>
    /// <param name="minimum">The independently declared singleton minimum.</param>
    /// <param name="bearing">The independently declared singleton bearing.</param>
    /// <param name="placement">The offset reaching the inclusive signed-word boundary.</param>
    /// <param name="clearsOutline">Whether a zero-contour leaf clears the assembled outline.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-150, -151, 117, 32_649, false)]
    [Arguments(150, 150, -118, -32_650, true)]
    [Arguments(32_766, 0, 0, 1, true)]
    [Arguments(-32_767, -32_767, -32_767, -1, false)]
    public async Task MetricSingletonEnforcesSignedWordRange(int pointX, int minimum, int bearing, int placement, bool clearsOutline)
    {
        var fixture = MetricSingletonFixture(clearsOutline, new(pointX, 0, false)) with
        {
            LeafHeaderMinimumX = (short)minimum,
            Bearings = new Dictionary<int, short> { [1] = (short)bearing },
        };
        var glyph = clearsOutline ? MetricSingletonInnerGlyph : MetricSingletonRootGlyph;
        var bounds = MetricSingletonBounds with { MinimumX = short.MinValue, MaximumX = short.MaxValue };
        var glyphs = new Dictionary<int, CompositeGlyph>(fixture.Glyphs);
        var source = glyphs[glyph].Components[0];
        var sibling = glyphs[glyph].Components[1];
        glyphs[glyph] = new(bounds, [source with { FirstArgument = placement }, sibling]);
        var accepted = CreateComposite(fixture with { Glyphs = glyphs });
        glyphs[glyph] = new(bounds, [source with { FirstArgument = placement + Math.Sign(placement) }, sibling]);
        var rejected = CreateComposite(fixture with { Glyphs = glyphs });

        var geometry = OpenTypeGlyphGeometry.Read(accepted, MetricSingletonRootGlyph, UnitsPerEm, Limits, Expansion);
        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(clearsOutline ? 0 : 1);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(rejected, MetricSingletonRootGlyph, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects phantom points, an underdeclared absent singleton and unsupported component flags before clearing.</summary>
    /// <param name="kind">The unsupported replacement for the visible sibling.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("parent phantom")]
    [Arguments("child phantom")]
    [Arguments("underdeclared absent singleton")]
    [Arguments("transformed metric source")]
    [Arguments("conflicting offset flags")]
    public async Task MetricSingletonZeroContourRejectsUnsupportedComponents(string kind)
    {
        const int firstCurvePhantom = 3;
        var fixture = MetricSingletonFixture(clearsOutline: true, new(-0x96, -0x32, false));
        var glyphs = new Dictionary<int, CompositeGlyph>(fixture.Glyphs);
        var inner = glyphs[MetricSingletonInnerGlyph];
        var sibling = inner.Components[1];
        sibling = kind switch
        {
            "parent phantom" => sibling with { Flags = 1, FirstArgument = 1 },
            "child phantom" => sibling with { Flags = 1, SecondArgument = firstCurvePhantom },
            "underdeclared absent singleton" => sibling with { Glyph = 0 },
            "transformed metric source" => sibling with { Flags = 0x0203, Matrix = [0, 0x4000, -0x4000, 0] },
            _ => sibling with { Flags = 0x1803 },
        };
        glyphs[MetricSingletonInnerGlyph] = inner with { Components = [inner.Components[0], sibling] };
        var bytes = CreateComposite(fixture with { Glyphs = glyphs });

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, MetricSingletonRootGlyph, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects a malformed point index even when a present zero-contour component would clear the outline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetricSingletonZeroContourRejectsMalformedAttachment()
    {
        const int missingParentPoint = 5;
        var fixture = MetricSingletonFixture(clearsOutline: true, new(-0x96, -0x32, false));
        var glyphs = new Dictionary<int, CompositeGlyph>(fixture.Glyphs);
        var inner = glyphs[MetricSingletonInnerGlyph];
        var attachment = inner.Components[1] with { Flags = 1, FirstArgument = missingParentPoint };
        glyphs[MetricSingletonInnerGlyph] = inner with { Components = [inner.Components[0], attachment] };
        var bytes = CreateComposite(fixture with { Glyphs = glyphs });

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, MetricSingletonRootGlyph, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Creates an outline with a selected singleton and an ordinary quadratic.</summary>
    /// <param name="clearsOutline">Whether to wrap the two contours alongside a present zero-contour leaf.</param>
    /// <param name="point">The singleton design point.</param>
    /// <returns>The authored fixture.</returns>
    private static CompositeFixture MetricSingletonFixture(bool clearsOutline, FontPoint point)
    {
        CompositeGlyph visible = new(MetricSingletonBounds, [new(0x0203, 1, 0, 0, []), new(0x03, 0x02, 0, 0, [])]);
        Dictionary<int, CompositeGlyph> glyphs = new() { [MetricSingletonRootGlyph] = visible };
        if (clearsOutline)
        {
            glyphs[MetricSingletonRootGlyph] = new(MetricSingletonBounds, [new(0x0203, MetricSingletonInnerGlyph, 0, 0, []), new(0x03, MetricSingletonZeroGlyph, 0, 0, [])]);
            glyphs[MetricSingletonInnerGlyph] = visible;
        }

        return new(glyphs, LeafPoints: [point]) { LeafEnds = [0], EmptyGlyphHasHeader = clearsOutline };
    }

    /// <summary>Builds the existing metric boundary fixture with the last point authored as a separate singleton.</summary>
    /// <param name="overLimit">Whether the expanded root point count exceeds the metric boundary by one.</param>
    /// <returns>The authored fixture.</returns>
    private static CompositeFixture MetricSingletonPointLimitFixture(bool overLimit)
    {
        var fixture = MetricPointLimitFixture(overLimit, attach: true);
        var leafCount = fixture.LeafPoints!.Length;
        var singletonIndex = leafCount - 1;
        return fixture with { LeafEnds = [(ushort)(singletonIndex - 1), (ushort)singletonIndex] };
    }
}
