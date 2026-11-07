// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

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

    /// <summary>Rejects origin-source policies beyond a single identity-transformed direct component.</summary>
    /// <param name="kind">The independently unsupported relationship.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("multiple flags")]
    [Arguments("transformed source")]
    [Arguments("attached source")]
    [Arguments("attached sibling")]
    [Arguments("nested source")]
    [Arguments("nested flag")]
    [Arguments("nested sibling")]
    [Arguments("three direct components")]
    public async Task InheritedMetricOriginRejectsUnsupportedComponentPolicies(string kind)
    {
        CompositeComponent source = new(0x0203, 1, -0x64, 0x14, []);
        CompositeComponent sibling = new(0x03, 0x02, 0x51, -0x03, []);
        CompositeComponent nested = new(0x03, 0x04, 0, 0, []);
        CompositeComponent[] components = kind switch
        {
            "multiple flags" => [source, sibling with { Flags = 0x0203 }],
            "transformed source" => [source with { Matrix = [0, 0x4000, -0x4000, 0] }, sibling],
            "attached source" => [sibling, source with { Flags = 0x0201, FirstArgument = 0, SecondArgument = 0 }],
            "attached sibling" => [source, sibling with { Flags = 1, FirstArgument = 0, SecondArgument = 0 }],
            "nested source" => [nested with { Flags = 0x0203 }, sibling],
            "nested flag" => [nested, sibling],
            "nested sibling" => [source, nested],
            _ => [source, sibling, sibling],
        };
        var inner = kind == "nested flag" ? source : source with { Flags = 0x03 };
        var bytes = CreateComposite(MetricComposite(components, inner));

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects an absent or present zero-contour glyph regardless of whether it carries the metric flag.</summary>
    /// <param name="present">Whether the empty glyph has a zero-contour header.</param>
    /// <param name="flagged">Whether the empty glyph is the metric source.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task InheritedMetricOriginRejectsEmptyComponents(bool present, bool flagged)
    {
        CompositeComponent polygon = new(flagged ? (ushort)0x03 : (ushort)0x0203, 1, 0, 0, []);
        CompositeComponent empty = new(flagged ? (ushort)0x0203 : (ushort)0x03, 0x05, 0, 0, []);
        var bytes = CreateComposite(MetricComposite([polygon, empty]) with { EmptyGlyphHasHeader = present });

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects a singleton contour even when its glyph contains another visible contour.</summary>
    /// <param name="visible">Whether the glyph containing the singleton also has a visible contour.</param>
    /// <param name="flagged">Whether the glyph containing the singleton is the metric source.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task InheritedMetricOriginRejectsSingletonComponents(bool visible, bool flagged)
    {
        CompositeComponent polygon = new(flagged ? (ushort)0x0203 : (ushort)0x03, 1, 0, 0, []);
        CompositeComponent curve = new(flagged ? (ushort)0x03 : (ushort)0x0203, 0x02, 0, 0, []);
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
        var fixture = MetricComposite([new(0x0203, 1, -0x64, 0x14, []), new(0x03, 0x02, 0x51, -0x03, [])]);
        var acceptedBytes = CreateComposite(fixture with { MaxpOverride = (word, accepted) });
        var rejectedBytes = CreateComposite(fixture with { MaxpOverride = (word, rejected) });

        var geometry = OpenTypeGlyphGeometry.Read(acceptedBytes, 0x03, UnitsPerEm, Limits, Expansion);
        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(0x02);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(rejectedBytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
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
