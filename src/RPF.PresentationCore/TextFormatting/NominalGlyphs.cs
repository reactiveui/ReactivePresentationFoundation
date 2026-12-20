// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Typeface.cs (CheckFastPathNominalGlyphs).
// The complex, fast text and ideograph ranges were read from the native character attribute table of WPF 11.0.0 (MILGetClassificationTables)
// through MS.Internal.Classification on Windows.

using System.Globalization;

namespace System.Windows.Media.TextFormatting;

/// <summary>Decides whether a run of text can be shown with the nominal glyphs of its face, as the simple text line of WPF requires.</summary>
internal static class NominalGlyphs
{
    /// <summary>The first character that is not ASCII, from which every character is looked up in the face.</summary>
    private const int AsciiLimit = 0x80;

    /// <summary>The number of ASCII characters that one word of the record of the characters found in the face holds.</summary>
    private const int KnownWordBits = 64;

    /// <summary>The number of values that describe a range: its first and its last code unit.</summary>
    private const int RangeValues = 2;

    /// <summary>Gets the ranges, first and last code unit in pairs, that WPF's native character attribute table flags <c>CharacterComplex</c>.</summary>
    private static ReadOnlySpan<ushort> ComplexRanges =>
    [
        0x0000, 0x001F, 0x007F, 0x00A0, 0x00AD, 0x00AD, 0x0300, 0x036F, 0x0483, 0x0489, 0x0590, 0x109F, 0x1100, 0x167F, 0x1700, 0x1DFF,
        0x200B, 0x200F, 0x2028, 0x202E, 0x2060, 0x2060, 0x206A, 0x206F, 0x20AA, 0x20AA, 0x20D0, 0x20FF, 0x23DA, 0x23DB, 0x2B00, 0x2E7F,
        0x3006, 0x3007, 0x3021, 0x302F, 0x3031, 0x3035, 0x3038, 0x303A, 0x3099, 0x309A, 0x3100, 0x318F, 0x31A0, 0x31EF, 0x3200, 0x321F,
        0x3260, 0x327F, 0x32C0, 0x3357, 0x3371, 0x3376, 0x3380, 0x33DF, 0xA000, 0xF8FF, 0xFB1D, 0xFE2F, 0xFE69, 0xFE69, 0xFE70, 0xFF00,
        0xFF04, 0xFF04, 0xFFA0, 0xFFDF, 0xFFE1, 0xFFE1, 0xFFE5, 0xFFE7, 0xFFEF, 0xFFEF, 0xFFF9, 0xFFFB, 0xFFFE, 0xFFFF
    ];

    /// <summary>Gets the ranges, first and last code unit in pairs, that WPF's native character attribute table flags <c>CharacterFastText</c>.</summary>
    private static ReadOnlySpan<ushort> FastTextRanges =>
    [
        0x0020, 0x007E, 0x00A1, 0x00AC, 0x00AE, 0x00FF, 0x0180, 0x024F, 0x1E00, 0x1EFF, 0x3040, 0x3098, 0x309B, 0x30FF
    ];

    /// <summary>Gets the ranges, first and last code unit in pairs, that WPF's native character attribute table flags <c>CharacterIdeo</c>.</summary>
    private static ReadOnlySpan<ushort> IdeographRanges =>
    [
        0x3400, 0x9FFF, 0xF900, 0xFAFF
    ];

    /// <summary>Determines whether a character is shown with a nominal glyph, whatever the face.</summary>
    /// <param name="character">The character.</param>
    /// <returns>False for the characters that WPF's native character attribute table flags complex.</returns>
    internal static bool IsSimple(char character) => !InRanges(ComplexRanges, character);

    /// <summary>Determines whether the characters of a text are all shown with nominal glyphs, whatever the face.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Whether every character is simple.</returns>
    internal static bool AreSimple(string text)
    {
        for (var index = 0; index < text.Length; index++)
        {
            if (!IsSimple(text[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether a text can be shown with the nominal glyphs of a face.</summary>
    /// <param name="face">The face of the text.</param>
    /// <param name="text">The text, whose characters are all simple.</param>
    /// <param name="culture">The culture of the text.</param>
    /// <returns>
    /// Whether the face has a glyph for every character and no layout feature that touches them: a face without required features qualifies,
    /// a face with a localized form qualifies for the major languages, and a face with features for ideographs or fast text does not
    /// for text of those characters. A symbol face always qualifies.
    /// </returns>
    internal static bool Check(GlyphTypeface face, string text, CultureInfo? culture)
    {
        if (face.Symbol)
        {
            return true;
        }

        var allFastText = true;
        var allIdeographs = true;
        ulong knownLow = 0;
        ulong knownHigh = 0;
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (!HasGlyph(face, character, ref knownLow, ref knownHigh))
            {
                return false;
            }

            allFastText &= IsFastText(character);
            allIdeographs &= IsIdeograph(character);
        }

        var typography = face.TypographyAvailabilities;
        if (allFastText)
        {
            if ((typography & (TypographyAvailabilities.FastTextTypographyAvailable | TypographyAvailabilities.FastTextMajorLanguageLocalizedFormAvailable)) != 0)
            {
                return false;
            }

            return (typography & TypographyAvailabilities.FastTextExtraLanguageLocalizedFormAvailable) == 0
                || OpenTypeLayoutTypography.IsMajorCulture(TextCultureMapper.GetSpecificCulture(culture));
        }

        return allIdeographs
            ? (typography & TypographyAvailabilities.IdeoTypographyAvailable) == 0
            : (typography & TypographyAvailabilities.Available) == 0;
    }

    /// <summary>Determines whether the face has a glyph for a character, asking the face once for each ASCII character of a text.</summary>
    /// <param name="face">The face.</param>
    /// <param name="character">The character.</param>
    /// <param name="knownLow">The ASCII characters below 64 that were found in the face.</param>
    /// <param name="knownHigh">The ASCII characters from 64 that were found in the face.</param>
    /// <returns>Whether the face has a glyph.</returns>
    private static bool HasGlyph(GlyphTypeface face, char character, ref ulong knownLow, ref ulong knownHigh)
    {
        if (character >= AsciiLimit)
        {
            return face.MapCodePoint(character) != 0;
        }

        ref var known = ref (character < KnownWordBits ? ref knownLow : ref knownHigh);
        var bit = 1UL << (character % KnownWordBits);
        if ((known & bit) != 0)
        {
            return true;
        }

        if (face.MapCodePoint(character) == 0)
        {
            return false;
        }

        known |= bit;
        return true;
    }

    /// <summary>Determines whether a character is fast text, as WPF's native character attribute table flags it.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Whether it is fast text.</returns>
    private static bool IsFastText(char character) => InRanges(FastTextRanges, character);

    /// <summary>Determines whether a character is an ideograph, as WPF's native character attribute table flags it.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Whether it is an ideograph.</returns>
    private static bool IsIdeograph(char character) => InRanges(IdeographRanges, character);

    /// <summary>Determines whether a character is in one of a sorted list of ranges.</summary>
    /// <param name="ranges">The first and the last code unit of each range, in pairs, in ascending order.</param>
    /// <param name="character">The character.</param>
    /// <returns>Whether a range holds the character.</returns>
    private static bool InRanges(ReadOnlySpan<ushort> ranges, char character)
    {
        var low = 0;
        var high = (ranges.Length / RangeValues) - 1;
        while (low <= high)
        {
            var middle = (low + high) >>> 1;
            if (character < ranges[middle * RangeValues])
            {
                high = middle - 1;
            }
            else if (character > ranges[(middle * RangeValues) + 1])
            {
                low = middle + 1;
            }
            else
            {
                return true;
            }
        }

        return false;
    }
}
