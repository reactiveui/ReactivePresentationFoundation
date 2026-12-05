// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;

namespace System.Windows.Media.TextFormatting;

/// <summary>
/// The line break class of a code point. The classes follow Unicode Standard Annex 14. The class and the properties the rules need
/// come from the tables of <c>LineBreakClasses.Data.cs</c>, which are generated from the Unicode 15.1.0 data files.
/// </summary>
internal static partial class LineBreakClasses
{
    /// <summary>Holds the carriage return line feed length.</summary>
    private const int CarriageReturnLineFeedLength = 2;

    /// <summary>The number of UTF-16 code units of a supplementary code point.</summary>
    private const int SurrogatePairLength = 2;

    /// <summary>Holds the bmp count.</summary>
    private const int BmpCount = 0x10000;

    /// <summary>The largest Unicode code point.</summary>
    private const int MaxCodePoint = 0x10FFFF;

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

    /// <summary>The class of every code point of the Basic Multilingual Plane, built once from the generated ranges.</summary>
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

    /// <summary>Gets the line break class of a code point, with the resolution of rule LB1 applied.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The class.</returns>
    internal static LineBreakClass GetClass(int codePoint)
    {
        if (codePoint < BmpCount)
        {
            return (LineBreakClass)Bmp[codePoint];
        }

        return codePoint > MaxCodePoint ? LineBreakClass.Other : (LineBreakClass)ClassValues[FindRange(ClassStarts, codePoint)];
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
    internal static bool IsWide(int codePoint) => HasFlag(codePoint, WideFlag);

    /// <summary>Gets whether a code point is unassigned and has the property Extended_Pictographic (rule LB30b).</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>True for an unassigned pictographic code point.</returns>
    internal static bool IsUnassignedPictographic(int codePoint) => HasFlag(codePoint, UnassignedPictographicFlag);

    /// <summary>Gets the number of UTF-16 code units a code point takes.</summary>
    /// <param name="codePoint">The code point as <see cref="CodePointAt"/> returns it.</param>
    /// <returns>The number of code units.</returns>
    internal static int GetUtf16Length(int codePoint) => codePoint > char.MaxValue ? SurrogatePairLength : 1;

    /// <summary>Gets whether a code point is a quotation mark of the general category Pi (initial punctuation), which LB15a and LB19 treat as an opening quote.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>True for an initial quotation mark.</returns>
    internal static bool IsInitialQuote(int codePoint) => HasFlag(codePoint, InitialQuoteFlag);

    /// <summary>Gets whether a code point is a quotation mark of the general category Pf (final punctuation), which LB15b and LB19 treat as a closing quote.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>True for a final quotation mark.</returns>
    internal static bool IsFinalQuote(int codePoint) => HasFlag(codePoint, FinalQuoteFlag);

    /// <summary>Gets whether a class is a space, a tab or a terminator, which hangs at the end of a line.</summary>
    /// <param name="value">The class.</param>
    /// <returns>True for white space.</returns>
    internal static bool IsWhitespace(LineBreakClass value) => value is LineBreakClass.Space or LineBreakClass.Tab or LineBreakClass.Newline;

    /// <summary>Gets whether a code point is a space that hangs at the end of a line: UAX 14 class SP, or a space separator that the data file puts in the class break after.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <param name="value">The class of the code point.</param>
    /// <returns>True for a space.</returns>
    internal static bool IsSpace(int codePoint, LineBreakClass value) =>
        value == LineBreakClass.Space
        || (value == LineBreakClass.BreakAfter && Rune.IsValid(codePoint) && Rune.GetUnicodeCategory(new(codePoint)) == UnicodeCategory.SpaceSeparator);

    /// <summary>Gets whether the code point that starts at an index is a space that hangs at the end of a line.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the first character of the code point.</param>
    /// <returns>True for a space.</returns>
    internal static bool IsSpaceAt(ReadOnlySpan<char> text, int index)
    {
        var codePoint = CodePointAt(text, index);
        return IsSpace(codePoint, GetClass(codePoint));
    }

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

    /// <summary>Gets whether a code point has a property flag of the generated flag table.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <param name="flag">The flag.</param>
    /// <returns>True when the flag is set.</returns>
    private static bool HasFlag(int codePoint, byte flag) =>
        codePoint <= MaxCodePoint && (FlagValues[FindRange(FlagStarts, codePoint)] & flag) != 0;

    /// <summary>Finds the range of a sorted list of range starts that holds a code point.</summary>
    /// <param name="starts">The first code points of the ranges; the first is 0.</param>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The index of the last range that starts at or before the code point.</returns>
    private static int FindRange(ReadOnlySpan<int> starts, int codePoint)
    {
        var low = 0;
        var high = starts.Length - 1;
        while (low < high)
        {
            var middle = (low + high + 1) >> 1;
            if (starts[middle] <= codePoint)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        return low;
    }

    /// <summary>Builds the table of the Basic Multilingual Plane from the generated ranges.</summary>
    /// <returns>The class of every code point of the plane.</returns>
    private static byte[] CreateBmp()
    {
        var table = new byte[BmpCount];
        var starts = ClassStarts;
        var values = ClassValues;
        for (var index = 0; index < starts.Length && starts[index] < BmpCount; index++)
        {
            var end = index + 1 < starts.Length ? Math.Min(starts[index + 1], BmpCount) : BmpCount;
            table.AsSpan(starts[index], end - starts[index]).Fill(values[index]);
        }

        return table;
    }
}
