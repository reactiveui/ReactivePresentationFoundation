// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides color behavior.</summary>
/// <param name = "A">The A value.</param>
/// <param name = "R">The R value.</param>
/// <param name = "G">The G value.</param>
/// <param name = "B">The B value.</param>
public readonly record struct Color(byte A, byte R, byte G, byte B)
{
    /// <summary>The opaque alpha and maximum RGB channel value.</summary>
    private const byte MaximumChannelValue = byte.MaxValue;

    /// <summary>The number of hexadecimal digits for RGB channels.</summary>
    private const int RgbHexadecimalLength = 6;

    /// <summary>The number of hexadecimal digits for alpha and RGB channels.</summary>
    private const int ArgbHexadecimalLength = 8;

    /// <summary>Performs the from argb operation.</summary>
    /// <param name = "a">The a value.</param>
    /// <param name = "r">The r value.</param>
    /// <param name = "g">The g value.</param>
    /// <param name = "b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Color FromArgb(byte a, byte r, byte g, byte b) => new(a, r, g, b);

    /// <summary>Performs the from rgb operation.</summary>
    /// <param name = "r">The r value.</param>
    /// <param name = "g">The g value.</param>
    /// <param name = "b">The b value.</param>
    /// <returns>The operation result.</returns>
    public static Color FromRgb(byte r, byte g, byte b) => new(MaximumChannelValue, r, g, b);

    /// <summary>Performs the parse operation.</summary>
    /// <param name = "value">The value.</param>
    /// <returns>The operation result.</returns>
    public static Color Parse(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (!value.StartsWith('#'))
        {
            return value.ToUpperInvariant() switch
            {
                "WHITE" => Colors.White,
                "BLACK" => Colors.Black,
                "RED" => Colors.Red,
                "TRANSPARENT" => Colors.Transparent,
                _ => throw new NotSupportedException($"Color '{value}' is not supported. Use #RRGGBB or #AARRGGBB."),
            };
        }

        var hex = value.AsSpan(1);
        var number = uint.Parse(hex, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture);
        return hex.Length switch
        {
            RgbHexadecimalLength => new(MaximumChannelValue, (byte)(number >> 16), (byte)(number >> 8), (byte)number),
            ArgbHexadecimalLength => new((byte)(number >> 24), (byte)(number >> 16), (byte)(number >> 8), (byte)number),
            _ => throw new FormatException("Use #RRGGBB or #AARRGGBB."),
        };
    }
}
