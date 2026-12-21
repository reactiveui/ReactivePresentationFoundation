// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;
using MS.Internal.Text;
using RPF.Media;

using InlineTextEffectCapture = System.Windows.Controls.TextEffectRenderSupport.TextEffectCapture;
using InlineTextEffectRange = System.Windows.Controls.TextEffectRenderSupport.TextEffectRange;

namespace System.Windows.Controls;

/// <summary>Captures and measures effective ranges independently of the wrapping state.</summary>
public partial class TextBlock
{
    /// <summary>Counts the start and end symbols of a text-container element.</summary>
    private const int InlineElementEdgeCount = 2;

    /// <summary>Checks the captured child identity and the validity of its measured size.</summary>
    /// <param name="range">The captured inline range.</param>
    /// <returns>Whether the captured child still represents this container.</returns>
    private static bool IsInlineChildCurrent(InlineLayoutRange range) => range.Child is null ||
        (range.Child.IsMeasureValid && ReferenceEquals(range.Container?.Child, range.Child));

    /// <summary>Captures effective run styles and actual embedded elements in logical order.</summary>
    /// <param name="inlines">The inline collection.</param>
    /// <param name="text">The combined UTF-16 content.</param>
    /// <param name="ranges">The corresponding styled ranges.</param>
    /// <param name="inheritedDecorations">Decorations contributed by enclosing scopes.</param>
    /// <param name="effectCapture">The absolute symbol position and captured effect resources.</param>
    /// <param name="inheritedAlignment">The nearest enclosing explicit alignment, if any.</param>
    private static void AppendLayoutInlines(
        InlineCollection inlines,
        StringBuilder text,
        List<InlineLayoutRange> ranges,
        InlineDecoration[] inheritedDecorations,
        InlineTextEffectCapture effectCapture,
        BaselineAlignment? inheritedAlignment = null)
    {
        foreach (var inline in inlines.SnapshotItems())
        {
            AppendLayoutInline(inline, text, ranges, inheritedDecorations, effectCapture, inheritedAlignment);
        }
    }

    /// <summary>Captures one inline's effective appearance and appends its content.</summary>
    /// <param name="inline">The current inline element.</param>
    /// <param name="text">The combined UTF-16 content.</param>
    /// <param name="ranges">The corresponding styled ranges.</param>
    /// <param name="inheritedDecorations">Decorations contributed by enclosing scopes.</param>
    /// <param name="effectCapture">The absolute symbol position and captured effect resources.</param>
    /// <param name="inheritedAlignment">The nearest enclosing explicit alignment, if any.</param>
    private static void AppendLayoutInline(
        Inline inline,
        StringBuilder text,
        List<InlineLayoutRange> ranges,
        InlineDecoration[] inheritedDecorations,
        InlineTextEffectCapture effectCapture,
        BaselineAlignment? inheritedAlignment)
    {
        var decorations = CaptureInlineDecorations(inline.TextDecorations, inline.Foreground, inheritedDecorations);
        var alignmentScope = inline.HasNonDefaultValueSource(Inline.BaselineAlignmentProperty) ? inline.BaselineAlignment : inheritedAlignment;
        if (inline is Span span)
        {
            effectCapture.Position++;
            AppendLayoutInlines(span.Inlines, text, ranges, decorations, effectCapture, alignmentScope);
            effectCapture.Position++;
            return;
        }

        var style = new InlineLayoutStyle(
            inline.FontFamily,
            inline.FontStyle,
            inline.FontWeight,
            inline.FontStretch,
            ResolveInlineFontSize(inline),
            inline.Foreground,
            inline.RenderingBackground,
            alignmentScope ?? inline.BaselineAlignment)
        {
            Features = TypographyFeatures.Compile(inline),
            Culture = DynamicPropertyReader.GetCultureInfo(inline),
            Numbers = DynamicPropertyReader.GetNumberSubstitutionOrNull(inline),
            Language = DynamicPropertyReader.GetShapingLanguage(inline),
        };
        if (inline is Run run)
        {
            AppendLayoutRun(run, style, text, ranges, decorations, effectCapture, alignmentScope);
            return;
        }

        if (inline is LineBreak)
        {
            var start = text.Length;
            AppendLayoutRange("\n", style, null, text, ranges, decorations);
            AttributeInlineContent(ranges, start, text.Length, inline);
            effectCapture.Position += InlineElementEdgeCount;
            return;
        }

        effectCapture.Position++;
        if (inline is InlineUIContainer { Child: not null } container)
        {
            var start = text.Length;
            AppendLayoutRange("\uFFFC", style, container, text, ranges, decorations);
            AttributeInlineContent(ranges, start, text.Length, inline);
            effectCapture.Position++;
        }

        effectCapture.Position++;
    }

    /// <summary>Uses the block's desktop size for unformatted text without modifying recovered inline values.</summary>
    /// <param name="inline">The content being formatted.</param>
    /// <returns>The size used for layout and drawing.</returns>
    private static double ResolveInlineFontSize(Inline inline) =>
        inline.ReadInheritanceContribution(FontSizeProperty) == InheritanceContribution.Absent &&
        inline.GetDetachedTextRoot().PhysicalParent is TextBlock host
            ? host.FontSize
            : inline.FontSize;

    /// <summary>Captures a text run while retaining its physical text-effect offsets.</summary>
    /// <param name="run">The source run.</param>
    /// <param name="style">The effective appearance.</param>
    /// <param name="text">The captured drawing text.</param>
    /// <param name="ranges">The corresponding appearance ranges.</param>
    /// <param name="decorations">The enclosing decoration scopes.</param>
    /// <param name="effectCapture">The physical effect position.</param>
    /// <param name="alignmentScope">The enclosing baseline alignment.</param>
    private static void AppendLayoutRun(
        Run run,
        InlineLayoutStyle style,
        StringBuilder text,
        List<InlineLayoutRange> ranges,
        InlineDecoration[] decorations,
        InlineTextEffectCapture effectCapture,
        BaselineAlignment? alignmentScope)
    {
        AdvanceInlineRunEdge(run, effectCapture);
        var runText = run.PhysicalText;
        var start = text.Length;
        if (!TryAppendAccessTextRun(run, style, text, ranges, decorations, effectCapture))
        {
            decorations = CaptureTransferredMnemonicDecorations(run, decorations);
            AppendLayoutRange(runText, style, null, text, ranges, decorations, effectCapture.Capture(run.TextEffects));
        }

        AttributeInlineContent(ranges, start, text.Length, run);
        effectCapture.Position += runText.Length;
        if (run.EditingSplitChild is { } child)
        {
            AppendLayoutInline(child, text, ranges, decorations, effectCapture, alignmentScope);
        }

        AdvanceInlineRunEdge(run, effectCapture);
    }

    /// <summary>Attributes source leaves after effect splitting and appearance coalescing.</summary>
    /// <param name="ranges">The captured appearance ranges.</param>
    /// <param name="start">The leaf's first UTF-16 offset.</param>
    /// <param name="end">The leaf's exclusive UTF-16 end.</param>
    /// <param name="inline">The physical leaf.</param>
    private static void AttributeInlineContent(List<InlineLayoutRange> ranges, int start, int end, Inline inline)
    {
        foreach (var range in ranges)
        {
            var first = Math.Max(start, range.Start);
            var last = Math.Min(end, range.End);
            if (first < last)
            {
                range.Content.Add(new(first, last, inline));
            }
        }
    }

    /// <summary>Counts an actual run tag while leaving bare physical text untagged.</summary>
    /// <param name="run">The captured physical character owner.</param>
    /// <param name="effectCapture">The absolute symbol position.</param>
    private static void AdvanceInlineRunEdge(Run run, InlineTextEffectCapture effectCapture)
    {
        if (run.IsHostedEditingShellExtracted)
        {
            return;
        }

        effectCapture.Position++;
    }

    /// <summary>Coalesces equal adjacent appearance so ordinary run boundaries preserve shaping.</summary>
    /// <param name="value">The text content.</param>
    /// <param name="style">The effective appearance.</param>
    /// <param name="container">The embedded child container, if any.</param>
    /// <param name="text">The combined UTF-16 content.</param>
    /// <param name="ranges">The corresponding styled ranges.</param>
    /// <param name="decorations">The ordered effective decoration scopes.</param>
    /// <param name="effectRange">The absolute symbol start and the leaf's own effects.</param>
    private static void AppendLayoutRange(
        string value,
        InlineLayoutStyle style,
        InlineUIContainer? container,
        StringBuilder text,
        List<InlineLayoutRange> ranges,
        InlineDecoration[] decorations,
        InlineTextEffectRange? effectRange = null)
    {
        if (value.Length == 0)
        {
            return;
        }

        var start = text.Length;
        _ = text.Append(value);
        AppendInlineEffectRanges(start, text.Length, style, container, ranges, decorations, effectRange);
    }

    /// <summary>Extends adjacent identical decoration scopes or appends a new slice.</summary>
    /// <param name="range">The coalesced glyph range.</param>
    /// <param name="start">The appended content start.</param>
    /// <param name="end">The appended content end.</param>
    /// <param name="decorations">The captured decoration scopes.</param>
    private static void AppendLayoutDecorationSlice(InlineLayoutRange range, int start, int end, InlineDecoration[] decorations)
    {
        if (decorations.Length == 0)
        {
            return;
        }

        if (range.Decorations.Count > 0 && range.Decorations[^1] is { } slice && slice.End == start && ReferenceEquals(slice.Decorations, decorations))
        {
            range.Decorations[^1] = slice with { End = end };
            return;
        }

        range.Decorations.Add(new(start, end, decorations));
    }

    /// <summary>Removes consumed whitespace from an automatic line break's visible extent.</summary>
    /// <param name="text">The combined content.</param>
    /// <param name="start">The line start.</param>
    /// <param name="end">The consumed line end.</param>
    /// <returns>The visible line end.</returns>
    private static int TrimInlineEnd(string text, int start, int end)
    {
        while (end > start && char.IsWhiteSpace(text[end - 1]))
        {
            end--;
        }

        return end;
    }

    /// <summary>Measures whole appearance ranges rather than summing character estimates.</summary>
    /// <param name="text">The combined content.</param>
    /// <param name="start">The candidate start.</param>
    /// <param name="end">The candidate end.</param>
    /// <param name="ranges">The effective appearance ranges.</param>
    /// <returns>The candidate advance width.</returns>
    private static double MeasureInlineWidth(string text, int start, int end, List<InlineLayoutRange> ranges)
    {
        var width = 0.0;
        foreach (var range in ranges)
        {
            var rangeStart = Math.Max(start, range.Start);
            var rangeEnd = Math.Min(end, range.End);
            if (rangeEnd > rangeStart)
            {
                width += range.Child?.DesiredSize.Width
                    ?? TextRunServices.Measure(range.Style.ShapeText(text[rangeStart..rangeEnd]), range.Style.Size, range.Style.Typeface, range.Style.GetShapingOptions(null)).Width;
            }
        }

        return width;
    }

    /// <summary>Creates retained draw fragments and a shared baseline for a measured line.</summary>
    /// <param name="text">The combined content.</param>
    /// <param name="start">The line start.</param>
    /// <param name="end">The line end.</param>
    /// <param name="ranges">The effective appearance ranges.</param>
    /// <param name="defaultStyle">The appearance of an empty line.</param>
    /// <param name="lines">The unpublished formatted lines.</param>
    /// <param name="hyphen">Whether the line ends inside a word, with a hyphen.</param>
    private static void AddInlineLine(
        string text,
        int start,
        int end,
        List<InlineLayoutRange> ranges,
        InlineLayoutStyle defaultStyle,
        List<InlineLayoutLine> lines,
        bool hyphen = false)
    {
        var line = new InlineLayoutLine { Start = start, End = end, RightToLeft = defaultStyle.Direction == FlowDirection.RightToLeft };
        var split = InlineLineSplit.Create(text, start, end, defaultStyle);
        var descent = 0.0;
        InlineLayoutRange? last = null;
        foreach (var range in ranges)
        {
            descent = Math.Max(descent, AddInlineRangeFragments(text, line, range, Math.Max(start, range.Start), Math.Min(end, range.End), split));
            last = range.Container is null && Math.Max(start, range.Start) < Math.Min(end, range.End) ? range : last;
        }

        if (hyphen && last is not null)
        {
            descent = Math.Max(descent, AddInlineHyphen(line, last, end));
        }

        if (line.Fragments.Count == 0)
        {
            var emptyText = new FormattedText(" ", defaultStyle.Culture, FlowDirection.LeftToRight, defaultStyle.Typeface, defaultStyle.Size, defaultStyle.Foreground);
            emptyText.SetElementMetrics(defaultStyle.DisplayPixelsPerDip > 0 ? TextFormattingMode.Display : TextFormattingMode.Ideal, Math.Max(defaultStyle.DisplayPixelsPerDip, 1));
            line.Baseline = DisplayMetrics.RoundToPixels(emptyText.Baseline, defaultStyle.DisplayPixelsPerDip);
            descent = DisplayMetrics.RoundToPixels(emptyText.Height, defaultStyle.DisplayPixelsPerDip) - line.Baseline;
        }

        line.Height = line.Baseline + descent;
        AdjustInlineBaselineAlignment(line);
        lines.Add(line);
    }

    /// <summary>Adds the fragments of the part of an appearance range on a line, split at the boundaries of the line.</summary>
    /// <param name="text">The combined content.</param>
    /// <param name="line">The line being built.</param>
    /// <param name="range">The appearance range.</param>
    /// <param name="start">The start of the part on the line.</param>
    /// <param name="end">The end of the part on the line.</param>
    /// <param name="split">The levels and boundaries of the line, or null.</param>
    /// <returns>The largest descent below the baseline, or zero.</returns>
    private static double AddInlineRangeFragments(string text, InlineLayoutLine line, InlineLayoutRange range, int start, int end, InlineLineSplit? split)
    {
        var descent = 0.0;
        while (start < end)
        {
            var segmentEnd = split?.NextBoundary(start, end) ?? end;
            descent = Math.Max(descent, AddInlineFragment(text, line, range, start, segmentEnd, split));
            start = segmentEnd;
        }

        return descent;
    }

    /// <summary>Creates the glyph text of a fragment, or null for an embedded object.</summary>
    /// <param name="text">The text of the fragment.</param>
    /// <param name="range">The appearance range.</param>
    /// <param name="options">The direction and features.</param>
    /// <returns>The formatted text, or null.</returns>
    private static FormattedText? CreateInlineFragmentText(string text, InlineLayoutRange range, in TextShapingOptions options)
    {
        if (range.Container is not null)
        {
            return null;
        }

        var foreground = ResolveInlineEffectForeground(range.Style.Foreground, range.Effects);
        var formatted = new FormattedText(text, range.Style.Culture, FlowDirection.LeftToRight, range.Style.Typeface, range.Style.Size, foreground)
        {
            ShapingOptions = options,
        };
        if (range.Style.Numbers is { } numbers)
        {
            formatted.SetNumberSubstitution(numbers);
        }

        if (options.DisplayPixelsPerDip > 0)
        {
            formatted.SetElementMetrics(TextFormattingMode.Display, options.DisplayPixelsPerDip);
        }

        return formatted;
    }

    /// <summary>Measures the size and baseline of a fragment, rounded to whole device pixels in display mode.</summary>
    /// <param name="formatted">The glyph text of the fragment, or null for an embedded object.</param>
    /// <param name="range">The appearance range.</param>
    /// <param name="options">The shaping options of the fragment.</param>
    /// <returns>The size and the baseline relative to the top.</returns>
    private static (Size Size, double Baseline) MeasureInlineFragment(FormattedText? formatted, InlineLayoutRange range, in TextShapingOptions options)
    {
        // The height and the baseline both come from the text that draws the fragment, so that its glyphs sit on the line it reserves.
        var size = range.Child?.DesiredSize ?? new(TextRunServices.Measure(range.Style.ShapeText(formatted!.Text), range.Style.Size, range.Style.Typeface, options).Width, formatted.Height);
        var baseline = formatted?.Baseline ?? GetBaselineOffset(range.Child!);
        if (formatted is not null && options.DisplayPixelsPerDip > 0)
        {
            size = new(size.Width, DisplayMetrics.RoundToPixels(size.Height, options.DisplayPixelsPerDip));
            baseline = DisplayMetrics.RoundToPixels(baseline, options.DisplayPixelsPerDip);
        }

        return (size, double.IsNaN(baseline) ? size.Height : baseline);
    }

    /// <summary>Adds the fragment of one appearance range segment, shaped in the direction of its level.</summary>
    /// <param name="text">The combined content.</param>
    /// <param name="line">The line being built.</param>
    /// <param name="range">The appearance range.</param>
    /// <param name="start">The segment start.</param>
    /// <param name="end">The segment end.</param>
    /// <param name="split">The levels and boundaries of the line, or null when the line needs neither.</param>
    /// <returns>The descent of the fragment below its baseline.</returns>
    private static double AddInlineFragment(string text, InlineLayoutLine line, InlineLayoutRange range, int start, int end, InlineLineSplit? split)
    {
        var level = split?.LevelAt(start) ?? 0;
        var options = range.Style.GetShapingOptions(split?.HasLevels == true ? Bidi.IsRightToLeft(level) : null);
        var formatted = CreateInlineFragmentText(text[start..end], range, options);
        var (size, baseline) = MeasureInlineFragment(formatted, range, options);
        var decorations = LayoutInlineDecorations(range, start, end, formatted, size.Width, baseline);
        line.Fragments.Add(new(formatted, range.Container, range.Child, size, baseline, line.Width, range.Style.Background)
        {
            Start = start,
            End = end,
            Content = [.. range.Content],
            Decorations = decorations,
            Alignment = range.Style.Alignment,
            Effects = range.Effects,
            Level = level,
        });
        line.Width += size.Width;
        line.Baseline = Math.Max(line.Baseline, baseline);
        return size.Height - baseline;
    }
}
