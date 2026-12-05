// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Formatting of lines that hold text, embedded objects and modifiers.</summary>
internal sealed partial class PortableTextFormatter
{
    /// <summary>The number of characters of text one line holds before it is cut as if a line break stood there (TextStore.MaxCharactersPerLine in WPF: 60 characters, 40 lines, 4 pages).</summary>
    internal const int MaxCharactersPerLine = 9600;

    /// <summary>The number of characters fetched for a line before the width of the paragraph is taken into account.</summary>
    private const int BaseFetchBudget = 512;

    /// <summary>The number of characters fetched for each device-independent unit of paragraph width.</summary>
    private const int FetchBudgetPerUnit = 4;

    /// <summary>The factor by which the fetch budget grows when a line needs more content.</summary>
    private const int BudgetGrowth = 4;

    /// <summary>Fetches, shapes, breaks and builds the layout of one line.</summary>
    /// <param name="context">The line context.</param>
    /// <param name="previousLineBreak">The break of the previous line, or null.</param>
    /// <returns>The layout.</returns>
    internal static LineLayout BuildLayout(LineContext context, TextLineBreak? previousLineBreak)
    {
        var width = (context.FormatWidth ?? context.ParagraphWidth) / LineUnits.IdealPerDip;
        var budget = context.AvailableWidth == int.MaxValue ? int.MaxValue : BaseFetchBudget + (int)Math.Min((double)int.MaxValue / BudgetGrowth, FetchBudgetPerUnit * width);
        while (true)
        {
            var fetcher = new LineFetcher(context, previousLineBreak) { MaximumTextCharacters = MaxCharactersPerLine };
            var pieces = fetcher.Fetch(budget);
            var segments = LinePreparer.Prepare(context, pieces, fetcher.BidiText);
            var result = new LineBreaker(context, segments).Break();
            if (!fetcher.IsTruncated || !result.ReachedEnd || budget == int.MaxValue)
            {
                var layout = LineBuilder.Build(context, result, fetcher.GetInitialScopes());
                layout.Context = context;
                layout.PreviousBreak = previousLineBreak;
                return layout;
            }

            budget = budget > int.MaxValue / BudgetGrowth ? int.MaxValue : budget * BudgetGrowth;
        }
    }

    /// <summary>Describes why the line formatter does not support paragraph settings.</summary>
    /// <param name="paragraphProperties">The paragraph properties.</param>
    /// <returns>The reason, or null when the settings are supported.</returns>
    private static string? GetUnsupportedReason(TextParagraphProperties paragraphProperties)
    {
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
    /// <param name="forcedLength">The number of source positions the line must have, or null to break where the width requires.</param>
    /// <returns>The line.</returns>
    private PortableTextLine FormatTextLine(
        TextSource textSource,
        int firstCharIndex,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak? previousLineBreak,
        TextRunCache textRunCache,
        int? forcedLength = null)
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
            paragraphWidth > 0 ? LineUnits.ToIdealFloor(paragraphWidth) : 0)
        {
            Marker = LineMarkers.Create(paragraphProperties, units),
            ForcedLength = forcedLength,
        };
        var layout = BuildLayout(context, previousLineBreak);
        return new(layout);
    }
}
