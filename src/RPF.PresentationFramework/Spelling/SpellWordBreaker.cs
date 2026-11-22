// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Spelling;

/// <summary>Finds the words in a text: runs of letters, digits and combining marks, with apostrophes and the word characters of the dictionary between them.</summary>
internal static class SpellWordBreaker
{
    /// <summary>The apostrophe of typewriters.</summary>
    private const char Apostrophe = '\'';

    /// <summary>The apostrophe of typesetting.</summary>
    private const char TypographicApostrophe = '’';

    /// <summary>The number of UTF-16 units of a character outside the basic plane.</summary>
    private const int PairWidth = 2;

    /// <summary>The shortest word that is checked.</summary>
    private const int MinimumWordLength = 2;

    /// <summary>The categories of the characters a word is made of, as a set of bits: letters, digits and combining marks.</summary>
    private static readonly uint CoreCategories = CategoryBit(UnicodeCategory.UppercaseLetter) | CategoryBit(UnicodeCategory.LowercaseLetter)
        | CategoryBit(UnicodeCategory.TitlecaseLetter) | CategoryBit(UnicodeCategory.ModifierLetter) | CategoryBit(UnicodeCategory.OtherLetter)
        | CategoryBit(UnicodeCategory.DecimalDigitNumber) | CategoryBit(UnicodeCategory.NonSpacingMark)
        | CategoryBit(UnicodeCategory.SpacingCombiningMark) | CategoryBit(UnicodeCategory.EnclosingMark);

    /// <summary>Finds the next word at or after a position.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The position to search from, which moves to the end of the word that was found.</param>
    /// <param name="limit">The end of the part of the text to search.</param>
    /// <param name="extraCharacters">The characters that are part of words between letters.</param>
    /// <param name="start">The start of the word.</param>
    /// <param name="length">The length of the word.</param>
    /// <returns>Whether a word was found.</returns>
    internal static bool TryNext(string text, ref int position, int limit, string extraCharacters, out int start, out int length)
    {
        var index = position;
        while (index < limit && CoreLength(text, index) == 0)
        {
            index++;
        }

        start = index;
        length = 0;
        if (index >= limit)
        {
            position = limit;
            return false;
        }

        while (index < limit)
        {
            var width = CoreLength(text, index);
            if (width > 0)
            {
                index += width;
            }
            else if (IsInner(text[index], extraCharacters) && index + 1 < limit && CoreLength(text, index + 1) > 0)
            {
                index++;
            }
            else
            {
                break;
            }
        }

        position = index;
        length = index - start;
        return true;
    }

    /// <summary>Checks whether a word that was found is one to check: not a number, not a single letter and not a part of an address.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">The start of the word.</param>
    /// <param name="length">The length of the word.</param>
    /// <returns>Whether the word is to be checked.</returns>
    internal static bool IsCheckable(string text, int start, int length)
    {
        if (length < MinimumWordLength)
        {
            return false;
        }

        for (var index = start; index < start + length; index++)
        {
            if (char.IsDigit(text[index]))
            {
                return false;
            }
        }

        return !IsPartOfAddress(text, start, length);
    }

    /// <summary>Finds the start of the word that touches a position, looking backwards.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The position.</param>
    /// <param name="extraCharacters">The characters that are part of words between letters.</param>
    /// <returns>The start of the word, or the position when no word touches it.</returns>
    internal static int WordStart(string text, int position, string extraCharacters)
    {
        var index = Math.Min(position, text.Length);
        while (index > 0 && IsWordCharacterBefore(text, index, extraCharacters))
        {
            index--;
        }

        return index;
    }

    /// <summary>Finds the end of the word that touches a position, looking forwards.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The position.</param>
    /// <param name="extraCharacters">The characters that are part of words between letters.</param>
    /// <returns>The end of the word, or the position when no word touches it.</returns>
    internal static int WordEnd(string text, int position, string extraCharacters)
    {
        var index = position;
        while (index < text.Length && (CoreLength(text, index) > 0 || (IsInner(text[index], extraCharacters) && index + 1 < text.Length && CoreLength(text, index + 1) > 0)))
        {
            index++;
        }

        return index;
    }

    /// <summary>Checks whether the character before a position can be a part of a word.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The position.</param>
    /// <param name="extraCharacters">The characters that are part of words between letters.</param>
    /// <returns>Whether the character is a letter, digit or mark, or a character that joins letters.</returns>
    private static bool IsWordCharacterBefore(string text, int index, string extraCharacters)
    {
        var previous = text[index - 1];
        if (char.IsLowSurrogate(previous) || CoreLength(text, index - 1) > 0)
        {
            return true;
        }

        return IsInner(previous, extraCharacters) && index > 1 && index < text.Length && CoreLength(text, index - PairWidth) > 0 && CoreLength(text, index) > 0;
    }

    /// <summary>Checks whether a character joins the letters on both of its sides into one word.</summary>
    /// <param name="value">The character.</param>
    /// <param name="extraCharacters">The characters that are part of words between letters.</param>
    /// <returns>Whether the character is an apostrophe or one of the extra characters.</returns>
    private static bool IsInner(char value, string extraCharacters) =>
        value is Apostrophe or TypographicApostrophe || extraCharacters.Contains(value, StringComparison.Ordinal);

    /// <summary>Gets the number of UTF-16 units of the letter, digit or mark at a position.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The position.</param>
    /// <returns>Zero when the character is none of them, otherwise the number of units.</returns>
    private static int CoreLength(string text, int index)
    {
        if (((CoreCategories >> (int)CharUnicodeInfo.GetUnicodeCategory(text, index)) & 1) == 0)
        {
            return 0;
        }

        return char.IsHighSurrogate(text[index]) && index + 1 < text.Length ? PairWidth : 1;
    }

    /// <summary>Gets the bit of a Unicode category in a set of categories.</summary>
    /// <param name="category">The category.</param>
    /// <returns>A number with only the bit of the category set.</returns>
    private static uint CategoryBit(UnicodeCategory category) => 1U << (int)category;

    /// <summary>Checks whether a word is part of a domain name, an address, or a path.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">The start of the word.</param>
    /// <param name="length">The length of the word.</param>
    /// <returns>Whether the word touches a character that makes it part of an address.</returns>
    private static bool IsPartOfAddress(string text, int start, int length)
    {
        var end = start + length;
        return (start > 0 && text[start - 1] is '@' or '/' or '\\' or '#')
            || (end < text.Length && text[end] is '@' or '/' or '\\')
            || IsDotted(text, start, end);
    }

    /// <summary>Checks whether a word is joined to another word by a dot, as the parts of a domain name are.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">The start of the word.</param>
    /// <param name="end">The end of the word.</param>
    /// <returns>Whether a dot touches the word and a letter is on its other side.</returns>
    private static bool IsDotted(string text, int start, int end)
    {
        var before = start > 1 && text[start - 1] == '.' && CoreLength(text, start - PairWidth) > 0;
        return before || (end + 1 < text.Length && text[end] == '.' && CoreLength(text, end + 1) > 0);
    }
}
