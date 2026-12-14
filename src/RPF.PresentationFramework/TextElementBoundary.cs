// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Controls;

/// <summary>Finds the text element (grapheme) boundary that an offset of a text rounds to, without parsing the whole text.</summary>
internal static class TextElementBoundary
{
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

    /// <summary>Checks whether a text element boundary lies between two UTF-16 units whatever the text around them is.</summary>
    /// <param name="before">The unit before the boundary.</param>
    /// <param name="after">The unit after the boundary.</param>
    /// <returns>Whether the units are both below the first combining unit and are no carriage return followed by a line feed.</returns>
    private static bool IsGuaranteedBreak(char before, char after) =>
        before < FirstJoiningUnit && after < FirstJoiningUnit && !(before == '\r' && after == '\n');
}
