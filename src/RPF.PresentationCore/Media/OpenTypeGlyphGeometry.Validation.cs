// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Selects the glyph that supplies the metrics of a composite and detects the clearing component.</summary>
internal static partial class OpenTypeGlyphGeometry
{
    /// <summary>The component metric-inheritance flag.</summary>
    private const ushort UseMyMetricsMask = 0x0200;

    /// <summary>Finds the clearing flag and the metric source of a composite.</summary>
    /// <param name="graph">The independently bounded reachable glyph graph.</param>
    /// <returns>Whether a component without contours clears the outline, and the glyph that supplies the metrics.</returns>
    private static (bool ClearsOutline, ushort MetricGlyphId) ValidateGraph(OpenTypeGlyphGraph graph)
    {
        var clearsOutline = false;
        var hasMetricFlags = false;
        foreach (var glyph in graph.Glyphs.Values)
        {
            if (glyph.GlyphId != graph.RootGlyphId)
            {
                clearsOutline |= glyph.ContourCount == 0;
            }

            foreach (var component in glyph.Components)
            {
                hasMetricFlags |= (component.Flags & UseMyMetricsMask) != 0;
            }
        }

        var metricGlyphId = hasMetricFlags ? FindMetricGlyphId(graph, graph.RootGlyphId) : graph.RootGlyphId;
        return (clearsOutline, metricGlyphId);
    }

    /// <summary>Follows the last flagged direct component at each level of the graph.</summary>
    /// <param name="graph">The validated reachable glyph graph.</param>
    /// <param name="glyphId">The current glyph whose direct components can supply metrics.</param>
    /// <returns>The glyph at the end of the selected chain.</returns>
    private static ushort FindMetricGlyphId(OpenTypeGlyphGraph graph, ushort glyphId)
    {
        var components = graph.Glyphs[glyphId].Components;
        for (var index = components.Count - 1; index >= 0; index--)
        {
            var component = components[index];
            if ((component.Flags & UseMyMetricsMask) != 0)
            {
                return FindMetricGlyphId(graph, component.GlyphId);
            }
        }

        return glyphId;
    }
}
