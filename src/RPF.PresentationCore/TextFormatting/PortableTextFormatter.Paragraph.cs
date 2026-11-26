// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>The portable formatter, paragraph part: total-fit breaking of paragraphs and lines of a given length.</summary>
internal sealed partial class PortableTextFormatter
{
    /// <inheritdoc/>
    internal override TextLine RecreateLine(
        TextSource textSource,
        int firstCharIndex,
        int lineLength,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak? previousLineBreak,
        TextRunCache textRunCache)
    {
        ValidateArguments(textSource, paragraphWidth, paragraphProperties, textRunCache);
        ArgumentOutOfRangeException.ThrowIfNegative(firstCharIndex);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(lineLength);
        return FormatTextLine(textSource, firstCharIndex, paragraphWidth, paragraphProperties, previousLineBreak, textRunCache, lineLength);
    }

    /// <inheritdoc/>
    internal override TextParagraphCache CreateParagraphCache(
        TextSource textSource,
        int firstCharIndex,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak? previousLineBreak,
        TextRunCache textRunCache)
    {
        ValidateArguments(textSource, paragraphWidth, paragraphProperties, textRunCache);
        ArgumentOutOfRangeException.ThrowIfNegative(firstCharIndex);
        if (GetUnsupportedReason(paragraphProperties) is { } reason)
        {
            throw new NotSupportedException(reason);
        }

        var units = new LineUnits(formattingMode, textSource.PixelsPerDip);
        var width = paragraphWidth > 0 ? LineUnits.ToIdealFloor(paragraphWidth) : 0;
        List<int> lengths = [];
        var index = firstCharIndex;
        var brk = previousLineBreak;
        var first = true;
        while (BreakHardLine(textSource, paragraphProperties, GetStorage(textRunCache), units, (index, width, first), brk, lengths) is { } next)
        {
            index += next.Length;
            brk = next.Break;
            first = false;
        }

        return new(lengths);
    }

    /// <summary>Turns the offsets where lines end into the lengths of the lines of a hard line.</summary>
    /// <param name="offsets">The source offsets where every line but the last one ends.</param>
    /// <param name="total">The number of source positions of the hard line.</param>
    /// <returns>The length of each line.</returns>
    private static List<int> ToLengths(List<int> offsets, int total)
    {
        List<int> lengths = [with(offsets.Count + 1)];
        var consumed = 0;
        foreach (var offset in offsets)
        {
            lengths.Add(offset - consumed);
            consumed = offset;
        }

        lengths.Add(total - consumed);
        return lengths;
    }

    /// <summary>Breaks one hard line of a paragraph with total fit and adds the lengths of its lines.</summary>
    /// <param name="source">The text source.</param>
    /// <param name="paragraph">The paragraph properties.</param>
    /// <param name="storage">The run cache storage.</param>
    /// <param name="units">The units of the formatter.</param>
    /// <param name="position">The first index of the hard line, the width of the paragraph in ideal units and whether the line starts the paragraph.</param>
    /// <param name="previous">The break of the previous line.</param>
    /// <param name="lengths">Receives the number of source positions of each line.</param>
    /// <returns>The length of the hard line and its break record when another hard line follows, else null.</returns>
    private static (int Length, TextLineBreak? Break)? BreakHardLine(
        TextSource source,
        TextParagraphProperties paragraph,
        TextRunSpanCache storage,
        in LineUnits units,
        (int Index, int Width, bool First) position,
        TextLineBreak? previous,
        List<int> lengths)
    {
        var marker = position.First ? LineMarkers.Create(paragraph, units) : null;
        var wide = new LineContext(source, paragraph, storage, units, position.Index, 0) { Marker = marker };
        var fetcher = new LineFetcher(wide, previous);
        var pieces = fetcher.Fetch(int.MaxValue);
        var segments = LinePreparer.Prepare(wide, pieces, fetcher.BidiText);
        var result = new LineBreaker(wide, segments).Break();
        var items = ParagraphItemsBuilder.Build(wide, result.Segments);
        var limit = new LineContext(source, paragraph, storage, units, position.Index, position.Width) { Marker = marker };
        var other = new LineContext(source, paragraph, storage, units, position.Index, position.Width);
        if (items.HasTab)
        {
            AddGreedy(source, paragraph, storage, units, (position.Index, position.Width, position.First), previous, (items.TotalLength, lengths));
        }
        else
        {
            lengths.AddRange(ToLengths(new TotalFitBreaker(items, other.AvailableWidth, limit.AvailableWidth).Solve(), items.TotalLength));
        }

        var endsParagraph = result.Segments.Count > 0 && result.Segments[^1].Run is TextEndOfParagraph;
        return !result.IsTerminated || endsParagraph || items.TotalLength == 0
            ? null
            : (items.TotalLength, LineBuilder.GetBreak(result.Segments, fetcher.GetInitialScopes(), true));
    }

    /// <summary>Breaks a hard line greedily and adds the lengths of its lines.</summary>
    /// <param name="source">The text source.</param>
    /// <param name="paragraph">The paragraph properties.</param>
    /// <param name="storage">The run cache storage.</param>
    /// <param name="units">The units of the formatter.</param>
    /// <param name="position">The first index of the hard line, the width of the paragraph in ideal units and whether the line starts the paragraph.</param>
    /// <param name="previous">The break of the previous line.</param>
    /// <param name="target">The number of source positions of the hard line and the list that receives the lengths of its lines.</param>
    private static void AddGreedy(
        TextSource source,
        TextParagraphProperties paragraph,
        TextRunSpanCache storage,
        in LineUnits units,
        (int Index, int Width, bool First) position,
        TextLineBreak? previous,
        (int Total, List<int> Lengths) target)
    {
        var consumed = 0;
        var brk = previous;
        var first = position.First;
        while (consumed < target.Total)
        {
            var context = new LineContext(source, paragraph, storage, units, position.Index + consumed, position.Width)
            {
                Marker = first ? LineMarkers.Create(paragraph, units) : null,
            };
            var layout = BuildLayout(context, brk);
            var length = Math.Max(1, Math.Min(layout.Length, target.Total - consumed));
            target.Lengths.Add(length);
            consumed += length;
            brk = layout.Break;
            first = false;
        }
    }
}
