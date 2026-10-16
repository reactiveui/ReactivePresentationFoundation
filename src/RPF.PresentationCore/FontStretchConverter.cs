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

/// <summary>Converts font stretches to and from text and serialization descriptors.</summary>
public sealed class FontStretchConverter : TypeConverter
{
    /// <summary>Stores the canonical names in OpenType width order.</summary>
    private static readonly string[] _stretchNames = ["UltraCondensed", "ExtraCondensed", "Condensed", "SemiCondensed", "Normal", "SemiExpanded", "Expanded", "ExtraExpanded", "UltraExpanded"];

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

        if (value is not string text)
        {
            throw new ArgumentException("The object passed to 'ConvertFrom' is not a valid type.", nameof(value));
        }

        var width = GetKnownWidth(text);
        if (width != 0 || int.TryParse(text, NumberStyles.Integer, ci, out width))
        {
            return FontStretch.FromOpenTypeStretch(width);
        }

        throw new FormatException("Token is not valid.");
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (destinationType is not null && value is FontStretch stretch)
        {
            if (destinationType == typeof(string))
            {
                return _stretchNames[stretch.ToOpenTypeStretch() - 1];
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                return new InstanceDescriptor(typeof(FontStretch).GetMethod(nameof(FontStretch.FromOpenTypeStretch), [typeof(int)]), new object[] { stretch.ToOpenTypeStretch() });
            }
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }

    /// <summary>Resolves a canonical width name without trimming it.</summary>
    /// <param name="text">The font width name.</param>
    /// <returns>The OpenType width, or zero when the name is unknown.</returns>
    private static int GetKnownWidth(string text)
    {
        if (string.Equals(text, "Medium", StringComparison.OrdinalIgnoreCase))
        {
            return FontStretches.Normal.ToOpenTypeStretch();
        }

        for (var index = 0; index < _stretchNames.Length; index++)
        {
            if (string.Equals(text, _stretchNames[index], StringComparison.OrdinalIgnoreCase))
            {
                return index + 1;
            }
        }

        return 0;
    }
}
