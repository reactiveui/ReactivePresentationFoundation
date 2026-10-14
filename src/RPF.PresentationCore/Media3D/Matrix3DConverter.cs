// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Provides conversion between text and Media3D values.</summary>
public sealed class Matrix3DConverter : System.ComponentModel.TypeConverter
{
    /// <summary>Performs the CanConvertFrom operation.</summary>
    /// <param name="context">The context value.</param>
    /// <param name="sourceType">The sourceType value.</param>
    /// <returns>The operation result.</returns>
    public override bool CanConvertFrom(System.ComponentModel.ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

    /// <summary>Performs the CanConvertTo operation.</summary>
    /// <param name="context">The context value.</param>
    /// <param name="destinationType">The destinationType value.</param>
    /// <returns>The operation result.</returns>
    public override bool CanConvertTo(System.ComponentModel.ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(string);

    /// <summary>Performs the ConvertFrom operation.</summary>
    /// <param name="context">The context value.</param>
    /// <param name="culture">The culture value.</param>
    /// <param name="value">The input value.</param>
    /// <returns>The operation result.</returns>
    public override object ConvertFrom(System.ComponentModel.ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object value)
    {
        if (value is not string source)
        {
            throw GetConvertFromException(value);
        }

        if (Media3DText.IsKeyword(source, "Identity"))
        {
            return Matrix3D.Identity;
        }

        var v = Media3DText.Parse(source, Media3DNumbers.MatrixComponentCount, culture);

        return new Matrix3D(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9], v[10], v[11], v[12], v[13], v[14], v[15]);
    }

    /// <summary>Performs the ConvertTo operation.</summary>
    /// <param name="context">The context value.</param>
    /// <param name="culture">The culture value.</param>
    /// <param name="value">The input value.</param>
    /// <param name="destinationType">The destinationType value.</param>
    /// <returns>The operation result.</returns>
    public override object ConvertTo(System.ComponentModel.ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object? value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        if (destinationType == typeof(string) && value is Matrix3D typed)
        {
            return typed.ToString(culture);
        }

        throw GetConvertToException(value, destinationType);
    }
}
