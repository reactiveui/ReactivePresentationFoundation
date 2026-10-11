// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace System.Windows.Media.TextFormatting;

/// <summary>
/// The portable hyphenator: it hyphenates words with the pattern sets that the application registered in
/// <see cref="RPF.Text.HyphenationPatterns"/>. It stands in for the hyphenation component of Windows that WPF uses.
/// </summary>
internal sealed class PatternHyphenator : TextLexicalService
{
    /// <summary>Holds the stack word.</summary>
    private const int StackWord = 128;

    /// <summary>Gets the shared hyphenator.</summary>
    internal static PatternHyphenator Instance { get; } = new();

    /// <inheritdoc/>
    internal override bool IsCultureSupported(CultureInfo culture) => RPF.Text.HyphenationPatterns.Find(culture) is not null;

    /// <inheritdoc/>
    internal override TextLexicalBreaks? AnalyzeText(char[] characterSource, int length, CultureInfo textCulture)
    {
        ArgumentNullException.ThrowIfNull(characterSource);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, characterSource.Length);
        var patterns = RPF.Text.HyphenationPatterns.Find(textCulture);
        if (patterns is null || length <= 0)
        {
            return null;
        }

        List<int> positions = [];
        var text = characterSource.AsSpan(0, length);
        var start = 0;
        while (start < length)
        {
            if (!HyphenationPatternSet.IsWordCharacter(text[start]))
            {
                start++;
                continue;
            }

            var end = start + 1;
            while (end < length && HyphenationPatternSet.IsWordCharacter(text[end]))
            {
                end++;
            }

            AddWordBreaks(patterns, text[start..end], start, positions);
            start = end;
        }

        return positions.Count == 0 ? null : new HyphenationBreaks(length, [.. positions]);
    }

    /// <summary>Performs the step 'add word breaks'.</summary>
    /// <param name="patterns">The patterns.</param>
    /// <param name="word">The word.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="positions">The positions.</param>
    private static void AddWordBreaks(HyphenationPatternSet patterns, ReadOnlySpan<char> word, int offset, List<int> positions)
    {
        Span<bool> opportunities = word.Length <= StackWord ? stackalloc bool[word.Length] : new bool[word.Length];
        patterns.Hyphenate(word, opportunities);
        for (var index = 0; index < opportunities.Length; index++)
        {
            if (opportunities[index])
            {
                positions.Add(offset + index);
            }
        }
    }
}
