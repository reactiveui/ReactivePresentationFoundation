// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Markup;

#nullable disable

/// <summary>Converts XML languages to and from strings and serialization descriptors.</summary>
public class XmlLanguageConverter : TypeConverter
{
    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter names.")]
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType) => sourceType == typeof(string);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter names.")]
    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType) => destinationType == typeof(InstanceDescriptor) || destinationType == typeof(string);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter names.")]
    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object source)
    {
        if (source is string tag)
        {
            return XmlLanguage.GetLanguage(tag);
        }

        throw GetConvertFromException(source);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter names.")]
    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (value is XmlLanguage language)
        {
            if (destinationType == typeof(string))
            {
                return language.IetfLanguageTag;
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                return new InstanceDescriptor(typeof(XmlLanguage).GetMethod(nameof(XmlLanguage.GetLanguage), [typeof(string)]), new object[] { language.IetfLanguageTag });
            }
        }

        throw GetConvertToException(value, destinationType);
    }
}
