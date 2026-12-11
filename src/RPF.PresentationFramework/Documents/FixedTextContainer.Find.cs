// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;

namespace System.Windows.Documents;

/// <content>Search over the text of all pages.</content>
internal sealed partial class FixedTextContainer
{
    /// <summary>Finds a text in a part of the document.</summary>
    /// <param name="pattern">The text to find.</param>
    /// <param name="flags">How to match; <see cref="FindFlags.FindInReverse"/> finds the last match.</param>
    /// <param name="culture">The culture that decides the case and the word boundaries.</param>
    /// <param name="start">The start of the part to search.</param>
    /// <param name="end">The end of the part to search.</param>
    /// <returns>The range of the match, or null when the part holds no match.</returns>
    internal FixedTextSpan? FindSpan(string pattern, FindFlags flags, CultureInfo culture, FixedTextPosition start, FixedTextPosition end)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(culture);
        if (pattern.Length == 0 || start >= end)
        {
            return null;
        }

        var text = new StringBuilder();
        List<FixedTextPosition> positions = [];
        CollectText(text, positions);
        var from = IndexOf(positions, start);
        var to = IndexOf(positions, end);
        var found = TextFindEngine.FindInText(text.ToString(), from, to, pattern, flags, culture);
        return found is { } match ? new FixedTextSpan(positions[match.Start], Next(positions[match.End - 1])) : null;
    }

    /// <summary>Gets the position behind the character at a position.</summary>
    /// <param name="position">The position of a character.</param>
    /// <returns>The position after it.</returns>
    private static FixedTextPosition Next(FixedTextPosition position) => position with { Offset = position.Offset + 1 };

    /// <summary>Gets the index of the first character that is not before a position.</summary>
    /// <param name="positions">The position of each character of the searched text.</param>
    /// <param name="position">The position.</param>
    /// <returns>The index, which is the count when every character is before the position.</returns>
    private static int IndexOf(List<FixedTextPosition> positions, FixedTextPosition position)
    {
        var index = 0;
        while (index < positions.Count && positions[index] < position)
        {
            index++;
        }

        return index;
    }

    /// <summary>Gathers the text of all pages with the position of each character.</summary>
    /// <param name="text">Receives the characters, with a separator between runs.</param>
    /// <param name="positions">Receives the position of each character.</param>
    private void CollectText(StringBuilder text, List<FixedTextPosition> positions)
    {
        for (var page = 0; page < PageCount; page++)
        {
            var runs = GetRuns(page);
            for (var index = 0; index < runs.Count; index++)
            {
                var run = runs[index];
                for (var offset = 0; offset < run.Text.Length; offset++)
                {
                    _ = text.Append(run.Text[offset]);
                    positions.Add(new(page, index, offset));
                }

                _ = text.Append(RunSeparator);
                positions.Add(new(page, index, run.Text.Length));
            }
        }
    }
}
