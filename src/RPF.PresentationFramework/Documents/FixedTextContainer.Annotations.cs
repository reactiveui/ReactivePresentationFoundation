// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using MS.Internal.Annotations;
using MS.Internal.Annotations.Component;

namespace System.Windows.Documents;

/// <content>The highlights of annotations and the rectangles of positions and ranges in the coordinates of the elements that show the pages.</content>
internal sealed partial class FixedTextContainer
{
    /// <summary>Gets the layer that holds the highlights of annotations, or null when no annotation highlights text of the document.</summary>
    internal AnnotationHighlightLayer? HighlightLayer { get; private set; }

    /// <summary>Gets the layer that holds the highlights of annotations, and creates it when the document has none.</summary>
    /// <returns>The layer.</returns>
    internal AnnotationHighlightLayer GetOrCreateHighlightLayer()
    {
        if (HighlightLayer is { } existing)
        {
            return existing;
        }

        AnnotationHighlightLayer layer = new();
        HighlightLayer = layer;
        foreach (var document in GetDocuments())
        {
            document.AnnotationHighlightSource = this;
        }

        layer.Changed += OnAnnotationHighlightsChanged;
        return layer;
    }

    /// <summary>Gets the index of the page that a page element is the root of.</summary>
    /// <param name="page">The page element.</param>
    /// <returns>The page index, or -1 when the page is not one of the document.</returns>
    internal int GetPageIndex(FixedPage page)
    {
        for (var visual = VisualTreeHelper.GetParent(page); visual is not null; visual = VisualTreeHelper.GetParent(visual))
        {
            if (visual is DocumentPageView { PageNumber: >= 0 } view)
            {
                return view.PageNumber;
            }
        }

        foreach (var entry in _pages)
        {
            if (ReferenceEquals(entry.Value.Page, page))
            {
                return entry.Key;
            }
        }

        var offset = 0;
        foreach (var document in GetDocuments())
        {
            for (var local = 0; local < document.Pages.Count; local++)
            {
                if (ReferenceEquals(ReadPageRoot(document, local), page))
                {
                    return offset + local;
                }
            }

            offset += document.Pages.Count;
        }

        return -1;
    }

    /// <summary>Gets the rectangle of the caret at a position in the coordinates of its page.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The rectangle, which has no width and the height of the character; empty when the position has no glyph run.</returns>
    internal Rect GetCaretRectangle(FixedTextPosition position)
    {
        var runs = GetRuns(position.Page);
        return position.Run < 0 || position.Run >= runs.Count || GetPage(position.Page) is not { } page
            ? Rect.Empty
            : GetCaretRectangle(runs[position.Run], page, position.Offset);
    }

    /// <summary>Gets the rectangle of the caret at a position in the coordinates of an element that shows the page.</summary>
    /// <param name="position">The position.</param>
    /// <param name="element">The element, which is the page or one of its ancestors.</param>
    /// <returns>The rectangle, or an empty rectangle when the page is not shown in the element.</returns>
    internal Rect GetCaretRectangle(FixedTextPosition position, UIElement element)
    {
        var rectangle = GetCaretRectangle(position);
        return rectangle.IsEmpty || GetPage(position.Page) is not { } page ? Rect.Empty : ToElement(page, element, rectangle);
    }

    /// <summary>Adds the rectangles that a range covers on the pages that an element shows.</summary>
    /// <param name="range">The range.</param>
    /// <param name="element">The element, whose coordinates the rectangles are in.</param>
    /// <param name="rectangles">The list that receives the rectangles.</param>
    internal void AddRectangles(FixedTextRange range, UIElement element, List<AnchorRectangle> rectangles)
    {
        var span = GetSpan(range);
        foreach (var index in GetShownPages(element, span.Start.Page, span.End.Page))
        {
            if (GetPage(index) is not { } page)
            {
                continue;
            }

            foreach (var highlight in GetHighlights(span, index))
            {
                var bounds = highlight.Element.TransformToAncestor(page).TransformBounds(highlight.Bounds);
                var converted = ToElement(page, element, bounds);
                if (!converted.IsEmpty)
                {
                    rectangles.Add(new(index, converted));
                }
            }
        }
    }

    /// <summary>Gets the highlights that the annotations draw on a page.</summary>
    /// <param name="page">The page element.</param>
    /// <param name="layer">The layer that holds the highlights, or null for the layer of the document.</param>
    /// <returns>The highlights in the order they are drawn: the ones that are on top come last.</returns>
    internal List<FixedAnnotationHighlight> GetAnnotationHighlights(FixedPage page, AnnotationHighlightLayer? layer = null)
    {
        List<FixedAnnotationHighlight> result = [];
        var index = GetPageIndex(page);
        layer ??= HighlightLayer;
        if (layer is null || index < 0)
        {
            return result;
        }

        var order = layer.GetPaintOrder();
        for (var i = order.Count - 1; i >= 0; i--)
        {
            if (order[i].Owner.Range is not FixedTextAnchor anchor || !ReferenceEquals(anchor.Container, this))
            {
                continue;
            }

            var brush = RPF.Presentation.FrozenBrushes.Create(order[i].Color);
            foreach (var segment in anchor.Segments)
            {
                foreach (var highlight in GetHighlights(GetSpan(segment), index))
                {
                    result.Add(new(highlight, brush));
                }
            }
        }

        return result;
    }

    /// <summary>Gets the rectangle of the caret at an offset of a run in the coordinates of its page.</summary>
    /// <param name="run">The run.</param>
    /// <param name="page">The page.</param>
    /// <param name="offset">The number of characters before the caret in the run.</param>
    /// <returns>The rectangle, which has no width; empty when the run has no glyph run.</returns>
    private static Rect GetCaretRectangle(FixedTextRun run, FixedPage page, int offset)
    {
        if (run.Glyphs is not { } glyphs || run.GlyphLength == 0)
        {
            var bounds = GetBounds(run, page);
            return bounds.IsEmpty ? Rect.Empty : new(offset > 0 ? bounds.Right : bounds.Left, bounds.Top, 0, bounds.Height);
        }

        var index = Math.Min(offset, run.GlyphLength);
        var before = index >= run.GlyphLength;
        if (GetSpan(glyphs, run.StartIndex + index - (before ? 1 : 0), run.StartIndex + index + (before ? 0 : 1)) is not { } span)
        {
            return Rect.Empty;
        }

        var caret = new Rect(before ? span.Right : span.Left, span.Top, 0, span.Height);
        return glyphs.TransformToAncestor(page).TransformBounds(caret);
    }

    /// <summary>Converts a rectangle of a page to the coordinates of an element that shows it.</summary>
    /// <param name="page">The page.</param>
    /// <param name="element">The element, which is the page or one of its ancestors.</param>
    /// <param name="rectangle">The rectangle in the coordinates of the page.</param>
    /// <returns>The rectangle, or an empty rectangle when the page is not shown in the element.</returns>
    private static Rect ToElement(FixedPage page, UIElement element, Rect rectangle)
    {
        if (ReferenceEquals(page, element))
        {
            return rectangle;
        }

        return element.IsAncestorOf(page) ? page.TransformToAncestor(element).TransformBounds(rectangle) : Rect.Empty;
    }

    /// <summary>Gets the pages of a range of pages that an element shows.</summary>
    /// <param name="element">The element: a page view, a viewer, or any other element that holds pages.</param>
    /// <param name="first">The first page of the range.</param>
    /// <param name="last">The last page of the range.</param>
    /// <returns>The page indices, in order.</returns>
    private static List<int> GetShownPages(UIElement element, int first, int last)
    {
        List<int> pages = [];
        if (element is DocumentPageView view)
        {
            AddIfInRange(pages, view, first, last);
        }
        else if (element is DocumentViewerBase viewer)
        {
            foreach (var pageView in viewer.PageViews)
            {
                AddIfInRange(pages, pageView, first, last);
            }
        }
        else
        {
            for (var page = first; page <= last; page++)
            {
                pages.Add(page);
            }
        }

        return pages;
    }

    /// <summary>Adds the page of a page view to a list when the view shows a page of a range.</summary>
    /// <param name="pages">The list.</param>
    /// <param name="view">The page view.</param>
    /// <param name="first">The first page of the range.</param>
    /// <param name="last">The last page of the range.</param>
    private static void AddIfInRange(List<int> pages, DocumentPageView view, int first, int last)
    {
        if (view.DocumentPage == DocumentPage.Missing || view.PageNumber < first || view.PageNumber > last)
        {
            return;
        }

        pages.Add(view.PageNumber);
    }

    /// <summary>Draws the highlights of annotations again on all pages that are loaded.</summary>
    /// <param name="sender">The layer.</param>
    /// <param name="e">The event data.</param>
    private void OnAnnotationHighlightsChanged(object? sender, EventArgs e)
    {
        foreach (var document in GetDocuments())
        {
            document.RaiseAnnotationHighlightsChanged();
        }
    }
}
