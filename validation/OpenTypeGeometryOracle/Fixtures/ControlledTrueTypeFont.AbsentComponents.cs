// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.FontOracle;

/// <summary>Builds composites with independently declared absent component profiles.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>The requested composite glyph.</summary>
    internal const ushort AbsentComponentRootGlyph = 3;

    /// <summary>The component slot with no glyph data.</summary>
    internal const ushort AbsentComponentLeafGlyph = 5;

    /// <summary>The design-space baseline of the placed attachment fixture.</summary>
    internal const int AbsentAttachmentBaseline = 40;

    /// <summary>The component flags for signed word-sized XY offsets.</summary>
    private const ushort AbsentFixtureWordOffsets = 3;

    /// <summary>Builds a point attachment using the absent slot on either side.</summary>
    /// <param name="absentIsChild">Whether the absent glyph supplies the child point.</param>
    /// <param name="selectAbsentMetrics">Whether the absent glyph supplies the horizontal origin.</param>
    /// <param name="fractional">Whether the unflagged absent edge uses a half-scale matrix.</param>
    /// <returns>The profiled composite controls.</returns>
    internal static CompositeFixture AbsentAttachmentFixture(bool absentIsChild, bool selectAbsentMetrics, bool fractional = false)
    {
        const ushort useMyMetrics = 0x0200;
        const ushort unscaledWordOffsets = 0x1003;
        const ushort wordPointIndices = 1;
        const int anchorX = 120;
        const int polygonOffset = 100;
        const int polygonFirstX = 50;
        const int polygonLastX = 450;
        const int polygonWidth = 400;
        const int top = 640;
        const int absentBearing = 73;
        var metricFlags = selectAbsentMetrics ? useMyMetrics : 0;
        short[] matrix = fractional ? [0x2000] : [];
        CompositeComponent[] components = absentIsChild
            ? [new(AbsentFixtureWordOffsets, 1, polygonOffset, AbsentAttachmentBaseline, []), new((ushort)(wordPointIndices | metricFlags), AbsentComponentLeafGlyph, 1, 0, matrix)]
            : [new((ushort)(unscaledWordOffsets | metricFlags), AbsentComponentLeafGlyph, anchorX, AbsentAttachmentBaseline, matrix), new(0, 1, 0, 1, [])];
        CompositeBounds bounds = absentIsChild
            ? new(polygonOffset + polygonFirstX, AbsentAttachmentBaseline, polygonOffset + polygonLastX, top)
            : new(anchorX - polygonWidth, AbsentAttachmentBaseline, anchorX, top);
        return new(new Dictionary<int, CompositeGlyph> { [AbsentComponentRootGlyph] = new(bounds, components) })
        {
            Bearings = new Dictionary<int, short> { [AbsentComponentLeafGlyph] = absentBearing },
            CountAbsentComponentsInProfile = true,
        };
    }

    /// <summary>Creates a depth-three composite with 32,758 or 32,759 renderer points.</summary>
    /// <param name="overLimit">Whether a second absent component adds one more renderer point.</param>
    /// <returns>The exact expanded-point fixture controls.</returns>
    internal static CompositeFixture AbsentPointLimitFixture(bool overLimit)
    {
        const int polygonPoints = 16_377;
        const ushort inner = 4;
        const ushort sibling = 6;
        const ushort curveBranch = 0;
        const ushort curveGlyph = 2;
        const int triangleMinX = 50;
        const int triangleMaxX = 450;
        const int triangleMaxY = 600;
        const int curveMaxX = 451;
        var points = new FontPoint[polygonPoints];
        FontPoint[] triangle = [new(triangleMinX, 0, true), new(triangleMaxX, 0, true), new(triangleMinX, triangleMaxY, true)];
        for (var index = 0; index < points.Length; index++)
        {
            points[index] = triangle[index % triangle.Length];
        }

        CompositeBounds bounds = new(0, 0, curveMaxX, triangleMaxY);
        CompositeComponent polygon = new(AbsentFixtureWordOffsets, 1, 0, 0, []);
        CompositeComponent absent = new(AbsentFixtureWordOffsets, AbsentComponentLeafGlyph, 0, 0, []);
        CompositeComponent curve = new(AbsentFixtureWordOffsets, curveGlyph, 0, 0, []);
        var glyphs = new Dictionary<int, CompositeGlyph>
        {
            [AbsentComponentRootGlyph] = new(bounds, [new(AbsentFixtureWordOffsets, inner, 0, 0, []), new(AbsentFixtureWordOffsets, sibling, 0, 0, [])]),
            [inner] = new(bounds, [polygon, absent]),
            [sibling] = new(bounds, [polygon, new(AbsentFixtureWordOffsets, curveBranch, 0, 0, [])]),
            [curveBranch] = new(bounds, overLimit ? [curve, absent] : [curve]),
        };
        return new(glyphs, LeafPoints: points) { CountAbsentComponentsInProfile = true };
    }
}
