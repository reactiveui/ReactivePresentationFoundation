// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Documents;
using RPF.Media;

namespace System.Windows.Controls;

/// <content>Answers the layout queries of the text positions inside this text block from the lines of its last layout.</content>
public partial class TextBlock
{
    /// <summary>Gets a value indicating whether text positions can be mapped to the lines of the last layout.</summary>
    internal bool HasPointerLayout => IsContentHostLayoutValid;

    /// <summary>Finds the start of the line a number of lines away from the line of a position.</summary>
    /// <param name="position">The position inside this text block.</param>
    /// <param name="count">The number of lines to move by: negative towards the start, zero for the line of the position.</param>
    /// <param name="lineStart">The start of the line that was reached.</param>
    /// <param name="actualCount">The number of lines moved by, which is nearer to zero than the count when the text has fewer lines.</param>
    /// <returns>True when the layout is valid.</returns>
    internal bool TryGetPointerLineStart(TextPointer position, int count, [NotNullWhen(true)] out TextPointer? lineStart, out int actualCount)
    {
        lineStart = null;
        actualCount = 0;
        if (!IsContentHostLayoutValid)
        {
            return false;
        }

        var lines = _inlineLines;
        var current = FindPointerLine(lines, SourceOffsetOf(position), position.LogicalDirection);
        var target = (int)Math.Clamp((long)current + count, 0, lines.Count - 1);
        actualCount = target - current;
        lineStart = PositionAtSourceOffset(lines[target].Start);
        return true;
    }

    /// <summary>Gets the edge of the content next to a position: a rectangle without width that is as high as the line.</summary>
    /// <param name="position">The position inside this text block.</param>
    /// <param name="direction">The side of the position the content is on, which chooses the line of a position between two lines.</param>
    /// <returns>The rectangle relative to this text block; empty when the layout is not valid.</returns>
    internal Rect GetPointerCharacterRect(TextPointer position, LogicalDirection direction)
    {
        if (!IsContentHostLayoutValid)
        {
            return Rect.Empty;
        }

        var offset = SourceOffsetOf(position);
        var line = _inlineLines[FindPointerLine(_inlineLines, offset, direction)];
        return new(_inlineContentPadding.Left + FindLineX(line, offset), _inlineContentPadding.Top + line.Y, 0, line.Height);
    }

    /// <summary>Finds the line a source offset is on.</summary>
    /// <param name="lines">The lines of the layout, of which there is at least one.</param>
    /// <param name="offset">The offset in the laid out source.</param>
    /// <param name="direction">The direction of the position, which decides for an offset where a paragraph was wrapped.</param>
    /// <returns>The index of the line.</returns>
    private static int FindPointerLine(List<InlineLayoutLine> lines, int offset, LogicalDirection direction)
    {
        var index = 0;
        while (index + 1 < lines.Count && lines[index + 1].Start <= offset)
        {
            index++;
        }

        // Where a paragraph was wrapped, the position at the start of a line is also the end of the line before it.
        var isWrapPosition = index > 0 && lines[index].Start == offset && !lines[index].StartsParagraph;
        return isWrapPosition && direction == LogicalDirection.Backward ? index - 1 : index;
    }

    /// <summary>Finds the horizontal position of a source offset on its line.</summary>
    /// <param name="line">The line.</param>
    /// <param name="offset">The offset in the laid out source.</param>
    /// <returns>The position relative to the content area.</returns>
    private static double FindLineX(InlineLayoutLine line, int offset)
    {
        foreach (var fragment in line.Fragments)
        {
            if (offset <= fragment.Start)
            {
                return GetInlineFragmentLeadingX(line, fragment);
            }

            if (offset < fragment.End)
            {
                return fragment.X + FindFragmentX(line, fragment, offset - fragment.Start);
            }
        }

        return line.Fragments.Count == 0 ? line.Offset : GetInlineFragmentTrailingX(line, line.Fragments[^1]);
    }

    /// <summary>Finds the horizontal position of an offset inside a fragment.</summary>
    /// <param name="line">The line of the fragment.</param>
    /// <param name="fragment">The fragment.</param>
    /// <param name="offset">The offset from the start of the fragment.</param>
    /// <returns>The position relative to the fragment.</returns>
    private static double FindFragmentX(InlineLayoutLine line, InlineLayoutFragment fragment, int offset)
    {
        if (fragment.Text is not { } text)
        {
            return 0;
        }

        foreach (var cluster in TextRunServices.Shape(text.Text, text.FontSize, text.Typeface, text.ShapingOptions))
        {
            if (cluster.Start >= offset)
            {
                return ToInlineFragmentBox(line, fragment, cluster.IsRightToLeft ? cluster.X + cluster.Width : cluster.X);
            }
        }

        return IsInlineFragmentForward(line, fragment) ? fragment.Size.Width : 0;
    }

    /// <summary>Gets what the content after a position adds to the laid out source.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The number of characters: those of text, and one for a line break or an embedded element.</returns>
    private static int SourceLengthAfter(TextPointer position) => position.GetPointerContext(LogicalDirection.Forward) switch
    {
        TextPointerContext.Text => position.GetTextRunLength(LogicalDirection.Forward),
        TextPointerContext.ElementStart when position.GetAdjacentElement(LogicalDirection.Forward) is LineBreak or InlineUIContainer { Child: not null } => 1,
        _ => 0,
    };

    /// <summary>Converts a position into its offset in the laid out source.</summary>
    /// <param name="position">The position inside this text block.</param>
    /// <returns>The offset.</returns>
    private int SourceOffsetOf(TextPointer position)
    {
        var target = position.SymbolOffset;
        var offset = 0;
        for (var current = ContentStart; current is not null && current.SymbolOffset < target; current = current.GetNextContextPosition(LogicalDirection.Forward))
        {
            offset += Math.Min(SourceLengthAfter(current), target - current.SymbolOffset);
        }

        return offset;
    }

    /// <summary>Converts an offset in the laid out source into a position that belongs to the content after it.</summary>
    /// <param name="offset">The offset.</param>
    /// <returns>The position.</returns>
    private TextPointer PositionAtSourceOffset(int offset)
    {
        var container = GetTextContainer();
        var remaining = offset;
        for (var current = ContentStart; current is not null; current = current.GetNextContextPosition(LogicalDirection.Forward))
        {
            var length = SourceLengthAfter(current);
            if (remaining <= 0 && length > 0)
            {
                return TextPointer.CreateSymbol(container, current.SymbolOffset);
            }

            if (remaining < length)
            {
                return TextPointer.CreateSymbol(container, current.SymbolOffset + remaining);
            }

            remaining -= length;
        }

        return TextPointer.CreateSymbol(container, container.GetSnapshot().SymbolCount);
    }
}
