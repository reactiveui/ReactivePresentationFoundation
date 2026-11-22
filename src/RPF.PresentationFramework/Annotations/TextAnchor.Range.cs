// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using MS.Internal.Annotations;
using MS.Internal.Annotations.Component;

namespace System.Windows.Annotations;

/// <content>The anchor as a range of text of a flow document.</content>
public sealed partial class TextAnchor : IAnchorRange
{
    /// <inheritdoc/>
    bool IAnchorRange.IsEmpty => IsEmpty;

    /// <inheritdoc/>
    string IAnchorRange.Text => Text;

    /// <inheritdoc/>
    AnnotationHighlightLayer? IAnchorRange.HighlightLayer => Start?.Container.HighlightLayer;

    /// <inheritdoc/>
    AnnotationHighlightLayer IAnchorRange.GetOrCreateHighlightLayer() => Start!.Container.GetOrCreateHighlightLayer();

    /// <inheritdoc/>
    Rect IAnchorRange.GetStartRectangle(UIElement element) => Start is { } start ? HighlightSurfaces.GetAnchorRectangle(element, start, false) : Rect.Empty;

    /// <inheritdoc/>
    Rect IAnchorRange.GetEndRectangle(UIElement element) => End is { } end ? HighlightSurfaces.GetAnchorRectangle(element, end, true) : Rect.Empty;

    /// <inheritdoc/>
    bool IAnchorRange.ContainsPoint(UIElement element, Point point) =>
        Start is { } start && HighlightSurfaces.TryGetOffsetFromPoint(element, point, start.Container, out var offset) && ContainsOffset(offset);

    /// <inheritdoc/>
    IReadOnlyList<AnchorRectangle> IAnchorRange.GetRectangles(UIElement element)
    {
        List<AnchorRectangle> rectangles = [];
        foreach (var segment in _segments)
        {
            HighlightSurfaces.AddRangeRectangles(element, segment.Start.Container, segment.Start.Utf16Offset, segment.End.Utf16Offset, rectangles);
        }

        return rectangles;
    }
}
