// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/TextMetrics.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>Turns the segments chosen by the line breaker into a finished line layout: trailing white space, justification, visual order, alignment and metrics.</summary>
internal static partial class LineBuilder
{
    /// <summary>The fraction of the free width that goes before centered content.</summary>
    private const double CenterFraction = 0.5;

    /// <summary>Builds the layout of a line.</summary>
    /// <param name="context">The line context.</param>
    /// <param name="result">The segments of the line.</param>
    /// <param name="initialScopes">The modifier scopes open at the start of the line.</param>
    /// <returns>The layout.</returns>
    internal static LineLayout Build(LineContext context, in BreakResult result, TextModifier[] initialScopes)
    {
        var segments = result.Segments;
        var paragraphLevel = context.IsRightToLeft ? Bidi.RightToLeftLevel : Bidi.LeftToRightLevel;
        AssignMarkerLevels(segments, paragraphLevel);
        var trailing = MeasureTrailing(segments);
        var contentWidth = SumWidths(segments) - trailing.Width;
        var symbol = context.CollapsingSymbol ?? result.Hyphen;
        var symbolWidth = SumWidths(symbol);
        contentWidth += JustifyWidth(context, result, trailing, contentWidth + (result.Hyphen is null ? 0 : symbolWidth)) + symbolWidth;
        SplitTrailing(segments, ref trailing, paragraphLevel);
        var layout = new LineLayout
        {
            Units = context.Units,
            Paragraph = context.Paragraph,
            Segments = segments,
            FlowOrder = PlaceSegments(segments, context.IsRightToLeft),
            FirstIndex = context.FirstIndex,
            ParagraphWidth = context.ParagraphWidth,
            TextStart = context.TextIndent,
            ContentWidth = contentWidth,
            TrailingWidth = trailing.Width,
            TrailingLength = trailing.Length,
            TrailingSegment = trailing.Segment,
            PixelsPerDip = context.Source.PixelsPerDip,
            Marker = context.Marker,
            Symbol = symbol,
            DependentLength = result.DependentLength,
            IsTruncated = result.IsTruncated,
            SymbolWidth = symbolWidth,
        };
        foreach (var segment in segments)
        {
            layout.Length += segment.Length;
        }

        layout.NewlineLength = segments.Count > 0 && segments[^1].Kind == LineSegmentKind.EndOfLine ? segments[^1].Length : 0;
        layout.ContentStart = GetContentStart(context, contentWidth);
        ComputeMetrics(context, layout);
        layout.HasOverflowed = context.CollapsingSymbol is null && context.ParagraphWidth > 0
            && context.Units.ToReal(contentWidth + layout.TextStart) > context.Units.ToReal(context.ParagraphWidth);
        layout.Break = GetBreak(segments, initialScopes, result.IsTerminated);
        return layout;
    }

    /// <summary>Adds up the advances of segments.</summary>
    /// <param name="segments">The segments, or null.</param>
    /// <returns>The total advance in ideal units.</returns>
    internal static int SumWidths(List<LineSegment>? segments)
    {
        var total = 0;
        foreach (var segment in segments ?? [])
        {
            total += segment.Width;
        }

        return total;
    }

    /// <summary>Computes the modifier scopes that are open at the end of the line.</summary>
    /// <param name="segments">The segments of the line.</param>
    /// <param name="initialScopes">The scopes open at the start of the line.</param>
    /// <param name="terminated">Whether the line ends with a terminator.</param>
    /// <returns>The line break, or null when no scope continues.</returns>
    internal static TextLineBreak? GetBreak(List<LineSegment> segments, TextModifier[] initialScopes, bool terminated)
    {
        List<TextModifier> open = [.. initialScopes];
        foreach (var segment in segments)
        {
            if (segment.Kind == LineSegmentKind.Modifier)
            {
                open.Add((TextModifier)segment.Run);
            }
            else if (segment.Kind == LineSegmentKind.EndOfSegment && open.Count > 0)
            {
                open.RemoveAt(open.Count - 1);
            }
        }

        var endsParagraph = terminated && segments.Count > 0 && segments[^1].Run is TextEndOfParagraph;
        return open.Count == 0 || endsParagraph ? null : new([.. open]);
    }

    /// <summary>Gives zero width segments the level of the content before them so they do not split a reordered run.</summary>
    /// <param name="segments">The segments.</param>
    /// <param name="paragraphLevel">The paragraph level.</param>
    private static void AssignMarkerLevels(List<LineSegment> segments, byte paragraphLevel)
    {
        var level = paragraphLevel;
        foreach (var segment in segments)
        {
            if (segment.Kind is LineSegmentKind.Hidden or LineSegmentKind.Modifier or LineSegmentKind.EndOfSegment)
            {
                segment.Level = level;
            }
            else if (segment.Kind == LineSegmentKind.EndOfLine)
            {
                segment.Level = paragraphLevel;
            }
            else
            {
                level = segment.Level;
            }
        }
    }

    /// <summary>Computes the distance from the start edge of the paragraph to the first content, following the alignment rules of the WPF line metrics.</summary>
    /// <param name="context">The line context.</param>
    /// <param name="contentWidth">The content width without trailing white space.</param>
    /// <returns>The distance in ideal units.</returns>
    private static int GetContentStart(LineContext context, int contentWidth)
    {
        var width = context.ParagraphWidth;
        var indent = context.TextIndent;
        return context.Paragraph.TextAlignment switch
        {
            TextAlignment.Right => width - contentWidth,
            TextAlignment.Center => (int)Math.Round((width + indent - contentWidth) * CenterFraction),
            _ => context.ParagraphIndent + indent,
        };
    }

    /// <summary>Widens the spaces of a justified line that ended by wrapping and returns how much wider the line became.</summary>
    /// <param name="context">The line context.</param>
    /// <param name="result">The segments of the line.</param>
    /// <param name="trailing">The trailing white space of the line.</param>
    /// <param name="used">The width the line takes before justification, including a hyphen.</param>
    /// <returns>The added width in ideal units.</returns>
    private static int JustifyWidth(LineContext context, in BreakResult result, TrailingInfo trailing, int used)
    {
        var justify = context.Paragraph.TextAlignment == TextAlignment.Justify && !result.IsTerminated && context.AvailableWidth != int.MaxValue;
        return justify ? Justify(result.Segments, trailing, context.AvailableWidth - used, context.ForcedLength.HasValue) : 0;
    }
}
