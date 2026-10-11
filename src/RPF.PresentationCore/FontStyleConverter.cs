// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows;

#nullable disable

/// <summary>Converts font styles to and from text and instance descriptors.</summary>
public sealed class FontStyleConverter : TypeConverter
{
    /// <summary>The canonical constructor code for the italic style.</summary>
    private const int ItalicStyleCode = 2;

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter names.")]
    public override bool CanConvertFrom(ITypeDescriptorContext td, Type t) => t == typeof(string);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => destinationType == typeof(InstanceDescriptor) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter names.")]
    public override object ConvertFrom(ITypeDescriptorContext td, CultureInfo ci, object value)
    {
        if (value is null)
        {
            throw GetConvertFromException(value);
        }

        if (value is string text)
        {
            if (string.Equals(text, nameof(FontStyles.Normal), StringComparison.OrdinalIgnoreCase))
            {
                return FontStyles.Normal;
            }

            if (string.Equals(text, nameof(FontStyles.Italic), StringComparison.OrdinalIgnoreCase))
            {
                return FontStyles.Italic;
            }

            if (string.Equals(text, nameof(FontStyles.Oblique), StringComparison.OrdinalIgnoreCase))
            {
                return FontStyles.Oblique;
            }

            throw new FormatException("Token is not valid.");
        }

        throw new ArgumentException("The object passed to 'ConvertFrom' is not a valid type.", nameof(value));
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (destinationType is not null && value is FontStyle style)
        {
            if (destinationType == typeof(string))
            {
                return style.ToString();
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                var styleCode = 0;
                if (style == FontStyles.Italic)
                {
                    styleCode = ItalicStyleCode;
                }
                else if (style == FontStyles.Oblique)
                {
                    styleCode = 1;
                }

                return new InstanceDescriptor(typeof(FontStyle).GetConstructor([typeof(int)]), new object[] { styleCode });
            }
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }
}
