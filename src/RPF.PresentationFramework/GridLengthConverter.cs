// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace System.Windows;

#nullable disable annotations
/// <summary>Converts values to and from grid lengths.</summary>
public class GridLengthConverter : TypeConverter
{
    /// <summary>The tolerance for displaying a star weight as one.</summary>
    private const double UnitStarTolerance = 2.2204460492503131e-15D;

    /// <summary>The number of characters in an absolute unit suffix.</summary>
    private const int UnitSuffixLength = 2;

    /// <summary>The number of device independent pixels per inch.</summary>
    private const double PixelsPerInch = 96D;

    /// <summary>The number of centimeters per inch.</summary>
    private const double CentimetersPerInch = 2.54D;

    /// <summary>The number of typographic points per inch.</summary>
    private const double PointsPerInch = 72D;

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter names.")]
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType) =>
        sourceType == typeof(string) || Type.GetTypeCode(sourceType) is >= TypeCode.Int16 and <= TypeCode.Decimal;

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter names.")]
    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType) =>
        destinationType == typeof(string) || destinationType == typeof(InstanceDescriptor);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter names.")]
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

        var value = ((IConvertible)source).ToDouble(cultureInfo);
        return double.IsNaN(value) ? GridLength.Auto : new GridLength(value);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter names.")]
    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (value is GridLength length)
        {
            if (destinationType == typeof(string))
            {
                if (length.IsAuto)
                {
                    return "Auto";
                }

                if (length.IsStar)
                {
                    return Math.Abs(length.Value - 1D) < UnitStarTolerance ? "*" : $"{length.Value.ToString(cultureInfo)}*";
                }

                return length.Value.ToString(cultureInfo);
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                return new InstanceDescriptor(typeof(GridLength).GetConstructor([typeof(double), typeof(GridUnitType)]), new object[] { length.Value, length.GridUnitType });
            }
        }

        throw GetConvertToException(value, destinationType);
    }

    /// <summary>Parses a grid length with a culture specific number and an optional unit.</summary>
    /// <param name="text">The input text.</param>
    /// <param name="cultureInfo">The numeric culture.</param>
    /// <returns>The parsed grid length.</returns>
    private static GridLength Parse(string text, CultureInfo cultureInfo)
    {
        var token = text.Trim();
        if (token.Equals("Auto", StringComparison.OrdinalIgnoreCase))
        {
            return GridLength.Auto;
        }

        if (token.EndsWith('*'))
        {
            return new(token.Length == 1 ? 1 : double.Parse(token[..^1], cultureInfo), GridUnitType.Star);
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

        return new(double.Parse(token, cultureInfo) * scale);
    }
}
#nullable restore annotations
