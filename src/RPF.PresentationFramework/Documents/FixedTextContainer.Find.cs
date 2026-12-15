// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;

namespace System.Windows.Documents;

/// <content>
/// Search over the text of all pages. The searched text is the text that <see cref="GetText(FixedTextSpan)"/> reads: the text of the runs of one paragraph
/// follows each other without a gap, a line break stands between paragraphs, pages and documents, and an image is an embedded object that no text matches, as
/// the find engine of WPF reads the flow. A match therefore spans runs, pages and the documents of a sequence, and a pattern needs the line break to span a
/// paragraph break.
/// </content>
internal sealed partial class FixedTextContainer
{
    /// <summary>The offset that the place of a line break has: before the first character of the run that the line break leads to.</summary>
    private const int BreakOffset = -1;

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
        if (TextFindEngine.FindInText(text.ToString(), from, to, pattern, flags, culture) is not { } match)
        {
            return null;
        }

        var (first, behind) = match;

        var last = behind - 1;
        var matchStart = positions[first] with { Offset = Math.Max(0, positions[first].Offset) };
        var matchEnd = positions[last].Offset < 0 && behind < positions.Count ? positions[behind] : Next(positions[last]);
        return new FixedTextSpan(matchStart, matchEnd);
    }

    /// <summary>Gets the position behind the character at a position.</summary>
    /// <param name="position">The position of a character.</param>
    /// <returns>The position after it.</returns>
    private static FixedTextPosition Next(FixedTextPosition position) => position with { Offset = Math.Max(0, position.Offset) + 1 };

    /// <summary>Gets the index of the first character that is not before a position.</summary>
    /// <param name="positions">The position of each character of the searched text, in ascending order.</param>
    /// <param name="position">The position.</param>
    /// <returns>The index, which is the count when every character is before the position.</returns>
    private static int IndexOf(List<FixedTextPosition> positions, FixedTextPosition position)
    {
        var index = positions.BinarySearch(position);
        return index >= 0 ? index : ~index;
    }

    /// <summary>Gathers the text of all pages with the position of each character.</summary>
    /// <param name="text">Receives the characters.</param>
    /// <param name="positions">Receives the position of each character; a line break has the position before the first character of the run that it leads to.</param>
    private void CollectText(StringBuilder text, List<FixedTextPosition> positions)
    {
        for (var page = 0; page < PageCount; page++)
        {
            var runs = GetRuns(page);
            for (var index = 0; index < runs.Count; index++)
            {
                var run = runs[index];
                if (text.Length > 0 && run.Break != FixedTextBreak.None)
                {
                    _ = text.Append('\n');
                    positions.Add(new(page, index, BreakOffset));
                }

                var isText = run.Glyphs is not null;
                for (var offset = 0; offset < run.Text.Length; offset++)
                {
                    _ = text.Append(isText ? run.Text[offset] : RunSeparator);
                    positions.Add(new(page, index, offset));
                }
            }
        }
    }
}
