// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF v10.0.13, licensed to the .NET Foundation under the MIT license.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Media;

// The pinned public contract has oblivious reference annotations, including its null-returning static helper.
#nullable disable annotations

/// <summary>Converts colors to and from their WPF text representation.</summary>
public sealed class ColorConverter : TypeConverter
{
    /// <summary>The canonical English diagnostic for a non-string conversion input.</summary>
    private const string InvalidInputMessage = "The object passed to 'ConvertFrom' is not a valid type.";

    /// <summary>Parses a color using the current culture, returning null for a null input.</summary>
    /// <param name="value">The color text, or null.</param>
    /// <returns>The parsed boxed color, or null.</returns>
    public static new object ConvertFromString(string value) =>
        value is null ? null : ColorParser.Parse(value, null);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725:Parameter names should match base declaration", Justification = "Preserve the pinned WPF parameter names for named callers.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserve the pinned WPF parameter names for named callers.")]
    public override bool CanConvertFrom(ITypeDescriptorContext td, Type t) => t == typeof(string);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(InstanceDescriptor) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725:Parameter names should match base declaration", Justification = "Preserve the pinned WPF parameter names for named callers.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserve the pinned WPF parameter names for named callers.")]
    public override object ConvertFrom(ITypeDescriptorContext td, CultureInfo ci, object value)
    {
        if (value is null)
        {
            throw GetConvertFromException(value);
        }

        if (value is not string text)
        {
            throw new ArgumentException(InvalidInputMessage, nameof(value));
        }

        return ColorParser.Parse(text, ci, td);
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (destinationType is not null && value is Color color)
        {
            if (destinationType == typeof(InstanceDescriptor))
            {
                var factory = typeof(Color).GetMethod(nameof(Color.FromArgb), [typeof(byte), typeof(byte), typeof(byte), typeof(byte)]);
                return new InstanceDescriptor(factory, new object[] { color.A, color.R, color.G, color.B });
            }

            if (destinationType == typeof(string))
            {
                return color.ToString(culture);
            }
        }

        return base.ConvertTo(context, culture, value, destinationType!);
    }
}

#nullable restore annotations
