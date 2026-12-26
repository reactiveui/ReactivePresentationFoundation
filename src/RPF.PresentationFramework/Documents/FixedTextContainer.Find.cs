// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;
using System.Globalization;
using System.Text;

namespace System.Windows.Documents;

/// <content>
/// Search over the text between two positions. The searched text is read by walking the positions from the start to the end, as the find engine of WPF reads the
/// flow: the text of the runs of one paragraph follows each other without a gap, a line break stands for the edges of the blocks (paragraphs, cells, list items,
/// pages and documents) between two runs, and an image is an embedded object that no text matches. A match therefore spans runs, pages and the documents of a
/// sequence, and a pattern needs the line break to span a paragraph break. Only the text between the two positions is read.
/// </content>
internal sealed partial class FixedTextContainer
{
    /// <summary>The number of characters that one read of a text run takes at most.</summary>
    private const int ReadChunk = 256;

    /// <summary>Finds a text between two positions.</summary>
    /// <param name="pattern">The text to find.</param>
    /// <param name="flags">How to match; <see cref="FindFlags.FindInReverse"/> finds the last match.</param>
    /// <param name="culture">The culture that decides the case and the word boundaries.</param>
    /// <param name="start">The start of the part to search, a position of this container.</param>
    /// <param name="end">The end of the part to search.</param>
    /// <returns>The matching range, if present.</returns>
    internal FixedTextRange? Find(string pattern, FindFlags flags, CultureInfo culture, ITextPointer start, ITextPointer end) =>
        FindCore(pattern, flags, culture, start, end, '\n');

    /// <summary>Finds text with the boundary rules of the requesting surface.</summary>
    /// <param name="pattern">The text to find.</param>
    /// <param name="flags">The search options.</param>
    /// <param name="culture">The culture for matching.</param>
    /// <param name="start">The first position.</param>
    /// <param name="end">The last position.</param>
    /// <param name="blockSeparator">A newline for viewer searches or an object boundary for UI Automation searches.</param>
    /// <returns>The range of the match, or null when the part holds no match.</returns>
    internal FixedTextRange? FindCore(string pattern, FindFlags flags, CultureInfo culture, ITextPointer start, ITextPointer end, char blockSeparator)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(culture);
        VerifyOwned(start);
        VerifyOwned(end);
        if (pattern.Length == 0 || start.CompareTo(end) >= 0)
        {
            return null;
        }

        var text = new StringBuilder();
        List<int> offsets = [];
        var before = AppendContext(start, LogicalDirection.Backward, text, offsets, -1);
        var limit = CollectText(start, end, text, offsets, before, blockSeparator);
        var searched = text.Length;
        _ = AppendContext(end, LogicalDirection.Forward, text, offsets, limit);
        if (TextFindEngine.FindInText(text.ToString(), before, searched, pattern, flags, culture) is not { } match)
        {
            return null;
        }

        var (first, behind) = match;
        var last = behind - 1;
        var startOffset = offsets[first];
        var endOffset = text[last] == '\n' && IsBreak(offsets, last) ? offsets[last] : offsets[last] + 1;
        return new FixedTextRange(start.CreatePointer(startOffset, LogicalDirection.Backward), start.CreatePointer(endOffset, LogicalDirection.Forward));
    }

    /// <summary>Gets whether a character of the searched text is a break between blocks, which covers no symbol of its own.</summary>
    /// <param name="offsets">The offsets of the characters.</param>
    /// <param name="index">The index of the character.</param>
    /// <returns>True when the next character starts at the same offset.</returns>
    private static bool IsBreak(List<int> offsets, int index) => index + 1 >= offsets.Count || offsets[index + 1] == offsets[index];

    /// <summary>Gets whether an element starts or ends a block, which the searched text marks with a line break.</summary>
    /// <param name="type">The type of the element.</param>
    /// <returns>True for anything but an inline.</returns>
    private static bool IsBlockEdge(Type? type) => type is not null && !typeof(Inline).IsAssignableFrom(type);

    /// <summary>Reads the text between two positions with the offset of each character from the first position.</summary>
    /// <param name="start">The first position.</param>
    /// <param name="end">The last position.</param>
    /// <param name="text">Receives the characters; a line break stands between two blocks, and the separator of a run for an embedded object.</param>
    /// <param name="offsets">Receives the offset of each character; a line break has the offset of the character that follows it.</param>
    /// <param name="first">The index in the text of the first character of the part, after the character before it.</param>
    /// <param name="blockSeparator">The separator representing a structural break.</param>
    /// <returns>The number of symbols between the two positions.</returns>
    private static int CollectText(ITextPointer start, ITextPointer end, StringBuilder text, List<int> offsets, int first, char blockSeparator)
    {
        var navigator = start.CreatePointer();
        var limit = start.GetOffsetToPosition(end);
        var buffer = ArrayPool<char>.Shared.Rent(ReadChunk);
        try
        {
            var offset = 0;
            var pendingBreak = false;
            while (offset < limit)
            {
                var context = navigator.GetPointerContext(LogicalDirection.Forward);
                if (context == TextPointerContext.Text)
                {
                    var length = Math.Min(navigator.GetTextRunLength(LogicalDirection.Forward), limit - offset);
                    AppendBreak(text, offsets, offset, first, blockSeparator, ref pendingBreak);
                    AppendTextRun(navigator, length, buffer, text, offsets, offset);
                    offset += length;
                }
                else if (context == TextPointerContext.EmbeddedElement)
                {
                    AppendBreak(text, offsets, offset, first, blockSeparator, ref pendingBreak);
                    _ = text.Append(RunSeparator);
                    offsets.Add(offset);
                    _ = navigator.MoveToNextContextPosition(LogicalDirection.Forward);
                    offset++;
                }
                else if (context is TextPointerContext.ElementStart or TextPointerContext.ElementEnd)
                {
                    pendingBreak |= IsBlockEdge(navigator.GetElementType(LogicalDirection.Forward));
                    _ = navigator.MoveToNextContextPosition(LogicalDirection.Forward);
                    offset++;
                }
                else
                {
                    break;
                }
            }

            return limit;
        }
        finally
        {
            ArrayPool<char>.Shared.Return(buffer);
        }
    }

    /// <summary>Reads the characters of a text run and moves past them.</summary>
    /// <param name="navigator">The position before the run, which is moved past the characters read.</param>
    /// <param name="length">The number of characters to read.</param>
    /// <param name="buffer">The buffer to read through.</param>
    /// <param name="text">Receives the characters.</param>
    /// <param name="offsets">Receives the offset of each character.</param>
    /// <param name="offset">The offset of the first character.</param>
    private static void AppendTextRun(ITextPointer navigator, int length, char[] buffer, StringBuilder text, List<int> offsets, int offset)
    {
        for (var read = 0; read < length;)
        {
            var count = navigator.GetTextInRun(LogicalDirection.Forward, buffer, 0, Math.Min(buffer.Length, length - read));
            _ = text.Append(buffer, 0, count);
            for (var index = 0; index < count; index++)
            {
                offsets.Add(offset + read + index);
            }

            _ = navigator.MoveByOffset(count);
            read += count;
        }
    }

    /// <summary>Adds the line break of the block edges that were passed before a character, unless the text is still empty.</summary>
    /// <param name="text">The text.</param>
    /// <param name="offsets">The offsets of the characters.</param>
    /// <param name="offset">The offset of the character that follows the break.</param>
    /// <param name="first">The index of the first character of the searched part; a break before it is left out.</param>
    /// <param name="blockSeparator">The separator representing a structural break.</param>
    /// <param name="pendingBreak">Whether a block edge was passed; cleared.</param>
    private static void AppendBreak(StringBuilder text, List<int> offsets, int offset, int first, char blockSeparator, ref bool pendingBreak)
    {
        if (pendingBreak && text.Length > first)
        {
            _ = text.Append(blockSeparator);
            offsets.Add(offset);
        }

        pendingBreak = false;
    }

    /// <summary>Adds the character next to an edge of the searched part when it is text, so that the search sees whether a match at the edge is a whole word.</summary>
    /// <param name="edge">The edge.</param>
    /// <param name="direction">The direction to look in from the edge.</param>
    /// <param name="text">The text, which receives the character.</param>
    /// <param name="offsets">The offsets of the characters, which receive the offset of the character.</param>
    /// <param name="offset">The offset that the character is given.</param>
    /// <returns>The number of characters added: one, or zero when no text is next to the edge.</returns>
    private static int AppendContext(ITextPointer edge, LogicalDirection direction, StringBuilder text, List<int> offsets, int offset)
    {
        if (edge.GetPointerContext(direction) != TextPointerContext.Text)
        {
            return 0;
        }

        var buffer = ArrayPool<char>.Shared.Rent(1);
        try
        {
            if (edge.GetTextInRun(direction, buffer, 0, 1) == 0)
            {
                return 0;
            }

            _ = text.Append(buffer[0]);
        }
        finally
        {
            ArrayPool<char>.Shared.Return(buffer);
        }

        offsets.Add(offset);
        return 1;
    }
}
