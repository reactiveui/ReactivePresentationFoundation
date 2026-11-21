// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>The ordered lists of widely installed families that stand in for the Windows families a system composite font names.</summary>
internal static class SystemFontFallback
{
    /// <summary>The first code point of the Hebrew block.</summary>
    private const int FirstRightToLeft = 0x0590;

    /// <summary>The last code point of the Arabic Extended-A block.</summary>
    private const int LastRightToLeft = 0x08FF;

    /// <summary>The first code point of the Hebrew and Arabic presentation forms.</summary>
    private const int FirstPresentationForm = 0xFB1D;

    /// <summary>The last code point of the Arabic presentation forms.</summary>
    private const int LastPresentationForm = 0xFEFF;

    /// <summary>The first code point of the arrows block, where symbols begin.</summary>
    private const int FirstSymbol = 0x2190;

    /// <summary>The last code point of the Miscellaneous Symbols and Arrows block.</summary>
    private const int LastSymbol = 0x2BFF;

    /// <summary>The first code point of the Mahjong Tiles block, where emoji and pictographs begin.</summary>
    private const int FirstPictograph = 0x1F000;

    /// <summary>The last code point of the Symbols and Pictographs Extended-A block.</summary>
    private const int LastPictograph = 0x1FAFF;

    /// <summary>The first code point of the Hiragana block.</summary>
    private const int FirstKana = 0x3040;

    /// <summary>The last code point of the Katakana block.</summary>
    private const int LastKana = 0x30FF;

    /// <summary>The first code point of the Hangul Jamo block.</summary>
    private const int FirstHangulJamo = 0x1100;

    /// <summary>The last code point of the Hangul Jamo block.</summary>
    private const int LastHangulJamo = 0x11FF;

    /// <summary>The first code point of the Hangul Compatibility Jamo block.</summary>
    private const int FirstHangul = 0x3130;

    /// <summary>The last code point of the Hangul Syllables block.</summary>
    private const int LastHangul = 0xD7AF;

    /// <summary>The first code point of the CJK Radicals Supplement block.</summary>
    private const int FirstIdeograph = 0x2E80;

    /// <summary>The last code point of the CJK Unified Ideographs block.</summary>
    private const int LastIdeograph = 0xA4CF;

    /// <summary>The first code point of the CJK Compatibility Ideographs block.</summary>
    private const int FirstCompatibilityIdeograph = 0xF900;

    /// <summary>The last code point of the Halfwidth and Fullwidth Forms block.</summary>
    private const int LastFullwidth = 0xFFEF;

    /// <summary>The first code point of the supplementary ideographic planes.</summary>
    private const int FirstSupplementaryIdeograph = 0x20000;

    /// <summary>The last code point of the supplementary ideographic planes.</summary>
    private const int LastSupplementaryIdeograph = 0x3FFFF;

    /// <summary>The families that cover Latin, Greek, Cyrillic and most other alphabetic text.</summary>
    private static readonly string[] Latin =
    [
        "Arial", "Helvetica Neue", "Helvetica", "Liberation Sans", "DejaVu Sans", "Noto Sans", "Cantarell", "Ubuntu",
    ];

    /// <summary>The families that cover Hebrew and Arabic.</summary>
    private static readonly string[] RightToLeft =
    [
        "Arial", "Tahoma", "Geeza Pro", "Arial Hebrew", "Noto Sans Arabic", "Noto Sans Hebrew", "DejaVu Sans",
    ];

    /// <summary>The families that cover symbols and emoji.</summary>
    private static readonly string[] Symbols =
    [
        "Segoe UI Symbol", "Segoe UI Emoji", "Apple Symbols", "Apple Color Emoji", "Noto Sans Symbols", "Noto Sans Symbols 2", "Noto Color Emoji", "DejaVu Sans",
    ];

    /// <summary>The families that cover Han characters for Simplified Chinese.</summary>
    private static readonly string[] SimplifiedChinese =
    [
        "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Noto Sans SC", "Source Han Sans SC", "WenQuanYi Micro Hei",
    ];

    /// <summary>The families that cover Han characters for Traditional Chinese.</summary>
    private static readonly string[] TraditionalChinese =
    [
        "Microsoft JhengHei", "PingFang TC", "Noto Sans CJK TC", "Noto Sans TC", "Source Han Sans TC",
    ];

    /// <summary>The families that cover Han characters and kana for Japanese.</summary>
    private static readonly string[] Japanese =
    [
        "Yu Gothic", "Meiryo", "Hiragino Sans", "Hiragino Kaku Gothic ProN", "Noto Sans CJK JP", "Noto Sans JP", "Source Han Sans JP", "IPAGothic",
    ];

    /// <summary>The families that cover Hangul and Han characters for Korean.</summary>
    private static readonly string[] Korean =
    [
        "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Noto Sans KR", "Source Han Sans KR", "NanumGothic",
    ];

    /// <summary>Gets the ordered list of families to try for a character when the families a composite map names are not installed.</summary>
    /// <param name="codePoint">The Unicode scalar value.</param>
    /// <param name="languageTag">The IETF language tag of the text, or null.</param>
    /// <returns>The family names, most preferred first.</returns>
    internal static string[] GetPreferredFamilies(int codePoint, string? languageTag)
    {
        if (IsSymbol(codePoint))
        {
            return Symbols;
        }

        if (IsRightToLeft(codePoint))
        {
            return RightToLeft;
        }

        if (codePoint is >= FirstKana and <= LastKana)
        {
            return Japanese;
        }

        if (IsHangul(codePoint))
        {
            return Korean;
        }

        return IsIdeograph(codePoint) ? GetHanFamilies(languageTag) : Latin;
    }

    /// <summary>Checks whether a code point is a symbol, an arrow, an emoji or a pictograph.</summary>
    /// <param name="codePoint">The Unicode scalar value.</param>
    /// <returns>Whether the code point belongs to a symbol block.</returns>
    private static bool IsSymbol(int codePoint) => codePoint is >= FirstSymbol and <= LastSymbol or >= FirstPictograph and <= LastPictograph;

    /// <summary>Checks whether a code point is Hebrew or Arabic.</summary>
    /// <param name="codePoint">The Unicode scalar value.</param>
    /// <returns>Whether the code point belongs to a right-to-left block.</returns>
    private static bool IsRightToLeft(int codePoint) =>
        codePoint is >= FirstRightToLeft and <= LastRightToLeft or >= FirstPresentationForm and <= LastPresentationForm;

    /// <summary>Checks whether a code point is Hangul.</summary>
    /// <param name="codePoint">The Unicode scalar value.</param>
    /// <returns>Whether the code point belongs to a Hangul block.</returns>
    private static bool IsHangul(int codePoint) =>
        codePoint is >= FirstHangulJamo and <= LastHangulJamo or >= FirstHangul and <= LastHangul;

    /// <summary>Checks whether a code point lies in an ideographic block.</summary>
    /// <param name="codePoint">The Unicode scalar value.</param>
    /// <returns>Whether the code point is an ideograph, radical or fullwidth form.</returns>
    private static bool IsIdeograph(int codePoint) =>
        codePoint is >= FirstIdeograph and <= LastIdeograph
            or >= FirstCompatibilityIdeograph and <= LastFullwidth
            or >= FirstSupplementaryIdeograph and <= LastSupplementaryIdeograph;

    /// <summary>Chooses the families for Han characters from the language of the text.</summary>
    /// <param name="languageTag">The IETF language tag of the text, or null.</param>
    /// <returns>The families of the language; Simplified Chinese when the language does not decide.</returns>
    private static string[] GetHanFamilies(string? languageTag)
    {
        var tag = languageTag ?? string.Empty;
        if (tag.StartsWith("ja", StringComparison.OrdinalIgnoreCase))
        {
            return Japanese;
        }

        if (tag.StartsWith("ko", StringComparison.OrdinalIgnoreCase))
        {
            return Korean;
        }

        var traditional = tag.Contains("Hant", StringComparison.OrdinalIgnoreCase)
            || tag.EndsWith("-TW", StringComparison.OrdinalIgnoreCase)
            || tag.EndsWith("-HK", StringComparison.OrdinalIgnoreCase)
            || tag.EndsWith("-MO", StringComparison.OrdinalIgnoreCase);
        return traditional ? TraditionalChinese : SimplifiedChinese;
    }
}
