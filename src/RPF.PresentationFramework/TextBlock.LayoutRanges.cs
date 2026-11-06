// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;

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
            inline.FontSize,
            inline.Foreground,
            inline.RenderingBackground,
            alignmentScope ?? inline.BaselineAlignment);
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
                width += range.Child?.DesiredSize.Width ?? TextServices.MeasureFormatted(text[rangeStart..rangeEnd], range.Style.Size, range.Style.Typeface).Width;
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
    private static void AddInlineLine(string text, int start, int end, List<InlineLayoutRange> ranges, InlineLayoutStyle defaultStyle, List<InlineLayoutLine> lines)
    {
        var line = new InlineLayoutLine { Start = start, End = end };
        var descent = 0.0;
        foreach (var range in ranges)
        {
            var rangeStart = Math.Max(start, range.Start);
            var rangeEnd = Math.Min(end, range.End);
            if (rangeEnd <= rangeStart)
            {
                continue;
            }

            var foreground = ResolveInlineEffectForeground(range.Style.Foreground, range.Effects);
            var formatted = range.Container is null
                ? new FormattedText(text[rangeStart..rangeEnd], Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, range.Style.Typeface, range.Style.Size, foreground)
                : null;
            var size = range.Child?.DesiredSize ?? TextServices.MeasureFormatted(formatted!.Text, range.Style.Size, range.Style.Typeface);
            var baseline = formatted?.Baseline ?? GetBaselineOffset(range.Child!);
            if (double.IsNaN(baseline))
            {
                baseline = size.Height;
            }

            var decorations = LayoutInlineDecorations(range, rangeStart, rangeEnd, formatted, size.Width, baseline);
            line.Fragments.Add(new(formatted, range.Container, range.Child, size, baseline, line.Width, range.Style.Background)
            {
                Start = rangeStart,
                End = rangeEnd,
                Content = [.. range.Content],
                Decorations = decorations,
                Alignment = range.Style.Alignment,
                Effects = range.Effects,
            });
            line.Width += size.Width;
            line.Baseline = Math.Max(line.Baseline, baseline);
            descent = Math.Max(descent, size.Height - baseline);
        }

        if (line.Fragments.Count == 0)
        {
            var emptyText = new FormattedText(" ", Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, defaultStyle.Typeface, defaultStyle.Size, defaultStyle.Foreground);
            var size = TextServices.MeasureFormatted(" ", defaultStyle.Size, defaultStyle.Typeface);
            line.Baseline = emptyText.Baseline;
            descent = size.Height - line.Baseline;
        }

        line.Height = line.Baseline + descent;
        AdjustInlineBaselineAlignment(line);
        lines.Add(line);
    }
}
