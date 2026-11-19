// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace System.Windows;

/// <summary>Converts thickness values to and from culture-aware numeric strings.</summary>
public class ThicknessConverter : TypeConverter
{
    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    public override bool CanConvertFrom(ITypeDescriptorContext? typeDescriptorContext, Type sourceType) =>
        Type.GetTypeCode(sourceType) is TypeCode.String or TypeCode.Decimal or TypeCode.Single or TypeCode.Double or
            TypeCode.Int16 or TypeCode.Int32 or TypeCode.Int64 or TypeCode.UInt16 or TypeCode.UInt32 or TypeCode.UInt64;

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    public override bool CanConvertTo(ITypeDescriptorContext? typeDescriptorContext, Type? destinationType) =>
        destinationType == typeof(string) || destinationType == typeof(InstanceDescriptor);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    public override object? ConvertFrom(ITypeDescriptorContext? typeDescriptorContext, CultureInfo? cultureInfo, object source)
    {
        if (source is null)
        {
            throw GetConvertFromException(source);
        }

        if (source is not string text)
        {
            return new Thickness(Convert.ToDouble(source, cultureInfo));
        }

        Span<double> values = stackalloc double[GeometryConverterText.ComponentCount];
        var count = GeometryConverterText.Parse(text, cultureInfo ?? CultureInfo.CurrentCulture, lengthUnits: true, values);
        return count switch
        {
            1 => new Thickness(values[0]),
            GeometryConverterText.PairComponentCount => new Thickness(values[0], values[1], values[0], values[1]),
            GeometryConverterText.ComponentCount => new Thickness(values[0], values[1], values[2], values[3]),
            _ => throw new FormatException($"'{text}' value is not valid. It must contain one, two, or four delimited Lengths."),
        };
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    [SuppressMessage("StyleSharp", "SST2492", Justification = "WPF rejects null values despite the nullable base override signature.")]
    public override object? ConvertTo(ITypeDescriptorContext? typeDescriptorContext, CultureInfo? cultureInfo, object? value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(destinationType);
        if (value is not Thickness thickness)
        {
            throw new ArgumentException($"Parameter is unexpected type '{value.GetType()}'. Expected type is '{typeof(Thickness)}'.", nameof(value));
        }

        if (destinationType == typeof(string))
        {
            return Format(thickness, cultureInfo ?? CultureInfo.CurrentCulture);
        }

        if (destinationType == typeof(InstanceDescriptor))
        {
            var constructor = typeof(Thickness).GetConstructor([typeof(double), typeof(double), typeof(double), typeof(double)]);
            return new InstanceDescriptor(constructor!, new object[] { thickness.Left, thickness.Top, thickness.Right, thickness.Bottom });
        }

        throw new ArgumentException($"Cannot convert type '{typeof(Thickness)}' to '{destinationType.FullName}'.");
    }

    /// <summary>Formats each WPF length, including the Auto representation of NaN.</summary>
    /// <param name="thickness">The four lengths to format.</param>
    /// <param name="culture">The numeric culture.</param>
    /// <returns>The delimited length text.</returns>
    internal static string Format(Thickness thickness, CultureInfo culture)
    {
        var separator = GeometryConverterText.GetSeparator(culture);
        return string.Join(
            separator,
            FormatLength(thickness.Left, culture),
            FormatLength(thickness.Top, culture),
            FormatLength(thickness.Right, culture),
            FormatLength(thickness.Bottom, culture));
    }

    /// <summary>Formats an individual length as WPF does.</summary>
    /// <param name="value">The length to format.</param>
    /// <param name="culture">The numeric culture.</param>
    /// <returns>Auto for NaN, otherwise the numeric value.</returns>
    private static string FormatLength(double value, CultureInfo culture) => double.IsNaN(value) ? "Auto" : value.ToString(culture);
}
