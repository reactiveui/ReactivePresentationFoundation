// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks the verified identity component subset and its independent expansion/domain limits.</summary>
public sealed partial class GlyphGeometryTests
{
    /// <summary>Gets generous independent flattened storage/work limits for small fixtures.</summary>
    private static OpenTypeGlyphOutline.ExpansionLimits Expansion => new(0x1000, 0x100, 0x1000, 0x100, 0x10);

    /// <summary>Checks real-point attachment before implied quadratic point insertion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AlignsOrdinaryCurvePointToPriorPolygonPoint()
    {
        CompositeGlyph root = new(new(0x32, -0x1F5, 0x28A, 0x258), [new(0x03, 1, 0, 0, []), new(1, 0x02, 1, 1, [])]);
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }));
        var path = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion));
        await Assert.That(path.Figures.Count).IsEqualTo(0x02);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(0x19, 0));
        await Assert.That(path.Figures[1].StartPoint).IsEqualTo(new(0xE0, 0x1F5));
        await Assert.That(CubicPoints(path.Figures[1]).Count).IsEqualTo(0x03);
    }

    /// <summary>Checks optional domain enforcement catches nested overflow even when the root returns in range.</summary>
    /// <param name="vertical">Whether the intermediate overflow is vertical rather than horizontal.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectsIntermediateOverflowBeforeParentRestoresRange(bool vertical)
    {
        const int offset = 0x7FBC;
        CompositeGlyph inner = new(new(0, 0, 0x7FFF, 0x7FFF), [new(0x03, 1, vertical ? 0 : offset, vertical ? offset : 0, [])]);
        CompositeGlyph root = new(new(0x32, 0, 0x1C2, 0x258), [new(0x03, 0x04, vertical ? 0 : -offset, vertical ? -offset : 0, [])]);
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root, [0x04] = inner }));
        var graph = OpenTypeGlyphGraph.Read(bytes, 0x03, Limits);
        var mathematical = OpenTypeGlyphOutline.Create(graph, Expansion);
        await Assert.That(mathematical.Contours[0].Start).IsEqualTo(new(0x32, 0));
        await Assert.That(() => OpenTypeGlyphOutline.CreateWithSignedWordRange(graph, Expansion)).Throws<NotSupportedException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Checks a large ordinary attachment translation cannot bypass intermediate-domain restrictions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsOutOfRangeAttachmentTranslationWithInRangeFinalPoints()
    {
        FontPoint[] points = [new(-0x7D00, 0, true), new(-0x7CFF, 0, true), new(-0x7D00, 0x64, true)];
        CompositeGlyph root = new(new(0x7D00, 0, 0x7E91, 0x1F5), [new(0x03, 0x02, 0x7CCE, 0, []), new(1, 1, 0, 0, [])]);
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: points));
        var graph = OpenTypeGlyphGraph.Read(bytes, 0x03, Limits);
        var mathematical = OpenTypeGlyphOutline.Create(graph, Expansion);
        await Assert.That(mathematical.Contours[1].Start.X).IsEqualTo(0x7D00);
        await Assert.That(() => OpenTypeGlyphOutline.CreateWithSignedWordRange(graph, Expansion)).Throws<NotSupportedException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Checks cumulative cached storage and actual commands rather than raw unique-point counts.</summary>
    /// <param name="budget">The independent resource dimension to reduce, or negative for the exact boundary.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    public async Task EnforcesIndependentCompositeExpansionBudgets(int budget)
    {
        var bounds = new CompositeBounds(0x32, 0, 0x1C3, 0x1F5);
        CompositeGlyph inner = new(bounds, [new(0x03, 0x02, 0, 0, []), new(0x03, 0x02, 0, 0, [])]);
        CompositeGlyph root = new(bounds, [new(0x03, 0x04, 0, 0, []), new(0x03, 0x04, 0, 0, [])]);
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root, [0x04] = inner }));
        var raw = new OpenTypeGlyphGraph.ReadLimits(0x03, 0x03, 0x04, 0, 0x02);
        var exact = new OpenTypeGlyphOutline.ExpansionLimits(0x15, 0x07, 0x04, 0x04, 0x02);
        var limits = budget switch
        {
            0 => exact with { MaximumStoredPoints = exact.MaximumStoredPoints - 1 },
            1 => exact with { MaximumStoredContours = exact.MaximumStoredContours - 1 },
            0x02 => exact with { MaximumSegments = exact.MaximumSegments - 1 },
            0x03 => exact with { MaximumComponentOperations = exact.MaximumComponentOperations - 1 },
            0x04 => exact with { MaximumDepth = exact.MaximumDepth - 1 },
            _ => exact,
        };
        if (budget >= 0)
        {
            await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, limits)).Throws<InvalidDataException>();
            return;
        }

        var path = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, limits));
        await Assert.That(path.Figures.Count).IsEqualTo(0x04);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw)).Throws<InvalidDataException>();
    }

    /// <summary>Checks unsupported native policies are rejected independently.</summary>
    /// <param name="kind">The unresolved component policy.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(5)]
    [Arguments(6)]
    [Arguments(7)]
    public async Task RejectsUnresolvedCompositePolicies(int kind)
    {
        var flags = kind switch { 1 => (ushort)0x0203, 0x02 => (ushort)0x1803, 0x03 or 0x06 or 0x07 => (ushort)1, _ => (ushort)0x03 };
        short[] matrix = kind == 0 ? [0x2000] : [];
        var leaf = kind == 0x04 ? (ushort)0x05 : (ushort)1;
        var parent = kind switch { 0x03 => 0x03, 0x06 => 0x07, _ => 0 };
        var child = kind == 0x07 ? 0x07 : 0;
        CompositeGlyph root = new(new(0x32, 0, 0x1C2, 0x258), [new(0x03, 1, 0, 0, []), new(flags, leaf, parent, child, matrix)]);
        FontPoint[]? points = kind == 0x05 ? [new(0x32, 0, true)] : null;
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: points));
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }
}
