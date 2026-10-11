// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows;

#nullable disable

/// <summary>Converts cultures to and from IETF language tags and serialization descriptors.</summary>
public class CultureInfoIetfLanguageTagConverter : TypeConverter
{
    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter names.")]
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType) =>
        sourceType == typeof(string);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter names.")]
    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType) =>
        destinationType == typeof(InstanceDescriptor) || destinationType == typeof(string);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter names.")]
    public override object ConvertFrom(
        ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object source)
    {
        if (source is string tag)
        {
            return CultureInfo.GetCultureInfoByIetfLanguageTag(tag);
        }

        throw GetConvertFromException(source);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter names.")]
    public override object ConvertTo(
        ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (value is CultureInfo culture)
        {
            if (destinationType == typeof(string))
            {
                return culture.IetfLanguageTag;
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                return new InstanceDescriptor(
                    typeof(CultureInfo).GetMethod(nameof(CultureInfo.GetCultureInfo), [typeof(string)]),
                    new object[] { culture.Name });
            }
        }

        throw GetConvertToException(value, destinationType);
    }
}
