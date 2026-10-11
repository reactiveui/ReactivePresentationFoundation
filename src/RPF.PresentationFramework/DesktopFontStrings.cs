// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using RPF.Presentation;

namespace System.Windows;

/// <summary>Reads the font strings of the Linux desktops: the Pango description GNOME and GTK keep and the Qt string of KDE.</summary>
internal static class DesktopFontStrings
{
    /// <summary>The number of device-independent units in a point: 96 per inch over 72 per inch.</summary>
    private const double UnitsPerPoint = 96.0 / 72.0;

    /// <summary>The fewest words of a Pango description: a family and a size.</summary>
    private const int MinimumWords = 2;

    /// <summary>The suffix of a Pango size given in pixels.</summary>
    private const string PixelSuffix = "px";

    /// <summary>The smallest number of fields of a Qt font string that has the style: family, point size, pixel size, hint, weight and style.</summary>
    private const int QtStyleFieldCount = 6;

    /// <summary>The index of the point size in a Qt font string.</summary>
    private const int QtPointSizeField = 1;

    /// <summary>The index of the pixel size in a Qt font string.</summary>
    private const int QtPixelSizeField = 2;

    /// <summary>The index of the weight in a Qt font string.</summary>
    private const int QtWeightField = 4;

    /// <summary>The index of the style in a Qt font string.</summary>
    private const int QtStyleField = 5;

    /// <summary>The index of the underline flag in a Qt font string.</summary>
    private const int QtUnderlineField = 6;

    /// <summary>The index of the strike-out flag in a Qt font string.</summary>
    private const int QtStrikeOutField = 7;

    /// <summary>The weight Qt 5 gives a thin font, on its scale of 0 to 99.</summary>
    private const int QtThin = 0;

    /// <summary>The weight Qt 5 gives an extra light font.</summary>
    private const int QtExtraLight = 12;

    /// <summary>The weight Qt 5 gives a light font.</summary>
    private const int QtLight = 25;

    /// <summary>The weight Qt 5 gives a normal font.</summary>
    private const int QtNormal = 50;

    /// <summary>The weight Qt 5 gives a medium font.</summary>
    private const int QtMedium = 57;

    /// <summary>The weight Qt 5 gives a demi-bold font.</summary>
    private const int QtDemiBold = 63;

    /// <summary>The weight Qt 5 gives a bold font.</summary>
    private const int QtBold = 75;

    /// <summary>The weight Qt 5 gives an extra bold font.</summary>
    private const int QtExtraBold = 81;

    /// <summary>The weight Qt 5 gives a black font.</summary>
    private const int QtBlack = 87;

    /// <summary>The largest weight of the scale Qt 5 used; Qt 6 uses the 100 to 900 scale of OpenType.</summary>
    private const int QtFiveWeightLimit = 99;

    /// <summary>The smallest weight of OpenType.</summary>
    private const int MinimumOpenTypeWeight = 1;

    /// <summary>The largest weight of OpenType.</summary>
    private const int MaximumOpenTypeWeight = 999;

    /// <summary>The weights of Qt 5 and the weight of OpenType each one means.</summary>
    private static readonly (int Qt, FontWeight Weight)[] QtWeights =
    [
        (QtThin, FontWeights.Thin),
        (QtExtraLight, FontWeights.ExtraLight),
        (QtLight, FontWeights.Light),
        (QtNormal, FontWeights.Normal),
        (QtMedium, FontWeights.Medium),
        (QtDemiBold, FontWeights.DemiBold),
        (QtBold, FontWeights.Bold),
        (QtExtraBold, FontWeights.ExtraBold),
        (QtBlack, FontWeights.Black),
    ];

    /// <summary>The Pango style words and the weight each one means.</summary>
    private static readonly (string Word, FontWeight Weight)[] WeightWords =
    [
        ("thin", FontWeights.Thin),
        ("ultra-light", FontWeights.ExtraLight),
        ("ultralight", FontWeights.ExtraLight),
        ("extra-light", FontWeights.ExtraLight),
        ("light", FontWeights.Light),
        ("semi-light", FontWeights.Light),
        ("book", FontWeights.Normal),
        ("regular", FontWeights.Normal),
        ("normal", FontWeights.Normal),
        ("medium", FontWeights.Medium),
        ("semi-bold", FontWeights.SemiBold),
        ("semibold", FontWeights.SemiBold),
        ("demi-bold", FontWeights.SemiBold),
        ("bold", FontWeights.Bold),
        ("ultra-bold", FontWeights.ExtraBold),
        ("extra-bold", FontWeights.ExtraBold),
        ("heavy", FontWeights.Black),
        ("black", FontWeights.Black),
    ];

    /// <summary>The Pango style words that name no weight and no slant: they are dropped from the family name.</summary>
    private static readonly string[] IgnoredWords =
    [
        "roman",
        "condensed",
        "semi-condensed",
        "expanded",
        "semi-expanded",
        "ultra-condensed",
        "extra-condensed",
        "small-caps",
    ];

    /// <summary>Reads a Pango font description such as "Cantarell Bold Italic 11".</summary>
    /// <param name="text">The description.</param>
    /// <param name="scale">The factor of the text scaling setting of the desktop.</param>
    /// <param name="font">The font; the size is in device-independent units.</param>
    /// <returns>True when the text has a family and a size.</returns>
    internal static bool TryParsePango(string? text, double scale, out SystemFontDescription font)
    {
        font = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var count = words.Length;
        if (count < MinimumWords || !TryParsePangoSize(words[count - 1], out var size))
        {
            return false;
        }

        count--;
        var weight = FontWeights.Normal;
        var italic = false;
        while (count > 1 && TryParseStyleWord(words[count - 1], ref weight, ref italic))
        {
            count--;
        }

        var family = string.Join(' ', words, 0, count);
        var comma = family.IndexOf(',', StringComparison.Ordinal);
        family = (comma >= 0 ? family[..comma] : family).Trim();
        if (family.Length == 0)
        {
            return false;
        }

        font = new(family, size * scale, weight, italic ? FontStyles.Italic : FontStyles.Normal);
        return true;
    }

    /// <summary>Reads a Qt font string such as "Noto Sans,10,-1,5,50,0,0,0,0,0".</summary>
    /// <param name="text">The string.</param>
    /// <param name="font">The font; the size is in device-independent units.</param>
    /// <returns>True when the text has a family and a size.</returns>
    internal static bool TryParseQt(string? text, out SystemFontDescription font)
    {
        font = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var fields = text.Split(',', StringSplitOptions.TrimEntries);
        if (fields.Length <= QtPointSizeField || fields[0].Length == 0 || !TryParseQtSize(fields, out var size))
        {
            return false;
        }

        var weight = FontWeights.Normal;
        var italic = false;
        if (fields.Length >= QtStyleFieldCount)
        {
            weight = QtWeight(ParseInt(fields[QtWeightField], QtNormal));
            italic = ParseInt(fields[QtStyleField], 0) != 0;
        }

        var underline = fields.Length > QtUnderlineField && ParseInt(fields[QtUnderlineField], 0) != 0;
        var strikeOut = fields.Length > QtStrikeOutField && ParseInt(fields[QtStrikeOutField], 0) != 0;
        font = new(fields[0], size, weight, italic ? FontStyles.Italic : FontStyles.Normal, underline, strikeOut);
        return true;
    }

    /// <summary>Maps a weight of Qt to the weight of OpenType.</summary>
    /// <param name="weight">The weight, on the scale of Qt 5 or Qt 6.</param>
    /// <returns>The weight of OpenType; the nearest one when the scale is the one of Qt 5.</returns>
    internal static FontWeight QtWeight(int weight)
    {
        if (weight > QtFiveWeightLimit)
        {
            return FontWeight.FromOpenTypeWeight(Math.Clamp(weight, MinimumOpenTypeWeight, MaximumOpenTypeWeight));
        }

        var nearest = FontWeights.Normal;
        var distance = int.MaxValue;
        foreach (var (qt, mapped) in QtWeights)
        {
            var candidate = Math.Abs(qt - weight);
            if (candidate < distance)
            {
                distance = candidate;
                nearest = mapped;
            }
        }

        return nearest;
    }

    /// <summary>Reads the size of a Qt font: the point size, or the pixel size when no point size is given.</summary>
    /// <param name="fields">The fields of the string.</param>
    /// <param name="size">The size in device-independent units.</param>
    /// <returns>True when the string has a positive size.</returns>
    private static bool TryParseQtSize(string[] fields, out double size)
    {
        if (double.TryParse(fields[QtPointSizeField], NumberStyles.Float, CultureInfo.InvariantCulture, out var points) && points > 0)
        {
            size = points * UnitsPerPoint;
            return true;
        }

        size = 0;
        return fields.Length > QtPixelSizeField
            && double.TryParse(fields[QtPixelSizeField], NumberStyles.Float, CultureInfo.InvariantCulture, out size)
            && size > 0;
    }

    /// <summary>Reads the size that ends a Pango description: points, or pixels with the suffix px.</summary>
    /// <param name="word">The last word of the description.</param>
    /// <param name="size">The size in device-independent units.</param>
    /// <returns>True when the word is a positive size.</returns>
    private static bool TryParsePangoSize(string word, out double size)
    {
        var pixels = word.EndsWith(PixelSuffix, StringComparison.OrdinalIgnoreCase);
        var number = pixels ? word[..^PixelSuffix.Length] : word;
        if (!double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out size) || size <= 0)
        {
            return false;
        }

        size = pixels ? size : size * UnitsPerPoint;
        return true;
    }

    /// <summary>Takes a Pango style word into account.</summary>
    /// <param name="word">The word.</param>
    /// <param name="weight">The weight so far.</param>
    /// <param name="italic">Whether the font is italic so far.</param>
    /// <returns>True when the word is a style word and so not part of the family name.</returns>
    private static bool TryParseStyleWord(string word, ref FontWeight weight, ref bool italic)
    {
        if (word.Equals("italic", StringComparison.OrdinalIgnoreCase) || word.Equals("oblique", StringComparison.OrdinalIgnoreCase))
        {
            italic = true;
            return true;
        }

        foreach (var (name, value) in WeightWords)
        {
            if (word.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                weight = value;
                return true;
            }
        }

        foreach (var ignored in IgnoredWords)
        {
            if (word.Equals(ignored, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reads an integer field.</summary>
    /// <param name="text">The text.</param>
    /// <param name="fallback">The value for text that is not an integer.</param>
    /// <returns>The integer.</returns>
    private static int ParseInt(string text, int fallback) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;
}
