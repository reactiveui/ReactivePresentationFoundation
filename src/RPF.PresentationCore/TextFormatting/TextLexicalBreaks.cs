// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextLexicalBreaks.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>The lexical breaks of a piece of text, as a lexical service produces them (internal in WPF).</summary>
internal abstract class TextLexicalBreaks
{
    /// <summary>Gets the number of characters the breaks describe.</summary>
    internal abstract int Length { get; }

    /// <summary>Gets the break position after the character at an index (a break after a character is the index of that character plus one).</summary>
    /// <param name="currentIndex">The character index.</param>
    /// <returns>The character index of the next break, or a negative value when there is none.</returns>
    internal abstract int GetNextBreak(int currentIndex);

    /// <summary>Gets the break position before the character at an index (a break before a character is the index of that character).</summary>
    /// <param name="currentIndex">The character index.</param>
    /// <returns>The character index of the previous break, or a negative value when there is none.</returns>
    internal virtual int GetPreviousBreak(int currentIndex)
    {
        var previous = -1;
        for (var next = GetNextBreak(-1); next >= 0 && next <= currentIndex; next = GetNextBreak(next))
        {
            previous = next;
        }

        return previous;
    }
}
