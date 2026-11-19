// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows;

/// <summary>Parses documented geometry string forms without allocating component strings.</summary>
internal static class GeometryConverterText
{
    /// <summary>The maximum number of geometry components.</summary>
    internal const int ComponentCount = 4;

    /// <summary>The number of components in a symmetric thickness pair.</summary>
    internal const int PairComponentCount = 2;

    /// <summary>The number of characters in a documented length unit.</summary>
    private const int UnitLength = 2;

    /// <summary>The number of device-independent pixels in an inch.</summary>
    private const double PixelsPerInch = 96;

    /// <summary>The number of centimeters in an inch.</summary>
    private const double CentimetersPerInch = 2.54;

    /// <summary>The number of points in an inch.</summary>
    private const double PointsPerInch = 72;

    /// <summary>Reads at most four components into caller-owned storage.</summary>
    /// <param name="source">The supplied string.</param>
    /// <param name="culture">The numeric culture.</param>
    /// <param name="lengthUnits">Whether documented length suffixes are permitted.</param>
    /// <param name="components">The fixed component buffer.</param>
    /// <returns>The number of parsed components.</returns>
    internal static int Parse(string source, CultureInfo culture, bool lengthUnits, Span<double> components)
    {
        // As WPF's TokenizerHelper, white space, one list separator or both end a component; an empty component or a trailing separator is malformed.
        var remaining = source.AsSpan().Trim();
        var separator = GetSeparator(culture);
        var count = 0;
        while (!remaining.IsEmpty)
        {
            if (count == components.Length)
            {
                throw new FormatException("Too many geometry components.");
            }

            var end = IndexOfBoundary(remaining, separator);
            var token = end < 0 ? remaining : remaining[..end];
            if (token.IsEmpty)
            {
                throw new FormatException("Empty geometry component.");
            }

            components[count] = lengthUnits ? ParseLength(token, culture) : double.Parse(token, NumberStyles.Float, culture);
            count++;
            remaining = end < 0 ? [] : SkipSeparator(remaining[end..], separator);
        }

        return count;
    }

    /// <summary>Formats four components without creating component strings.</summary>
    /// <param name="first">The first component.</param>
    /// <param name="second">The second component.</param>
    /// <param name="third">The third component.</param>
    /// <param name="fourth">The fourth component.</param>
    /// <param name="culture">The numeric culture.</param>
    /// <returns>The roundtrip numeric representation.</returns>
    internal static string Format(double first, double second, double third, double fourth, CultureInfo culture)
    {
        var separator = GetSeparator(culture);
        return string.Create(culture, $"{first:R}{separator}{second:R}{separator}{third:R}{separator}{fourth:R}");
    }

    /// <summary>Uses the existing RPF numeric-text separator policy.</summary>
    /// <param name="culture">The numeric culture.</param>
    /// <returns>A list separator distinct from a leading comma decimal separator.</returns>
    internal static char GetSeparator(CultureInfo culture) => culture.NumberFormat.NumberDecimalSeparator.StartsWith(',') ? ';' : ',';

    /// <summary>Finds where the first component ends.</summary>
    /// <param name="text">Text that starts with a component.</param>
    /// <param name="separator">The list separator.</param>
    /// <returns>The index of the first white space or separator, or -1 when the component runs to the end.</returns>
    private static int IndexOfBoundary(ReadOnlySpan<char> text, char separator)
    {
        for (var index = 0; index < text.Length; index++)
        {
            if (text[index] == separator || char.IsWhiteSpace(text[index]))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Skips the white space and at most one separator that follow a component.</summary>
    /// <param name="text">Text that starts just after a component.</param>
    /// <param name="separator">The list separator.</param>
    /// <returns>The text of the next component.</returns>
    private static ReadOnlySpan<char> SkipSeparator(ReadOnlySpan<char> text, char separator)
    {
        text = text.TrimStart();
        if (text.IsEmpty || text[0] != separator)
        {
            return text;
        }

        text = text[1..].TrimStart();
        return text.IsEmpty ? throw new FormatException("Trailing geometry separator.") : text;
    }

    /// <summary>Reads a number with an optional documented length suffix.</summary>
    /// <param name="token">The complete component.</param>
    /// <param name="culture">The numeric culture.</param>
    /// <returns>The length in device-independent pixels.</returns>
    private static double ParseLength(ReadOnlySpan<char> token, CultureInfo culture)
    {
        if (token.Equals("Auto", StringComparison.OrdinalIgnoreCase))
        {
            return double.NaN;
        }

        var factor = 1D;
        if (token.EndsWith("px", StringComparison.OrdinalIgnoreCase))
        {
            token = token[..^UnitLength].TrimEnd();
        }
        else if (token.EndsWith("in", StringComparison.OrdinalIgnoreCase))
        {
            factor = PixelsPerInch;
            token = token[..^UnitLength].TrimEnd();
        }
        else if (token.EndsWith("cm", StringComparison.OrdinalIgnoreCase))
        {
            factor = PixelsPerInch / CentimetersPerInch;
            token = token[..^UnitLength].TrimEnd();
        }
        else if (token.EndsWith("pt", StringComparison.OrdinalIgnoreCase))
        {
            factor = PixelsPerInch / PointsPerInch;
            token = token[..^UnitLength].TrimEnd();
        }

        return double.Parse(token, NumberStyles.Float, culture) * factor;
    }
}
