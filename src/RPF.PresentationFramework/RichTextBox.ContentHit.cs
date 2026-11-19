// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Controls;

/// <content>Answers the content host queries of the view of the document.</content>
public partial class RichTextBox
{
    /// <summary>Finds the text element of the document at a point of the view.</summary>
    /// <param name="viewPoint">The point relative to the view.</param>
    /// <returns>The innermost text element at the point, or null when no text is there.</returns>
    internal IInputElement? HitTestContent(Point viewPoint) => FindGlyphInView(viewPoint)?.Element;

    /// <summary>Gets the rectangles of the text of a text element in the view, one for each line the element covers.</summary>
    /// <param name="child">The text element.</param>
    /// <returns>The rectangles relative to the view.</returns>
    internal ReadOnlyCollection<Rect> GetContentRectangles(ContentElement child)
    {
        List<Rect> rectangles = [];
        var lineOrdinal = -1;
        foreach (var glyph in ResolveScrollLayout(LayoutSize).Glyphs)
        {
            if (!IsInside(glyph.Element, child))
            {
                continue;
            }

            var rectangle = GlyphRect(glyph);
            if (rectangles.Count > 0 && lineOrdinal == glyph.LineOrdinal)
            {
                rectangles[^1] = Rect.Union(rectangles[^1], rectangle);
                continue;
            }

            lineOrdinal = glyph.LineOrdinal;
            rectangles.Add(rectangle);
        }

        return rectangles.AsReadOnly();
    }

    /// <summary>Checks whether a text element is a text element, or inside a text element, that is given.</summary>
    /// <param name="element">The text element.</param>
    /// <param name="container">The element that may contain it.</param>
    /// <returns>Whether the element is the container or inside it.</returns>
    private static bool IsInside(Documents.TextElement element, ContentElement container)
    {
        for (var current = element; current is not null; current = current.Parent as Documents.TextElement)
        {
            if (ReferenceEquals(current, container))
            {
                return true;
            }
        }

        return false;
    }
}
