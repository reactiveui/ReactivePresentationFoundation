// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/PtsHost/ListMarkerSourceInfo.cs.
using System.Text;

namespace System.Windows.Documents;

/// <summary>Produces the marker text of list items and the default indent of a list (ListMarkerSourceInfo of WPF).</summary>
internal static class FlowListMarkers
{
    /// <summary>The width of a symbol marker as a share of the font size; WPF measures a Wingdings glyph, which RPF does not have.</summary>
    internal const double SymbolWidthShare = 0.5;

    /// <summary>The size of the shape drawn for a symbol marker as a share of the font size.</summary>
    internal const double SymbolSizeShare = 0.4;

    /// <summary>The share of the line height added to the marker width before the indent is rounded up to whole lines.</summary>
    private const double IndentLines = 1.5;

    /// <summary>The largest number a roman marker shows.</summary>
    private const int MaximumRoman = 3999;

    /// <summary>The widest roman marker in upper case.</summary>
    private const string LargestRomanUpper = "MMMDCCCLXXXVIII";

    /// <summary>The widest roman marker in lower case.</summary>
    private const string LargestRomanLower = "mmmdccclxxxviii";

    /// <summary>The character that ends a numbered marker.</summary>
    private const char NumberSuffix = '.';

    /// <summary>The letters of the lower case Latin marker.</summary>
    private const string LowerLatin = "abcdefghijklmnopqrstuvwxyz";

    /// <summary>The letters of the upper case Latin marker.</summary>
    private const string UpperLatin = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    /// <summary>The number of ones, hundreds, tens and thousands groups of a roman number.</summary>
    private const int RomanGroups = 4;

    /// <summary>The thousand that the first roman group counts in.</summary>
    private const int Thousand = 1000;

    /// <summary>The hundred that the second roman group counts in.</summary>
    private const int Hundred = 100;

    /// <summary>The ten that the third roman group counts in.</summary>
    private const int Ten = 10;

    /// <summary>The five of a roman group.</summary>
    private const int Five = 5;

    /// <summary>The four of a roman group.</summary>
    private const int Four = 4;

    /// <summary>The nine of a roman group.</summary>
    private const int Nine = 9;

    /// <summary>The roman letters of the thousands, hundreds, tens and ones, in lower case, as one, five and ten.</summary>
    private static readonly string[] LowerRoman = ["m??", "cdm", "xlc", "ivx"];

    /// <summary>The roman letters of the thousands, hundreds, tens and ones, in upper case, as one, five and ten.</summary>
    private static readonly string[] UpperRoman = ["M??", "CDM", "XLC", "IVX"];

    /// <summary>Checks whether a marker style is drawn as a shape.</summary>
    /// <param name="style">The marker style.</param>
    /// <returns>Whether the style is disc, circle, square or box.</returns>
    internal static bool IsSymbol(TextMarkerStyle style) => style is TextMarkerStyle.Disc or TextMarkerStyle.Circle or TextMarkerStyle.Square or TextMarkerStyle.Box;

    /// <summary>Checks whether a marker style numbers the items.</summary>
    /// <param name="style">The marker style.</param>
    /// <returns>Whether the style is decimal, Latin or roman.</returns>
    internal static bool IsNumbered(TextMarkerStyle style) =>
        style is TextMarkerStyle.Decimal or TextMarkerStyle.LowerLatin or TextMarkerStyle.UpperLatin or TextMarkerStyle.LowerRoman or TextMarkerStyle.UpperRoman;

    /// <summary>Gets the text of a numbered marker.</summary>
    /// <param name="style">The marker style.</param>
    /// <param name="number">The number of the item, starting at one.</param>
    /// <returns>The marker text with its trailing period, or an empty string for a style that shows a symbol or nothing.</returns>
    internal static string GetText(TextMarkerStyle style, int number) => style switch
    {
        TextMarkerStyle.Decimal => ConvertNumber(number, false, string.Empty),
        TextMarkerStyle.LowerLatin => ConvertNumber(number, true, LowerLatin),
        TextMarkerStyle.UpperLatin => ConvertNumber(number, true, UpperLatin),
        TextMarkerStyle.LowerRoman => ConvertRoman(number, false),
        TextMarkerStyle.UpperRoman => ConvertRoman(number, true),
        _ => string.Empty,
    };

    /// <summary>Gets the default left padding of a list: the width of its widest marker, rounded up to whole lines (ListMarkerSourceInfo.CalculatePadding).</summary>
    /// <param name="list">The list.</param>
    /// <param name="lineHeight">The line height of the list.</param>
    /// <returns>The padding on the start side.</returns>
    internal static double GetDefaultIndent(List list, double lineHeight)
    {
        var width = GetWidestMarkerWidth(list);
        var indent = width + (IndentLines * lineHeight);
        return ((int)(indent / lineHeight) + 1) * lineHeight;
    }

    /// <summary>Measures the widest marker of a list.</summary>
    /// <param name="list">The list.</param>
    /// <returns>The width of the widest marker.</returns>
    private static double GetWidestMarkerWidth(List list)
    {
        if (!IsNumbered(list.MarkerStyle))
        {
            return list.FontSize * SymbolWidthShare;
        }

        var start = list.StartIndex;
        var size = list.ListItems.Count;
        var highest = start;
        if (size > 0)
        {
            highest = int.MaxValue - size < start ? int.MaxValue : start + size - 1;
        }

        var text = list.MarkerStyle switch
        {
            TextMarkerStyle.LowerRoman => GetLargestRoman(start, highest, false),
            TextMarkerStyle.UpperRoman => GetLargestRoman(start, highest, true),
            _ => GetText(list.MarkerStyle, highest),
        };
        var face = new Typeface(list.FontFamily, list.FontStyle, list.FontWeight, list.FontStretch);
        return TextServices.MeasureFormatted(text, list.FontSize, face).Width;
    }

    /// <summary>Converts a number to digits or letters followed by the period.</summary>
    /// <param name="number">The number.</param>
    /// <param name="oneBased">Whether the symbols have no zero, as the letters of the alphabet.</param>
    /// <param name="symbols">The digits or letters.</param>
    /// <returns>The marker text.</returns>
    private static string ConvertNumber(int number, bool oneBased, string symbols)
    {
        if (number < 0 || (oneBased && number < 1))
        {
            return string.Empty;
        }

        if (!oneBased)
        {
            return number.ToString(Globalization.CultureInfo.InvariantCulture) + NumberSuffix;
        }

        var builder = new StringBuilder();
        var rest = number;
        while (rest > 0)
        {
            rest--;
            _ = builder.Insert(0, symbols[rest % symbols.Length]);
            rest /= symbols.Length;
        }

        _ = builder.Append(NumberSuffix);
        return builder.ToString();
    }

    /// <summary>Converts a number to a roman numeral followed by the period.</summary>
    /// <param name="number">The number from one to 3999.</param>
    /// <param name="upper">Whether the letters are upper case.</param>
    /// <returns>The marker text, or an empty string for a number outside the range.</returns>
    private static string ConvertRoman(int number, bool upper)
    {
        if (number is < 1 or > MaximumRoman)
        {
            return string.Empty;
        }

        var letters = upper ? UpperRoman : LowerRoman;
        var builder = new StringBuilder();
        var rest = number;
        var divisor = Thousand;
        for (var group = 0; group < RomanGroups; group++)
        {
            AppendRoman(builder, rest / divisor, letters[group]);
            rest %= divisor;
            divisor /= Ten;
        }

        _ = builder.Append(NumberSuffix);
        return builder.ToString();
    }

    /// <summary>Appends one digit of a roman numeral.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="digit">The digit from zero to nine.</param>
    /// <param name="oneFiveTen">The letters for one, five and ten of this group.</param>
    private static void AppendRoman(StringBuilder builder, int digit, string oneFiveTen)
    {
        if (digit is < 1 or > Nine)
        {
            return;
        }

        if (digit is Four or Nine)
        {
            _ = builder.Append(oneFiveTen[0]);
        }

        if (digit == Nine)
        {
            _ = builder.Append(oneFiveTen[2]);
            return;
        }

        if (digit >= Four)
        {
            _ = builder.Append(oneFiveTen[1]);
        }

        for (var count = digit % Five; count is > 0 and < Four; count--)
        {
            _ = builder.Append(oneFiveTen[0]);
        }
    }

    /// <summary>Finds the roman marker with the most letters among the markers of a list (GetStringForLargestRomanMarker).</summary>
    /// <param name="start">The first number.</param>
    /// <param name="highest">The last number.</param>
    /// <param name="upper">Whether the letters are upper case.</param>
    /// <returns>The marker text.</returns>
    private static string GetLargestRoman(int start, int highest, bool upper)
    {
        if (highest > MaximumRoman)
        {
            return upper ? LargestRomanUpper : LargestRomanLower;
        }

        var best = ConvertRoman(start, upper);
        for (var number = start + 1; number <= highest; number++)
        {
            var text = ConvertRoman(number, upper);
            if (text.Length > best.Length)
            {
                best = text;
            }
        }

        return best;
    }
}
