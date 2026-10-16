// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace System.Windows;

#nullable disable annotations
/// <summary>Converts between figure lengths and numeric, string, or instance descriptor values.</summary>
[SuppressMessage("Compatibility", "CA1725", Justification = "Preserve canonical public parameter names.")]
[SuppressMessage("Compatibility", "SST1318", Justification = "Preserve canonical public parameter names.")]
public class FigureLengthConverter : TypeConverter
{
    /// <summary>The number of pixels in an inch.</summary>
    private const double PixelsPerInch = 96D;

    /// <summary>The number of centimeters in an inch.</summary>
    private const double CentimetersPerInch = 2.54D;

    /// <summary>The number of typographic points in an inch.</summary>
    private const double PointsPerInch = 72D;

    /// <summary>The recognized suffixes and their sizing references.</summary>
    private static readonly (string Suffix, FigureUnitType Unit, double Scale)[] Units =
    [
        ("Columns", FigureUnitType.Column, 1D),
        ("Column", FigureUnitType.Column, 1D),
        ("Content", FigureUnitType.Content, 1D),
        ("Page", FigureUnitType.Page, 1D),
        ("px", FigureUnitType.Pixel, 1D),
        ("in", FigureUnitType.Pixel, PixelsPerInch),
        ("cm", FigureUnitType.Pixel, PixelsPerInch / CentimetersPerInch),
        ("pt", FigureUnitType.Pixel, PixelsPerInch / PointsPerInch),
    ];

    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType) =>
        sourceType == typeof(string) || Type.GetTypeCode(sourceType) is >= TypeCode.Int16 and <= TypeCode.Decimal;

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType) =>
        destinationType == typeof(string) || destinationType == typeof(InstanceDescriptor);

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object source)
    {
        if (source is string text)
        {
            return Parse(text, cultureInfo);
        }

        if (source is null)
        {
            throw GetConvertFromException(source);
        }

        return new FigureLength(((IConvertible)source).ToDouble(cultureInfo));
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (value is FigureLength length)
        {
            if (destinationType == typeof(string))
            {
                if (length.IsAuto)
                {
                    return "Auto";
                }

                var number = length.Value.ToString(cultureInfo);
                return length.FigureUnitType switch
                {
                    FigureUnitType.Column => $"{number} Column",
                    FigureUnitType.Content => $"{number} Content",
                    FigureUnitType.Page => $"{number} Page",
                    _ => number,
                };
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                return new InstanceDescriptor(typeof(FigureLength).GetConstructor([typeof(double), typeof(FigureUnitType)]), new object[] { length.Value, length.FigureUnitType });
            }
        }

        throw GetConvertToException(value, destinationType);
    }

    /// <summary>Parses a figure length using an optional culture and unit suffix.</summary>
    /// <param name="text">The text to parse.</param>
    /// <param name="cultureInfo">The numeric culture.</param>
    /// <returns>The parsed length.</returns>
    private static FigureLength Parse(string text, CultureInfo cultureInfo)
    {
        var token = text.Trim();
        if (token.Equals("Auto", StringComparison.OrdinalIgnoreCase))
        {
            return new(1D, FigureUnitType.Auto);
        }

        var unit = FigureUnitType.Pixel;
        var scale = 1D;
        foreach (var candidate in Units)
        {
            if (token.EndsWith(candidate.Suffix, StringComparison.OrdinalIgnoreCase))
            {
                token = token[..^candidate.Suffix.Length];
                unit = candidate.Unit;
                scale = candidate.Scale;
                break;
            }
        }

        var number = token.Length == 0 && unit != FigureUnitType.Pixel ? 1D : double.Parse(token, cultureInfo);
        return new(number * scale, unit);
    }
}
#nullable restore annotations
