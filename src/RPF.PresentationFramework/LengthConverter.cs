// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows;

#nullable disable annotations
/// <summary>Converts lengths to and from other representations.</summary>
public class LengthConverter : TypeConverter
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
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter names.")]
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType) =>
        Type.GetTypeCode(sourceType) is TypeCode.Int16 or TypeCode.UInt16 or TypeCode.Int32 or TypeCode.UInt32
        or TypeCode.Int64 or TypeCode.UInt64 or TypeCode.Single or TypeCode.Double or TypeCode.Decimal or TypeCode.String;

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
        if (source is null)
        {
            throw GetConvertFromException(source);
        }

        return source is string text ? Parse(text, cultureInfo) : Convert.ToDouble(source, cultureInfo);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter names.")]
    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (value is double number)
        {
            if (destinationType == typeof(string))
            {
                return double.IsNaN(number) ? "Auto" : number.ToString(cultureInfo);
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                // Preserve the framework's descriptor with no callable member.
                return new InstanceDescriptor(null, new object[] { number });
            }
        }

        throw GetConvertToException(value, destinationType);
    }

    /// <summary>Parses a culture specific length with an optional absolute unit.</summary>
    /// <param name="text">The input text.</param>
    /// <param name="cultureInfo">The numeric culture.</param>
    /// <returns>The length in device independent pixels.</returns>
    private static double Parse(string text, CultureInfo cultureInfo)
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

        if (double.TryParse(token, NumberStyles.Float | NumberStyles.AllowThousands, cultureInfo, out var number))
        {
            return number * scale;
        }

        throw new FormatException($"'{token}' string cannot be converted to Length.");
    }
}
#nullable restore annotations
