// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextFindEngine.cs.
using System.Globalization;
using System.Text;

namespace System.Windows.Documents;

/// <summary>Finds a text in a range of a flow document: the search of the find tool bar of the document viewers.</summary>
internal static class TextFindEngine
{
    /// <summary>The character that stands for a boundary of an element in the searched text, so a match never spans two blocks.</summary>
    private const char ElementSeparator = '\uf8ff';

    /// <summary>The Arabic kashida.</summary>
    private const char Kashida = '\u0640';

    /// <summary>The Arabic letter alef.</summary>
    private const char Alef = '\u0627';

    /// <summary>The Arabic letter alef with madda above.</summary>
    private const char AlefMaddaAbove = '\u0622';

    /// <summary>The Arabic letter alef with hamza above.</summary>
    private const char AlefHamzaAbove = '\u0623';

    /// <summary>The Arabic letter alef with hamza below.</summary>
    private const char AlefHamzaBelow = '\u0625';

    /// <summary>Finds the first or the last match of a text in a range.</summary>
    /// <param name="start">The start of the range to search.</param>
    /// <param name="end">The end of the range to search.</param>
    /// <param name="pattern">The text to find.</param>
    /// <param name="flags">How to match.</param>
    /// <param name="culture">The culture that decides the case and the word boundaries.</param>
    /// <returns>The range of the match, or null when the range holds no match.</returns>
    internal static TextRange? Find(TextPointer start, TextPointer end, string pattern, FindFlags flags, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(end);
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(culture);
        if (pattern.Length == 0 || start.CompareTo(end) >= 0)
        {
            return null;
        }

        var searched = Collect(start, end, flags);
        var needle = Normalize(pattern, flags);
        return needle.Length == 0 || searched.Text.Length == 0 ? null : FindIn(searched, needle, flags, culture);
    }

    /// <summary>Finds the first or the last match of a text in a part of a text whose characters have positions that the caller keeps.</summary>
    /// <param name="text">The text, in which an element boundary is <c>\uf8ff</c>.</param>
    /// <param name="start">The index of the first character to search.</param>
    /// <param name="end">The index behind the last character to search.</param>
    /// <param name="pattern">The text to find.</param>
    /// <param name="flags">How to match.</param>
    /// <param name="culture">The culture that decides the case and the word boundaries.</param>
    /// <returns>The index of the first character and the index behind the last character of the match, or null when the part holds no match.</returns>
    internal static (int Start, int End)? FindInText(string text, int start, int end, string pattern, FindFlags flags, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(culture);
        var needle = Normalize(pattern, flags);
        if (needle.Length == 0 || start >= end)
        {
            return null;
        }

        var kept = new StringBuilder(end - start);
        List<int> map = [];
        for (var i = start; i < end; i++)
        {
            if ((text[i] == ElementSeparator ? text[i] : Filter(text[i], flags)) is not { } value)
            {
                continue;
            }

            _ = kept.Append(value);
            map.Add(i);
        }

        var (index, length) = FindSpan(kept.ToString(), needle, flags, culture);
        return length == 0 ? null : (map[index], map[index + length - 1] + 1);
    }

    /// <summary>Finds the first or the last match of a text in the collected text.</summary>
    /// <param name="searched">The collected text.</param>
    /// <param name="needle">The text to find, in the form that is searched.</param>
    /// <param name="flags">How to match.</param>
    /// <param name="culture">The culture that decides the case.</param>
    /// <returns>The range of the match, or null when the text holds no match.</returns>
    private static TextRange? FindIn(SearchedText searched, string needle, FindFlags flags, CultureInfo culture) =>
        FindSpan(searched.Text, needle, flags, culture) is var (index, matched) && matched > 0 ? searched.ToRange(index, matched) : null;

    /// <summary>Finds the first or the last match of a text in a text.</summary>
    /// <param name="text">The text to search.</param>
    /// <param name="needle">The text to find, in the form that is searched.</param>
    /// <param name="flags">How to match.</param>
    /// <param name="culture">The culture that decides the case.</param>
    /// <returns>The index and the length of the match, or a length of zero when the text holds no match.</returns>
    private static (int Index, int Length) FindSpan(string text, string needle, FindFlags flags, CultureInfo culture)
    {
        var options = (flags & FindFlags.MatchCase) != 0 ? CompareOptions.None : CompareOptions.IgnoreCase;
        var reverse = (flags & FindFlags.FindInReverse) != 0;
        var low = 0;
        var high = text.Length;
        while (low < high)
        {
            if (!TryMatch(text.AsSpan(low, high - low), needle, options, culture, reverse, out var index, out var matched))
            {
                return default;
            }

            index += low;
            if (Accepts(text, index, matched, needle, flags))
            {
                return (index, matched);
            }

            // The match is part of a longer word: continue behind it, or in front of it when searching up.
            if (reverse)
            {
                high = index + matched - 1;
            }
            else
            {
                low = index + 1;
            }
        }

        return default;
    }

    /// <summary>Finds a match of a text in a span of the searched text.</summary>
    /// <param name="source">The span to search.</param>
    /// <param name="pattern">The text to find.</param>
    /// <param name="options">The comparison options.</param>
    /// <param name="culture">The culture.</param>
    /// <param name="reverse">Whether to find the last match.</param>
    /// <param name="index">The index of the match in the span.</param>
    /// <param name="length">The length of the match.</param>
    /// <returns>Whether the span holds a match.</returns>
    private static bool TryMatch(ReadOnlySpan<char> source, string pattern, CompareOptions options, CultureInfo culture, bool reverse, out int index, out int length)
    {
        index = reverse ? culture.CompareInfo.LastIndexOf(source, pattern, options, out length) : culture.CompareInfo.IndexOf(source, pattern, options, out length);
        return index >= 0;
    }

    /// <summary>Gets whether a match that the culture comparison found satisfies the options that it does not know: whole words and kashida.</summary>
    /// <param name="text">The searched text.</param>
    /// <param name="index">The index of the match.</param>
    /// <param name="length">The length of the match.</param>
    /// <param name="needle">The text that was searched for.</param>
    /// <param name="flags">How to match.</param>
    /// <returns>True when the match is accepted.</returns>
    private static bool Accepts(string text, int index, int length, string needle, FindFlags flags)
    {
        if ((flags & FindFlags.FindWholeWordsOnly) != 0 && !IsWholeWord(text, index, length))
        {
            return false;
        }

        var matched = text.AsSpan(index, length);
        return ((flags & FindFlags.MatchKashida) == 0 || matched.Count(Kashida) == needle.AsSpan().Count(Kashida))
            && ((flags & FindFlags.MatchAlefHamza) == 0 || CountAlefs(matched) == CountAlefs(needle));
    }

    /// <summary>Counts the letters alef, alef with madda above, alef with hamza above and alef with hamza below in a text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The four counts, which are equal for two texts that have the same alefs.</returns>
    private static (int Plain, int Madda, int HamzaAbove, int HamzaBelow) CountAlefs(ReadOnlySpan<char> text) =>
        (text.Count(Alef), text.Count(AlefMaddaAbove), text.Count(AlefHamzaAbove), text.Count(AlefHamzaBelow));

    /// <summary>Gets whether a match is a whole word: the characters in front of it and behind it separate words.</summary>
    /// <param name="text">The searched text.</param>
    /// <param name="index">The index of the match.</param>
    /// <param name="length">The length of the match.</param>
    /// <returns>True when the match is a whole word.</returns>
    private static bool IsWholeWord(string text, int index, int length) =>
        (index == 0 || IsSeparator(text[index - 1])) && (index + length >= text.Length || IsSeparator(text[index + length]));

    /// <summary>Gets whether a character separates words.</summary>
    /// <param name="character">The character.</param>
    /// <returns>True for white space, punctuation, symbols and the boundary of an element.</returns>
    private static bool IsSeparator(char character) =>
        character == ElementSeparator || char.IsWhiteSpace(character) || char.IsPunctuation(character) || char.IsSymbol(character) || char.IsControl(character);

    /// <summary>Gets the text of a range in the form that is searched.</summary>
    /// <param name="start">The start of the range.</param>
    /// <param name="end">The end of the range.</param>
    /// <param name="flags">How to match, which decides what is dropped from the text.</param>
    /// <returns>The text with the positions of its characters.</returns>
    private static SearchedText Collect(TextPointer start, TextPointer end, FindFlags flags)
    {
        var searched = new SearchedText();
        TextPointer? position = start;
        while (position?.CompareTo(end) < 0)
        {
            var context = position.GetPointerContext(LogicalDirection.Forward);
            if (context == TextPointerContext.Text)
            {
                var run = position.GetTextInRun(LogicalDirection.Forward);
                var room = position.GetOffsetToPosition(end);
                var count = Math.Min(run.Length, room);
                for (var i = 0; i < count; i++)
                {
                    searched.Append(run[i], position, i, flags);
                }
            }
            else
            {
                searched.Append(ElementSeparator, position, 0, flags);
            }

            position = position.GetNextContextPosition(LogicalDirection.Forward);
        }

        searched.Seal();
        return searched;
    }

    /// <summary>Gets a text in the form that is searched: without the characters that the flags do not match, and with the letters that the flags equate replaced.</summary>
    /// <param name="text">The text.</param>
    /// <param name="flags">How to match.</param>
    /// <returns>The text to compare.</returns>
    private static string Normalize(string text, FindFlags flags)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            if (character != ElementSeparator && Filter(character, flags) is { } kept)
            {
                _ = builder.Append(kept);
            }
        }

        return builder.ToString();
    }

    /// <summary>Applies the flags to a character of the text.</summary>
    /// <param name="character">The character.</param>
    /// <param name="flags">How to match.</param>
    /// <returns>The character to compare, or null when the flags do not match it.</returns>
    private static char? Filter(char character, FindFlags flags)
    {
        if (character == Kashida && (flags & FindFlags.MatchKashida) == 0)
        {
            return null;
        }

        if ((flags & FindFlags.MatchDiacritics) == 0 && CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
        {
            return null;
        }

        if (character is AlefMaddaAbove or AlefHamzaAbove or AlefHamzaBelow)
        {
            return (flags & FindFlags.MatchAlefHamza) == 0 ? Alef : character;
        }

        return (flags & FindFlags.MatchDiacritics) == 0 ? StripAccent(character) : character;
    }

    /// <summary>Replaces a precomposed letter with its base letter.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The base letter, or the character when it has none.</returns>
    private static char StripAccent(char character)
    {
        if (character < '\u00c0')
        {
            return character;
        }

        var decomposed = character.ToString().Normalize(NormalizationForm.FormD);
        return decomposed.Length > 1 && CharUnicodeInfo.GetUnicodeCategory(decomposed[1]) == UnicodeCategory.NonSpacingMark ? decomposed[0] : character;
    }

    /// <summary>The text that is searched, with the document position of each of its characters.</summary>
    private sealed class SearchedText
    {
        /// <summary>The characters that are compared.</summary>
        private readonly StringBuilder _text = new();

        /// <summary>The position of the run of each character.</summary>
        private readonly List<TextPointer> _runs = [];

        /// <summary>The offset of each character in its run.</summary>
        private readonly List<int> _offsets = [];

        /// <summary>Gets the characters that are compared; it is set by <see cref="Seal"/>.</summary>
        internal string Text { get; private set; } = string.Empty;

        /// <summary>Ends the collection of characters.</summary>
        internal void Seal() => Text = _text.ToString();

        /// <summary>Adds a character, unless the flags drop it.</summary>
        /// <param name="character">The character.</param>
        /// <param name="run">The start of the run that holds it.</param>
        /// <param name="offset">The offset of the character in the run.</param>
        /// <param name="flags">How to match.</param>
        internal void Append(char character, TextPointer run, int offset, FindFlags flags)
        {
            var kept = character == ElementSeparator ? character : Filter(character, flags);
            if (kept is not { } value)
            {
                return;
            }

            _ = _text.Append(value);
            _runs.Add(run);
            _offsets.Add(offset);
        }

        /// <summary>Gets the range of a match.</summary>
        /// <param name="index">The index of the match in <see cref="Text"/>.</param>
        /// <param name="length">The length of the match.</param>
        /// <returns>The range, or null when its ends have no position.</returns>
        internal TextRange? ToRange(int index, int length)
        {
            var first = _runs[index].GetPositionAtOffset(_offsets[index]);
            var last = _runs[index + length - 1].GetPositionAtOffset(_offsets[index + length - 1] + 1);
            return first is null || last is null ? null : new(first, last);
        }
    }
}
