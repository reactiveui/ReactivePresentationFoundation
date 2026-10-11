// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Media;

namespace System.Windows.Controls;

/// <content>Resolves the bidirectional levels of each line and the boundaries at which its ranges are split.</content>
public partial class TextBlock
{
    /// <summary>Holds the levels of one line after rule L1, and the sorted positions where fragments must end.</summary>
    private sealed class InlineLineSplit
    {
        /// <summary>The line start.</summary>
        private readonly int _start;

        /// <summary>The levels of the line's code units, or null when every level is zero.</summary>
        private readonly byte[]? _levels;

        /// <summary>The absolute positions where a fragment must end.</summary>
        private readonly List<int> _boundaries;

        /// <summary>Initializes a new instance of the <see cref="InlineLineSplit"/> class.</summary>
        /// <param name="start">The line start.</param>
        /// <param name="levels">The levels of the line, or null.</param>
        /// <param name="boundaries">The sorted absolute boundaries.</param>
        private InlineLineSplit(int start, byte[]? levels, List<int> boundaries)
        {
            _start = start;
            _levels = levels;
            _boundaries = boundaries;
        }

        /// <summary>Gets a value indicating whether the line has resolved levels.</summary>
        internal bool HasLevels => _levels is not null;

        /// <summary>Resolves a line, or returns null when the line needs neither levels nor justification boundaries.</summary>
        /// <param name="text">The combined content.</param>
        /// <param name="start">The line start.</param>
        /// <param name="end">The line end.</param>
        /// <param name="defaultStyle">The host appearance, which carries the paragraph direction and alignment.</param>
        /// <returns>The split, or null.</returns>
        internal static InlineLineSplit? Create(string text, int start, int end, InlineLayoutStyle defaultStyle)
        {
            var rightToLeft = defaultStyle.Direction == FlowDirection.RightToLeft;
            var justify = defaultStyle.ParagraphAlignment == TextAlignment.Justify;
            var levels = ResolveLineLevels(text, start, end, rightToLeft);
            if (levels is null && !justify)
            {
                return null;
            }

            List<int> boundaries = [];
            for (var index = start + 1; index < end; index++)
            {
                var levelChange = levels is not null && levels[index - start] != levels[index - start - 1];
                var spaceChange = justify && char.IsWhiteSpace(text[index]) != char.IsWhiteSpace(text[index - 1]);
                if (levelChange || spaceChange)
                {
                    boundaries.Add(index);
                }
            }

            return new(start, levels, boundaries);
        }

        /// <summary>Gets the level at a position of the line.</summary>
        /// <param name="position">The absolute position.</param>
        /// <returns>The level.</returns>
        internal byte LevelAt(int position) => _levels?[position - _start] ?? Bidi.LeftToRightLevel;

        /// <summary>Gets the end of the segment that starts at a position.</summary>
        /// <param name="position">The segment start.</param>
        /// <param name="limit">The end of the appearance range.</param>
        /// <returns>The first boundary after the position, or the limit.</returns>
        internal int NextBoundary(int position, int limit)
        {
            foreach (var boundary in _boundaries)
            {
                if (boundary > position)
                {
                    return Math.Min(boundary, limit);
                }
            }

            return limit;
        }

        /// <summary>Resolves the levels of the paragraph of a line and applies rule L1 to the line.</summary>
        /// <param name="text">The combined content.</param>
        /// <param name="start">The line start.</param>
        /// <param name="end">The line end.</param>
        /// <param name="rightToLeft">Whether the paragraph runs from right to left.</param>
        /// <returns>The levels of the line, or null when every level is zero.</returns>
        private static byte[]? ResolveLineLevels(string text, int start, int end, bool rightToLeft)
        {
            var paragraphStart = start;
            while (paragraphStart > 0 && text[paragraphStart - 1] is not ('\n' or '\r'))
            {
                paragraphStart--;
            }

            var paragraphEnd = Math.Max(end, GetInlineParagraphEnd(text, start));
            var paragraph = text.AsSpan(paragraphStart, paragraphEnd - paragraphStart);
            if (!Bidi.RequiresAnalysis(paragraph, rightToLeft))
            {
                return null;
            }

            var levels = Bidi.GetLevels(paragraph, rightToLeft).AsSpan(start - paragraphStart, end - start).ToArray();
            Bidi.ResetWhitespaceLevels(text.AsSpan(start, end - start), levels, rightToLeft ? Bidi.RightToLeftLevel : Bidi.LeftToRightLevel);
            return levels;
        }
    }
}
