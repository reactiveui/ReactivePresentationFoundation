// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Controls;

/// <content>Answers the content host queries of the view of the document.</content>
public partial class RichTextBox
{
    /// <summary>The factor that takes the middle of a length.</summary>
    private const double HalfExtent = 0.5;

    /// <summary>Finds the text element of the document at a point of the view.</summary>
    /// <param name="viewPoint">The point relative to the view.</param>
    /// <returns>The innermost text element at the point, or null when no text is there.</returns>
    internal IInputElement? HitTestContent(Point viewPoint)
    {
        var element = FindGlyphInView(viewPoint)?.Element;
        if (element is not null && _layoutSource is not null)
        {
            // The columns share one document, so the column under the pointer becomes its host for input routing.
            ContentOperations.SetParent(Document, this);
        }

        return element;
    }

    /// <summary>Gets the target of the hyperlink that the text in an area of the view belongs to.</summary>
    /// <param name="bounds">The area relative to the view.</param>
    /// <returns>The target of the innermost hyperlink that holds the text at the centre of the area, or null when there is none.</returns>
    internal Uri? GetNavigateUri(Rect bounds)
    {
        var centre = new Point(bounds.X + (bounds.Width * HalfExtent), bounds.Y + (bounds.Height * HalfExtent));
        for (var current = FindGlyphInView(centre)?.Element; current is not null; current = current.Parent as Documents.TextElement)
        {
            if (current is Documents.Hyperlink { NavigateUri: { } target })
            {
                return target;
            }
        }

        return null;
    }

    /// <summary>Gets the rectangles of the text of a text element in the view, one for each line the element covers; a column view gives the lines in its band.</summary>
    /// <param name="child">The text element.</param>
    /// <returns>The rectangles relative to the view.</returns>
    internal ReadOnlyCollection<Rect> GetContentRectangles(ContentElement child)
    {
        List<Rect> rectangles = [];
        var lineOrdinal = -1;
        foreach (var glyph in ResolveScrollLayout(LayoutSize).Glyphs)
        {
            if (!ShowsLine(glyph.Y, glyph.Height) || !IsInside(glyph.Element, child))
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

    /// <summary>Gets the content elements and the embedded elements that the view shows, in document order; a column view gives those in its band.</summary>
    /// <returns>Each text element that holds text in the view, outer elements first, and the child of each embedded container.</returns>
    internal List<IInputElement> GetHostedContent()
    {
        List<IInputElement> hosted = [];
        HashSet<Documents.TextElement> seen = [];
        List<Documents.TextElement> chain = [];
        foreach (var glyph in ResolveScrollLayout(LayoutSize).Glyphs)
        {
            if (!ShowsLine(glyph.Y, glyph.Height))
            {
                continue;
            }

            chain.Clear();
            for (var current = glyph.Element; current is not null && !seen.Contains(current); current = current.Parent as Documents.TextElement)
            {
                chain.Add(current);
            }

            for (var index = chain.Count - 1; index >= 0; index--)
            {
                _ = seen.Add(chain[index]);
                hosted.Add(chain[index]);
                if (chain[index] is Documents.InlineUIContainer { Child: { } child })
                {
                    hosted.Add(child);
                }
            }
        }

        return hosted;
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
