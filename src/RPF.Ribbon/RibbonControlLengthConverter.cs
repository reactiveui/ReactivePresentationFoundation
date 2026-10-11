// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;

#nullable disable
namespace System.Windows.Controls.Ribbon;

/// <summary>Converts values to and from Ribbon control lengths.</summary>
public class RibbonControlLengthConverter : TypeConverter
{
    /// <summary>The exclusive distance from one used to omit a unit star weight.</summary>
    private const double UnitStarTolerance = 2.2204460492503131e-15D;

    /// <summary>The number of device independent pixels per inch.</summary>
    private const double PixelsPerInch = 96D;

    /// <summary>The number of centimeters per inch.</summary>
    private const double CentimetersPerInch = 2.54D;

    /// <summary>The number of points per inch.</summary>
    private const double PointsPerInch = 72D;

    /// <summary>The character count of the px, in, cm, and pt unit suffixes.</summary>
    private const int AbbreviatedUnitSuffixLength = 2;

    /// <summary>The character count of the items unit suffix.</summary>
    private const int ItemSuffixLength = 5;

    /// <summary>The character count of the proportional sizing suffix.</summary>
    private const int StarSuffixLength = 1;

    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
        Type.GetTypeCode(sourceType) is TypeCode.String or TypeCode.Decimal or TypeCode.Single or TypeCode.Double or
            TypeCode.Int16 or TypeCode.Int32 or TypeCode.Int64 or TypeCode.UInt16 or TypeCode.UInt32 or TypeCode.UInt64;

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(InstanceDescriptor) || destinationType == typeof(string);

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is string text)
        {
            return Parse(text, culture);
        }

        if (value is null)
        {
            throw GetConvertFromException(value);
        }

        // Conversion is deliberately broader than CanConvertFrom, as in the canonical converter.
        var number = Convert.ToDouble(value, culture);
        return double.IsNaN(number) ? RibbonControlLength.Auto : new RibbonControlLength(number);
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        if (value is RibbonControlLength length)
        {
            if (destinationType == typeof(string))
            {
                return Format(length, culture);
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                var constructor = typeof(RibbonControlLength).GetConstructor([typeof(double), typeof(RibbonControlLengthUnitType)]);
                return new InstanceDescriptor(constructor, new object[] { length.Value, length.RibbonControlLengthUnitType });
            }
        }

        throw GetConvertToException(value, destinationType);
    }

    /// <summary>Formats a length using the supplied numeric culture.</summary>
    /// <param name="length">The length to format.</param>
    /// <param name="culture">The numeric culture, or null for the current culture.</param>
    /// <returns>The formatted length.</returns>
    internal static string Format(RibbonControlLength length, CultureInfo culture)
    {
        if (length.RibbonControlLengthUnitType == RibbonControlLengthUnitType.Auto)
        {
            return "Auto";
        }

        if (length.RibbonControlLengthUnitType == RibbonControlLengthUnitType.Item)
        {
            return $"{Convert.ToString(length.Value, culture)}items";
        }

        if (length.RibbonControlLengthUnitType == RibbonControlLengthUnitType.Star)
        {
            return Math.Abs(length.Value - 1D) < UnitStarTolerance ? "*" : $"{Convert.ToString(length.Value, culture)}*";
        }

        return Convert.ToString(length.Value, culture);
    }

    /// <summary>Parses a length using the supplied numeric culture.</summary>
    /// <param name="text">The input text.</param>
    /// <param name="culture">The numeric culture, or null for the current culture.</param>
    /// <returns>The parsed length.</returns>
    private static RibbonControlLength Parse(string text, CultureInfo culture)
    {
        // Lowercase the entire input before parsing, including text reported in FormatException.
        var token = text.Trim().ToLowerInvariant();
        if (token == "auto")
        {
            return RibbonControlLength.Auto;
        }

        var unit = RibbonControlLengthUnitType.Pixel;
        var suffixLength = 0;
        var factor = 1D;
        if (token.EndsWith("px", StringComparison.Ordinal))
        {
            suffixLength = AbbreviatedUnitSuffixLength;
        }
        else if (token.EndsWith("items", StringComparison.Ordinal))
        {
            suffixLength = ItemSuffixLength;
            unit = RibbonControlLengthUnitType.Item;
        }
        else if (token.EndsWith('*'))
        {
            suffixLength = StarSuffixLength;
            unit = RibbonControlLengthUnitType.Star;
        }
        else if (token.EndsWith("in", StringComparison.Ordinal))
        {
            suffixLength = AbbreviatedUnitSuffixLength;
            factor = PixelsPerInch;
        }
        else if (token.EndsWith("cm", StringComparison.Ordinal))
        {
            suffixLength = AbbreviatedUnitSuffixLength;
            factor = PixelsPerInch / CentimetersPerInch;
        }
        else if (token.EndsWith("pt", StringComparison.Ordinal))
        {
            suffixLength = AbbreviatedUnitSuffixLength;
            factor = PixelsPerInch / PointsPerInch;
        }

        var number = token.Length == suffixLength && unit == RibbonControlLengthUnitType.Star
            ? 1D
            : double.Parse(token.AsSpan(0, token.Length - suffixLength), provider: culture) * factor;
        return new(number, unit);
    }
}
