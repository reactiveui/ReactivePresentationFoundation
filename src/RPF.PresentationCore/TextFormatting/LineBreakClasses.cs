// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;

namespace System.Windows.Media.TextFormatting;

/// <summary>
/// The line break class of a code point. The classes follow Unicode Standard Annex 14. The Unicode line break data file is not
/// available to the build, so the class is derived from the general category of the runtime and from the ranges of
/// <c>LineBreakClasses.Ranges.cs</c>, which are written to follow the assignments of Unicode 15.0.
/// </summary>
internal static partial class LineBreakClasses
{
    /// <summary>The number of entries of a range in a list of first and last code points.</summary>
    private const int PairSize = 2;

    /// <summary>Holds the carriage return line feed length.</summary>
    private const int CarriageReturnLineFeedLength = 2;

    /// <summary>The number of UTF-16 code units of a supplementary code point.</summary>
    private const int SurrogatePairLength = 2;

    /// <summary>Holds the bmp count.</summary>
    private const int BmpCount = 0x10000;

    /// <summary>Holds the hangul syllable first.</summary>
    private const int HangulSyllableFirst = 0xAC00;

    /// <summary>Holds the hangul syllable last.</summary>
    private const int HangulSyllableLast = 0xD7A3;

    /// <summary>Holds the hangul trailing count.</summary>
    private const int HangulTrailingCount = 28;

    /// <summary>Holds the line feed.</summary>
    private const char LineFeed = '\n';

    /// <summary>Holds the carriage return.</summary>
    private const char CarriageReturn = '\r';

    /// <summary>Holds the vertical tab.</summary>
    private const char VerticalTab = '\v';

    /// <summary>Holds the form feed.</summary>
    private const char FormFeed = '\f';

    /// <summary>Holds the next line.</summary>
    private const char NextLine = (char)0x0085;

    /// <summary>Holds the line separator.</summary>
    private const char LineSeparator = (char)0x2028;

    /// <summary>Holds the paragraph separator.</summary>
    private const char ParagraphSeparator = (char)0x2029;

    /// <summary>Holds the zero width joiner character.</summary>
    private const char ZeroWidthJoinerCharacter = (char)0x200D;

    /// <summary>The explicit ranges of classes; declared before the table that is built from them, as static fields of a class run in order.</summary>
    private static readonly ClassRange[] Ranges = CreateRanges();

    /// <summary>The class of every code point of the Basic Multilingual Plane.</summary>
    private static readonly byte[] Bmp = CreateBmp();

    /// <summary>Gets the length of the line terminator at <paramref name="index"/>, or 0 when there is none.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the first character of the terminator.</param>
    /// <returns>The length in characters.</returns>
    internal static int GetNewlineLength(ReadOnlySpan<char> text, int index)
    {
        var character = text[index];
        if (character == CarriageReturn)
        {
            return index + 1 < text.Length && text[index + 1] == LineFeed ? CarriageReturnLineFeedLength : 1;
        }

        return IsNewline(character) ? 1 : 0;
    }

    /// <summary>Gets whether a character is a mandatory break (UAX 14 BK, CR, LF and NL).</summary>
    /// <param name="character">The character.</param>
    /// <returns>True for a line or paragraph terminator.</returns>
    internal static bool IsNewline(char character) =>
        character is LineFeed or CarriageReturn or VerticalTab or FormFeed or NextLine or LineSeparator or ParagraphSeparator;

    /// <summary>Gets the line break class of a code point.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The class.</returns>
    internal static LineBreakClass GetClass(int codePoint)
    {
        if (codePoint == '\t')
        {
            return LineBreakClass.Tab;
        }

        if (codePoint < char.MaxValue && IsNewline((char)codePoint))
        {
            return LineBreakClass.Newline;
        }

        return codePoint < BmpCount ? (LineBreakClass)Bmp[codePoint] : GetSupplementaryClass(codePoint);
    }

    /// <summary>Gets the class of the code point that starts at an index.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the first character of the code point.</param>
    /// <returns>The class.</returns>
    internal static LineBreakClass GetClassAt(ReadOnlySpan<char> text, int index) => GetClass(CodePointAt(text, index));

    /// <summary>Gets whether the cluster that ends at an index ends with a zero width joiner, which allows no break after it.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">The index of the first character of the cluster.</param>
    /// <param name="end">The index after the last character of the cluster.</param>
    /// <returns>True when the last character of the cluster is a joiner.</returns>
    internal static bool EndsWithJoiner(ReadOnlySpan<char> text, int start, int end) =>
        end > start && end <= text.Length && text[end - 1] == ZeroWidthJoinerCharacter;

    /// <summary>Gets whether a code point has an East Asian width of wide, full or half (as the line breaking rules use it for brackets).</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>True for a wide character.</returns>
    internal static bool IsWide(int codePoint)
    {
        return InPairs(WideRanges, codePoint);
    }

    /// <summary>Gets the number of UTF-16 code units a code point takes.</summary>
    /// <param name="codePoint">The code point as <see cref="CodePointAt"/> returns it.</param>
    /// <returns>The number of code units.</returns>
    internal static int GetUtf16Length(int codePoint) => codePoint > char.MaxValue ? SurrogatePairLength : 1;

    /// <summary>Gets whether a code point is a quotation mark of the general category Pi (initial punctuation), which LB15a and LB19 treat as an opening quote.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>True for an initial quotation mark.</returns>
    internal static bool IsInitialQuote(int codePoint) => IsQuoteOfCategory(codePoint, UnicodeCategory.InitialQuotePunctuation);

    /// <summary>Gets whether a code point is a quotation mark of the general category Pf (final punctuation), which LB15b and LB19 treat as a closing quote.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>True for a final quotation mark.</returns>
    internal static bool IsFinalQuote(int codePoint) => IsQuoteOfCategory(codePoint, UnicodeCategory.FinalQuotePunctuation);

    /// <summary>Gets whether a class is a space, a tab or a terminator, which hangs at the end of a line.</summary>
    /// <param name="value">The class.</param>
    /// <returns>True for white space.</returns>
    internal static bool IsWhitespace(LineBreakClass value) => value is LineBreakClass.Space or LineBreakClass.Tab or LineBreakClass.Newline;

    /// <summary>Gets the code point that starts at an index (a lone surrogate is returned as it is).</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index.</param>
    /// <returns>The code point.</returns>
    internal static int CodePointAt(ReadOnlySpan<char> text, int index) =>
        Rune.DecodeFromUtf16(text[index..], out var rune, out _) == Buffers.OperationStatus.Done ? rune.Value : text[index];

    /// <summary>Gets the last code point of a range of a text (a lone surrogate is returned as it is).</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">The index of the first character of the range.</param>
    /// <param name="end">The index after the last character of the range.</param>
    /// <returns>The code point.</returns>
    internal static int LastCodePoint(string text, int start, int end)
    {
        var last = end - 1;
        return last > start && char.IsLowSurrogate(text[last]) && char.IsHighSurrogate(text[last - 1]) ? char.ConvertToUtf32(text[last - 1], text[last]) : text[last];
    }

    /// <summary>Gets whether a quotation mark has a general category.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <param name="category">The category.</param>
    /// <returns>True when the code point is a quotation mark of that category.</returns>
    private static bool IsQuoteOfCategory(int codePoint, UnicodeCategory category) =>
        Rune.IsValid(codePoint) && Rune.GetUnicodeCategory(new(codePoint)) == category && GetClass(codePoint) == LineBreakClass.Quotation;

    /// <summary>Performs the step 'create bmp'.</summary>
    /// <returns>The result.</returns>
    private static byte[] CreateBmp()
    {
        var table = new byte[BmpCount];
        for (var codePoint = 0; codePoint < BmpCount; codePoint++)
        {
            var fromCategory = FromCategory(codePoint);
            table[codePoint] = (byte)(fromCategory == LineBreakClass.Other && InPairs(IdeographicRanges, codePoint) ? LineBreakClass.Ideograph : fromCategory);
        }

        foreach (var range in Ranges)
        {
            for (var codePoint = range.First; codePoint <= range.Last && codePoint < BmpCount; codePoint++)
            {
                table[codePoint] = (byte)range.Class;
            }
        }

        for (var codePoint = HangulSyllableFirst; codePoint <= HangulSyllableLast; codePoint++)
        {
            table[codePoint] = (byte)((codePoint - HangulSyllableFirst) % HangulTrailingCount == 0 ? LineBreakClass.HangulLv : LineBreakClass.HangulLvt);
        }

        return table;
    }

    /// <summary>Performs the step 'get supplementary class'.</summary>
    /// <param name="codePoint">The codePoint.</param>
    /// <returns>The result.</returns>
    private static LineBreakClass GetSupplementaryClass(int codePoint)
    {
        if (!Rune.IsValid(codePoint))
        {
            return LineBreakClass.Other;
        }

        var ranges = Ranges;
        for (var index = ranges.Length - 1; index >= 0; index--)
        {
            if (codePoint >= ranges[index].First && codePoint <= ranges[index].Last)
            {
                return ranges[index].Class;
            }
        }

        var category = FromCategory(codePoint);
        return category == LineBreakClass.Other && InPairs(IdeographicRanges, codePoint) ? LineBreakClass.Ideograph : category;
    }

    /// <summary>Performs the step 'in pairs'.</summary>
    /// <param name="pairs">The pairs.</param>
    /// <param name="codePoint">The codePoint.</param>
    /// <returns>The result.</returns>
    private static bool InPairs(ReadOnlySpan<int> pairs, int codePoint)
    {
        for (var index = 0; index < pairs.Length; index += PairSize)
        {
            if (codePoint >= pairs[index] && codePoint <= pairs[index + 1])
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the default class of a code point from its general category.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The class, which is a letter for a value that is not a Unicode scalar.</returns>
    private static LineBreakClass FromCategory(int codePoint) =>
        Rune.IsValid(codePoint) ? FromCategory(Rune.GetUnicodeCategory(new(codePoint))) : LineBreakClass.Other;

    /// <summary>Gets the default class of a general category.</summary>
    /// <param name="category">The category.</param>
    /// <returns>The class.</returns>
    private static LineBreakClass FromCategory(UnicodeCategory category) =>
        category switch
        {
            UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.SpacingCombiningMark
                or UnicodeCategory.Control or UnicodeCategory.Format => LineBreakClass.CombiningMark,
            UnicodeCategory.DecimalDigitNumber => LineBreakClass.Digit,
            UnicodeCategory.OpenPunctuation => LineBreakClass.Opening,
            UnicodeCategory.ClosePunctuation => LineBreakClass.Closing,
            UnicodeCategory.InitialQuotePunctuation or UnicodeCategory.FinalQuotePunctuation => LineBreakClass.Quotation,
            UnicodeCategory.DashPunctuation => LineBreakClass.BreakAfter,
            UnicodeCategory.CurrencySymbol => LineBreakClass.Prefix,
            UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator => LineBreakClass.Newline,
            _ => LineBreakClass.Other,
        };
}
