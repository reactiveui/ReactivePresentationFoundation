// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>The hyphenation opportunities of a piece of text, as sorted character indices where a hyphen may stand before the character.</summary>
/// <param name="length">The number of characters analyzed.</param>
/// <param name="positions">The sorted break positions.</param>
internal sealed class HyphenationBreaks(int length, int[] positions) : TextLexicalBreaks
{
    /// <inheritdoc/>
    internal override int Length => length;

    /// <inheritdoc/>
    internal override int GetNextBreak(int currentIndex)
    {
        foreach (var position in positions)
        {
            if (position > currentIndex)
            {
                return position;
            }
        }

        return -1;
    }

    /// <inheritdoc/>
    internal override int GetPreviousBreak(int currentIndex)
    {
        for (var index = positions.Length - 1; index >= 0; index--)
        {
            if (positions[index] <= currentIndex)
            {
                return positions[index];
            }
        }

        return -1;
    }
}
