// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using MS.Internal.Annotations.Component;

namespace MS.Internal.Annotations;

/// <summary>A range of text of one text container, whether the container is a flow document or a fixed document.</summary>
internal interface IAnchorRange
{
    /// <summary>Gets a value indicating whether the range holds no text.</summary>
    bool IsEmpty { get; }

    /// <summary>Gets the text of the range, the text of its segments joined.</summary>
    string Text { get; }

    /// <summary>Gets the layer that draws the highlights of the container of the range, or null when the container has none yet.</summary>
    AnnotationHighlightLayer? HighlightLayer { get; }

    /// <summary>Gets the layer that draws the highlights of the container of the range, and creates it when it does not exist.</summary>
    /// <returns>The layer.</returns>
    AnnotationHighlightLayer GetOrCreateHighlightLayer();

    /// <summary>Gets the rectangle of the first character of the range.</summary>
    /// <param name="element">The element whose coordinates the rectangle is in.</param>
    /// <returns>The rectangle, or an empty rectangle when the character is not shown.</returns>
    Rect GetStartRectangle(UIElement element);

    /// <summary>Gets the rectangle of the last character of the range, which has no width and is at the trailing edge of the character.</summary>
    /// <param name="element">The element whose coordinates the rectangle is in.</param>
    /// <returns>The rectangle, or an empty rectangle when the character is not shown.</returns>
    Rect GetEndRectangle(UIElement element);

    /// <summary>Determines whether a point of an element is over the text of the range.</summary>
    /// <param name="element">The element.</param>
    /// <param name="point">The point in the coordinates of the element.</param>
    /// <returns>True when the point is over text of the range.</returns>
    bool ContainsPoint(UIElement element, Point point);

    /// <summary>Gets the rectangles that the text of the range covers on the pages that are shown.</summary>
    /// <param name="element">The element whose coordinates the rectangles are in.</param>
    /// <returns>The rectangles, each with the page it is on; flow documents have one page, 0.</returns>
    IReadOnlyList<AnchorRectangle> GetRectangles(UIElement element);
}
