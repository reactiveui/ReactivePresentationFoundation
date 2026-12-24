// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/FullTextState.cs.

using System.Globalization;

namespace System.Windows.Media.TextFormatting;

/// <summary>Finds the hyphenation opportunities in the text of line segments and shapes the hyphen that a hyphenated line ends with.</summary>
internal static class LineHyphenation
{
    /// <summary>The fewest characters of a word that is hyphenated (FullTextState.MinCchWordToHyphenate).</summary>
    private const int MinimumWordLength = 7;

    /// <summary>The most characters of a word that is hyphenated (TextStore.MaxCchWordToHyphenate).</summary>
    private const int MaximumWordLength = 80;

    /// <summary>The text of the hyphen a hyphenated line ends with.</summary>
    private const string HyphenText = "-";

    /// <summary>Finds where the words of a segment may be hyphenated and keeps the result on the segment.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="service">The lexical service.</param>
    internal static void Prepare(LineSegment segment, TextLexicalService service)
    {
        if (segment.HyphenDependent is not null)
        {
            return;
        }

        var dependent = segment.CreateHyphenTable();
        if (segment.Properties?.CultureInfo is not { } culture || segment.Kind != LineSegmentKind.Text || !service.IsCultureSupported(culture))
        {
            return;
        }

        var text = segment.Text;
        var start = 0;
        while (start < text.Length)
        {
            var end = FindWordEnd(text, start);
            if (end - start is >= MinimumWordLength and <= MaximumWordLength)
            {
                MarkWord(segment, service, culture, (start, end), dependent);
            }

            start = Math.Max(end, start + 1);
        }
    }

    /// <summary>Shapes the hyphen that ends a line broken inside a word of a segment, with the properties of the text.</summary>
    /// <param name="segment">The segment the word is in.</param>
    /// <param name="context">The formatting context.</param>
    /// <returns>The segments of the hyphen.</returns>
    internal static List<LineSegment> Shape(LineSegment segment, LineContext context)
    {
        var properties = segment.Properties!;
        List<LineSegment> result = [];
        var offset = 0;
        foreach (var shaped in LineShaping.Shape(HyphenText, properties, context.IsRightToLeft, context.Units))
        {
            result.Add(new(LineSegmentKind.Text, segment.Run, segment.Index, shaped.Length, properties)
            {
                Text = HyphenText.Substring(offset, shaped.Length),
                Shaped = shaped,
                Level = segment.Level,
                Effects = segment.Effects,
                Width = shaped.GetTotalWidth(),
            });
            offset += shaped.Length;
        }

        return result;
    }

    /// <summary>Finds the positions in a text where a hyphen may stand inside a word that is long enough to be hyphenated.</summary>
    /// <param name="text">The text.</param>
    /// <param name="culture">The culture of the text.</param>
    /// <param name="service">The lexical service.</param>
    /// <returns>The sorted indices of the characters a hyphen may precede.</returns>
    internal static int[] FindWordBreaks(string text, CultureInfo culture, TextLexicalService service)
    {
        if (!service.IsCultureSupported(culture))
        {
            return [];
        }

        List<int> positions = [];
        var start = 0;
        while (start < text.Length)
        {
            var end = FindWordEnd(text, start);
            if (end - start is >= MinimumWordLength and <= MaximumWordLength)
            {
                AddWordBreaks(text, (start, end), (service, culture), positions);
            }

            start = Math.Max(end, start + 1);
        }

        return [.. positions];
    }

    /// <summary>Adds the hyphenation positions of one word.</summary>
    /// <param name="text">The text.</param>
    /// <param name="word">The first character and the character after the last one.</param>
    /// <param name="analysis">The lexical service and the culture of the text.</param>
    /// <param name="positions">Receives the positions in the text.</param>
    private static void AddWordBreaks(string text, (int Start, int End) word, (TextLexicalService Service, CultureInfo Culture) analysis, List<int> positions)
    {
        var breaks = analysis.Service.TryAnalyze(text.ToCharArray(word.Start, word.End - word.Start), analysis.Culture);
        for (var position = breaks?.GetNextBreak(0) ?? -1; position > 0; position = breaks!.GetNextBreak(position))
        {
            positions.Add(word.Start + position);
        }
    }

    /// <summary>Finds the end of the run of word characters that starts at an index.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">The index to start at.</param>
    /// <returns>The index after the last word character, which is <paramref name="start"/> when there is none.</returns>
    private static int FindWordEnd(string text, int start)
    {
        var end = start;
        while (end < text.Length && HyphenationPatternSet.IsWordCharacter(text[end]))
        {
            end++;
        }

        return end;
    }

    /// <summary>Marks the clusters of a word that a hyphen may precede.</summary>
    /// <param name="segment">The segment the word is in.</param>
    /// <param name="service">The lexical service.</param>
    /// <param name="culture">The culture of the text.</param>
    /// <param name="word">The first character and the character after the last one.</param>
    /// <param name="dependent">Receives, for each marked cluster, the number of characters to the end of the word.</param>
    private static void MarkWord(LineSegment segment, TextLexicalService service, CultureInfo culture, (int Start, int End) word, int[] dependent)
    {
        var characters = segment.Text.ToCharArray(word.Start, word.End - word.Start);
        var breaks = service.TryAnalyze(characters, culture);
        if (breaks is null)
        {
            return;
        }

        var cluster = 0;
        for (var position = breaks.GetNextBreak(0); position > 0; position = breaks.GetNextBreak(position))
        {
            var offset = word.Start + position;
            while (cluster < segment.ClusterCount && segment.GetClusterStart(cluster) < offset)
            {
                cluster++;
            }

            if (cluster < segment.ClusterCount && segment.GetClusterStart(cluster) == offset)
            {
                dependent[cluster] = word.End - offset;
            }
        }
    }
}
