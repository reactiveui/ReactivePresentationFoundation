// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides an opt-in coordinate-domain policy without changing mathematical assembly defaults.</summary>
internal sealed partial class OpenTypeGlyphOutline
{
    /// <summary>Assembles exact contours while bounding products, transformed points, cached nodes and attachment translations to signed-word coordinates.</summary>
    /// <param name="graph">The validated raw graph.</param>
    /// <param name="limits">The independent expansion budgets.</param>
    /// <returns>The exact mathematical outline in the selected coordinate domain.</returns>
    /// <exception cref="InvalidDataException">An attachment, finite-arithmetic check or resource budget fails.</exception>
    /// <exception cref="NotSupportedException">A phantom attachment or intermediate coordinate is outside the selected domain.</exception>
    /// <remarks>This entry point does not emulate native affine rounding; callers must separately restrict unsupported transforms.</remarks>
    internal static OpenTypeGlyphOutline CreateWithSignedWordRange(OpenTypeGlyphGraph graph, ExpansionLimits limits)
        => Create(graph, limits, CoordinatePolicy.SignedWordRange);

    /// <summary>Assembles signed-word contours with integral products for every coefficient applied to an assembled point.</summary>
    /// <param name="graph">The validated raw graph.</param>
    /// <param name="limits">The independent expansion budgets.</param>
    /// <returns>The exact mathematical outline with integral assembled real points.</returns>
    /// <exception cref="InvalidDataException">An attachment, finite-arithmetic check or resource budget fails.</exception>
    /// <exception cref="NotSupportedException">A product needs fractional rounding, or an attachment or intermediate coordinate is outside the selected domain.</exception>
    internal static OpenTypeGlyphOutline CreateWithSignedWordRangeAndIntegralProducts(OpenTypeGlyphGraph graph, ExpansionLimits limits)
        => Create(graph, limits, CoordinatePolicy.SignedWordRangeWithIntegralProducts);

    /// <summary>Assembles geometry input with signed-word coordinates, rounded component products and native singleton points for absent components.</summary>
    /// <param name="graph">The validated raw graph.</param>
    /// <param name="limits">The independent expansion budgets.</param>
    /// <param name="transform">An optional transform of each assembled real point before contour conversion.</param>
    /// <returns>The bounded design-space outline used by the geometry renderer.</returns>
    internal static OpenTypeGlyphOutline CreateForGeometry(OpenTypeGlyphGraph graph, ExpansionLimits limits, Func<OutlinePoint, OutlinePoint>? transform = null)
        => Create(graph, limits, CoordinatePolicy.Geometry, synthesizeAbsentComponents: true, transform);

    /// <summary>Rejects coordinate-domain overflow before caching a node or applying an attachment translation.</summary>
    /// <param name="point">The finite exact mathematical coordinate.</param>
    private static void ValidateSignedWordPoint(OutlinePoint point)
    {
        if (point.X is >= short.MinValue and <= short.MaxValue && point.Y is >= short.MinValue and <= short.MaxValue)
        {
            return;
        }

        throw new NotSupportedException("An intermediate glyph point or attachment translation exceeds the selected signed-word coordinate domain.");
    }

    /// <summary>Rejects every attachment outside previously appended parent and real child points.</summary>
    /// <param name="parentIndex">The nonnegative parent point index.</param>
    /// <param name="parentCount">The previously appended parent point count.</param>
    /// <param name="childIndex">The nonnegative child point index.</param>
    /// <param name="childCount">The real child point count.</param>
    private static void ValidateOrdinaryAttachment(int parentIndex, int parentCount, int childIndex, int childCount)
    {
        if (parentIndex < parentCount && childIndex < childCount)
        {
            return;
        }

        throw new NotSupportedException("Only prior-parent and child ordinary real-point attachments are supported by the selected coordinate policy.");
    }
}
