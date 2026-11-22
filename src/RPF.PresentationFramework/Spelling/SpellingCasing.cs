// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Spelling;

/// <summary>Classifies and converts the capitalisation of words, as the dictionaries of the spelling engine need it.</summary>
internal static class SpellingCasing
{
    /// <summary>The number of UTF-16 units of a character outside the basic plane.</summary>
    private const int PairWidth = 2;

    /// <summary>Finds the capitalisation pattern of a word.</summary>
    /// <param name="word">The word.</param>
    /// <returns>The pattern.</returns>
    internal static CapitalizationKind Classify(string word)
    {
        var upper = 0;
        var lower = 0;
        var firstUpper = false;
        for (var index = 0; index < word.Length; index++)
        {
            var current = word[index];
            if (char.IsUpper(current))
            {
                upper++;
                firstUpper |= index == 0;
            }
            else if (char.IsLower(current))
            {
                lower++;
            }
        }

        if (upper == 0)
        {
            return CapitalizationKind.NoCaps;
        }

        if (lower == 0)
        {
            return upper > 1 ? CapitalizationKind.AllCaps : CapitalizationKind.InitialCap;
        }

        return firstUpper && upper == 1 ? CapitalizationKind.InitialCap : CapitalizationKind.Mixed;
    }

    /// <summary>Converts a word to lower case.</summary>
    /// <param name="word">The word.</param>
    /// <param name="culture">The culture whose casing rules apply.</param>
    /// <returns>The lower-case word.</returns>
    internal static string ToLower(string word, CultureInfo culture) => word.ToLower(culture);

    /// <summary>Converts a word to upper case.</summary>
    /// <param name="word">The word.</param>
    /// <param name="culture">The culture whose casing rules apply.</param>
    /// <returns>The upper-case word.</returns>
    internal static string ToUpper(string word, CultureInfo culture) => word.ToUpper(culture);

    /// <summary>Converts a word to lower case with a capital first letter.</summary>
    /// <param name="word">The word.</param>
    /// <param name="culture">The culture whose casing rules apply.</param>
    /// <returns>The capitalised word.</returns>
    internal static string ToTitle(string word, CultureInfo culture)
    {
        if (word.Length == 0)
        {
            return word;
        }

        var width = char.IsHighSurrogate(word[0]) && word.Length > 1 ? PairWidth : 1;
        return string.Concat(word.AsSpan(0, width).ToString().ToUpper(culture), word.AsSpan(width).ToString().ToLower(culture));
    }

    /// <summary>Gives a suggestion the capitalisation of the misspelled word.</summary>
    /// <param name="suggestion">The suggested word.</param>
    /// <param name="original">The capitalisation pattern of the misspelled word.</param>
    /// <param name="culture">The culture whose casing rules apply.</param>
    /// <returns>The suggestion in capitals when the original is in capitals, or with a capital when the original is capitalised and the suggestion has none.</returns>
    internal static string Adapt(string suggestion, CapitalizationKind original, CultureInfo culture)
    {
        if (original == CapitalizationKind.AllCaps)
        {
            return ToUpper(suggestion, culture);
        }

        return original == CapitalizationKind.InitialCap && Classify(suggestion) == CapitalizationKind.NoCaps ? ToTitle(suggestion, culture) : suggestion;
    }
}
