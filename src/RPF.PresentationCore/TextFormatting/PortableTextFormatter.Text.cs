// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Formatting of lines that hold text, embedded objects and modifiers.</summary>
internal sealed partial class PortableTextFormatter
{
    /// <summary>The number of characters fetched for a line before the width of the paragraph is taken into account.</summary>
    private const int BaseFetchBudget = 512;

    /// <summary>The number of characters fetched for each device-independent unit of paragraph width.</summary>
    private const int FetchBudgetPerUnit = 4;

    /// <summary>The factor by which the fetch budget grows when a line needs more content.</summary>
    private const int BudgetGrowth = 4;

    /// <summary>Describes why the line formatter does not support paragraph settings.</summary>
    /// <param name="paragraphProperties">The paragraph properties.</param>
    /// <returns>The reason, or null when the settings are supported.</returns>
    private static string? GetUnsupportedReason(TextParagraphProperties paragraphProperties)
    {
        if (paragraphProperties.TextMarkerProperties is not null && paragraphProperties.FirstLineInParagraph)
        {
            return "The portable TextFormatter does not format text markers.";
        }

        var defined = Enum.IsDefined(paragraphProperties.TextAlignment) && Enum.IsDefined(paragraphProperties.TextWrapping) && Enum.IsDefined(paragraphProperties.FlowDirection);
        return defined ? null : "The portable TextFormatter requires defined alignment, wrapping and flow direction values.";
    }

    /// <summary>Formats one line of text.</summary>
    /// <param name="textSource">The text source.</param>
    /// <param name="firstCharIndex">The text source index of the first character.</param>
    /// <param name="paragraphWidth">The paragraph width.</param>
    /// <param name="paragraphProperties">The paragraph properties.</param>
    /// <param name="previousLineBreak">The break of the previous line, or null.</param>
    /// <param name="textRunCache">The run cache.</param>
    /// <returns>The line.</returns>
    private PortableTextLine FormatTextLine(
        TextSource textSource,
        int firstCharIndex,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak? previousLineBreak,
        TextRunCache textRunCache)
    {
        if (GetUnsupportedReason(paragraphProperties) is { } reason)
        {
            throw new NotSupportedException(reason);
        }

        var units = new LineUnits(formattingMode, textSource.PixelsPerDip);
        var context = new LineContext(
            textSource,
            paragraphProperties,
            GetStorage(textRunCache),
            units,
            firstCharIndex,
            paragraphWidth > 0 ? LineUnits.ToIdealFloor(paragraphWidth) : 0);
        var budget = context.AvailableWidth == int.MaxValue ? int.MaxValue : BaseFetchBudget + (int)Math.Min((double)int.MaxValue / BudgetGrowth, FetchBudgetPerUnit * paragraphWidth);
        while (true)
        {
            var fetcher = new LineFetcher(context, previousLineBreak);
            var pieces = fetcher.Fetch(budget);
            var segments = LinePreparer.Prepare(context, pieces, fetcher.BidiText);
            var result = new LineBreaker(context, segments).Break();
            if (!fetcher.IsTruncated || !result.ReachedEnd || budget == int.MaxValue)
            {
                return new(LineBuilder.Build(context, result, fetcher.GetInitialScopes()));
            }

            budget = budget > int.MaxValue / BudgetGrowth ? int.MaxValue : budget * BudgetGrowth;
        }
    }
}
