// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;
using RPF.Media;

namespace System.Windows.Controls;

/// <summary>Breaks the words of wrapped text with a hyphen where <see cref="IsHyphenationEnabled"/> asks for it.</summary>
public partial class TextBlock
{
    /// <summary>The text of the hyphen a hyphenated line ends with.</summary>
    private const string InlineHyphen = "-";

    /// <summary>Finds the bounds of the word around an offset.</summary>
    /// <param name="text">The combined content.</param>
    /// <param name="offset">An offset inside or at the start of the word.</param>
    /// <param name="wordStart">The first offset of the word.</param>
    /// <param name="wordEnd">The exclusive end of the word.</param>
    private static void FindInlineWord(string text, int offset, out int wordStart, out int wordEnd)
    {
        wordStart = offset;
        while (wordStart > 0 && HyphenationPatternSet.IsWordCharacter(text[wordStart - 1]))
        {
            wordStart--;
        }

        wordEnd = offset;
        while (wordEnd < text.Length && HyphenationPatternSet.IsWordCharacter(text[wordEnd]))
        {
            wordEnd++;
        }
    }

    /// <summary>Picks the last hyphenation opportunity before an offset where the head of the word and a hyphen still fit the line.</summary>
    /// <param name="paragraph">The paragraph being wrapped.</param>
    /// <param name="start">The start of the element that overflows the line.</param>
    /// <param name="wordStart">The first offset of the word.</param>
    /// <param name="breaks">The hyphenation opportunities relative to the word.</param>
    /// <returns>The offset where the line ends, or -1 when no opportunity fits.</returns>
    private static int PickInlineHyphenBreak(InlineParagraphLayout paragraph, int start, int wordStart, int[] breaks)
    {
        for (var index = breaks.Length - 1; index >= 0; index--)
        {
            var position = wordStart + breaks[index];
            if (position <= paragraph.LineStart)
            {
                break;
            }

            if (position <= start && FitsWithInlineHyphen(paragraph, position))
            {
                return position;
            }
        }

        return -1;
    }

    /// <summary>Checks that a line up to a position and the hyphen that ends it fit the width of the paragraph.</summary>
    /// <param name="paragraph">The paragraph being wrapped.</param>
    /// <param name="position">The position where the line would end.</param>
    /// <returns>Whether the line fits.</returns>
    private static bool FitsWithInlineHyphen(InlineParagraphLayout paragraph, int position)
    {
        var width = MeasureInlineWidth(paragraph.Text, paragraph.LineStart, position, paragraph.Ranges);
        var style = FindInlineRange(paragraph.Ranges, position - 1)?.Style ?? paragraph.DefaultStyle;
        width += TextRunServices.Measure(InlineHyphen, style.Size, style.Typeface, style.GetShapingOptions(null)).Width;
        return width <= paragraph.Width;
    }

    /// <summary>Finds the range of appearance that holds an offset of the combined content.</summary>
    /// <param name="ranges">The captured appearance ranges.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The range, or null.</returns>
    private static InlineLayoutRange? FindInlineRange(List<InlineLayoutRange> ranges, int offset)
    {
        for (var index = 0; index < ranges.Count; index++)
        {
            if (offset >= ranges[index].Start && offset < ranges[index].End)
            {
                return ranges[index];
            }
        }

        return null;
    }

    /// <summary>Appends the hyphen that ends a line broken inside a word, with the appearance of the text before it.</summary>
    /// <param name="line">The line being built.</param>
    /// <param name="range">The last range of text on the line.</param>
    /// <param name="end">The source offset where the line ends.</param>
    /// <returns>The descent of the hyphen below the baseline.</returns>
    private static double AddInlineHyphen(InlineLayoutLine line, InlineLayoutRange range, int end)
    {
        var options = range.Style.GetShapingOptions(null);
        var formatted = CreateInlineFragmentText(InlineHyphen, range, options)!;
        var (size, baseline) = MeasureInlineFragment(formatted, range, options);
        line.Fragments.Add(new(formatted, null, null, size, baseline, line.Width, range.Style.Background)
        {
            Start = end,
            End = end,
            Alignment = range.Style.Alignment,
            Effects = range.Effects,

            // The hyphen has the level of the paragraph, so that it ends a right-to-left line at its left edge.
            Level = line.RightToLeft ? Bidi.RightToLeftLevel : Bidi.LeftToRightLevel,
        });
        line.Width += size.Width;
        line.Baseline = Math.Max(line.Baseline, baseline);
        return size.Height - baseline;
    }

    /// <summary>Breaks a line inside the word that overflows it, at the last hyphenation opportunity where the head of the word and a hyphen still fit.</summary>
    /// <param name="paragraph">The paragraph being wrapped.</param>
    /// <param name="start">The start of the element that overflows the line.</param>
    /// <returns>Whether the line was broken inside the word.</returns>
    private bool TryHyphenateInlineOverflow(InlineParagraphLayout paragraph, int start)
    {
        if (!paragraph.DefaultStyle.IsHyphenationEnabled)
        {
            return false;
        }

        var text = paragraph.Text;
        FindInlineWord(text, start, out var wordStart, out var wordEnd);
        if (wordEnd == wordStart || FindInlineRange(paragraph.Ranges, wordStart) is not { Container: null } range)
        {
            return false;
        }

        var breaks = LineHyphenation.FindWordBreaks(text[wordStart..wordEnd], range.Style.Culture, PatternHyphenator.Instance);
        var position = PickInlineHyphenBreak(paragraph, start, wordStart, breaks);
        if (position < 0)
        {
            return false;
        }

        AddInlineLine(text, paragraph.LineStart, position, paragraph.Ranges, paragraph.DefaultStyle, paragraph.Lines, hyphen: true);
        paragraph.LineStart = position;
        paragraph.LastBreak = position;
        return true;
    }
}
