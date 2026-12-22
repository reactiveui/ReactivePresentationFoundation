// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Maps fixture UTF-16 text offsets to canonical document symbol positions.</summary>
internal static class DocumentTextPositions
{
    /// <summary>Finds a position whose extracted text prefix has the requested length.</summary>
    /// <param name="document">The fixture document.</param>
    /// <param name="offset">The UTF-16 offset in its extracted text.</param>
    /// <returns>An insertion position with the exact prefix length, or an exact raw position when insertion normalization would change that length.</returns>
    internal static TextPointer AtTextOffset(FlowDocument document, int offset)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        TextPointer? exact = null;
        for (TextPointer? candidate = document.ContentStart; candidate is not null; candidate = candidate.GetPositionAtOffset(1))
        {
            if (PrefixLength(document, candidate) != offset)
            {
                continue;
            }

            exact ??= candidate;
            var forward = candidate.GetInsertionPosition(LogicalDirection.Forward);
            if (PrefixLength(document, forward) == offset)
            {
                return forward;
            }

            var backward = candidate.GetInsertionPosition(LogicalDirection.Backward);
            if (PrefixLength(document, backward) == offset)
            {
                return backward;
            }
        }

        // Surrogate-interior fixtures deliberately exercise the editor's normalization.
        return exact ?? throw new ArgumentOutOfRangeException(nameof(offset), offset, "No canonical symbol position has the requested text prefix length.");
    }

    /// <summary>Counts text before a position without including the rest of a touched table row.</summary>
    /// <param name="document">The fixture document.</param>
    /// <param name="position">The original character position.</param>
    /// <returns>The UTF-16 length in the fixture's plain text projection.</returns>
    internal static int PrefixLength(FlowDocument document, TextPointer position)
    {
        var range = new TextRange(document.ContentStart, position);
        if (range.End.Parent is not TableRow || range.End.CompareTo(position) <= 0)
        {
            return range.Text.Length;
        }

        // Prefix ranges inside tables expand to the row edge. Count text and
        // paragraph separators directly in these text-only table fixtures.
        var length = 0;
        const LogicalDirection Forward = LogicalDirection.Forward;
        for (var cursor = document.ContentStart; cursor is not null && cursor.CompareTo(position) < 0; cursor = cursor.GetNextContextPosition(Forward))
        {
            var context = cursor.GetPointerContext(Forward);
            if (context == TextPointerContext.Text)
            {
                length += Math.Min(cursor.GetTextRunLength(Forward), cursor.GetOffsetToPosition(position));
            }
            else if (context == TextPointerContext.ElementEnd && cursor.GetAdjacentElement(Forward) is Paragraph paragraph)
            {
                length += SeparatorLength(paragraph);
            }
        }

        return length;
    }

    /// <summary>Counts a tab between simple cells and a line break after other paragraphs.</summary>
    /// <param name="paragraph">The paragraph preceding the separator.</param>
    /// <returns>The number of UTF-16 code units in the separator.</returns>
    private static int SeparatorLength(Paragraph paragraph) =>
        paragraph.Parent is TableCell { Parent: TableRow row, Blocks.Count: 1 } cell && !ReferenceEquals(row.Cells[^1], cell)
            ? "\t".Length
            : "\r\n".Length;
}
