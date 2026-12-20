// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;
using MS.Internal.Text;

using InlineTextEffectCapture = System.Windows.Controls.TextEffectRenderSupport.TextEffectCapture;

namespace System.Windows.Controls;

/// <summary>Formats effective inline ranges into measured and drawable lines.</summary>
public partial class TextBlock
{
    /// <summary>Stores the current measured lines, including embedded visual positions.</summary>
    private List<InlineLayoutLine> _inlineLines = [];

    /// <summary>Retains the host fill belonging to the accepted line snapshot.</summary>
    private Brush? _inlineContentBackground;

    /// <summary>Invalidates snapshots after committed content or appearance changes.</summary>
    private ulong _inlineLayoutRevision;

    /// <summary>Fences a layout invocation after a callback starts a newer invocation.</summary>
    private ulong _inlineLayoutGeneration;

    /// <summary>Bounds recursive layout callbacks independently of snapshot retries.</summary>
    private int _inlineLayoutDepth;

    /// <summary>Resolves line stacking without changing the natural formatter metrics.</summary>
    /// <param name="naturalHeight">The line's total ascent and descent.</param>
    /// <param name="lineHeight">The captured configured line height.</param>
    /// <param name="strategy">The captured line stacking strategy.</param>
    /// <returns>The advance to the following line's origin.</returns>
    private static double CalculateInlineLineAdvance(double naturalHeight, double lineHeight, LineStackingStrategy strategy)
    {
        if (double.IsNaN(lineHeight))
        {
            return naturalHeight;
        }

        return strategy == LineStackingStrategy.BlockLineHeight ? lineHeight : Math.Max(naturalHeight, lineHeight);
    }

    /// <summary>Checks whether an embedded container starts at a text position.</summary>
    /// <param name="ranges">The styled ranges.</param>
    /// <param name="start">The text position.</param>
    /// <returns>Whether a range with a container starts there.</returns>
    private static bool HasInlineContainerAt(List<InlineLayoutRange> ranges, int start)
    {
        for (var index = 0; index < ranges.Count; index++)
        {
            if (ranges[index].Start == start && ranges[index].Container is not null)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Captures inline content without using its plain text projection for formatting.</summary>
    /// <param name="width">The available line width.</param>
    /// <returns>The complete formatted extent.</returns>
    private Size LayoutInlineContent(double width)
    {
        _inlineLayoutDepth++;
        if (_inlineLayoutDepth > InlineProjectionPassLimit)
        {
            _inlineLayoutDepth--;
            throw new InvalidOperationException("The inline content continuously reentered text layout.");
        }

        try
        {
            if (TryReuseInlineLayout(width, out var kept))
            {
                return kept;
            }

            for (var pass = 0; pass < InlineProjectionPassLimit; pass++)
            {
                if (TryLayoutInlineContent(width, out var size))
                {
                    return size;
                }
            }

            throw new InvalidOperationException("The inline content continuously changed during text layout.");
        }
        finally
        {
            _inlineLayoutDepth--;
        }
    }

    /// <summary>Publishes one layout attempt only while its source and measured children remain current.</summary>
    /// <param name="width">The available width.</param>
    /// <param name="size">The resulting extent, when current.</param>
    /// <returns>Whether the snapshot was published.</returns>
    private bool TryLayoutInlineContent(double width, out Size size)
    {
        var measurer = TextServices.Measurer;
        var generation = ++_inlineLayoutGeneration;
        var revision = _inlineLayoutRevision;
        var lineHeight = LineHeight;
        var lineStackingStrategy = LineStackingStrategy;
        var padding = Padding;
        var background = Background;
        var contentWidth = GetInlineContentWidth(width, padding);
        SynchronizeInlineVisuals(materialize: true);
        CaptureInlineLayout(out var text, out var ranges, out var defaultStyle);
        if (!MeasureInlineChildren(GetInlineChildConstraint(padding), ranges, revision, generation))
        {
            size = default;
            return false;
        }

        var lines = FormatInlineLines(text, contentWidth, ranges, defaultStyle);
        var measuredWidth = 0.0;
        var measuredHeight = 0.0;
        foreach (var line in lines)
        {
            line.Y = measuredHeight;
            measuredWidth = Math.Max(measuredWidth, line.Width);
            measuredHeight += CalculateInlineLineAdvance(line.Height, lineHeight, lineStackingStrategy);
        }

        if (TextTrimming != TextTrimming.None)
        {
            var trimmedSize = TrimInlineContent(text, contentWidth, ranges, defaultStyle, lines);
            measuredWidth = trimmedSize.Width;
            measuredHeight = trimmedSize.Height;
        }
        else if (_inlineFormattingPhase == InlineFormattingPhase.Measure)
        {
            _inlineHasParagraphEllipses = false;
        }

        ArrangeInlineLines(contentWidth, lines, defaultStyle.ParagraphAlignment);
        size = AddInlinePadding(measuredWidth, measuredHeight, padding);
        var currentLineHeight = LineHeight;
        var currentLineStackingStrategy = LineStackingStrategy;
        var lineHeightChanged = lineHeight.CompareTo(currentLineHeight) != 0;
        if (lineHeightChanged || lineStackingStrategy != currentLineStackingStrategy ||
            revision != _inlineLayoutRevision || generation != _inlineLayoutGeneration || !ranges.TrueForAll(IsInlineChildAccepted))
        {
            return false;
        }

        return CommitInlineLayout(width, new(lines, padding, background, size), revision, generation, measurer, defaultStyle.DisplayPixelsPerDip);
    }

    /// <summary>Publishes accepted drawing state and retires any previously recorded commands.</summary>
    /// <param name="lines">The accepted formatted lines.</param>
    /// <param name="padding">The accepted content inset.</param>
    /// <param name="background">The accepted host fill.</param>
    /// <param name="revision">The captured source revision.</param>
    /// <param name="generation">The current layout invocation.</param>
    /// <returns>Whether render invalidation callbacks preserved this snapshot.</returns>
    /// <remarks>Publishing the lines that are already published, with the same inset and fill, changes nothing that was recorded.</remarks>
    private bool CommitInlineDrawing(List<InlineLayoutLine> lines, Thickness padding, Brush? background, ulong revision, ulong generation)
    {
        var unchanged = ReferenceEquals(lines, _inlineLines) && padding == _inlineContentPadding && ReferenceEquals(background, _inlineContentBackground);
        _inlineLines = lines;
        _inlineContentPadding = padding;
        _inlineContentBackground = background;
        if (!unchanged)
        {
            InvalidateRenderOnly();
        }

        return revision == _inlineLayoutRevision && generation == _inlineLayoutGeneration;
    }

    /// <summary>Captures a complete text and appearance snapshot before measuring any children.</summary>
    /// <param name="text">The combined text.</param>
    /// <param name="ranges">The corresponding appearance ranges.</param>
    /// <param name="defaultStyle">The host appearance for blank lines.</param>
    private void CaptureInlineLayout(out string text, out List<InlineLayoutRange> ranges, out InlineLayoutStyle defaultStyle)
    {
        var content = new StringBuilder();
        ranges = [];
        defaultStyle = new(FontFamily, FontStyle, FontWeight, FontStretch, FontSize, Foreground, null)
        {
            Direction = FlowDirection,
            ParagraphAlignment = TextAlignment,
            Features = TypographyFeatures.Compile(this),
            Culture = DynamicPropertyReader.GetCultureInfo(this),
            Numbers = DynamicPropertyReader.GetNumberSubstitutionOrNull(this),
            Language = DynamicPropertyReader.GetShapingLanguage(this),
        };
        var decorations = CaptureInlineDecorations(TextDecorations, Foreground, []);
        var effectCapture = new InlineTextEffectCapture();
        if (_inlines is null)
        {
            AppendLayoutRange(Text ?? string.Empty, defaultStyle, null, content, ranges, decorations, effectCapture.Capture(TextEffects));
        }
        else
        {
            AppendLayoutInlines(_inlines, content, ranges, decorations, effectCapture);
        }

        defaultStyle = ApplyHostTextOptions(ranges, defaultStyle);
        text = content.ToString();
    }

    /// <summary>Measures each captured child and stops immediately when a callback supersedes this attempt.</summary>
    /// <param name="availableSize">The original full content constraint.</param>
    /// <param name="ranges">The captured appearance ranges.</param>
    /// <param name="revision">The captured source revision.</param>
    /// <param name="generation">The captured layout invocation.</param>
    /// <returns>Whether measurement completed against the same source.</returns>
    private bool MeasureInlineChildren(Size availableSize, List<InlineLayoutRange> ranges, ulong revision, ulong generation)
    {
        foreach (var range in ranges)
        {
            if (revision != _inlineLayoutRevision || generation != _inlineLayoutGeneration)
            {
                return false;
            }

            MeasureInlineChild(range.Child, availableSize);
        }

        return revision == _inlineLayoutRevision && generation == _inlineLayoutGeneration;
    }

    /// <summary>Splits explicit paragraphs before wrapping their styled ranges.</summary>
    /// <param name="text">The combined text.</param>
    /// <param name="width">The available line width.</param>
    /// <param name="ranges">The captured appearance ranges.</param>
    /// <param name="defaultStyle">The appearance of blank lines.</param>
    /// <returns>The unpublished formatted lines.</returns>
    private List<InlineLayoutLine> FormatInlineLines(string text, double width, List<InlineLayoutRange> ranges, InlineLayoutStyle defaultStyle)
    {
        List<InlineLayoutLine> lines = [];
        var paragraphStart = 0;

        // Grapheme lengths are read in place, so splitting the paragraphs allocates no string per text element.
        for (var index = 0; index < text.Length;)
        {
            var length = Globalization.StringInfo.GetNextTextElementLength(text.AsSpan(index));
            if (text.AsSpan(index, length) is "\n" or "\r" or "\r\n")
            {
                LayoutInlineParagraph(text, paragraphStart, index, width, ranges, defaultStyle, lines);
                paragraphStart = index + length;
            }

            index += length;
        }

        LayoutInlineParagraph(text, paragraphStart, text.Length, width, ranges, defaultStyle, lines);
        return lines;
    }

    /// <summary>Formats the lines of a paragraph and marks the first of them, which is the only one that does not start at a wrap.</summary>
    /// <param name="text">The combined inline content.</param>
    /// <param name="start">The paragraph start.</param>
    /// <param name="end">The paragraph end.</param>
    /// <param name="width">The available width.</param>
    /// <param name="ranges">The styled ranges.</param>
    /// <param name="defaultStyle">The appearance of empty lines.</param>
    /// <param name="lines">The unpublished formatted lines.</param>
    private void LayoutInlineParagraph(string text, int start, int end, double width, List<InlineLayoutRange> ranges, InlineLayoutStyle defaultStyle, List<InlineLayoutLine> lines)
    {
        var first = lines.Count;
        WrapInlineParagraph(text, start, end, width, ranges, defaultStyle, lines);
        if (first >= lines.Count)
        {
            return;
        }

        lines[first].StartsParagraph = true;
    }

    /// <summary>Wraps a paragraph at word boundaries, with grapheme fallback for Wrap.</summary>
    /// <param name="text">The combined inline content.</param>
    /// <param name="start">The paragraph start.</param>
    /// <param name="end">The paragraph end.</param>
    /// <param name="width">The available width.</param>
    /// <param name="ranges">The styled ranges.</param>
    /// <param name="defaultStyle">The appearance of empty lines.</param>
    /// <param name="lines">The unpublished formatted lines.</param>
    private void WrapInlineParagraph(string text, int start, int end, double width, List<InlineLayoutRange> ranges, InlineLayoutStyle defaultStyle, List<InlineLayoutLine> lines)
    {
        if (TextWrapping == TextWrapping.NoWrap || !double.IsFinite(width) || start == end)
        {
            AddInlineLine(text, start, end, ranges, defaultStyle, lines);
            return;
        }

        var paragraph = new InlineParagraphLayout(text, width, ranges, defaultStyle, lines) { LineStart = start, LastBreak = start };
        for (var elementStart = start; elementStart < end;)
        {
            var length = Globalization.StringInfo.GetNextTextElementLength(text.AsSpan(elementStart, end - elementStart));
            var embedded = length == 1 && text[elementStart] == '\uFFFC' && HasInlineContainerAt(ranges, elementStart);
            ConsiderInlineWrap(paragraph, elementStart, elementStart + length, char.IsWhiteSpace(text[elementStart]), embedded);
            elementStart += length;
        }

        if (paragraph.LineStart >= end)
        {
            return;
        }

        AddInlineLine(text, paragraph.LineStart, end, ranges, defaultStyle, lines);
    }

    /// <summary>Considers one whole grapheme or embedded object for a permitted line break.</summary>
    /// <param name="paragraph">The paragraph being wrapped.</param>
    /// <param name="start">The candidate text element start.</param>
    /// <param name="end">The candidate text element end.</param>
    /// <param name="whitespace">Whether the element is whitespace.</param>
    /// <param name="embedded">Whether the element is an embedded visual.</param>
    private void ConsiderInlineWrap(InlineParagraphLayout paragraph, int start, int end, bool whitespace, bool embedded)
    {
        if (embedded && start > paragraph.LineStart)
        {
            paragraph.LastBreak = start;
        }

        if (!whitespace && start > paragraph.LineStart && MeasureInlineWidth(paragraph.Text, paragraph.LineStart, end, paragraph.Ranges) > paragraph.Width)
        {
            BreakInlineOverflow(paragraph, start, end);
        }

        if (!whitespace && !embedded)
        {
            return;
        }

        FinishInlineCandidate(paragraph, end);
    }

    /// <summary>Breaks before an overflowing text element at the last permitted boundary.</summary>
    /// <param name="paragraph">The paragraph being wrapped.</param>
    /// <param name="start">The overflowing element start.</param>
    /// <param name="end">The overflowing element end.</param>
    private void BreakInlineOverflow(InlineParagraphLayout paragraph, int start, int end)
    {
        if (TryHyphenateInlineOverflow(paragraph, start))
        {
            return;
        }

        var split = TextWrapping == TextWrapping.Wrap ? start : paragraph.LineStart;
        if (paragraph.LastBreak > paragraph.LineStart)
        {
            split = paragraph.LastBreak;
        }

        if (split <= paragraph.LineStart)
        {
            return;
        }

        AddInlineLine(paragraph.Text, paragraph.LineStart, TrimInlineEnd(paragraph.Text, paragraph.LineStart, split), paragraph.Ranges, paragraph.DefaultStyle, paragraph.Lines);
        paragraph.LineStart = split;
        paragraph.LastBreak = split;
        if (paragraph.LineStart >= start || TextWrapping != TextWrapping.Wrap || MeasureInlineWidth(paragraph.Text, paragraph.LineStart, end, paragraph.Ranges) <= paragraph.Width)
        {
            return;
        }

        AddInlineLine(paragraph.Text, paragraph.LineStart, start, paragraph.Ranges, paragraph.DefaultStyle, paragraph.Lines);
        paragraph.LineStart = start;
        paragraph.LastBreak = start;
    }

    /// <summary>Records a word boundary and permits an overflowing whole word to end there.</summary>
    /// <param name="paragraph">The paragraph being wrapped.</param>
    /// <param name="end">The element end.</param>
    private void FinishInlineCandidate(InlineParagraphLayout paragraph, int end)
    {
        paragraph.LastBreak = end;
        if (TextWrapping != TextWrapping.WrapWithOverflow || MeasureInlineWidth(paragraph.Text, paragraph.LineStart, end, paragraph.Ranges) <= paragraph.Width)
        {
            return;
        }

        AddInlineLine(paragraph.Text, paragraph.LineStart, TrimInlineEnd(paragraph.Text, paragraph.LineStart, end), paragraph.Ranges, paragraph.DefaultStyle, paragraph.Lines);
        paragraph.LineStart = end;
    }
}
