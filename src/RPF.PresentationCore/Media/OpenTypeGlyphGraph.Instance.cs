// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Replaces the rounded coordinates of an instance of a variable font with the exact ones of its private table.</summary>
internal sealed partial class OpenTypeGlyphGraph
{
    /// <summary>The number of coordinates of a point in the private table.</summary>
    private const int ExactStride = 2;

    /// <summary>Replaces the points and component offsets of the glyphs with the exact values of the private table of an instance.</summary>
    /// <param name="nodes">The unique reachable glyphs.</param>
    /// <param name="table">The bytes of the private table.</param>
    private static void ApplyExact(Dictionary<ushort, Glyph> nodes, ReadOnlySpan<byte> table)
    {
        foreach (var node in nodes.Values)
        {
            if (node.Components.Count != 0)
            {
                ApplyExactComponents(node, table);
            }
            else if (node.Points.Count != 0)
            {
                ApplyExactPoints(node, table);
            }
        }
    }

    /// <summary>Replaces the points of a simple glyph.</summary>
    /// <param name="node">The glyph.</param>
    /// <param name="table">The bytes of the private table.</param>
    private static void ApplyExactPoints(Glyph node, ReadOnlySpan<byte> table)
    {
        if (!OpenTypeInstanceData.TryReadExact(table, node.GlyphId, node.Points.Count, out var coordinates))
        {
            return;
        }

        var points = new GlyphPoint[node.Points.Count];
        for (var index = 0; index < points.Length; index++)
        {
            points[index] = new(coordinates[ExactStride * index], coordinates[(ExactStride * index) + 1], node.Points[index].Flags);
        }

        node.ReplacePoints(points);
    }

    /// <summary>Replaces the offsets of the components of a composite glyph that have offsets.</summary>
    /// <param name="node">The glyph.</param>
    /// <param name="table">The bytes of the private table.</param>
    private static void ApplyExactComponents(Glyph node, ReadOnlySpan<byte> table)
    {
        if (!OpenTypeInstanceData.TryReadExact(table, node.GlyphId, node.Components.Count, out var coordinates))
        {
            return;
        }

        var components = new Component[node.Components.Count];
        for (var index = 0; index < components.Length; index++)
        {
            var component = node.Components[index];
            components[index] = (component.Flags & XyArgumentsFlag) != 0
                ? component with { Argument1 = coordinates[ExactStride * index], Argument2 = coordinates[(ExactStride * index) + 1] }
                : component;
        }

        node.ReplaceComponents(components);
    }
}
