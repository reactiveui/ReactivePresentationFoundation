// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace MS.Internal.Annotations.Component;

/// <summary>
/// Finds the text boxes that show the text of an annotated element, which draw the highlights, and maps text positions to the coordinates of the element.
/// A flow document scroll viewer annotates the text box that shows its document, a page viewer the viewer whose pages are text boxes.
/// </summary>
internal static class HighlightSurfaces
{
    /// <summary>The factor that takes half of a length.</summary>
    private const double HalfLine = 0.5;

    /// <summary>Has the text boxes of an element and of its visual descendants draw their highlights again.</summary>
    /// <param name="element">The annotated element: the text box that shows the document, or the viewer whose pages show it.</param>
    internal static void Invalidate(DependencyObject? element)
    {
        if (element is null)
        {
            return;
        }

        List<RichTextBox> boxes = [];
        Collect(element, boxes);
        foreach (var box in boxes)
        {
            box.InvalidateHighlights();
        }
    }

    /// <summary>Gets the bounds of the character at a position of a text container, in the coordinates of the annotated element.</summary>
    /// <param name="element">The annotated element.</param>
    /// <param name="pointer">The position.</param>
    /// <param name="trailing">True to get the trailing edge of the character before the position, as a rectangle without width.</param>
    /// <returns>The bounds, or an empty rectangle when no text box that is laid out shows the position.</returns>
    internal static Rect GetAnchorRectangle(UIElement element, TextPointer pointer, bool trailing)
    {
        List<RichTextBox> boxes = [];
        Collect(element, boxes);
        var offset = pointer.Utf16Offset;
        foreach (var box in boxes)
        {
            if (!TryGetLocalOffset(box, pointer.Container, trailing ? offset - 1 : offset, out var local))
            {
                continue;
            }

            var rectangle = box.GetCharacterRect(local);
            if (trailing)
            {
                rectangle = new(rectangle.Right, rectangle.Y, 0, rectangle.Height);
            }

            return ReferenceEquals(box, element) || box.TransformToAncestor(element) is not { } transform ? rectangle : transform.TransformBounds(rectangle);
        }

        return Rect.Empty;
    }

    /// <summary>Adds the rectangles of the lines of a range of text of a container, in the coordinates of an element.</summary>
    /// <param name="element">The element that holds the text boxes that show the container.</param>
    /// <param name="container">The text container.</param>
    /// <param name="start">The UTF-16 offset of the start of the range in the container.</param>
    /// <param name="end">The UTF-16 offset of the end of the range in the container.</param>
    /// <param name="rectangles">The list that receives the rectangles.</param>
    internal static void AddRangeRectangles(UIElement element, TextContainer container, int start, int end, List<AnchorRectangle> rectangles)
    {
        List<RichTextBox> boxes = [];
        Collect(element, boxes);
        foreach (var box in boxes)
        {
            if (!ReferenceEquals(box.HighlightContainer ?? box.Document.TextContainer, container))
            {
                continue;
            }

            var length = Math.Min(box.Document.PlainText.Length, box.HighlightRangeEnd);
            Rect line = Rect.Empty;
            for (var offset = Math.Max(start + box.HighlightOffset, box.HighlightRangeStart); offset < Math.Min(end + box.HighlightOffset, length); offset++)
            {
                var character = box.GetCharacterRect(offset);
                if (character.IsEmpty || character.Width <= 0)
                {
                    continue;
                }

                if (!line.IsEmpty && Math.Abs(character.Top - line.Top) < line.Height * HalfLine)
                {
                    line.Union(character);
                    continue;
                }

                AddRectangle(rectangles, element, box, line);
                line = character;
            }

            AddRectangle(rectangles, element, box, line);
        }
    }

    /// <summary>Gets the offset of the text under a point of the annotated element, in the text container that a text box shows.</summary>
    /// <param name="element">The annotated element.</param>
    /// <param name="point">The point, in the coordinates of the element.</param>
    /// <param name="container">The text container whose text is looked for.</param>
    /// <param name="offset">The offset in the text container.</param>
    /// <returns>True when the point is over a text box that shows the text container.</returns>
    internal static bool TryGetOffsetFromPoint(UIElement element, Point point, TextContainer container, out int offset)
    {
        List<RichTextBox> boxes = [];
        Collect(element, boxes);
        foreach (var box in boxes)
        {
            if ((box.HighlightContainer ?? box.Document.TextContainer) != container)
            {
                continue;
            }

            var local = ReferenceEquals(box, element) ? point : element.TranslatePoint(point, box);
            if (!new Rect(box.RenderSize).Contains(local))
            {
                continue;
            }

            offset = box.HitTestPosition(local) - box.HighlightOffset;
            return true;
        }

        offset = 0;
        return false;
    }

    /// <summary>Adds the text boxes of an element and of its visual descendants, without looking inside a text box.</summary>
    /// <param name="element">The element.</param>
    /// <param name="boxes">The list that receives the text boxes.</param>
    internal static void Collect(DependencyObject element, List<RichTextBox> boxes)
    {
        if (element is RichTextBox box)
        {
            boxes.Add(box);
            return;
        }

        var count = VisualTreeHelper.GetChildrenCount(element);
        for (var index = 0; index < count; index++)
        {
            Collect(VisualTreeHelper.GetChild(element, index), boxes);
        }
    }

    /// <summary>Adds the rectangle of a line of a text box in the coordinates of an element.</summary>
    /// <param name="rectangles">The list that receives the rectangle.</param>
    /// <param name="element">The element.</param>
    /// <param name="box">The text box.</param>
    /// <param name="line">The rectangle in the coordinates of the text box; nothing is added when it is empty.</param>
    private static void AddRectangle(List<AnchorRectangle> rectangles, UIElement element, RichTextBox box, Rect line)
    {
        if (line.IsEmpty)
        {
            return;
        }

        rectangles.Add(new(0, ReferenceEquals(box, element) || box.TransformToAncestor(element) is not { } transform ? line : transform.TransformBounds(line)));
    }

    /// <summary>Converts an offset of a text container to the offset in the document that a text box shows.</summary>
    /// <param name="box">The text box.</param>
    /// <param name="container">The text container.</param>
    /// <param name="offset">The offset in the text container.</param>
    /// <param name="local">The offset in the document of the text box.</param>
    /// <returns>True when the text box shows that offset of the container.</returns>
    private static bool TryGetLocalOffset(RichTextBox box, TextContainer container, int offset, out int local)
    {
        local = offset + box.HighlightOffset;
        var length = box.Document.PlainText.Length;
        return ReferenceEquals(box.HighlightContainer ?? box.Document.TextContainer, container)
            && local >= box.HighlightRangeStart
            && local <= length
            && (local < box.HighlightRangeEnd || box.HighlightRangeEnd >= length);
    }
}
