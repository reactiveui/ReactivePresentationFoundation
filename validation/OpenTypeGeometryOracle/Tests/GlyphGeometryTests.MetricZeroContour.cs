// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks validation before a present zero-contour leaf clears a metric composite.</summary>
public sealed partial class GlyphGeometryTests
{
    /// <summary>The largest x coordinate of the independently authored polygon.</summary>
    private const int MetricZeroPolygonMaximumX = 450;

    /// <summary>Uses the selected zero-contour header and its trailing bearing for signed-word range validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetricZeroContourUsesSelectedLeafOriginBeforeClearing()
    {
        const int zeroGlyph = 5;
        const short minimum = -1_000;
        const short bearing = short.MaxValue - MetricZeroPolygonMaximumX + minimum;
        var fixture = MetricComposite([new(0x0203, 1, 0, 0, []), new(0x0203, zeroGlyph, 0, 0, [])]) with
        {
            EmptyGlyphHasHeader = true,
            EmptyGlyphHeaderMinimumX = minimum,
            LongHorizontalMetricCount = 1,
        };
        var accepted = CreateComposite(fixture with { Bearings = new Dictionary<int, short> { [zeroGlyph] = bearing } });
        var rejected = CreateComposite(fixture with { Bearings = new Dictionary<int, short> { [zeroGlyph] = bearing + 1 } });

        await AssertClearedMetricGeometry(accepted);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(rejected, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Uses the root's own origin when its only metric flag is below an unflagged edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetricZeroContourUsesRootOriginForHiddenFlagsBeforeClearing()
    {
        const int root = 3;
        var fixture = MetricComposite([new(0x03, 0x04, 0, 0, [])], [new(0x03, 1, 0, 0, []), new(0x0203, 0x05, 0, 0, [])]) with { EmptyGlyphHasHeader = true };
        var bearing = (short)(short.MaxValue - MetricZeroPolygonMaximumX + fixture.Glyphs[root].Bounds.MinimumX);
        var accepted = CreateComposite(fixture with { Bearings = new Dictionary<int, short> { [root] = bearing } });
        var rejected = CreateComposite(fixture with { Bearings = new Dictionary<int, short> { [root] = (short)(bearing + 1) } });

        await AssertClearedMetricGeometry(accepted);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(rejected, root, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Checks that clearing precedes float conversion of valid design-space coordinates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetricZeroContourClearsBeforeScalingWouldOverflow()
    {
        const int polygonOffset = 2_000;
        CompositeComponent polygon = new(0x0203, 1, polygonOffset, 0, []);
        CompositeComponent zero = new(0x03, 0x05, 0, 0, []);
        var visible = CreateComposite(MetricComposite([polygon]));
        var cleared = CreateComposite(MetricComposite([polygon, zero]) with { EmptyGlyphHasHeader = true });

        await Assert.That(() => OpenTypeGlyphGeometry.Read(visible, 0x03, float.MaxValue, Limits, Expansion)).Throws<InvalidDataException>();
        var geometry = OpenTypeGlyphGeometry.Read(cleared, 0x03, float.MaxValue, Limits, Expansion);
        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(0);
    }

    /// <summary>Validates placement, real-point availability, identity and component count before clearing.</summary>
    /// <param name="kind">The unsupported component arrangement.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("zero child point")]
    [Arguments("zero parent point")]
    [Arguments("transformed zero source")]
    [Arguments("placement overflow")]
    [Arguments("three components")]
    [Arguments("four composite levels")]
    public async Task MetricZeroContourDoesNotHideUnsupportedComponentGraph(string kind)
    {
        CompositeComponent polygon = new(0x0203, 1, 0, 0, []);
        CompositeComponent zero = new(0x0203, 0x05, 0, 0, []);
        CompositeComponent[] components = kind switch
        {
            "zero child point" => [polygon, zero with { Flags = 0x0201, FirstArgument = 1 }],
            "zero parent point" => [zero, polygon with { Flags = 0x0201 }],
            "transformed zero source" => [polygon, zero with { Matrix = [0, 0x4000, -0x4000, 0] }],
            "placement overflow" => [zero, polygon with { FirstArgument = short.MaxValue }],
            "three components" => [zero, polygon, polygon],
            _ => [new(0x03, 0x04, 0, 0, [])],
        };
        var fixture = MetricComposite(components) with { EmptyGlyphHasHeader = true };
        if (kind == "four composite levels")
        {
            var bounds = fixture.Glyphs[0x03].Bounds;
            fixture = fixture with
            {
                Glyphs = new Dictionary<int, CompositeGlyph>(fixture.Glyphs)
                {
                    [0x04] = new(bounds, [new(0x03, 0x06, 0, 0, [])]),
                    [0x06] = new(bounds, [new(0x03, 0x02, 0, 0, [])]),
                    [0x02] = new(bounds, [polygon, zero]),
                },
            };
        }

        var bytes = CreateComposite(fixture);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Clears a two-child composite when the absent sibling supplies the metric origin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetricZeroContourClearsWithAbsentMetricSource()
    {
        CompositeComponent zero = new(0x03, 0x05, 0, 0, []);
        CompositeComponent absent = new(0x0203, 0, 0, 0, []);
        var fixture = MetricComposite([zero, absent]) with { EmptyGlyphHasHeader = true, CountAbsentComponentsInProfile = true };
        var geometry = OpenTypeGlyphGeometry.Read(CreateComposite(fixture), 0x03, UnitsPerEm, Limits, Expansion);

        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(0);
    }

    /// <summary>Requires the supported maximum profile even though the final path is empty.</summary>
    /// <param name="word">The byte offset of the tested maxp word.</param>
    /// <param name="accepted">The supported declaration.</param>
    /// <param name="rejected">The immediately adjacent unsupported declaration.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(6, 3, 2)]
    [Arguments(8, 1, 0)]
    [Arguments(10, 3, 2)]
    [Arguments(12, 1, 0)]
    [Arguments(28, 65_531, 65_532)]
    [Arguments(30, 1, 0)]
    public async Task MetricZeroContourDoesNotBypassDeclaredProfile(int word, int accepted, int rejected)
    {
        var fixture = MetricZeroDirectFixture(reverse: false, metricFlags: 3, instructions: false);
        await AssertClearedMetricGeometry(CreateComposite(fixture with { MaxpOverride = (word, accepted) }));

        var bytes = CreateComposite(fixture with { MaxpOverride = (word, rejected) });
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Charges instructions, component operations and real-point assembly even when clearing the path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetricZeroContourDoesNotBypassResourceLimits()
    {
        var fixture = MetricZeroDirectFixture(reverse: true, metricFlags: 1, instructions: true);
        var bytes = CreateComposite(fixture);
        var raw = new OpenTypeGlyphGraph.ReadLimits(0x03, 0x03, 0x02, 1, 1);
        var expanded = new OpenTypeGlyphOutline.ExpansionLimits(0x06, 0x02, 0x02, 0x02, 1);

        var geometry = OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded);
        await Assert.That(geometry.IsFrozen).IsTrue();
        await Assert.That(geometry.Bounds.IsEmpty).IsTrue();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw with { MaximumInstructionBytes = 0 }, expanded)).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw with { MaximumComponents = 1 }, expanded)).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded with { MaximumComponentOperations = 1 })).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded with { MaximumStoredPoints = expanded.MaximumStoredPoints - 1 })).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded with { MaximumSegments = 1 })).Throws<InvalidDataException>();
    }

    /// <summary>Checks the frozen empty geometry for the validated composite.</summary>
    /// <param name="bytes">The complete TrueType font.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertClearedMetricGeometry(byte[] bytes)
    {
        var geometry = OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion);
        await Assert.That(geometry.IsFrozen).IsTrue();
        await Assert.That(geometry.Bounds.IsEmpty).IsTrue();
        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(0);
    }
}
