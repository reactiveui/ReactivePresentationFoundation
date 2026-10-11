// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;

namespace RPF.Presentation.Spelling;

/// <summary>A Hunspell word list with its affix rules, which answers whether a word is spelled correctly and what it may have been meant to be.</summary>
internal sealed partial class HunspellDictionary
{
    /// <summary>The character that separates a word from its flags in the word list.</summary>
    private const char FlagSeparator = '/';

    /// <summary>The character that escapes a following slash in the word list.</summary>
    private const char Escape = '\\';

    /// <summary>The characters that end a word in a line of the word list.</summary>
    private static readonly SearchValues<char> EntryEnd = SearchValues.Create(" \t");

    /// <summary>The words of the list, with the flags of each.</summary>
    private readonly Dictionary<string, int[]> _stems = [with(StringComparer.Ordinal)];

    /// <summary>The settings and rules of the affix file.</summary>
    private readonly HunspellAffixData _affixes;

    /// <summary>Looks words up by a slice of a text, without a copy.</summary>
    private readonly Dictionary<string, int[]>.AlternateLookup<ReadOnlySpan<char>> _stemLookup;

    /// <summary>Initializes a new instance of the <see cref="HunspellDictionary"/> class.</summary>
    /// <param name="affixes">The settings and rules of the affix file.</param>
    private HunspellDictionary(HunspellAffixData affixes)
    {
        _affixes = affixes;
        _stemLookup = _stems.GetAlternateLookup<ReadOnlySpan<char>>();
    }

    /// <summary>Gets the characters that are part of words in addition to the letters.</summary>
    internal string WordCharacters => _affixes.WordCharacters;

    /// <summary>Gets the number of words in the list.</summary>
    internal int StemCount => _stems.Count;

    /// <summary>Creates a dictionary from the content of an affix file and a word list.</summary>
    /// <param name="affixBytes">The content of the affix file.</param>
    /// <param name="wordListBytes">The content of the word list.</param>
    /// <returns>The dictionary, or null when the affix file asks for an encoding this runtime has no support for.</returns>
    internal static HunspellDictionary? Create(ReadOnlySpan<byte> affixBytes, ReadOnlySpan<byte> wordListBytes)
    {
        var affixes = HunspellAffixParser.Parse(affixBytes);
        if (affixes is null)
        {
            return null;
        }

        var dictionary = new HunspellDictionary(affixes);
        dictionary.ReadWordList(affixes.Encoding.GetString(wordListBytes).TrimStart('\uFEFF'));
        return dictionary;
    }

    /// <summary>Finds the slash that starts the flags of an entry.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The index of the slash, or -1 when the entry has no flags.</returns>
    private static int FindFlagSeparator(string entry)
    {
        for (var index = 0; index < entry.Length; index++)
        {
            if (entry[index] == FlagSeparator && (index == 0 || entry[index - 1] != Escape))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Reads the words of a word list.</summary>
    /// <param name="text">The content of the word list.</param>
    private void ReadWordList(string text)
    {
        var first = true;
        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            var isCount = first && line.Length > 0 && char.IsDigit(line[0]) && int.TryParse(line.AsSpan().Trim(), out _);
            first = false;
            if (line.Length == 0 || isCount || line[0] is '\t' or '#')
            {
                continue;
            }

            AddEntry(line);
        }
    }

    /// <summary>Adds the word of one line of the word list.</summary>
    /// <param name="line">The line.</param>
    private void AddEntry(string line)
    {
        var end = line.AsSpan().IndexOfAny(EntryEnd);
        var entry = end < 0 ? line : line[..end];
        var separator = FindFlagSeparator(entry);
        var word = (separator < 0 ? entry : entry[..separator]).Replace("\\/", "/", StringComparison.Ordinal);
        if (word.Length == 0)
        {
            return;
        }

        var flags = separator < 0 ? [] : _affixes.ParseFlags(entry[(separator + 1)..]);
        if (_stems.TryGetValue(word, out var existing))
        {
            flags = [.. existing, .. flags];
        }

        _stems[word] = flags;
    }
}
