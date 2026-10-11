// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from dotnet/wpf v10.0.13 TextMarkerSource.cs under the .NET Foundation MIT license.
using System.Globalization;
using System.Text;

namespace System.Windows.Media.TextFormatting;

/// <summary>Formats positive marker indices without culture-dependent digits.</summary>
internal static class SimpleMarkerNumbers
{
    /// <summary>The largest index represented as a Roman numeral.</summary>
    private const int RomanLimit = 3999;

    /// <summary>The value of one thousand.</summary>
    private const int Thousands = 1000;

    /// <summary>The value of one hundred.</summary>
    private const int Hundreds = 100;

    /// <summary>The value of ten.</summary>
    private const int Tens = 10;

    /// <summary>The subtractive Roman digit four.</summary>
    private const int Four = 4;

    /// <summary>The midpoint Roman digit five.</summary>
    private const int Five = 5;

    /// <summary>The subtractive Roman digit nine.</summary>
    private const int Nine = 9;

    /// <summary>The index of the ten symbol in a one/five/ten triplet.</summary>
    private const int TenSymbol = 2;

    /// <summary>Builds the characters for one already validated indexed marker.</summary>
    /// <param name="style">The indexed marker style.</param>
    /// <param name="index">The positive marker index.</param>
    /// <returns>The complete marker character buffer.</returns>
    internal static char[] Create(TextMarkerStyle style, int index) => style switch
    {
        TextMarkerStyle.Decimal => Digits(index, false, "0123456789"),
        TextMarkerStyle.LowerLatin => Digits(index, true, "abcdefghijklmnopqrstuvwxyz"),
        TextMarkerStyle.UpperLatin => Digits(index, true, "ABCDEFGHIJKLMNOPQRSTUVWXYZ"),
        TextMarkerStyle.LowerRoman => Roman(index, false),
        TextMarkerStyle.UpperRoman => Roman(index, true),
        _ => throw new ArgumentOutOfRangeException(nameof(style)),
    };

    /// <summary>Builds decimal or one-based alphabetic digits directly into the retained buffer.</summary>
    /// <param name="number">The positive index.</param>
    /// <param name="oneBased">Whether the alphabet has no zero digit.</param>
    /// <param name="symbols">The ordered numeric alphabet.</param>
    /// <returns>The digits followed by a period.</returns>
    private static char[] Digits(int number, bool oneBased, string symbols)
    {
        var disjoint = oneBased ? 1 : 0;
        number -= disjoint;
        var radix = symbols.Length;
        if (number < radix)
        {
            return [symbols[number], '.'];
        }

        var digits = 1;
        for (long limit = radix, power = radix; number >= limit; digits++)
        {
            power *= radix;
            limit = power + (limit * disjoint);
        }

        var result = new char[digits + 1];
        result[digits] = '.';
        for (var position = digits - 1; position >= 0; position--)
        {
            result[position] = symbols[number % radix];
            number = (number / radix) - disjoint;
        }

        return result;
    }

    /// <summary>Builds canonical Roman numerals, with a bare decimal fallback beyond 3999.</summary>
    /// <param name="number">The positive index.</param>
    /// <param name="uppercase">Whether to use uppercase symbols.</param>
    /// <returns>The retained Roman or fallback decimal characters.</returns>
    private static char[] Roman(int number, bool uppercase)
    {
        if (number > RomanLimit)
        {
            return number.ToString(CultureInfo.InvariantCulture).ToCharArray();
        }

        StringBuilder builder = new();
        AppendRoman(builder, number / Thousands, uppercase ? "M??" : "m??");
        number %= Thousands;
        AppendRoman(builder, number / Hundreds, uppercase ? "CDM" : "cdm");
        number %= Hundreds;
        AppendRoman(builder, number / Tens, uppercase ? "XLC" : "xlc");
        AppendRoman(builder, number % Tens, uppercase ? "IVX" : "ivx");
        _ = builder.Append('.');
        var result = new char[builder.Length];
        builder.CopyTo(0, result, 0, result.Length);
        return result;
    }

    /// <summary>Appends one Roman digit using its one/five/ten symbols.</summary>
    /// <param name="builder">The output buffer.</param>
    /// <param name="number">The digit from zero to nine.</param>
    /// <param name="symbols">The one/five/ten triplet.</param>
    private static void AppendRoman(StringBuilder builder, int number, string symbols)
    {
        if (number is Four or Nine)
        {
            _ = builder.Append(symbols[0]);
        }

        if (number == Nine)
        {
            _ = builder.Append(symbols[TenSymbol]);
            return;
        }

        if (number >= Four)
        {
            _ = builder.Append(symbols[1]);
        }

        for (var remaining = number % Five; remaining is > 0 and < Four; remaining--)
        {
            _ = builder.Append(symbols[0]);
        }
    }
}
