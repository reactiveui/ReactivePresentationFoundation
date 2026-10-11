// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace System.Windows;

#nullable disable annotations
/// <summary>Converts font sizes to and from other representations.</summary>
public class FontSizeConverter : TypeConverter
{
    /// <summary>The number of characters in an absolute unit suffix.</summary>
    private const int UnitSuffixLength = 2;

    /// <summary>The number of device independent pixels per inch.</summary>
    private const double PixelsPerInch = 96D;

    /// <summary>The number of centimeters per inch.</summary>
    private const double CentimetersPerInch = 2.54D;

    /// <summary>The number of typographic points per inch.</summary>
    private const double PointsPerInch = 72D;

    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
        sourceType == typeof(string) || sourceType == typeof(int) || sourceType == typeof(float) || sourceType == typeof(double);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(string) || destinationType == typeof(InstanceDescriptor);

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is null)
        {
            throw GetConvertFromException(value);
        }

        if (value is string text)
        {
            return Parse(text, culture);
        }

        return value is int or float or double ? (double)value : null;
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        var number = (double)value;
        if (destinationType == typeof(string))
        {
            return number.ToString(culture);
        }

        if (destinationType == typeof(int))
        {
            return (int)number;
        }

        if (destinationType == typeof(float))
        {
            return (float)number;
        }

        if (destinationType == typeof(double))
        {
            return number;
        }

        throw GetConvertToException(value, destinationType);
    }

    /// <summary>Parses a culture specific length with an optional absolute unit.</summary>
    /// <param name="text">The input text.</param>
    /// <param name="culture">The numeric culture.</param>
    /// <returns>The size in device independent pixels.</returns>
    private static double Parse(string text, CultureInfo culture)
    {
        var token = text.Trim();
        if (token.Equals("Auto", StringComparison.OrdinalIgnoreCase))
        {
            return double.NaN;
        }

        var scale = 1D;
        if (token.EndsWith("px", StringComparison.OrdinalIgnoreCase))
        {
            token = token[..^UnitSuffixLength];
        }
        else if (token.EndsWith("in", StringComparison.OrdinalIgnoreCase))
        {
            token = token[..^UnitSuffixLength];
            scale = PixelsPerInch;
        }
        else if (token.EndsWith("cm", StringComparison.OrdinalIgnoreCase))
        {
            token = token[..^UnitSuffixLength];
            scale = PixelsPerInch / CentimetersPerInch;
        }
        else if (token.EndsWith("pt", StringComparison.OrdinalIgnoreCase))
        {
            token = token[..^UnitSuffixLength];
            scale = PixelsPerInch / PointsPerInch;
        }

        if (token.Length == 0)
        {
            return 0D;
        }

        if (double.TryParse(token, NumberStyles.Float | NumberStyles.AllowThousands, culture, out var number))
        {
            return number * scale;
        }

        throw new FormatException($"'{token}' string cannot be converted to Length.");
    }
}
#nullable restore annotations
