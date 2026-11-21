// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace System.Windows.Media.TextFormatting;

/// <summary>Classifies characters for line breaking and decides where a line may break.</summary>
internal static class LineBreakClasses
{
    /// <summary>The number of characters of a carriage return followed by a line feed.</summary>
    private const int CarriageReturnLineFeedLength = 2;

    /// <summary>The number of values in each range pair.</summary>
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

    /// <summary>The characters that never break.</summary>
    private static readonly int[] GlueCharacters = [0x00A0, 0x2007, 0x202F, 0x2011, 0x2060, 0xFEFF, 0x200D, 0x200C];

    /// <summary>The hyphens after which a line may break.</summary>
    private static readonly int[] HyphenCharacters = ['-', 0x00AD, 0x2010, 0x2012, 0x2013];

    /// <summary>The closing punctuation before which a line may not break.</summary>
    private static readonly int[] ClosingCharacters = [')', ']', '}', '!', '?', ',', '.', ':', ';', 0x3001, 0x3002, 0xFF0C, 0xFF0E, 0xFF09, 0x3009, 0x300B, 0x300D, 0x300F, 0x3011, 0xFF01, 0xFF1F];

    /// <summary>The opening punctuation after which a line may not break.</summary>
    private static readonly int[] OpeningCharacters = ['(', '[', '{', 0x3008, 0x300A, 0x300C, 0x300E, 0x3010, 0xFF08];

    /// <summary>The ranges of ideographs and kana as pairs of first and last code point.</summary>
    private static readonly int[] IdeographRanges =
    [
        0x2E80, 0x2FDF, 0x3005, 0x3007, 0x3021, 0x3029, 0x3031, 0x3035, 0x3038, 0x303B, 0x3041, 0x30FF, 0x3105, 0x312F, 0x3400, 0x4DBF,
        0x4E00, 0x9FFF, 0xF900, 0xFAFF, 0xFF66, 0xFF9F, 0x20000, 0x2FFFF, 0x30000, 0x3FFFF,
    ];

    /// <summary>The ranges of spaces as pairs of first and last code point.</summary>
    private static readonly int[] SpaceRanges = [0x0020, 0x0020, 0x1680, 0x1680, 0x2000, 0x2006, 0x2008, 0x200A, 0x205F, 0x205F, 0x3000, 0x3000];

    /// <summary>Gets the length of the newline that starts at a position.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The position.</param>
    /// <returns>The number of characters of the newline, or zero when no newline starts there.</returns>
    internal static int GetNewlineLength(ReadOnlySpan<char> text, int index)
    {
        var character = text[index];
        if (character == CarriageReturn)
        {
            return index + 1 < text.Length && text[index + 1] == LineFeed ? CarriageReturnLineFeedLength : 1;
        }

        return IsNewline(character) ? 1 : 0;
    }

    /// <summary>Determines whether a character is a mandatory break other than a carriage return.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Whether the character ends a line.</returns>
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

        return codePoint == ZeroWidthSpace ? LineBreakClass.ZeroWidthSpace : GetListedClass(codePoint);
    }

    /// <summary>Gets the class of the first code point of a text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The position.</param>
    /// <returns>The class.</returns>
    internal static LineBreakClass GetClassAt(ReadOnlySpan<char> text, int index) =>
        GetClass(Rune.DecodeFromUtf16(text[index..], out var rune, out _) == Buffers.OperationStatus.Done ? rune.Value : text[index]);

    /// <summary>Determines whether a line may break between two clusters.</summary>
    /// <param name="before">The class of the cluster before the position.</param>
    /// <param name="after">The class of the cluster after the position.</param>
    /// <returns>Whether a break is allowed.</returns>
    internal static bool CanBreak(LineBreakClass before, LineBreakClass after)
    {
        if (IsUnbreakableBefore(after) || before is LineBreakClass.Glue or LineBreakClass.Opening)
        {
            return false;
        }

        return before switch
        {
            LineBreakClass.Space or LineBreakClass.Tab or LineBreakClass.ZeroWidthSpace => true,
            LineBreakClass.Hyphen => after != LineBreakClass.Digit,
            _ => before == LineBreakClass.Ideograph || after == LineBreakClass.Ideograph,
        };
    }

    /// <summary>Determines whether a class is white space that hangs at the end of a line.</summary>
    /// <param name="value">The class.</param>
    /// <returns>Whether the class is a space, a tab or a newline.</returns>
    internal static bool IsWhitespace(LineBreakClass value) => value is LineBreakClass.Space or LineBreakClass.Tab or LineBreakClass.Newline;

    /// <summary>Determines whether no break is allowed before a class.</summary>
    /// <param name="after">The class of the cluster after the position.</param>
    /// <returns>Whether the class refuses a break before it.</returns>
    private static bool IsUnbreakableBefore(LineBreakClass after) =>
        after is LineBreakClass.Space or LineBreakClass.Tab or LineBreakClass.Glue or LineBreakClass.ZeroWidthSpace or LineBreakClass.Closing;

    /// <summary>Gets the class of a code point that is not a tab, newline or zero width space.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The class.</returns>
    private static LineBreakClass GetListedClass(int codePoint)
    {
        if (InRanges(SpaceRanges, codePoint))
        {
            return LineBreakClass.Space;
        }

        if (Array.IndexOf(GlueCharacters, codePoint) >= 0)
        {
            return LineBreakClass.Glue;
        }

        if (Array.IndexOf(HyphenCharacters, codePoint) >= 0)
        {
            return LineBreakClass.Hyphen;
        }

        if (Array.IndexOf(ClosingCharacters, codePoint) >= 0)
        {
            return LineBreakClass.Closing;
        }

        if (Array.IndexOf(OpeningCharacters, codePoint) >= 0)
        {
            return LineBreakClass.Opening;
        }

        if (InRanges(IdeographRanges, codePoint))
        {
            return LineBreakClass.Ideograph;
        }

        return codePoint is >= '0' and <= '9' ? LineBreakClass.Digit : LineBreakClass.Other;
    }

    /// <summary>Determines whether a code point lies in one of the ranges.</summary>
    /// <param name="ranges">Pairs of first and last code point.</param>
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
