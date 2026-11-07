// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.IO;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks the supported boundaries for the metric-inheriting composite outline.</summary>
public sealed partial class GlyphGeometryTests
{
    /// <summary>Checks corrected coordinates at the signed-word endpoints and one unit beyond each.</summary>
    /// <param name="bearing">The source glyph's independent left bearing.</param>
    /// <param name="offset">The source glyph's horizontal placement.</param>
    /// <param name="accepted">Whether all corrected points fit the supported range.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(short.MinValue, 0, true)]
    [Arguments(short.MinValue, -1, false)]
    [Arguments((short)(short.MaxValue - 400), 0, true)]
    [Arguments((short)(short.MaxValue - 400), 1, false)]
    public async Task InheritedMetricOriginChecksCorrectedSignedWordEndpoints(short bearing, int offset, bool accepted)
    {
        var fixture = MetricComposite([new(0x0203, 1, offset, 0, [])]) with { LeafBearing = bearing };
        var bytes = CreateComposite(fixture);
        if (!accepted)
        {
            await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
            return;
        }

        var geometry = OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion);
        var path = PathGeometry.CreateFromGeometry(geometry);
        await Assert.That(geometry.IsFrozen).IsTrue();
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(bearing + offset, 0));
        await Assert.That(LinePoints(path.Figures[0])[0].X).IsEqualTo(bearing + offset + 0x190);
    }

    /// <summary>Checks the last source controls signed-word validation for both components.</summary>
    /// <param name="bearing">The last metric source's left bearing.</param>
    /// <param name="offset">The last metric source's horizontal placement.</param>
    /// <param name="accepted">Whether all points fit after the selected correction.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(short.MinValue, 0, true)]
    [Arguments(short.MinValue, -1, false)]
    [Arguments((short)(short.MaxValue - 401), 0, true)]
    [Arguments((short)(short.MaxValue - 401), 1, false)]
    public async Task LastMetricSourceControlsCorrectedSignedWordEndpoints(short bearing, int offset, bool accepted)
    {
        CompositeComponent polygon = new(0x0203, 1, 0, 0, []);
        CompositeComponent curve = new(0x0203, 0x02, offset, 0, []);
        var bearings = new Dictionary<int, short> { [1] = short.MaxValue, [0x02] = bearing };
        var fixture = MetricComposite([polygon, curve]) with
        {
            Bearings = bearings,
        };
        var bytes = CreateComposite(fixture);
        if (!accepted)
        {
            await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
            return;
        }

        var geometry = OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion);
        var path = PathGeometry.CreateFromGeometry(geometry);
        await Assert.That(path.Figures.Count).IsEqualTo(0x02);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(bearing, 0));
        await Assert.That(path.Figures[1].StartPoint).IsEqualTo(new(bearing + offset, 0));

        var reversed = CreateComposite(MetricComposite([curve, polygon]) with { Bearings = bearings });
        await Assert.That(() => OpenTypeGlyphGeometry.Read(reversed, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects placement and graph policies outside direct simple XY components with identity metric sources.</summary>
    /// <param name="kind">The independently unsupported relationship.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("transformed source")]
    [Arguments("transformed first source")]
    [Arguments("transformed last source")]
    [Arguments("attached source")]
    [Arguments("attached last source")]
    [Arguments("attached sibling")]
    [Arguments("nested source")]
    [Arguments("nested flag")]
    [Arguments("nested sibling")]
    [Arguments("three direct components")]
    [Arguments("three metric sources")]
    public async Task InheritedMetricOriginRejectsUnsupportedComponentPolicies(string kind)
    {
        CompositeComponent source = new(0x0203, 1, -0x64, 0x14, []);
        CompositeComponent sibling = new(0x03, 0x02, 0x51, -0x03, []);
        var secondSource = sibling with { Flags = 0x0203 };
        CompositeComponent nested = new(0x03, 0x04, 0, 0, []);
        short[] rotation = [0, 0x4000, -0x4000, 0];
        CompositeComponent[] components = kind switch
        {
            "transformed source" => [source with { Matrix = rotation }, sibling],
            "transformed first source" => [source with { Matrix = rotation }, secondSource],
            "transformed last source" => [source, secondSource with { Matrix = rotation }],
            "attached source" => [sibling, source with { Flags = 0x0201, FirstArgument = 0, SecondArgument = 0 }],
            "attached last source" => [source, secondSource with { Flags = 0x0201, FirstArgument = 0, SecondArgument = 0 }],
            "attached sibling" => [source, sibling with { Flags = 1, FirstArgument = 0, SecondArgument = 0 }],
            "nested source" => [nested with { Flags = 0x0203 }, sibling],
            "nested flag" => [nested, sibling],
            "nested sibling" => [source, nested],
            "three metric sources" => [source, secondSource, source],
            _ => [source, sibling, sibling],
        };
        var inner = kind == "nested flag" ? source : source with { Flags = 0x03 };
        var bytes = CreateComposite(MetricComposite(components, inner));

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects an absent or present zero-contour glyph regardless of whether it carries the metric flag.</summary>
    /// <param name="present">Whether the empty glyph has a zero-contour header.</param>
    /// <param name="metricSources">The component bits that carry the metric flag.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 1)]
    [Arguments(false, 2)]
    [Arguments(false, 3)]
    [Arguments(true, 1)]
    [Arguments(true, 2)]
    [Arguments(true, 3)]
    public async Task InheritedMetricOriginRejectsEmptyComponents(bool present, int metricSources)
    {
        CompositeComponent polygon = new((metricSources & 1) != 0 ? (ushort)0x0203 : (ushort)0x03, 1, 0, 0, []);
        CompositeComponent empty = new((metricSources & 0x02) != 0 ? (ushort)0x0203 : (ushort)0x03, 0x05, 0, 0, []);
        var bytes = CreateComposite(MetricComposite([polygon, empty]) with { EmptyGlyphHasHeader = present });

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects a singleton contour even when its glyph contains another visible contour.</summary>
    /// <param name="visible">Whether the glyph containing the singleton also has a visible contour.</param>
    /// <param name="metricSources">The component bits that carry the metric flag.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 1)]
    [Arguments(false, 2)]
    [Arguments(false, 3)]
    [Arguments(true, 1)]
    [Arguments(true, 2)]
    [Arguments(true, 3)]
    public async Task InheritedMetricOriginRejectsSingletonComponents(bool visible, int metricSources)
    {
        CompositeComponent polygon = new((metricSources & 1) != 0 ? (ushort)0x0203 : (ushort)0x03, 1, 0, 0, []);
        CompositeComponent curve = new((metricSources & 0x02) != 0 ? (ushort)0x0203 : (ushort)0x03, 0x02, 0, 0, []);
        FontPoint point = new(0x32, 0, true);
        var fixture = MetricComposite([polygon, curve]) with
        {
            LeafPoints = visible ? [point, new(0x64, 0, true), new(0x96, 0, true), new(0x64, 0xC8, true)] : [point],
            LeafEnds = visible ? [0, 0x03] : [0],
        };

        await Assert.That(() => OpenTypeGlyphGeometry.Read(CreateComposite(fixture), 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Checks the profile declarations at their verified bounds and immediately outside them.</summary>
    /// <param name="word">The byte offset of the tested maxp word.</param>
    /// <param name="accepted">The known in-range declaration.</param>
    /// <param name="rejected">The immediately adjacent unsupported declaration.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(6, 3, 2)]
    [Arguments(8, 1, 0)]
    [Arguments(10, 6, 5)]
    [Arguments(12, 2, 1)]
    [Arguments(30, 1, 0)]
    [Arguments(6, 65_526, 65_527)]
    [Arguments(10, 65_526, 65_527)]
    [Arguments(28, 65_531, 65_532)]
    public async Task InheritedMetricOriginEnforcesDeclaredProfile(int word, int accepted, int rejected)
    {
        foreach (var siblingFlags in new ushort[] { 0x03, 0x0203 })
        {
            var fixture = MetricComposite([new(0x0203, 1, -0x64, 0x14, []), new(siblingFlags, 0x02, 0x51, -0x03, [])]);
            var acceptedBytes = CreateComposite(fixture with { MaxpOverride = (word, accepted) });
            var rejectedBytes = CreateComposite(fixture with { MaxpOverride = (word, rejected) });

            var geometry = OpenTypeGlyphGeometry.Read(acceptedBytes, 0x03, UnitsPerEm, Limits, Expansion);
            await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(0x02);
            await Assert.That(() => OpenTypeGlyphGeometry.Read(rejectedBytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
        }
    }

    /// <summary>Charges decoding, placement and expansion when resolving the metric source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InheritedMetricOriginPreservesIndependentResourceBudgets()
    {
        var bytes = CreateComposite(MetricComposite([new(0x0203, 1, -0x64, 0x14, []), new(0x03, 0x02, 0x51, -0x03, [])]));
        var raw = new OpenTypeGlyphGraph.ReadLimits(0x03, 0x06, 0x02, 0, 1);
        var expanded = new OpenTypeGlyphOutline.ExpansionLimits(0x0C, 0x04, 0x03, 0x02, 1);

        var geometry = OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded);
        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(0x02);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw with { MaximumPoints = 0x05 }, expanded)).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw with { MaximumComponents = 1 }, expanded)).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded with { MaximumStoredPoints = 0x0B })).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded with { MaximumStoredContours = 0x03 })).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded with { MaximumComponentOperations = 1 })).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded with { MaximumSegments = 0x02 })).Throws<InvalidDataException>();
    }

    /// <summary>Charges composite instructions against the raw graph budget without applying them to the outline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LastMetricSourcePreservesInstructionBudget()
    {
        const int rootId = 0x03;
        var fixture = MetricComposite([new(0x0203, 1, 0, 0, []), new(0x0203, 0x02, 0, 0, [])]);
        var root = fixture.Glyphs[rootId];
        var instructed = fixture with { Glyphs = new Dictionary<int, CompositeGlyph> { [rootId] = root with { Instructions = [0x18] } } };
        var bytes = CreateComposite(instructed);
        var uninstructed = OpenTypeGlyphGeometry.Read(CreateComposite(fixture), rootId, UnitsPerEm, Limits, Expansion);
        var geometry = OpenTypeGlyphGeometry.Read(bytes, rootId, UnitsPerEm, Limits with { MaximumInstructionBytes = 1 }, Expansion);
        await Assert.That(geometry.ToString(CultureInfo.InvariantCulture)).IsEqualTo(uninstructed.ToString(CultureInfo.InvariantCulture));
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, rootId, UnitsPerEm, Limits with { MaximumInstructionBytes = 0 }, Expansion)).Throws<InvalidDataException>();
    }

    /// <summary>Creates a fixture with an independent root header and optional nested child.</summary>
    /// <param name="components">The ordered direct components.</param>
    /// <param name="nestedChild">The component inside the optional nested glyph.</param>
    /// <returns>The fixture settings.</returns>
    private static CompositeFixture MetricComposite(CompositeComponent[] components, CompositeComponent? nestedChild = null)
    {
        CompositeBounds bounds = new(-0x4B0, -0x3E8, 0x3E8, 0x3E8);
        var glyphs = new Dictionary<int, CompositeGlyph> { [0x03] = new(bounds, components) };
        if (nestedChild is not null)
        {
            glyphs.Add(0x04, new(bounds, [nestedChild]));
        }

        return new(glyphs);
    }
}
