// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable disable

namespace System.Windows.Media.Media3D;

/// <summary>Provides conversion between text and Media3D values.</summary>
public sealed class Vector3DConverter : System.ComponentModel.TypeConverter
{
    /// <summary>Determines whether a source type can be converted.</summary>
    /// <param name="context">The conversion context.</param>
    /// <param name="sourceType">The source type.</param>
    /// <returns>Whether conversion is supported.</returns>
    public override bool CanConvertFrom(System.ComponentModel.ITypeDescriptorContext context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <summary>Determines whether a destination type can be converted.</summary>
    /// <param name="context">The conversion context.</param>
    /// <param name="destinationType">The destination type.</param>
    /// <returns>Whether conversion is supported.</returns>
    public override bool CanConvertTo(System.ComponentModel.ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

    /// <summary>Converts invariant text or a value supported by the base converter.</summary>
    /// <param name="context">The conversion context.</param>
    /// <param name="culture">The requested culture.</param>
    /// <param name="value">The input value.</param>
    /// <returns>The converted value.</returns>
    public override object ConvertFrom(System.ComponentModel.ITypeDescriptorContext context, System.Globalization.CultureInfo culture, object value)
    {
        if (value is null)
        {
            throw GetConvertFromException(value);
        }

        return value is string source
            ? Vector3D.Parse(source)
            : base.ConvertFrom(context, culture, value);
    }

    /// <summary>Formats a vector or delegates to the base converter.</summary>
    /// <param name="context">The conversion context.</param>
    /// <param name="culture">The formatting culture.</param>
    /// <param name="value">The input value.</param>
    /// <param name="destinationType">The destination type.</param>
    /// <returns>The converted value.</returns>
    public override object ConvertTo(System.ComponentModel.ITypeDescriptorContext context, System.Globalization.CultureInfo culture, object value, Type destinationType)
    {
        return destinationType == typeof(string) && value is Vector3D typed
            ? typed.ToString(culture)
            : base.ConvertTo(context, culture, value, destinationType);
    }
}
