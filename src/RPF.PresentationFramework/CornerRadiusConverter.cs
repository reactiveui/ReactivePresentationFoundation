// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace System.Windows;

/// <summary>Converts corner-radius values to and from culture-aware numeric strings.</summary>
public class CornerRadiusConverter : TypeConverter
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
            return new CornerRadius(Convert.ToDouble(source, cultureInfo));
        }

        Span<double> values = stackalloc double[GeometryConverterText.ComponentCount];
        var count = GeometryConverterText.Parse(text, cultureInfo ?? CultureInfo.CurrentCulture, lengthUnits: false, values);
        return count switch
        {
            1 => new CornerRadius(values[0]),
            GeometryConverterText.ComponentCount => new CornerRadius(values[0], values[1], values[2], values[3]),
            _ => throw new FormatException("A corner radius requires one or four components."),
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
        if (value is not CornerRadius radius)
        {
            throw new ArgumentException($"Parameter is unexpected type '{value.GetType()}'. Expected type is '{typeof(CornerRadius)}'.", nameof(value));
        }

        if (destinationType == typeof(string))
        {
            return GeometryConverterText.Format(radius.TopLeft, radius.TopRight, radius.BottomRight, radius.BottomLeft, cultureInfo ?? CultureInfo.CurrentCulture);
        }

        if (destinationType == typeof(InstanceDescriptor))
        {
            var constructor = typeof(CornerRadius).GetConstructor([typeof(double), typeof(double), typeof(double), typeof(double)]);
            return new InstanceDescriptor(constructor!, new object[] { radius.TopLeft, radius.TopRight, radius.BottomRight, radius.BottomLeft });
        }

        throw new ArgumentException($"Cannot convert type '{typeof(CornerRadius)}' to '{destinationType.FullName}'.");
    }
}
