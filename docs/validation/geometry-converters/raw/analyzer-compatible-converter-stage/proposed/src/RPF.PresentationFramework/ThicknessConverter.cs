// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows;

/// <summary>Converts thickness values to and from culture-aware numeric strings.</summary>
public class ThicknessConverter : TypeConverter
{
    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    public override bool CanConvertFrom(ITypeDescriptorContext? typeDescriptorContext, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(typeDescriptorContext, sourceType);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    public override bool CanConvertTo(ITypeDescriptorContext? typeDescriptorContext, Type? destinationType) =>
        destinationType == typeof(string) || base.CanConvertTo(typeDescriptorContext, destinationType);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    public override object? ConvertFrom(ITypeDescriptorContext? typeDescriptorContext, CultureInfo? cultureInfo, object source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source is not string text)
        {
            return base.ConvertFrom(typeDescriptorContext, cultureInfo, source);
        }

        Span<double> values = stackalloc double[GeometryConverterText.ComponentCount];
        var count = GeometryConverterText.Parse(text, cultureInfo ?? CultureInfo.CurrentCulture, lengthUnits: true, values);
        return count switch
        {
            1 => new Thickness(values[0]),
            GeometryConverterText.PairComponentCount => new Thickness(values[0], values[1], values[0], values[1]),
            GeometryConverterText.ComponentCount => new Thickness(values[0], values[1], values[2], values[3]),
            _ => throw new FormatException("A thickness requires one, two or four components."),
        };
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    public override object? ConvertTo(ITypeDescriptorContext? typeDescriptorContext, CultureInfo? cultureInfo, object? value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        return destinationType == typeof(string) && value is Thickness thickness
            ? GeometryConverterText.Format(thickness.Left, thickness.Top, thickness.Right, thickness.Bottom, cultureInfo ?? CultureInfo.CurrentCulture)
            : base.ConvertTo(typeDescriptorContext, cultureInfo, value, destinationType);
    }
}
