// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Media;

namespace System.Windows.Controls;

/// <summary>Collapses overflowing lines while preserving captured inline appearance.</summary>
public partial class TextBlock
{
    /// <summary>The trailing collapsing symbol used by the WPF text formatter.</summary>
    private const string InlineEllipsis = "\u2026";

    /// <summary>Remembers whether measurement excluded lines from its desired height.</summary>
    private bool _inlineHasParagraphEllipses;

    /// <summary>Stores the arranged outer height independently of the measurement constraint.</summary>
    private double _inlineTrimmingRenderHeight = double.PositiveInfinity;

    /// <summary>Finds the hard paragraph break following a line.</summary>
    /// <param name="text">The captured source.</param>
    /// <param name="start">The line start.</param>
    /// <returns>The exclusive paragraph content end.</returns>
    private static int GetInlineParagraphEnd(string text, int start)
    {
        var end = text.AsSpan(start).IndexOfAny('\r', '\n');
        return end < 0 ? text.Length : start + end;
    }

    /// <summary>Creates a symbol with host formatting and no source-inline ownership.</summary>
    /// <param name="style">The captured host appearance.</param>
    /// <returns>The measured symbol fragment.</returns>
    private static InlineLayoutFragment CreateInlineEllipsis(InlineLayoutStyle style)
    {
        var formatted = new FormattedText(InlineEllipsis, style.Culture, FlowDirection.LeftToRight, style.Typeface, style.Size, style.Foreground)
        {
            ShapingOptions = style.GetShapingOptions(null),
        };
        formatted.SetElementMetrics(style.DisplayPixelsPerDip > 0 ? TextFormattingMode.Display : TextFormattingMode.Ideal, Math.Max(style.DisplayPixelsPerDip, 1));
        var width = TextRunServices.Measure(InlineEllipsis, style.Size, style.Typeface, style.GetShapingOptions(null)).Width;
        Size size = new(width, DisplayMetrics.RoundToPixels(formatted.Height, style.DisplayPixelsPerDip));
        return new(formatted, null, null, size, DisplayMetrics.RoundToPixels(formatted.Baseline, style.DisplayPixelsPerDip), 0, null);
    }

    /// <summary>Builds text-element boundaries and removes cuts inside backend shaping clusters.</summary>
    /// <param name="text">The captured source text.</param>
    /// <param name="start">The source start.</param>
    /// <param name="end">The exclusive source end.</param>
    /// <param name="ranges">The effective shaped appearance ranges.</param>
    /// <returns>The permitted prefix ends.</returns>
    private static List<int> GetInlineCollapsingBoundaries(string text, int start, int end, List<InlineLayoutRange> ranges)
    {
        List<int> boundaries = [];
        var elements = Globalization.StringInfo.GetTextElementEnumerator(text[start..end]);
        while (elements.MoveNext())
        {
            boundaries.Add(start + elements.ElementIndex + elements.GetTextElement().Length);
        }

        foreach (var range in ranges)
        {
            var first = Math.Max(start, range.Start);
            var last = Math.Min(end, range.End);
            if (range.Container is not null || first >= last)
            {
                continue;
            }

            foreach (var cluster in TextServices.ShapeFormatted(text[first..last], range.Style.Size, range.Style.Typeface))
            {
                var clusterStart = first + cluster.Start;
                var clusterEnd = clusterStart + cluster.Length;
                _ = boundaries.RemoveAll(boundary => boundary > clusterStart && boundary < clusterEnd);
            }
        }

        return boundaries;
    }

    /// <summary>Recognizes spacing, East Asian text, embedded-object, slash and dash word ends.</summary>
    /// <param name="text">The captured source text.</param>
    /// <param name="boundary">The candidate prefix end.</param>
    /// <param name="end">The exclusive line end.</param>
    /// <returns>Whether a whole word ends here.</returns>
    private static bool IsInlineWordBoundary(string text, int boundary, int end) => boundary == end ||
        IsInlineBreakableWhitespace(text[boundary]) ||
        IsInlineEastAsianWordBoundary(text[boundary - 1], text[boundary]) ||
        IsInlineWordTerminator(text[boundary - 1]);

    /// <summary>Preserves opening punctuation and following nonstarters in native East Asian words.</summary>
    /// <param name="previous">The character before the complete text-element boundary.</param>
    /// <param name="next">The character after the complete text-element boundary.</param>
    /// <returns>Whether an East Asian word may end at the boundary.</returns>
    private static bool IsInlineEastAsianWordBoundary(char previous, char next)
    {
        const string OpeningPunctuation = "（〔［｛〈《「『【〖〘〚‘“｟«";
        const string ClosingPunctuation = "）〕］｝〉》」』】〗〙〛｠、。，．・：；？！ー々ゝゞヽヾ";
        const string SmallKana = "ぁぃぅぇぉっゃゅょゎゕゖァィゥェォッャュョヮヵヶㇰㇱㇲㇳㇴㇵㇶㇷㇸㇹㇺㇻㇼㇽㇾㇿ";
        const string JoiningQuotes = "‘“«’”»";
        var nonstarter = ClosingPunctuation.Contains(next) || SmallKana.Contains(next) || JoiningQuotes.Contains(next);
        return !OpeningPunctuation.Contains(previous) && !nonstarter &&
            (IsInlineEastAsianWordCharacter(previous) || IsInlineEastAsianWordCharacter(next) || ClosingPunctuation.Contains(previous));
    }

    /// <summary>Identifies punctuation and explicit separators that terminate a collapsing word.</summary>
    /// <param name="value">The character preceding the complete text-element boundary.</param>
    /// <returns>Whether a word ends after the character.</returns>
    private static bool IsInlineWordTerminator(char value) => value is
        '-' or '/' or '\u200B' or '\u2010' or '\u2013' or '\u2014' or '\uFFFC';

    /// <summary>Identifies the BMP ideographs and kana with native WPF collapsing boundaries.</summary>
    /// <param name="value">The UTF-16 character at a complete text-element boundary.</param>
    /// <returns>Whether the character participates in East Asian word collapsing.</returns>
    private static bool IsInlineEastAsianWordCharacter(char value) => value is
        >= '\u3041' and <= '\u3096' or >= '\u30A1' and <= '\u30FA' or
        >= '\u3400' and <= '\u4DBF' or >= '\u4E00' and <= '\u9FFF' or >= '\uF900' and <= '\uFAFF';

    /// <summary>Distinguishes breakable spacing from Unicode nonbreaking spaces.</summary>
    /// <param name="value">The UTF-16 spacing character.</param>
    /// <returns>Whether the character can delimit a word.</returns>
    private static bool IsInlineBreakableWhitespace(char value) => char.IsWhiteSpace(value) && value is not ('\u00A0' or '\u202F');

    /// <summary>Computes collapsed desired widths and retains only the displayed lines.</summary>
    /// <param name="text">The captured source content.</param>
    /// <param name="width">The content width.</param>
    /// <param name="ranges">The captured appearance ranges.</param>
    /// <param name="defaultStyle">The host appearance of the collapsing symbol.</param>
    /// <param name="lines">The formatted natural lines, replaced with displayed lines.</param>
    /// <returns>The collapsed desired content extent.</returns>
    private Size TrimInlineContent(string text, double width, List<InlineLayoutRange> ranges, InlineLayoutStyle defaultStyle, List<InlineLayoutLine> lines)
    {
        var measuring = _inlineFormattingPhase == InlineFormattingPhase.Measure;
        var height = measuring ? _inlineMeasureConstraint.Height : _inlineTrimmingRenderHeight;
        height = Math.Max(0, height - Padding.Top - Padding.Bottom);
        var desiredWidth = 0.0;
        var desiredHeight = 0.0;
        var visibleCount = 0;
        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];
            var collapsed = CollapseInlineLine(text, width, ranges, defaultStyle, line);
            lines[index] = collapsed;
            desiredWidth = Math.Max(desiredWidth, collapsed.Width);
            var advance = CalculateInlineLineAdvance(line.Height, LineHeight, LineStackingStrategy);
            if (index == 0 || (visibleCount == index && desiredHeight + advance <= height))
            {
                visibleCount = index + 1;
                desiredHeight += advance;
            }
        }

        if (measuring)
        {
            _inlineHasParagraphEllipses = visibleCount < lines.Count;
        }

        if (!_inlineHasParagraphEllipses || visibleCount == lines.Count)
        {
            return new(desiredWidth, desiredHeight);
        }

        CollapseLastVisibleInlineLine(text, width, ranges, defaultStyle, lines, visibleCount);
        lines.RemoveRange(visibleCount, lines.Count - visibleCount);
        return new(desiredWidth, desiredHeight);
    }

    /// <summary>Collapses the remaining paragraph on the last arranged visible line.</summary>
    /// <param name="text">The captured source content.</param>
    /// <param name="width">The available content width.</param>
    /// <param name="ranges">The captured appearance ranges.</param>
    /// <param name="defaultStyle">The host symbol appearance.</param>
    /// <param name="lines">The collapsed lines.</param>
    /// <param name="visibleCount">The number of displayed lines.</param>
    private void CollapseLastVisibleInlineLine(string text, double width, List<InlineLayoutRange> ranges, InlineLayoutStyle defaultStyle, List<InlineLayoutLine> lines, int visibleCount)
    {
        if (_inlineFormattingPhase == InlineFormattingPhase.Measure || visibleCount == 0)
        {
            return;
        }

        var last = lines[visibleCount - 1];
        var paragraphEnd = GetInlineParagraphEnd(text, last.Start);
        if (paragraphEnd <= last.End)
        {
            return;
        }

        List<InlineLayoutLine> remainder = [];
        AddInlineLine(text, last.Start, paragraphEnd, ranges, defaultStyle, remainder);
        var collapsed = CollapseInlineLine(text, width, ranges, defaultStyle, remainder[0]);
        collapsed.Y = last.Y;
        collapsed.Height = last.Height;
        collapsed.Baseline = last.Baseline;
        collapsed.StartsParagraph = last.StartsParagraph;
        lines[visibleCount - 1] = collapsed;
    }

    /// <summary>Reformats the retained prefix and appends a separately styled host symbol.</summary>
    /// <param name="text">The complete captured source.</param>
    /// <param name="width">The collapsed line width.</param>
    /// <param name="ranges">The effective appearance ranges.</param>
    /// <param name="defaultStyle">The host symbol appearance.</param>
    /// <param name="line">The uncollapsed line.</param>
    /// <returns>The natural line or its collapsed replacement.</returns>
    private InlineLayoutLine CollapseInlineLine(string text, double width, List<InlineLayoutRange> ranges, InlineLayoutStyle defaultStyle, InlineLayoutLine line)
    {
        var visibleEnd = TrimInlineEnd(text, line.Start, line.End);
        if (!double.IsFinite(width) || MeasureInlineWidth(text, line.Start, visibleEnd, ranges) <= width)
        {
            return line;
        }

        var symbol = CreateInlineEllipsis(defaultStyle);
        var available = Math.Max(0, width - symbol.Size.Width);
        var end = GetInlineCollapsedEnd(text, line, ranges, available);
        List<InlineLayoutLine> prefix = [];
        AddInlineLine(text, line.Start, end, ranges, defaultStyle, prefix);
        var result = prefix[0];
        var level = defaultStyle.Direction == FlowDirection.RightToLeft ? RPF.Media.Bidi.RightToLeftLevel : RPF.Media.Bidi.LeftToRightLevel;
        result.Fragments.Add(symbol with { X = result.Width, Start = end, End = end, Level = level });
        result.Width += symbol.Size.Width;
        result.Y = line.Y;
        result.StartsParagraph = line.StartsParagraph;
        result.Height = line.Height;
        result.Baseline = line.Baseline;
        return result;
    }

    /// <summary>Finds the last whole grapheme and shaped cluster that fits before the symbol.</summary>
    /// <param name="text">The captured source text.</param>
    /// <param name="line">The natural line bounds.</param>
    /// <param name="ranges">The effective appearance ranges.</param>
    /// <param name="width">The width remaining after the symbol.</param>
    /// <returns>The visible prefix end.</returns>
    private int GetInlineCollapsedEnd(string text, InlineLayoutLine line, List<InlineLayoutRange> ranges, double width)
    {
        var boundaries = GetInlineCollapsingBoundaries(text, line.Start, line.End, ranges);
        var end = line.Start;
        var wordEnd = line.Start;
        foreach (var boundary in boundaries)
        {
            var candidate = boundary;
            while (candidate > line.Start && IsInlineBreakableWhitespace(text[candidate - 1]))
            {
                candidate--;
            }

            if (MeasureInlineWidth(text, line.Start, candidate, ranges) > width)
            {
                break;
            }

            end = candidate;
            if (IsInlineWordBoundary(text, boundary, line.End))
            {
                wordEnd = candidate;
            }
        }

        return TextTrimming == TextTrimming.WordEllipsis && wordEnd > line.Start ? wordEnd : end;
    }

    /// <summary>Clips embedded objects that no longer contribute a displayed fragment.</summary>
    private void UpdateTrimmedInlineVisuals()
    {
        var children = VisualChildren;
        for (var index = 0; index < children.Count; index++)
        {
            if (children[index] is MS.Internal.Documents.UIElementIsland island)
            {
                var visible = _inlineLines.Exists(line => line.Fragments.Exists(fragment => ReferenceEquals(fragment.Container, island.Owner)));
                island.Clip = visible ? null! : new RectangleGeometry(default(Rect));
            }
        }
    }
}
