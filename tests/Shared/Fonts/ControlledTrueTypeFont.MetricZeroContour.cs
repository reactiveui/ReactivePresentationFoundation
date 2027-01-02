// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Builds native-observed controls for metric inheritance with present zero-contour leaves.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>The independent advance of the composite root.</summary>
    internal const int MetricZeroRootAdvance = 777;

    /// <summary>The independent left bearing of the composite root.</summary>
    internal const int MetricZeroRootBearing = 39;

    /// <summary>The independently declared root width.</summary>
    internal const int MetricZeroRootWidth = 2_700;

    /// <summary>The fixture composite requested for rendering.</summary>
    private const ushort MetricZeroRootGlyph = 3;

    /// <summary>The zero-contour or visible control glyph's parent.</summary>
    private const ushort MetricZeroInnerGlyph = 4;

    /// <summary>The ordinary quadratic control glyph.</summary>
    private const ushort MetricZeroCurveGlyph = 2;

    /// <summary>The present zero-contour glyph.</summary>
    private const ushort MetricZeroEmptyGlyph = 5;

    /// <summary>The bounds independently stored in the composite headers.</summary>
    private static readonly CompositeBounds MetricZeroBounds = new(-200, -200, 2_500, 1_200);

    /// <summary>The ordinary polygon used in the native controls.</summary>
    private static readonly CompositeComponent MetricZeroPolygon = new(3, 1, -20, 30, []);

    /// <summary>The present zero-contour leaf, placed by signed byte offsets.</summary>
    private static readonly CompositeComponent MetricZeroLeaf = new(2, MetricZeroEmptyGlyph, -11, 17, []);

    /// <summary>The XY placement of the inner composite.</summary>
    private static readonly CompositeComponent MetricZeroInner = new(3, MetricZeroInnerGlyph, 50, 20, []);

    /// <summary>Creates two direct components with independently chosen metric sources.</summary>
    /// <param name="reverse">Whether the zero-contour component precedes the polygon.</param>
    /// <param name="metricFlags">A mask selecting component slots that inherit metrics.</param>
    /// <param name="instructions">Whether to include a benign SVTCA instruction.</param>
    /// <param name="visibleControl">Whether to use a visible curve in place of the zero-contour glyph.</param>
    /// <returns>The complete font controls.</returns>
    internal static CompositeFixture MetricZeroDirectFixture(bool reverse, int metricFlags, bool instructions, bool visibleControl = false)
    {
        var second = visibleControl ? MetricZeroLeaf with { Glyph = MetricZeroCurveGlyph } : MetricZeroLeaf;
        CompositeComponent[] components = reverse ? [second, MetricZeroPolygon] : [MetricZeroPolygon, second];
        return MetricZeroFixture(new() { [MetricZeroRootGlyph] = MetricZeroGlyph(components, metricFlags) }, instructions);
    }

    /// <summary>Creates a metric composite in which a nested zero-contour branch supplies one attachment point.</summary>
    /// <param name="innerIsChild">Whether the branch supplies the child point instead of the parent point.</param>
    /// <param name="wordIndices">Whether attachment arguments use words.</param>
    /// <param name="rootFlags">The root component slots that inherit metrics.</param>
    /// <param name="innerFlags">The inner component slots that inherit metrics.</param>
    /// <returns>The complete font controls.</returns>
    internal static CompositeFixture MetricZeroAttachmentFixture(bool innerIsChild, bool wordIndices, int rootFlags, int innerFlags)
    {
        const int parentPoint = 1;
        const int childPoint = 2;
        var parent = innerIsChild ? MetricZeroPolygon : MetricZeroInner;
        CompositeComponent attached = new(wordIndices ? (ushort)1 : (ushort)0, innerIsChild ? MetricZeroInnerGlyph : MetricZeroCurveGlyph, parentPoint, childPoint, []);
        return MetricZeroFixture(new()
        {
            [MetricZeroRootGlyph] = MetricZeroGlyph([parent, attached], rootFlags),
            [MetricZeroInnerGlyph] = MetricZeroGlyph([MetricZeroPolygon, MetricZeroLeaf], innerFlags),
        });
    }

    /// <summary>Creates a graph whose only metric flag is below an unflagged root edge.</summary>
    /// <param name="flagOnZeroBranch">Whether the metric flag is in the zero-contour branch.</param>
    /// <param name="reverse">Whether the visible branch precedes the zero-contour branch.</param>
    /// <returns>The complete font controls.</returns>
    internal static CompositeFixture MetricZeroHiddenFlagFixture(bool flagOnZeroBranch, bool reverse)
    {
        const ushort visibleGlyph = 6;
        const int useSecondComponentMetrics = 2;
        const int curveOffset = 2_000;
        CompositeComponent visible = new(0x03, visibleGlyph, 0x0A, 0x1E, []);
        CompositeComponent curve = new(0x03, MetricZeroCurveGlyph, curveOffset, 0x0A, []);
        return MetricZeroFixture(new()
        {
            [MetricZeroRootGlyph] = MetricZeroGlyph(reverse ? [visible, MetricZeroInner] : [MetricZeroInner, visible], 0),
            [MetricZeroInnerGlyph] = MetricZeroGlyph([MetricZeroPolygon, MetricZeroLeaf], flagOnZeroBranch ? useSecondComponentMetrics : 0),
            [visibleGlyph] = MetricZeroGlyph([curve, MetricZeroPolygon], flagOnZeroBranch ? 0 : useSecondComponentMetrics),
        });
    }

    /// <summary>Creates a composite containing only one or two present zero-contour components.</summary>
    /// <param name="metricFlags">The component slots that inherit metrics.</param>
    /// <param name="singleComponent">Whether only one component is declared.</param>
    /// <returns>The complete font controls.</returns>
    internal static CompositeFixture MetricZeroOnlyFixture(int metricFlags, bool singleComponent)
        => MetricZeroFixture(new()
        {
            [MetricZeroRootGlyph] = MetricZeroGlyph(singleComponent ? [MetricZeroLeaf] : [MetricZeroLeaf, MetricZeroLeaf with { FirstArgument = 0x78 }], metricFlags),
        });

    /// <summary>Sets USE_MY_METRICS while preserving the argument layout.</summary>
    /// <param name="components">The ordered components.</param>
    /// <param name="metricFlags">The slots that inherit metrics.</param>
    /// <returns>The flagged composite glyph.</returns>
    private static CompositeGlyph MetricZeroGlyph(CompositeComponent[] components, int metricFlags)
    {
        for (var index = 0; index < components.Length; index++)
        {
            if ((metricFlags & (1 << index)) != 0)
            {
                const ushort useMyMetrics = 0x0200;
                components[index] = components[index] with { Flags = (ushort)(components[index].Flags | useMyMetrics) };
            }
        }

        return new(MetricZeroBounds, components);
    }

    /// <summary>Gives the zero-contour leaf and root distinct raw metrics.</summary>
    /// <param name="glyphs">The reachable composite declarations.</param>
    /// <param name="instructions">Whether to include a benign SVTCA instruction.</param>
    /// <returns>The complete font controls.</returns>
    private static CompositeFixture MetricZeroFixture(Dictionary<int, CompositeGlyph> glyphs, bool instructions = false)
    {
        const ushort zeroAdvance = 345;
        const short zeroBearing = -20;
        return new(glyphs)
        {
            EmptyGlyphHasHeader = true,
            EmptyGlyphInstructions = instructions ? [0] : null,
            Advances = new Dictionary<int, ushort> { [MetricZeroRootGlyph] = MetricZeroRootAdvance, [MetricZeroEmptyGlyph] = zeroAdvance },
            Bearings = new Dictionary<int, short> { [MetricZeroRootGlyph] = MetricZeroRootBearing, [MetricZeroEmptyGlyph] = zeroBearing },
        };
    }
}
