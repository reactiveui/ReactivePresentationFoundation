// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using MS.Internal.Annotations.Component;
using MS.Internal.Automation;

namespace MS.Internal.Documents;

/// <content>Selects with the mouse: a click puts the anchor, a double click selects a word, a triple click a paragraph, and Shift extends the selection.</content>
internal sealed partial class FlowPageSelectionController
{
    /// <summary>The number of clicks in a row that select a word.</summary>
    private const int WordClickCount = 2;

    /// <summary>The number of clicks in a row that select a paragraph.</summary>
    private const int ParagraphClickCount = 3;

    /// <summary>What a drag extends the selection by.</summary>
    private Unit _unit;

    /// <summary>The start of the word or paragraph that a double or triple click selected.</summary>
    private int _originStart;

    /// <summary>The end of the word or paragraph that a double or triple click selected.</summary>
    private int _originEnd;

    /// <summary>Names the unit that a drag of the mouse selects by.</summary>
    private enum Unit
    {
        /// <summary>The selection grows by characters.</summary>
        Character,

        /// <summary>The selection grows by words.</summary>
        Word,

        /// <summary>The selection grows by paragraphs.</summary>
        Paragraph,
    }

    /// <summary>Gets a value indicating whether a drag of the mouse is selecting.</summary>
    internal bool IsSelecting { get; private set; }

    /// <summary>Starts a selection with the mouse.</summary>
    /// <param name="point">The point in the coordinates of the viewer.</param>
    /// <param name="clickCount">The number of clicks in a row.</param>
    /// <param name="extend">Whether Shift is held, which extends the selection from its anchor.</param>
    /// <returns>Whether a selection started, so that the viewer should capture the mouse.</returns>
    internal bool BeginSelection(Point point, int clickCount, bool extend)
    {
        if (_printing || Page is not { } page)
        {
            return false;
        }

        var offset = GetOffset(page, point, true);
        if (offset < 0)
        {
            return false;
        }

        _unit = Unit.Character;
        if (extend)
        {
            page.Select(page.Anchor, offset);
        }
        else if (clickCount == WordClickCount)
        {
            _unit = Unit.Word;
            (_originStart, _originEnd) = TextEditorWordBreaker.WordRange(page.Text, offset);
            page.Select(_originStart, _originEnd);
        }
        else if (clickCount >= ParagraphClickCount)
        {
            _unit = Unit.Paragraph;
            _originStart = TextEditorWordBreaker.ParagraphStart(page.Text, offset);
            _originEnd = TextEditorWordBreaker.ParagraphEnd(page.Text, offset);
            page.Select(_originStart, _originEnd);
        }
        else
        {
            page.Select(offset, offset);
        }

        IsSelecting = true;
        return true;
    }

    /// <summary>Extends the selection that the mouse started to a point.</summary>
    /// <param name="point">The point in the coordinates of the viewer.</param>
    internal void ExtendSelection(Point point)
    {
        if (!IsSelecting || Page is not { } page)
        {
            return;
        }

        var offset = GetOffset(page, point, true);
        if (offset < 0)
        {
            return;
        }

        if (_unit == Unit.Character)
        {
            page.Select(page.Anchor, offset);
            return;
        }

        var (start, end) = _unit == Unit.Word
            ? TextEditorWordBreaker.WordRange(page.Text, offset)
            : (TextEditorWordBreaker.ParagraphStart(page.Text, offset), TextEditorWordBreaker.ParagraphEnd(page.Text, offset));
        if (offset < _originStart)
        {
            page.Select(_originEnd, start);
        }
        else
        {
            page.Select(_originStart, Math.Max(end, _originEnd));
        }
    }

    /// <summary>Ends the selection that the mouse started.</summary>
    internal void EndSelection() => IsSelecting = false;

    /// <summary>Gets the offset of the character nearest to a point of the viewer.</summary>
    /// <param name="page">The selection of the document.</param>
    /// <param name="point">The point in the coordinates of the viewer.</param>
    /// <param name="nearest">Whether a point outside every column is given the offset of the nearest column; otherwise there is none.</param>
    /// <returns>The offset, or -1 when the point is over no column and none is nearest, or no page is shown.</returns>
    internal int GetOffset(FlowPageSelection page, Point point, bool nearest)
    {
        if (_viewer.Document is not FlowDocument document)
        {
            return -1;
        }

        var offset = FlowPageGeometry.GetOffsetFromPoint(_viewer, document.TextContainer, point);
        return offset >= 0 || !nearest ? offset : GetNearestOffset(page, point);
    }

    /// <summary>Gets the distance of a point from a rectangle, which is zero inside it.</summary>
    /// <param name="bounds">The rectangle.</param>
    /// <param name="point">The point.</param>
    /// <returns>The distance.</returns>
    private static double Distance(Rect bounds, Point point)
    {
        var dx = Math.Max(Math.Max(bounds.Left - point.X, point.X - bounds.Right), 0);
        var dy = Math.Max(Math.Max(bounds.Top - point.Y, point.Y - bounds.Bottom), 0);
        return Math.Sqrt((dx * dx) + (dy * dy));
    }

    /// <summary>Gets the offset of the character in the column that is nearest to a point.</summary>
    /// <param name="page">The selection of the document.</param>
    /// <param name="point">The point in the coordinates of the viewer.</param>
    /// <returns>The offset, or -1 when no column is shown.</returns>
    private int GetNearestOffset(FlowPageSelection page, Point point)
    {
        List<RichTextBox> boxes = [];
        HighlightSurfaces.Collect(_viewer, boxes);
        RichTextBox? best = null;
        var bestRect = Rect.Empty;
        var bestDistance = double.MaxValue;
        foreach (var box in boxes)
        {
            if (!ReferenceEquals(box.PageSelection, page) || box.ParentVisual is not FrameworkElement { RenderSize.IsEmpty: false } column)
            {
                continue;
            }

            var bounds = column.TransformToAncestor(_viewer).TransformBounds(new(column.RenderSize));
            var distance = Distance(bounds, point);
            if (distance < bestDistance)
            {
                (best, bestRect, bestDistance) = (box, bounds, distance);
            }
        }

        if (best is null)
        {
            return -1;
        }

        var inside = new Point(Math.Clamp(point.X, bestRect.Left, bestRect.Right), Math.Clamp(point.Y, bestRect.Top, bestRect.Bottom));
        var first = best.HighlightRangeStart - best.HighlightOffset;
        var last = Math.Min(best.HighlightRangeEnd, best.Document.PlainText.Length) - best.HighlightOffset;
        return Math.Clamp(best.HitTestPosition(_viewer.TranslatePoint(inside, best)) - best.HighlightOffset, first, Math.Max(first, last));
    }
}
