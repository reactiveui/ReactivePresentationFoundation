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
    /// <summary>Checks that nested real points align before the selected metric origin is applied.</summary>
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
    public async Task AlignsNestedMetricAttachments(int rootFlags, bool innerSelectsMetrics, bool deepSelectsAttached, bool rotateSibling, bool wordIndices, int origin)
    {
        var (attached, control) = MetricAttachmentFixtures(rootFlags, innerSelectsMetrics, deepSelectsAttached, rotateSibling, wordIndices, origin);
        var geometry = OpenTypeGlyphGeometry.Read(CreateComposite(attached), 0x03, UnitsPerEm, Limits, Expansion);
        var expected = OpenTypeGlyphGeometry.Read(CreateComposite(control), 0x03, UnitsPerEm, Limits, Expansion);
        await Assert.That(geometry.IsFrozen).IsTrue();
        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(MetricAttachmentFigureCount);
        await Assert.That(geometry.ToString(CultureInfo.InvariantCulture)).IsEqualTo(expected.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Uses both real-point arguments as unsigned indices at the ends of their byte and word ranges.</summary>
    /// <param name="pointCount">The real points in each instance of the polygon.</param>
    /// <param name="flags">The encoded argument layout with the metric flag.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(256, (ushort)0x0200)]
    [Arguments(257, (ushort)0x0201)]
    public async Task InheritedMetricOriginUsesUnsignedAttachmentIndices(int pointCount, ushort flags)
    {
        const int bearing = 120;
        const int minimum = 50;
        const int maximum = 450;
        const int componentCount = 2;
        const int previousPoint = 2;
        var points = new FontPoint[pointCount];
        Array.Fill(points, new(minimum, 0, true));
        points[^1] = new(maximum, 0, true);
        var fixture = MetricComposite([new(0x0203, 1, 0, 0, []), new(flags, 1, pointCount - 1, pointCount - previousPoint, [])]) with
        {
            LeafPoints = points,
            LeafBearing = bearing,
        };
        var bytes = CreateComposite(fixture);
        var geometry = OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits with { MaximumPoints = pointCount }, Expansion);
        var path = PathGeometry.CreateFromGeometry(geometry);

        await Assert.That(path.Figures.Count).IsEqualTo(componentCount);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(bearing, 0));
        await Assert.That(path.Figures[1].StartPoint).IsEqualTo(new(bearing + maximum - minimum, 0));
    }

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

    /// <summary>Rejects unsupported placement or component counts anywhere in a graph that contains a metric flag.</summary>
    /// <param name="kind">The independently unsupported relationship.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("transformed source")]
    [Arguments("transformed first source")]
    [Arguments("transformed last source")]
    [Arguments("transformed attached source")]
    [Arguments("transformed unselected nested flag")]
    [Arguments("three inner components")]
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
            "transformed attached source" => [source, secondSource with { Flags = 0x0201, FirstArgument = 0, SecondArgument = 0, Matrix = rotation }],
            "transformed unselected nested flag" or "three inner components" => [source, nested],
            "three metric sources" => [source, secondSource, source],
            _ => [source, sibling, sibling],
        };
        CompositeComponent[] inner = kind switch
        {
            "transformed unselected nested flag" => [source with { Matrix = rotation }],
            "three inner components" => [sibling, sibling, sibling],
            _ => [],
        };
        var bytes = CreateComposite(MetricComposite(components, inner));

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects every attachment outside the previously placed parent and real child points.</summary>
    /// <param name="parent">The parent point index.</param>
    /// <param name="child">The child point index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(3, 0)]
    [Arguments(6, 0)]
    [Arguments(0, 3)]
    [Arguments(65_535, 0)]
    [Arguments(0, 65_535)]
    public async Task InheritedMetricOriginRejectsNonordinaryAttachments(int parent, int child)
    {
        CompositeComponent source = new(0x0203, 1, -0x64, 0x14, []);
        CompositeComponent attached = new(0x0201, 0x02, parent, child, []);
        var bytes = CreateComposite(MetricComposite([source, attached]));

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects a first component that asks for a point before any components have been placed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InheritedMetricOriginRejectsFirstComponentAttachment()
    {
        var bytes = CreateComposite(MetricComposite([new(0x0201, 1, 0, 0, []), new(0x03, 0x02, 0, 0, [])]));

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<InvalidDataException>();
    }

    /// <summary>Rejects a fourth composite level even when no direct root edge selects metrics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedMetricFlagLimitsWholeGraphDepth()
    {
        CompositeComponent nested = new(0x03, 0x04, 0, 0, []);
        var fixture = MetricComposite([nested], [nested with { Glyph = 0x06 }]);
        var bounds = fixture.Glyphs[0x03].Bounds;
        var glyphs = new Dictionary<int, CompositeGlyph>(fixture.Glyphs)
        {
            [0x06] = new(bounds, [nested with { Glyph = 0x05 }]),
            [0x05] = new(bounds, [new(0x0203, 1, 0, 0, [])]),
        };
        var bytes = CreateComposite(fixture with { Glyphs = glyphs });

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects an absent leaf and omits singleton contours when the only metric flag is nested.</summary>
    /// <param name="kind">The unselected leaf form.</param>
    /// <param name="visibleFigures">The retained figure count, or null for an absent leaf.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("absent", null)]
    [Arguments("singleton", 1)]
    [Arguments("singleton and visible", 2)]
    public async Task NestedMetricFlagDistinguishesAbsentAndSingletonLeaves(string kind, int? visibleFigures)
    {
        CompositeComponent nested = new(0x03, 0x04, 0, 0, []);
        CompositeComponent source = new(0x0203, 0x02, 0, 0, []);
        var singleton = kind is "singleton" or "singleton and visible";
        var fixture = MetricComposite([nested, new(0x03, singleton ? (ushort)1 : (ushort)0x05, 0, 0, [])], [source]);
        FontPoint point = new(0x32, 0, true);
        fixture = fixture with
        {
            LeafPoints = kind switch
            {
                "singleton" => [point],
                "singleton and visible" => [point, new(0x64, 0, true), new(0x96, 0, true), new(0x64, 0xC8, true)],
                _ => null,
            },
            LeafEnds = kind switch { "singleton" => [0], "singleton and visible" => [0, 0x03], _ => null },
        };
        var bytes = CreateComposite(fixture);

        if (visibleFigures is not { } expected)
        {
            await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
            return;
        }

        var geometry = OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion);
        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(expected);
    }

    /// <summary>Checks that a nested flag gates the declared profile even when the root uses its own metrics.</summary>
    /// <param name="word">The byte offset of the tested maxp word.</param>
    /// <param name="accepted">The smallest declaration covering the graph.</param>
    /// <param name="rejected">The immediately smaller declaration.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(10, 12, 11)]
    [Arguments(12, 4, 3)]
    [Arguments(30, 2, 1)]
    public async Task NestedMetricFlagEnforcesDeclaredProfile(int word, int accepted, int rejected)
    {
        CompositeComponent nested = new(0x03, 0x04, 0, 0, []);
        var fixture = MetricComposite([nested, nested], [new(0x0203, 1, 0, 0, []), new(1, 0x02, 1, 0x02, [])]);
        var acceptedBytes = CreateComposite(fixture with { MaxpOverride = (word, accepted) });
        var rejectedBytes = CreateComposite(fixture with { MaxpOverride = (word, rejected) });

        var geometry = OpenTypeGlyphGeometry.Read(acceptedBytes, 0x03, UnitsPerEm, Limits, Expansion);
        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(0x04);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(rejectedBytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Accepts a declared component count below the actual count when only the nested glyph selects metrics.</summary>
    /// <param name="declaredComponents">The low maxp component element declaration.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    public async Task NestedMetricFlagAcceptsLowComponentElementDeclaration(int declaredComponents)
    {
        const int maxComponentElementsOffset = 28;
        CompositeComponent nested = new(0x03, 0x04, 0, 0, []);
        var fixture = MetricComposite([nested, nested], [new(0x0203, 1, 0, 0, []), new(0x03, 0x02, 0, 0, [])]);
        var baseline = OpenTypeGlyphGeometry.Read(CreateComposite(fixture), 0x03, UnitsPerEm, Limits, Expansion);
        var bytes = CreateComposite(fixture with { MaxpOverride = (maxComponentElementsOffset, declaredComponents) });

        var geometry = OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion);
        await Assert.That(geometry.ToString(CultureInfo.InvariantCulture)).IsEqualTo(baseline.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Charges a shared metric source once when decoding and accounts for both placements during expansion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedMetricSourcePreservesSharedGraphBudgets()
    {
        CompositeComponent nested = new(0x03, 0x04, 0, 0, []);
        var fixture = MetricComposite(
            [nested with { Flags = 0x0203 }, nested with { Flags = 1, FirstArgument = 0x04, SecondArgument = 0x02 }],
            [new(0x0203, 1, 0, 0, []), new(0x0201, 0x02, 1, 0x02, [])]);
        var bytes = CreateComposite(fixture);
        var raw = new OpenTypeGlyphGraph.ReadLimits(0x04, 0x06, 0x04, 0, 0x02);

        // The leaves and shared child each store six points and two contours. The root stores both child placements.
        var expanded = new OpenTypeGlyphOutline.ExpansionLimits(0x18, 0x08, 0x06, 0x04, 0x02);

        var geometry = OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded);
        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(0x04);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw with { MaximumPoints = 0x05 }, expanded)).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw with { MaximumComponents = 0x03 }, expanded)).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded with { MaximumStoredPoints = 0x17 })).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded with { MaximumStoredContours = 0x07 })).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded with { MaximumComponentOperations = 0x03 })).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded with { MaximumSegments = 0x05 })).Throws<InvalidDataException>();
    }

    /// <summary>Applies the point limit to expanded placements, including an attached metric source and an unselected curve.</summary>
    /// <param name="attach">Whether the second polygon is attached by an unsigned word index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedMetricSourceEnforcesExpandedPointLimit(bool attach)
    {
        var raw = Limits with { MaximumPoints = 0x8000 };
        var expanded = Expansion with { MaximumStoredPoints = 0x20000, MaximumSegments = 0x8000 };
        var accepted = CreateComposite(MetricPointLimitFixture(overLimit: false, attach));
        var rejected = CreateComposite(MetricPointLimitFixture(overLimit: true, attach));

        var geometry = OpenTypeGlyphGeometry.Read(accepted, 0x03, UnitsPerEm, raw, expanded);
        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(0x02);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(rejected, 0x03, UnitsPerEm, raw, expanded)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects an absent glyph regardless of whether it carries the metric flag.</summary>
    /// <param name="metricSources">The component bits that carry the metric flag.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public async Task InheritedMetricOriginRejectsAbsentComponents(int metricSources)
    {
        CompositeComponent polygon = new((metricSources & 1) != 0 ? (ushort)0x0203 : (ushort)0x03, 1, 0, 0, []);
        CompositeComponent empty = new((metricSources & 0x02) != 0 ? (ushort)0x0203 : (ushort)0x03, 0x05, 0, 0, []);
        var bytes = CreateComposite(MetricComposite([polygon, empty]));

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Omits the singleton contour while retaining other contours from its glyph.</summary>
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
    public async Task InheritedMetricOriginOmitsSingletonContours(bool visible, int metricSources)
    {
        CompositeComponent polygon = new((metricSources & 1) != 0 ? (ushort)0x0203 : (ushort)0x03, 1, 0, 0, []);
        CompositeComponent curve = new((metricSources & 0x02) != 0 ? (ushort)0x0203 : (ushort)0x03, 0x02, 0, 0, []);
        FontPoint point = new(0x32, 0, true);
        var fixture = MetricComposite([polygon, curve]) with
        {
            LeafPoints = visible ? [point, new(0x64, 0, true), new(0x96, 0, true), new(0x64, 0xC8, true)] : [point],
            LeafEnds = visible ? [0, 0x03] : [0],
        };

        var geometry = OpenTypeGlyphGeometry.Read(CreateComposite(fixture), 0x03, UnitsPerEm, Limits, Expansion);
        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(visible ? 0x02 : 1);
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
    /// <param name="nestedChildren">The components inside the optional nested glyph.</param>
    /// <returns>The fixture settings.</returns>
    private static CompositeFixture MetricComposite(CompositeComponent[] components, CompositeComponent[]? nestedChildren = null)
    {
        CompositeBounds bounds = new(-0x4B0, -0x3E8, 0x3E8, 0x3E8);
        var glyphs = new Dictionary<int, CompositeGlyph> { [0x03] = new(bounds, components) };
        if (nestedChildren is { Length: > 0 })
        {
            glyphs.Add(0x04, new(bounds, nestedChildren));
        }

        return new(glyphs);
    }
}
