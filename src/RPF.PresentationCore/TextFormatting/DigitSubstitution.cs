// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/NumberSubstitution.cs.

using System.Globalization;

namespace System.Windows.Media.TextFormatting;

/// <summary>Replaces the European digits of a run with the digits its number substitution asks for, before the text is shaped.</summary>
internal static class DigitSubstitution
{
    /// <summary>The number of decimal digits.</summary>
    private const int DigitCount = 10;

    /// <summary>The number of symbols that are substituted beside the digits: the percent sign, the group separator and the decimal separator.</summary>
    private const int SymbolCount = 3;

    /// <summary>The index of the percent sign in the symbols.</summary>
    private const int PercentIndex = 0;

    /// <summary>The index of the group separator in the symbols.</summary>
    private const int GroupIndex = 1;

    /// <summary>The index of the decimal separator in the symbols.</summary>
    private const int DecimalIndex = 2;

    /// <summary>The mask that selects the primary language of a culture identifier.</summary>
    private const int PrimaryLanguageMask = 0xFF;

    /// <summary>The primary language identifiers of Arabic and Persian, whose digits depend on the context in the context method.</summary>
    private const int ArabicLanguage = 0x01;

    /// <summary>The primary language identifier of Persian.</summary>
    private const int PersianLanguage = 0x29;

    /// <summary>The number of values that make up one entry of a table of pairs.</summary>
    private const int RangePairSize = 2;

    /// <summary>The Arabic percent sign that the Arabic scripts show beside their digits.</summary>
    private const char ArabicPercent = '٪';

    /// <summary>The Arabic decimal separator.</summary>
    private const char ArabicDecimal = '٫';

    /// <summary>The Arabic group separator.</summary>
    private const char ArabicGroup = '٬';

    /// <summary>The first and last characters of the Arabic blocks that give digits the Arabic context.</summary>
    private static readonly int[] ArabicRanges = [0x0600, 0x06FF, 0x0750, 0x077F, 0x08A0, 0x08FF, 0xFB50, 0xFDFF, 0xFE70, 0xFEFF];

    /// <summary>The primary language identifiers of the languages written in the Arabic script, which show Arabic symbols beside their traditional digits.</summary>
    private static readonly int[] ArabicScriptLanguages = [0x01, 0x20, 0x29, 0x63, 0x8C];

    /// <summary>The Unicode value of the zero of the traditional digits of each primary language, in pairs of language and zero.</summary>
    private static readonly int[] TraditionalZeros =
    [
        0x01, 0x0660, 0x1E, 0x0E50, 0x20, 0x06F0, 0x29, 0x06F0, 0x39, 0x0966, 0x45, 0x09E6, 0x47, 0x0AE6, 0x48, 0x0B66, 0x49, 0x0BE6, 0x4A, 0x0C66,
        0x4B, 0x0CE6, 0x4C, 0x0D66, 0x4D, 0x09E6, 0x4E, 0x0966, 0x4F, 0x0966, 0x51, 0x0F20, 0x53, 0x17E0, 0x54, 0x0ED0, 0x55, 0x1040, 0x57, 0x0966,
        0x58, 0x09E6, 0x61, 0x0966, 0x63, 0x06F0, 0x8C, 0x06F0,
    ];

    /// <summary>Applies the number substitution of a run to its text.</summary>
    /// <param name="text">The text of the run.</param>
    /// <param name="properties">The properties of the run.</param>
    /// <returns>The text with the substituted digits, or the same text when no digit changes.</returns>
    internal static string Apply(string text, TextRunProperties properties) => Apply(text, properties.CultureInfo, properties.NumberSubstitution);

    /// <summary>
    /// Applies a number substitution to the text of a run, as <c>DigitMap</c> does: the digits, and the percent sign, group separator and decimal
    /// separator that stand beside a digit.
    /// </summary>
    /// <param name="text">The text of the run.</param>
    /// <param name="textCulture">The culture of the text, which the substitution uses when its culture source is the text.</param>
    /// <param name="substitution">The number substitution, or null for the substitution of the culture.</param>
    /// <returns>The text with the substituted digits, or the same text when no digit changes.</returns>
    internal static string Apply(string text, CultureInfo? textCulture, NumberSubstitution? substitution)
    {
        if (text.AsSpan().IndexOfAnyInRange('0', '9') < 0 || !TryResolve(textCulture, substitution, out var digits, out var symbols, out var contextual))
        {
            return text;
        }

        var chars = text.ToCharArray();
        var arabicContext = false;
        for (var index = 0; index < chars.Length; index++)
        {
            var character = chars[index];
            if (char.IsLetter(character))
            {
                arabicContext = IsArabicLetter(character);
                continue;
            }

            if (contextual && !arabicContext)
            {
                continue;
            }

            if (character is >= '0' and <= '9')
            {
                chars[index] = digits[character - '0'];
            }
            else if (IsBesideDigit(text, index))
            {
                chars[index] = MapSymbol(character, symbols);
            }
        }

        return new(chars);
    }

    /// <summary>Resolves the digits and symbols a run is shown with.</summary>
    /// <param name="textCulture">The culture of the text.</param>
    /// <param name="substitution">The number substitution of the run, or null.</param>
    /// <param name="digits">Receives the characters of the digits zero to nine.</param>
    /// <param name="symbols">Receives the characters of the percent sign, the group separator and the decimal separator.</param>
    /// <param name="contextual">Receives whether the digits depend on the preceding letter.</param>
    /// <returns>Whether digits are substituted.</returns>
    private static bool TryResolve(CultureInfo? textCulture, NumberSubstitution? substitution, out char[] digits, out char[] symbols, out bool contextual)
    {
        digits = [];
        symbols = [];
        contextual = false;
        var culture = GetNumberCulture(textCulture, substitution);
        if (culture is null)
        {
            return false;
        }

        var method = substitution?.Substitution ?? NumberSubstitutionMethod.AsCulture;
        if (method == NumberSubstitutionMethod.AsCulture)
        {
            method = culture.NumberFormat.DigitSubstitution switch
            {
                DigitShapes.Context => NumberSubstitutionMethod.Context,
                DigitShapes.NativeNational => NumberSubstitutionMethod.NativeNational,
                _ => NumberSubstitutionMethod.European,
            };
        }

        if (method == NumberSubstitutionMethod.Context)
        {
            contextual = IsLanguage(culture, ArabicLanguage) || IsLanguage(culture, PersianLanguage);
            return contextual && TryGetTraditionalDigits(culture, out digits, out symbols);
        }

        return method switch
        {
            NumberSubstitutionMethod.NativeNational => TryGetNativeDigits(culture, out digits, out symbols),
            NumberSubstitutionMethod.Traditional => TryGetTraditionalDigits(culture, out digits, out symbols),
            _ => false,
        };
    }

    /// <summary>Gets the culture whose digits are used.</summary>
    /// <param name="textCulture">The culture of the text.</param>
    /// <param name="substitution">The number substitution of the run, or null.</param>
    /// <returns>The culture, or null.</returns>
    private static CultureInfo? GetNumberCulture(CultureInfo? textCulture, NumberSubstitution? substitution) => substitution?.CultureSource switch
    {
        null or NumberCultureSource.Text => TextCultureMapper.GetSpecificCulture(textCulture),
        NumberCultureSource.User => CultureInfo.CurrentCulture,
        NumberCultureSource.Override => substitution.CultureOverride,
        _ => null,
    };

    /// <summary>Checks whether a symbol character has a European digit next to it, so that it is part of a number.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the character.</param>
    /// <returns>Whether the character is a number symbol beside a digit.</returns>
    private static bool IsBesideDigit(string text, int index) =>
        text[index] is '%' or ',' or '.'
        && ((index > 0 && text[index - 1] is >= '0' and <= '9') || (index + 1 < text.Length && text[index + 1] is >= '0' and <= '9'));

    /// <summary>Gets the character a culture shows for a number symbol.</summary>
    /// <param name="character">The European symbol.</param>
    /// <param name="symbols">The percent sign, group separator and decimal separator of the digit culture.</param>
    /// <returns>The substituted symbol.</returns>
    private static char MapSymbol(char character, char[] symbols) => character switch
    {
        '%' => symbols[PercentIndex],
        ',' => symbols[GroupIndex],
        _ => symbols[DecimalIndex],
    };

    /// <summary>Gets the symbol a culture shows for a number symbol, or the European character when the symbol is not one character.</summary>
    /// <param name="symbol">The symbol of the culture.</param>
    /// <param name="fallback">The European character.</param>
    /// <returns>The character to show.</returns>
    private static char SingleCharacter(string symbol, char fallback) => symbol.Length == 1 ? symbol[0] : fallback;

    /// <summary>Gets the symbols of a culture.</summary>
    /// <param name="culture">The culture.</param>
    /// <returns>The percent sign, group separator and decimal separator.</returns>
    private static char[] GetNativeSymbols(CultureInfo culture)
    {
        var symbols = new char[SymbolCount];
        symbols[PercentIndex] = SingleCharacter(culture.NumberFormat.PercentSymbol, '%');
        symbols[GroupIndex] = SingleCharacter(culture.NumberFormat.NumberGroupSeparator, ',');
        symbols[DecimalIndex] = SingleCharacter(culture.NumberFormat.NumberDecimalSeparator, '.');
        return symbols;
    }

    /// <summary>Gets the native digits of a culture.</summary>
    /// <param name="culture">The culture.</param>
    /// <param name="digits">Receives the digits zero to nine.</param>
    /// <param name="symbols">Receives the symbols of the culture.</param>
    /// <returns>Whether the culture has native digits that are not the European ones, each of one character.</returns>
    private static bool TryGetNativeDigits(CultureInfo culture, out char[] digits, out char[] symbols)
    {
        digits = new char[DigitCount];
        symbols = [];
        var native = culture.NumberFormat.NativeDigits;
        var latin = true;
        for (var index = 0; index < DigitCount; index++)
        {
            if (native[index].Length != 1)
            {
                return false;
            }

            digits[index] = native[index][0];
            latin &= digits[index] == (char)('0' + index);
        }

        symbols = GetNativeSymbols(culture);
        return !latin;
    }

    /// <summary>Gets the traditional digits of a culture: those of its script, or its native digits when the script is not known.</summary>
    /// <param name="culture">The culture.</param>
    /// <param name="digits">Receives the digits zero to nine.</param>
    /// <param name="symbols">Receives the symbols shown beside the digits.</param>
    /// <returns>Whether the culture has traditional digits.</returns>
    private static bool TryGetTraditionalDigits(CultureInfo culture, out char[] digits, out char[] symbols)
    {
        var language = culture.LCID & PrimaryLanguageMask;
        for (var index = 0; index < TraditionalZeros.Length; index += RangePairSize)
        {
            if (TraditionalZeros[index] == language)
            {
                digits = new char[DigitCount];
                for (var digit = 0; digit < DigitCount; digit++)
                {
                    digits[digit] = (char)(TraditionalZeros[index + 1] + digit);
                }

                symbols = Array.IndexOf(ArabicScriptLanguages, language) >= 0 ? [ArabicPercent, ArabicGroup, ArabicDecimal] : ['%', ',', '.'];
                return true;
            }
        }

        return TryGetNativeDigits(culture, out digits, out symbols);
    }

    /// <summary>Checks the primary language of a culture.</summary>
    /// <param name="culture">The culture.</param>
    /// <param name="language">The primary language identifier.</param>
    /// <returns>Whether the culture is of that language.</returns>
    private static bool IsLanguage(CultureInfo culture, int language) => (culture.LCID & PrimaryLanguageMask) == language;

    /// <summary>Checks whether a letter is in an Arabic block.</summary>
    /// <param name="character">The letter.</param>
    /// <returns>Whether the letter gives following digits the Arabic context.</returns>
    private static bool IsArabicLetter(char character)
    {
        for (var index = 0; index < ArabicRanges.Length; index += RangePairSize)
        {
            if (character >= ArabicRanges[index] && character <= ArabicRanges[index + 1])
            {
                return true;
            }
        }

        return false;
    }
}
