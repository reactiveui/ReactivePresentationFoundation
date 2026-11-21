// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;

namespace System.Windows.Media.TextFormatting;

/// <summary>Assigns line breaking classes to characters, after Unicode Standard Annex 14, for the scripts and punctuation that matter for Latin and CJK text.</summary>
internal static partial class LineBreakClasses
{
    /// <summary>The number of source positions of a carriage return followed by a line feed.</summary>
    private const int CarriageReturnLineFeedLength = 2;

    /// <summary>The number of values that make up one range.</summary>
    private const int RangePairSize = 2;

    /// <summary>The line feed character.</summary>
    private const char LineFeed = '\n';

    /// <summary>The carriage return character.</summary>
    private const char CarriageReturn = '\r';

    /// <summary>The vertical tab character.</summary>
    private const char VerticalTab = '\v';

    /// <summary>The form feed character.</summary>
    private const char FormFeed = '\f';

    /// <summary>The next line character.</summary>
    private const char NextLine = (char)0x0085;

    /// <summary>The line separator character.</summary>
    private const char LineSeparator = (char)0x2028;

    /// <summary>The paragraph separator character.</summary>
    private const char ParagraphSeparator = (char)0x2029;

    /// <summary>The zero width space.</summary>
    private const int ZeroWidthSpace = 0x200B;

    /// <summary>The number of characters of the ASCII table.</summary>
    private const int AsciiCount = 128;

    /// <summary>The classes of the ASCII characters.</summary>
    private static readonly LineBreakClass[] Ascii = CreateAscii();

    /// <summary>The classes of single characters outside ASCII.</summary>
    private static readonly Dictionary<int, LineBreakClass> Singles = CreateSingles();

    /// <summary>The ranges of ideographs, kana, Hangul and fullwidth forms, as pairs of first and last character.</summary>
    private static readonly int[] IdeographRanges =
    [
        0x2E80, 0x2FDF, 0x3000, 0x303F, 0x3040, 0x30FF, 0x3100, 0x31FF, 0x3200, 0x33FF, 0x3400, 0x4DBF, 0x4E00, 0x9FFF, 0xA000, 0xA4CF,
        0xAC00, 0xD7A3, 0xF900, 0xFAFF, 0xFE30, 0xFE4F, 0xFF00, 0xFF9F, 0x20000, 0x2FFFF, 0x30000, 0x3FFFF,
    ];

    /// <summary>The ranges of spaces that allow a break after them and hang past the end of a line, as pairs of first and last character.</summary>
    private static readonly int[] SpaceRanges = [0x1680, 0x1680, 0x2000, 0x2006, 0x2008, 0x200A, 0x205F, 0x205F, 0x3000, 0x3000];

    /// <summary>Gets the length of the line or paragraph terminator at a position.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The position.</param>
    /// <returns>The number of characters of the terminator, or zero when there is none.</returns>
    internal static int GetNewlineLength(ReadOnlySpan<char> text, int index)
    {
        var character = text[index];
        if (character == CarriageReturn)
        {
            return index + 1 < text.Length && text[index + 1] == LineFeed ? CarriageReturnLineFeedLength : 1;
        }

        return IsNewline(character) ? 1 : 0;
    }

    /// <summary>Determines whether a character ends a line.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Whether the character is a line or paragraph terminator.</returns>
    internal static bool IsNewline(char character) =>
        character is LineFeed or CarriageReturn or VerticalTab or FormFeed or NextLine or LineSeparator or ParagraphSeparator;

    /// <summary>Gets the class of a code point.</summary>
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

        if (codePoint == ZeroWidthSpace)
        {
            return LineBreakClass.ZeroWidthSpace;
        }

        return codePoint < AsciiCount ? Ascii[codePoint] : GetWideClass(codePoint);
    }

    /// <summary>Gets the class of the character at a position.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The position.</param>
    /// <returns>The class.</returns>
    internal static LineBreakClass GetClassAt(ReadOnlySpan<char> text, int index) =>
        GetClass(Rune.DecodeFromUtf16(text[index..], out var rune, out _) == Buffers.OperationStatus.Done ? rune.Value : text[index]);

    /// <summary>Determines whether a class is white space that hangs past the end of a line.</summary>
    /// <param name="value">The class.</param>
    /// <returns>Whether the class is a space, a tab or a terminator.</returns>
    internal static bool IsWhitespace(LineBreakClass value) => value is LineBreakClass.Space or LineBreakClass.Tab or LineBreakClass.Newline;

    /// <summary>Creates the table of the ASCII characters.</summary>
    /// <returns>The classes by character.</returns>
    private static LineBreakClass[] CreateAscii()
    {
        var table = new LineBreakClass[AsciiCount];
        Fill(table, LineBreakClass.Digit, "0123456789");
        Fill(table, LineBreakClass.Space, " ");
        Fill(table, LineBreakClass.Hyphen, "-");
        Fill(table, LineBreakClass.Exclamation, "!?");
        Fill(table, LineBreakClass.InfixSeparator, ",.:;");
        Fill(table, LineBreakClass.SymbolBreak, "/");
        Fill(table, LineBreakClass.Opening, "([{");
        Fill(table, LineBreakClass.CloseParenthesis, ")]");
        Fill(table, LineBreakClass.Closing, "}");
        Fill(table, LineBreakClass.Quotation, "\"'");
        Fill(table, LineBreakClass.Prefix, "$+\\");
        Fill(table, LineBreakClass.Postfix, "%");
        Fill(table, LineBreakClass.BreakAfter, "|");
        return table;
    }

    /// <summary>Assigns a class to characters of a table.</summary>
    /// <param name="table">The table.</param>
    /// <param name="value">The class.</param>
    /// <param name="characters">The characters.</param>
    private static void Fill(LineBreakClass[] table, LineBreakClass value, string characters)
    {
        foreach (var character in characters)
        {
            table[character] = value;
        }
    }

    /// <summary>Creates the table of the single characters outside ASCII that have a class.</summary>
    /// <returns>The classes by code point.</returns>
    private static Dictionary<int, LineBreakClass> CreateSingles()
    {
        Dictionary<int, LineBreakClass> map = [];
        Add(map, LineBreakClass.Glue, 0x00A0, 0x2007, 0x202F, 0x2011, 0x200D, 0x200C);
        Add(map, LineBreakClass.WordJoiner, 0x2060, 0xFEFF);
        Add(map, LineBreakClass.BreakAfter, 0x00AD, 0x2010, 0x2012, 0x2013, 0x058A, 0x2027);
        Add(map, LineBreakClass.BreakBefore, 0x00B4, 0x02C8, 0x02CC, 0x02DF);
        Add(map, LineBreakClass.BreakBoth, 0x2014, 0x2E3A, 0x2E3B);
        Add(map, LineBreakClass.Quotation, 0x00AB, 0x00BB, 0x2018, 0x2019, 0x201A, 0x201B, 0x201C, 0x201D, 0x201E, 0x201F, 0x2039, 0x203A);
        Add(map, LineBreakClass.Opening, 0x00A1, 0x00BF, 0x2045, 0x207D, 0x208D, 0x2308, 0x230A, 0x2329, 0x3008, 0x300A, 0x300C, 0x300E, 0x3010, 0x3014);
        Add(map, LineBreakClass.Opening, 0x3016, 0x3018, 0x301A, 0x301D, 0xFE59, 0xFE5B, 0xFE5D, 0xFF08, 0xFF3B, 0xFF5B, 0xFF5F, 0xFF62);
        Add(map, LineBreakClass.Closing, 0x3001, 0x3002, 0xFE50, 0xFE52, 0xFF0C, 0xFF0E, 0xFF61, 0xFF64, 0x3009, 0x300B, 0x300D, 0x300F, 0x3011, 0x3015);
        Add(map, LineBreakClass.Closing, 0x3017, 0x3019, 0x301B, 0x301E, 0x301F, 0xFE5A, 0xFE5C, 0xFE5E, 0xFF09, 0xFF3D, 0xFF5D, 0xFF60, 0xFF63);
        Add(map, LineBreakClass.CloseParenthesis, 0x2046, 0x207E, 0x208E, 0x2309, 0x230B, 0x232A);
        Add(map, LineBreakClass.Exclamation, 0x203C, 0x203D, 0x2047, 0x2048, 0x2049, 0xFE15, 0xFE16, 0xFE56, 0xFE57, 0xFF01, 0xFF1F, 0x061B, 0x061E, 0x061F, 0x06D4, 0x05C6);
        Add(map, LineBreakClass.InfixSeparator, 0x037E, 0x0589, 0x060C, 0x060D, 0x07F8, 0x2044, 0xFE10, 0xFE13, 0xFE14);
        Add(map, LineBreakClass.Inseparable, 0x2024, 0x2025, 0x2026, 0xFE19);
        Add(map, LineBreakClass.Nonstarter, 0x3005, 0x3041, 0x3043, 0x3045, 0x3047, 0x3049, 0x3063, 0x3083, 0x3085, 0x3087, 0x308E, 0x3095, 0x3096);
        Add(map, LineBreakClass.Nonstarter, 0x309B, 0x309C, 0x309D, 0x309E, 0x30A0, 0x30A1, 0x30A3, 0x30A5, 0x30A7, 0x30A9, 0x30C3, 0x30E3, 0x30E5);
        Add(map, LineBreakClass.Nonstarter, 0x30E7, 0x30EE, 0x30F5, 0x30F6, 0x30FB, 0x30FC, 0x30FD, 0x30FE, 0x301C, 0x303B, 0xFF1A, 0xFF1B, 0xFF65, 0xFF9E, 0xFF9F);
        Add(map, LineBreakClass.Prefix, 0x00A3, 0x00A4, 0x00A5, 0x00B1, 0x2116, 0x2212);
        Add(map, LineBreakClass.Postfix, 0x00A2, 0x00B0, 0x2103, 0x2109, 0xFF05, 0xFFE0, 0x0609, 0x060A, 0x066A);
        return map;
    }

    /// <summary>Assigns a class to code points of a map.</summary>
    /// <param name="map">The map.</param>
    /// <param name="value">The class.</param>
    /// <param name="codePoints">The code points.</param>
    private static void Add(Dictionary<int, LineBreakClass> map, LineBreakClass value, params int[] codePoints)
    {
        foreach (var codePoint in codePoints)
        {
            map[codePoint] = value;
        }
    }

    /// <summary>Gets the class of a code point outside ASCII.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The class.</returns>
    private static LineBreakClass GetWideClass(int codePoint)
    {
        if (Singles.TryGetValue(codePoint, out var listed))
        {
            return listed;
        }

        return InRanges(SpaceRanges, codePoint) ? LineBreakClass.Space : GetRangeClass(codePoint);
    }

    /// <summary>Gets the class of a code point from the ranges and the character categories.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The class.</returns>
    private static LineBreakClass GetRangeClass(int codePoint)
    {
        if (codePoint is >= 0x20A0 and <= 0x20CF)
        {
            return LineBreakClass.Prefix;
        }

        if (codePoint is >= 0x2030 and <= 0x2037)
        {
            return LineBreakClass.Postfix;
        }

        if (InRanges(IdeographRanges, codePoint))
        {
            return LineBreakClass.Ideograph;
        }

        return Rune.IsValid(codePoint) && Rune.GetUnicodeCategory(new(codePoint)) == UnicodeCategory.DecimalDigitNumber ? LineBreakClass.Digit : LineBreakClass.Other;
    }

    /// <summary>Determines whether a code point is in one of the ranges.</summary>
    /// <param name="ranges">The ranges as pairs of first and last code point.</param>
    /// <param name="codePoint">The code point.</param>
    /// <returns>Whether the code point is in a range.</returns>
    private static bool InRanges(int[] ranges, int codePoint)
    {
        for (var index = 0; index < ranges.Length; index += RangePairSize)
        {
            if (codePoint >= ranges[index] && codePoint <= ranges[index + 1])
            {
                return true;
            }
        }

        return false;
    }
}
