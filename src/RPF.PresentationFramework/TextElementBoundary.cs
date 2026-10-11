// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Finds the text element (grapheme) boundary that an offset of a text rounds to, without parsing the whole text.</summary>
internal static class TextElementBoundary
{
    /// <summary>The length of the paragraph break that ends the text of every document.</summary>
    private const int TrailingBreakLength = 2;

    /// <summary>The first UTF-16 unit that can extend, join or prepend to a text element.</summary>
    /// <remarks>Everything below it breaks from its neighbors, apart from a carriage return followed by a line feed.</remarks>
    private const char FirstJoiningUnit = '̀';

    /// <summary>Rounds an offset to a text element boundary.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The UTF-16 offset.</param>
    /// <param name="forward">Whether to round forward, otherwise backward.</param>
    /// <returns>The offset itself at a text element start, otherwise the next start when rounding forward, or the start of the element holding the offset.</returns>
    internal static int Find(string text, int position, bool forward)
    {
        if (position == text.Length)
        {
            return position;
        }

        if (position <= 0)
        {
            return 0;
        }

        if (position > text.Length)
        {
            return FindBeyondEnd(text, forward);
        }

        var start = position;
        while (start > 0 && !IsGuaranteedBreak(text[start - 1], text[start]))
        {
            start--;
        }

        if (start == position)
        {
            return position;
        }

        var previous = start;
        var index = start;
        while (index < position)
        {
            previous = index;
            index += StringInfo.GetNextTextElementLength(text.AsSpan(index));
        }

        if (index == position)
        {
            return position;
        }

        return forward ? index : previous;
    }

    /// <summary>Gets the length of the text of the editor, which is the projection of a snapshot without its final paragraph break.</summary>
    /// <param name="snapshot">The snapshot that projects the text.</param>
    /// <returns>The length of the text.</returns>
    internal static int TextLength(TextSymbolSnapshot snapshot)
    {
        var length = snapshot.Utf16Length;
        return EndsWithBreak(snapshot, length) ? length - TrailingBreakLength : length;
    }

    /// <summary>Rounds an offset that sits between two units that always break, reading just those units from the projection of a symbol snapshot instead of the text.</summary>
    /// <param name="snapshot">The snapshot that projects the text.</param>
    /// <param name="position">The UTF-16 offset.</param>
    /// <param name="result">The offset itself when it is an element boundary that the units around it prove.</param>
    /// <returns>Whether the offset was resolved, otherwise the whole text is needed.</returns>
    internal static bool TryFind(TextSymbolSnapshot snapshot, int position, out int result)
    {
        result = position;
        var length = snapshot.Utf16Length;
        if (position <= 0)
        {
            result = 0;
            return true;
        }

        return position + TrailingBreakLength >= length
            ? position + TrailingBreakLength == length && EndsWithBreak(snapshot, length)
            : snapshot.TryGetProjectedCharacter(position - 1, out var before) && snapshot.TryGetProjectedCharacter(position, out var after) && IsGuaranteedBreak(before, after);
    }

    /// <summary>Rounds an offset behind the end of the text, which is the end when rounding forward and the start of the last text element otherwise.</summary>
    /// <param name="text">The text.</param>
    /// <param name="forward">Whether to round forward.</param>
    /// <returns>The offset.</returns>
    private static int FindBeyondEnd(string text, bool forward)
    {
        if (forward || text.Length == 0)
        {
            return text.Length;
        }

        var start = text.Length - 1;
        while (start > 0 && !IsGuaranteedBreak(text[start - 1], text[start]))
        {
            start--;
        }

        var previous = start;
        var index = start;
        while (index < text.Length)
        {
            previous = index;
            index += StringInfo.GetNextTextElementLength(text.AsSpan(index));
        }

        return previous;
    }

    /// <summary>Checks whether the projection ends with a carriage return and a line feed, which the text of the editor leaves out.</summary>
    /// <param name="snapshot">The snapshot that projects the text.</param>
    /// <param name="length">The length of the projection.</param>
    /// <returns>Whether the last two units are the paragraph break.</returns>
    private static bool EndsWithBreak(TextSymbolSnapshot snapshot, int length) =>
        snapshot.TryGetProjectedCharacter(length - TrailingBreakLength, out var first) && first == '\r' &&
        snapshot.TryGetProjectedCharacter(length - 1, out var second) && second == '\n';

    /// <summary>Checks whether a text element boundary lies between two UTF-16 units whatever the text around them is.</summary>
    /// <param name="before">The unit before the boundary.</param>
    /// <param name="after">The unit after the boundary.</param>
    /// <returns>Whether the units are both below the first combining unit and are no carriage return followed by a line feed.</returns>
    private static bool IsGuaranteedBreak(char before, char after) =>
        before < FirstJoiningUnit && after < FirstJoiningUnit && !(before == '\r' && after == '\n');
}
