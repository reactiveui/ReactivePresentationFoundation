// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from validation/COHORTS.md (cohort DataGridLengthParityV239); license: third-party/dotnet-wpf/LICENSE.TXT.
// See validation/COHORTS.md (cohort DataGridLengthParityV239) and third-party/dotnet-wpf/LICENSE.TXT.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;

#nullable disable annotations
namespace System.Windows.Controls;

/// <summary>Converts values to and from data grid lengths.</summary>
public class DataGridLengthConverter : TypeConverter
{
    /// <summary>The number of descriptive entries at the start of the unit table.</summary>
    private const int NumDescriptiveUnits = 3;

    /// <summary>The tolerance for displaying a star weight as one.</summary>
    private const double UnitStarTolerance = 2.2204460492503131e-15D;

    /// <summary>The length of a physical unit suffix.</summary>
    private const int PhysicalUnitSuffixLength = 2;

    /// <summary>The number of device independent pixels in an inch.</summary>
    private const double PixelsPerInch = 96D;

    /// <summary>The number of centimeters in an inch.</summary>
    private const double CentimetersPerInch = 2.54D;

    /// <summary>The number of points in an inch.</summary>
    private const double PointsPerInch = 72D;

    /// <summary>The unit names indexed by their sizing modes.</summary>
    private static readonly string[] _unitStrings = ["auto", "px", "sizetocells", "sizetoheader", "*"];

    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        var typeCode = Type.GetTypeCode(sourceType);
        return typeCode == TypeCode.String || IsNumericType(typeCode);
    }

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(string) || destinationType == typeof(InstanceDescriptor);

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is string text)
        {
            return ConvertFromString(text, culture);
        }

        if (value is not null)
        {
            var doubleValue = Convert.ToDouble(value, culture);
            var type = DataGridLengthUnitType.Pixel;
            if (double.IsNaN(doubleValue))
            {
                doubleValue = 1D;
                type = DataGridLengthUnitType.Auto;
            }

            if (!double.IsInfinity(doubleValue))
            {
                return new DataGridLength(doubleValue, type);
            }
        }

        throw GetConvertFromException(value);
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (value is DataGridLength length)
        {
            if (destinationType == typeof(string))
            {
                return ConvertToString(length, culture);
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                var constructor = typeof(DataGridLength).GetConstructor([typeof(double), typeof(DataGridLengthUnitType)]);
                return new InstanceDescriptor(constructor, new object[] { length.Value, length.UnitType });
            }
        }

        throw GetConvertToException(value, destinationType);
    }

    /// <summary>Formats a length using the specified numeric culture.</summary>
    /// <param name="length">The length to format.</param>
    /// <param name="cultureInfo">The numeric culture.</param>
    /// <returns>The formatted length.</returns>
    internal static string ConvertToString(DataGridLength length, CultureInfo cultureInfo)
    {
        if (length.IsAuto || length.IsSizeToCells || length.IsSizeToHeader)
        {
            return length.UnitType.ToString();
        }

        if (length.IsStar)
        {
            return Math.Abs(length.Value - 1D) < UnitStarTolerance ? "*" : $"{Convert.ToString(length.Value, cultureInfo)}*";
        }

        return Convert.ToString(length.Value, cultureInfo);
    }

    /// <summary>Determines whether a type code supports numeric conversion.</summary>
    /// <param name="typeCode">The source type code.</param>
    /// <returns>Whether the type code is supported.</returns>
    private static bool IsNumericType(TypeCode typeCode) =>
        typeCode is TypeCode.Decimal or TypeCode.Single or TypeCode.Double or TypeCode.Int16 or TypeCode.Int32 or
            TypeCode.Int64 or TypeCode.UInt16 or TypeCode.UInt32 or TypeCode.UInt64 or TypeCode.Byte;

    /// <summary>Finds the scale and suffix length for a physical unit.</summary>
    /// <param name="valueSpan">The trimmed input text.</param>
    /// <param name="unitLength">The length of the physical unit suffix, or zero.</param>
    /// <returns>The scale from the physical unit to device independent pixels.</returns>
    private static double GetPhysicalUnitFactor(ReadOnlySpan<char> valueSpan, out int unitLength)
    {
        unitLength = PhysicalUnitSuffixLength;
        if (valueSpan.EndsWith("in", StringComparison.OrdinalIgnoreCase))
        {
            return PixelsPerInch;
        }

        if (valueSpan.EndsWith("cm", StringComparison.OrdinalIgnoreCase))
        {
            return PixelsPerInch / CentimetersPerInch;
        }

        if (valueSpan.EndsWith("pt", StringComparison.OrdinalIgnoreCase))
        {
            return PixelsPerInch / PointsPerInch;
        }

        unitLength = 0;
        return 1D;
    }

    /// <summary>Parses a number with an optional sizing mode or physical unit suffix.</summary>
    /// <param name="text">The input text.</param>
    /// <param name="cultureInfo">The numeric culture.</param>
    /// <returns>The parsed length.</returns>
    private static DataGridLength ConvertFromString(string text, CultureInfo cultureInfo)
    {
        var valueSpan = text.AsSpan().Trim();
        for (var i = 0; i < NumDescriptiveUnits; i++)
        {
            if (valueSpan.Equals(_unitStrings[i], StringComparison.OrdinalIgnoreCase))
            {
                return new(1D, (DataGridLengthUnitType)i);
            }
        }

        var unit = DataGridLengthUnitType.Pixel;
        var unitLength = 0;
        var unitFactor = 1D;
        for (var i = NumDescriptiveUnits; i < _unitStrings.Length; i++)
        {
            if (valueSpan.EndsWith(_unitStrings[i], StringComparison.OrdinalIgnoreCase))
            {
                unitLength = _unitStrings[i].Length;
                unit = (DataGridLengthUnitType)i;
                break;
            }
        }

        if (unitLength == 0)
        {
            unitFactor = GetPhysicalUnitFactor(valueSpan, out unitLength);
        }

        var value = 0D;
        if (valueSpan.Length == unitLength)
        {
            if (unit == DataGridLengthUnitType.Star)
            {
                value = 1D;
            }
        }
        else
        {
            value = double.Parse(valueSpan[..(valueSpan.Length - unitLength)], provider: cultureInfo) * unitFactor;
        }

        return new(value, unit);
    }
}
#nullable restore annotations
