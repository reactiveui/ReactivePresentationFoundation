// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Controls;
using System.Windows.Documents;
using MS.Internal.Annotations.Component;

namespace MS.Internal.Automation;

/// <summary>
/// The geometry of the text of a flow document that a paginated viewer shows. A page is a canvas with one clipped rich text box for each column; each box
/// lays out the whole document and shows the part of it that its column holds, so an offset of the text container is shown by the box whose range holds it.
/// </summary>
internal static class FlowPageGeometry
{
    /// <summary>Gets the rectangle that a stretch of text on one line takes.</summary>
    /// <param name="scope">The viewer that shows the pages.</param>
    /// <param name="container">The text container of the document.</param>
    /// <param name="start">The start offset.</param>
    /// <param name="end">The end offset; not before the start.</param>
    /// <returns>The rectangle in the coordinates of the viewer; empty when the start is not on a page that is shown.</returns>
    internal static Rect GetSpanRect(UIElement scope, TextContainer container, int start, int end)
    {
        var first = HighlightSurfaces.GetAnchorRectangle(scope, At(container, start, LogicalDirection.Forward), false);
        if (first.IsEmpty || end <= start)
        {
            return first;
        }

        var last = HighlightSurfaces.GetAnchorRectangle(scope, At(container, end, LogicalDirection.Backward), true);
        return last.IsEmpty ? first : Rect.Union(first, last);
    }

    /// <summary>Gets the visual line of a page that holds an offset.</summary>
    /// <param name="scope">The viewer that shows the pages.</param>
    /// <param name="container">The text container of the document.</param>
    /// <param name="textLength">The length of the text of the document.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="start">Receives the offset of the first character of the line.</param>
    /// <param name="end">Receives the offset after the last character of the line, or the end of the column when the line is the last of it.</param>
    /// <returns>False when no laid out box of a page that is shown holds the offset.</returns>
    internal static bool TryGetLine(UIElement scope, TextContainer container, int textLength, int offset, out int start, out int end)
    {
        start = 0;
        end = 0;
        if (!TryFindBox(scope, container, offset, out var box, out var local) || !box.TryGetPointerLineStart(box.Document, local, LogicalDirection.Forward, 0, out var lineStart, out _))
        {
            return false;
        }

        _ = box.TryGetPointerLineStart(box.Document, local, LogicalDirection.Forward, 1, out var next, out var moved);
        var columnEnd = Math.Min(box.HighlightRangeEnd, box.Document.PlainText.Length);
        start = Math.Max(lineStart, box.HighlightRangeStart) - box.HighlightOffset;
        end = Math.Min((moved == 1 ? Math.Min(next, columnEnd) : columnEnd) - box.HighlightOffset, textLength);
        return end >= start;
    }

    /// <summary>Gets the offset of the character nearest to a point of a page.</summary>
    /// <param name="scope">The viewer that shows the pages.</param>
    /// <param name="container">The text container of the document.</param>
    /// <param name="point">The point in the coordinates of the viewer.</param>
    /// <returns>The offset, or -1 when the point is not over a column of a page that is shown.</returns>
    internal static int GetOffsetFromPoint(UIElement scope, TextContainer container, Point point)
    {
        List<RichTextBox> boxes = [];
        HighlightSurfaces.Collect(scope, boxes);
        foreach (var box in boxes)
        {
            if (ReferenceEquals(box.HighlightContainer ?? box.Document.TextContainer, container) && TryGetFigureOffset(scope, box, point, out var figureOffset))
            {
                return figureOffset;
            }
        }

        foreach (var box in boxes)
        {
            if (!ReferenceEquals(box.HighlightContainer ?? box.Document.TextContainer, container) || !IsInColumn(scope, box, point))
            {
                continue;
            }

            var first = box.HighlightRangeStart - box.HighlightOffset;
            var last = Math.Min(box.HighlightRangeEnd, box.Document.PlainText.Length) - box.HighlightOffset;
            return Math.Clamp(box.HitTestPosition(scope.TranslatePoint(point, box)) - box.HighlightOffset, first, Math.Max(first, last));
        }

        return -1;
    }

    /// <summary>Gets the range of text that the pages which are shown hold.</summary>
    /// <param name="scope">The viewer that shows the pages.</param>
    /// <param name="container">The text container of the document.</param>
    /// <param name="start">Receives the start offset.</param>
    /// <param name="end">Receives the end offset.</param>
    /// <returns>False when no page of the document is shown.</returns>
    internal static bool TryGetVisibleRange(UIElement scope, TextContainer container, out int start, out int end)
    {
        start = int.MaxValue;
        end = int.MinValue;
        List<RichTextBox> boxes = [];
        HighlightSurfaces.Collect(scope, boxes);
        var found = false;
        foreach (var box in boxes)
        {
            if (!ReferenceEquals(box.HighlightContainer ?? box.Document.TextContainer, container))
            {
                continue;
            }

            found = true;
            start = Math.Min(start, box.HighlightRangeStart - box.HighlightOffset);
            end = Math.Max(end, Math.Min(box.HighlightRangeEnd, box.Document.PlainText.Length) - box.HighlightOffset);
        }

        return found && end >= start;
    }

    /// <summary>Gets the area in which text of the pages can be seen: the columns that are shown.</summary>
    /// <param name="scope">The viewer that shows the pages.</param>
    /// <param name="container">The text container of the document.</param>
    /// <returns>The area in the coordinates of the viewer; empty when no page of the document is shown.</returns>
    internal static Rect GetVisibleArea(UIElement scope, TextContainer container)
    {
        List<RichTextBox> boxes = [];
        HighlightSurfaces.Collect(scope, boxes);
        var area = Rect.Empty;
        foreach (var box in boxes)
        {
            if (!ReferenceEquals(box.HighlightContainer ?? box.Document.TextContainer, container) || GetColumn(box) is not { } column || column.RenderSize.IsEmpty)
            {
                continue;
            }

            var bounds = column.TransformToAncestor(scope).TransformBounds(new(column.RenderSize));
            area = area.IsEmpty ? bounds : Rect.Union(area, bounds);
        }

        return area;
    }

    /// <summary>Tells whether a page that is shown holds an offset.</summary>
    /// <param name="scope">The viewer that shows the pages.</param>
    /// <param name="container">The text container of the document.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>Whether a box of a page that is shown holds the offset.</returns>
    internal static bool IsShown(UIElement scope, TextContainer container, int offset) => TryFindBox(scope, container, offset, out _, out _);

    /// <summary>Finds the text of a figure under a point of a page: a figure can lie over the neighbouring columns of its page, whose boxes show other text there.</summary>
    /// <param name="scope">The viewer that shows the pages.</param>
    /// <param name="box">The box of a column, which lays out the figures of the document.</param>
    /// <param name="point">The point in the coordinates of the viewer.</param>
    /// <param name="offset">Receives the offset of the nearest insertion edge of the content of the figure.</param>
    /// <returns>Whether the point is over a figure of the band that the column shows, in the area the page lets the column draw.</returns>
    private static bool TryGetFigureOffset(UIElement scope, RichTextBox box, Point point, out int offset)
    {
        offset = 0;
        if (GetColumn(box) is not { Clip: { } clip } column || !clip.Bounds.Contains(scope.TranslatePoint(point, column)) || !box.TryHitTestFigure(scope.TranslatePoint(point, box), out var found))
        {
            return false;
        }

        offset = Math.Max(0, found - box.HighlightOffset);
        return true;
    }

    /// <summary>Creates a position of a text container.</summary>
    /// <param name="container">The text container.</param>
    /// <param name="offset">The offset in the text.</param>
    /// <param name="direction">The direction of the position.</param>
    /// <returns>The position.</returns>
    private static TextPointer At(TextContainer container, int offset, LogicalDirection direction)
    {
        var snapshot = container.GetSnapshot();
        return TextPointer.CreateSymbol(container, snapshot.FromUtf16Offset(Math.Clamp(offset, 0, snapshot.Utf16Length), direction), direction);
    }

    /// <summary>Finds the box that shows an offset of the text container.</summary>
    /// <param name="scope">The viewer that shows the pages.</param>
    /// <param name="container">The text container of the document.</param>
    /// <param name="offset">The offset in the text container.</param>
    /// <param name="found">Receives the box.</param>
    /// <param name="local">Receives the offset in the document of the box.</param>
    /// <returns>True when a box shows the offset.</returns>
    private static bool TryFindBox(UIElement scope, TextContainer container, int offset, [NotNullWhen(true)] out RichTextBox? found, out int local)
    {
        List<RichTextBox> boxes = [];
        HighlightSurfaces.Collect(scope, boxes);
        foreach (var box in boxes)
        {
            local = offset + box.HighlightOffset;
            var length = box.Document.PlainText.Length;
            if (ReferenceEquals(box.HighlightContainer ?? box.Document.TextContainer, container) && local >= box.HighlightRangeStart && local <= length &&
                (local < box.HighlightRangeEnd || box.HighlightRangeEnd >= length))
            {
                found = box;
                return true;
            }
        }

        found = null;
        local = 0;
        return false;
    }

    /// <summary>Gets the clipped canvas that holds a box and shows its column.</summary>
    /// <param name="box">The box.</param>
    /// <returns>The canvas, or null when the box is not held by one.</returns>
    private static FrameworkElement? GetColumn(RichTextBox box) => box.ParentVisual as FrameworkElement;

    /// <summary>Tells whether a point is over the column of a box.</summary>
    /// <param name="scope">The viewer that shows the pages.</param>
    /// <param name="box">The box.</param>
    /// <param name="point">The point in the coordinates of the viewer.</param>
    /// <returns>Whether the point is inside the column.</returns>
    private static bool IsInColumn(UIElement scope, RichTextBox box, Point point) =>
        GetColumn(box) is { } column ? new Rect(column.RenderSize).Contains(scope.TranslatePoint(point, column)) : new Rect(box.RenderSize).Contains(scope.TranslatePoint(point, box));
}
