// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Parses and formats independently authored Media3D numeric text.</summary>
internal static class Media3DText
{
    /// <summary>Formats numeric components with an unambiguous culture separator.</summary>
    /// <param name="format">The numeric format.</param>
    /// <param name="provider">The numeric culture.</param>
    /// <param name="values">The components to format.</param>
    /// <returns>The numeric representation.</returns>
    internal static string Format(string? format, IFormatProvider? provider, params double[] values)
    {
        provider ??= System.Globalization.CultureInfo.CurrentCulture;
        var separator = GetSeparator(provider);
        var result = new System.Text.StringBuilder();
        for (var index = 0; index < values.Length; index++)
        {
            if (index != 0)
            {
                _ = result.Append(separator);
            }

            _ = result.Append(values[index].ToString(format, provider));
        }

        return result.ToString();
    }

    /// <summary>Tests whether the complete trimmed input is a reserved keyword.</summary>
    /// <param name="source">The input representation.</param>
    /// <param name="keyword">The reserved numeric keyword.</param>
    /// <returns>Whether the complete input matches the keyword exactly.</returns>
    internal static bool IsKeyword(string source, string keyword)
    {
        ArgumentNullException.ThrowIfNull(source);
        return source.AsSpan().Trim().SequenceEqual(keyword.AsSpan());
    }

    /// <summary>Parses exactly the requested number of numeric components.</summary>
    /// <param name="source">The numeric representation.</param>
    /// <param name="count">The required number of components.</param>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The parsed components.</returns>
    internal static double[] Parse(string source, int count, IFormatProvider? provider)
    {
        ArgumentNullException.ThrowIfNull(source);
        provider ??= System.Globalization.CultureInfo.CurrentCulture;
        var separator = GetSeparator(provider);
        var values = new double[count];
        var text = source.AsSpan().Trim();
        var position = 0;
        for (var index = 0; index < count; index++)
        {
            values[index] = ReadNumber(text, ref position, provider);
            ConsumeSeparator(text, ref position, separator, index == (count - 1));
        }

        return values;
    }

    /// <summary>Consumes one separator and verifies that the component count is exact.</summary>
    /// <param name="text">The input representation.</param>
    /// <param name="position">The current input position.</param>
    /// <param name="separator">The numeric separator.</param>
    /// <param name="last">Whether the previous number was the final component.</param>
    private static void ConsumeSeparator(ReadOnlySpan<char> text, ref int position, char separator, bool last)
    {
        var whitespace = SkipWhitespace(text, ref position);
        var punctuation = (position < text.Length) && (text[position] == separator);
        if (punctuation)
        {
            position++;
            _ = SkipWhitespace(text, ref position);
        }

        if (last)
        {
            EnsureInputEnd(text, position, punctuation);
            return;
        }

        if ((punctuation || whitespace) && (position != text.Length))
        {
            return;
        }

        throw new FormatException("Missing numeric component.");
    }

    /// <summary>Verifies that no extra component or trailing separator remains.</summary>
    /// <param name="text">The input representation.</param>
    /// <param name="position">The current input position.</param>
    /// <param name="punctuation">Whether a numeric separator was just consumed.</param>
    private static void EnsureInputEnd(ReadOnlySpan<char> text, int position, bool punctuation)
    {
        if (!punctuation && (position == text.Length))
        {
            return;
        }

        throw new FormatException("Unexpected component or separator.");
    }

    /// <summary>Selects a separator that differs from the decimal separator.</summary>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>A comma or semicolon separator.</returns>
    private static char GetSeparator(IFormatProvider provider) => System.Globalization.NumberFormatInfo.GetInstance(provider).NumberDecimalSeparator.StartsWith(',') ? ';' : ',';

    /// <summary>Reads one complete numeric component without allocating a substring.</summary>
    /// <param name="text">The input representation.</param>
    /// <param name="position">The current input position.</param>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The parsed numeric component.</returns>
    private static double ReadNumber(ReadOnlySpan<char> text, ref int position, IFormatProvider provider)
    {
        var start = position;
        var separator = GetSeparator(provider);
        while ((position < text.Length) && (text[position] != separator) && !char.IsWhiteSpace(text[position]))
        {
            position++;
        }

        if (start == position)
        {
            throw new FormatException("Expected a numeric component.");
        }

        return double.Parse(text[start..position], System.Globalization.NumberStyles.Float, provider);
    }

    /// <summary>Skips whitespace between numeric components.</summary>
    /// <param name="text">The input representation.</param>
    /// <param name="position">The current input position.</param>
    /// <returns>Whether any whitespace was consumed.</returns>
    private static bool SkipWhitespace(ReadOnlySpan<char> text, ref int position)
    {
        var start = position;
        while ((position < text.Length) && char.IsWhiteSpace(text[position]))
        {
            position++;
        }

        return start != position;
    }
}
