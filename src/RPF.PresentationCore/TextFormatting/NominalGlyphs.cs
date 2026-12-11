// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Typeface.cs (CheckFastPathNominalGlyphs).

using System.Globalization;

namespace System.Windows.Media.TextFormatting;

/// <summary>Decides whether a run of text can be shown with the nominal glyphs of its face, as the simple text line of WPF requires.</summary>
internal static class NominalGlyphs
{
    /// <summary>The first character that may need shaping beyond nominal glyphs (combining marks start here).</summary>
    private const int FirstShapedCharacter = 0x0300;

    /// <summary>The first character after the combining marks of the Latin script block that is nominal again (Greek).</summary>
    private const int FirstNominalAfterMarks = 0x0370;

    /// <summary>The first character of the scripts that need shaping or reordering (Hebrew).</summary>
    private const int FirstComplexScript = 0x0590;

    /// <summary>The first character that is not ASCII, from which every character is looked up in the face.</summary>
    private const int AsciiLimit = 0x80;

    /// <summary>The number of ASCII characters that one word of the record of the characters found in the face holds.</summary>
    private const int KnownWordBits = 64;

    /// <summary>Determines whether a character is shown with a nominal glyph, whatever the face.</summary>
    /// <param name="character">The character.</param>
    /// <returns>False for combining marks, surrogates and the scripts that need shaping or reordering; the fast text and ideographic characters are not complex.</returns>
    internal static bool IsSimple(char character) =>
        character < FirstShapedCharacter
        || character is >= (char)FirstNominalAfterMarks and < (char)FirstComplexScript
        || IsFastText(character)
        || IsIdeograph(character);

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

    /// <summary>Determines whether a character is one of the fast text ranges: Latin, Vietnamese precomposed letters, hiragana and kana.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Whether it is fast text.</returns>
    private static bool IsFastText(char character) =>
        character is >= (char)0x20 and <= (char)0x7E
        or >= (char)0xA1 and <= (char)0x24F
        or >= (char)0x1E00 and <= (char)0x1EFF
        or >= (char)0x3040 and <= (char)0x3098
        or >= (char)0x309B and <= (char)0x30FF;

    /// <summary>Determines whether a character is a CJK ideograph.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Whether it is in the unified, extension A or compatibility ideograph blocks of the basic plane.</returns>
    private static bool IsIdeograph(char character) =>
        character is >= (char)0x3400 and <= (char)0x4DBF
        or >= (char)0x4E00 and <= (char)0x9FFF
        or >= (char)0xF900 and <= (char)0xFAFF;
}
