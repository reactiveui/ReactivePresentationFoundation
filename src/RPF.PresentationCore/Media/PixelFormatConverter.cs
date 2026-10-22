// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13, licensed by the .NET Foundation under the MIT license.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Converts built-in pixel format names and values.</summary>
public sealed class PixelFormatConverter : TypeConverter
{
    /// <summary>Checks whether a source type is a string.</summary>
    /// <param name="td">The conversion context, ignored.</param>
    /// <param name="t">The source type.</param>
    /// <returns>Whether the source is a string.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the override parameters td and t.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the override parameters td and t.")]
    public override bool CanConvertFrom(ITypeDescriptorContext td, Type t) => t == typeof(string);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(InstanceDescriptor) || destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

    /// <summary>Converts a built-in name, preserving a null input.</summary>
    /// <param name="value">The format name.</param>
    /// <returns>The format, or null.</returns>
    public new object ConvertFromString(string value) => value is not null ? new PixelFormat(value) : null;

    /// <summary>Converts a built-in name, preserving a null input.</summary>
    /// <param name="td">The conversion context, ignored.</param>
    /// <param name="ci">The culture, ignored.</param>
    /// <param name="o">The name to convert.</param>
    /// <returns>The format, or null.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the override parameters td, ci and o.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the override parameters td, ci and o.")]
    public override object ConvertFrom(ITypeDescriptorContext td, CultureInfo ci, object o) => o is not null ? new PixelFormat(o as string) : null;

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        ArgumentNullException.ThrowIfNull(value);
        if (value is not PixelFormat pixelFormat)
        {
            throw new ArgumentException("Expected PixelFormat type.");
        }

        if (destinationType == typeof(InstanceDescriptor))
        {
            // WPF requests a public string constructor even though its constructor is internal.
            ConstructorInfo ci = typeof(PixelFormat).GetConstructor([typeof(string)]);
            return new InstanceDescriptor(ci, new object[] { pixelFormat.ToString() });
        }

        return destinationType == typeof(string) ? pixelFormat.ToString() : base.ConvertTo(context, culture, value, destinationType);
    }
}
