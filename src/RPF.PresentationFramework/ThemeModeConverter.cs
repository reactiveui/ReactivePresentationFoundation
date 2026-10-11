// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows;

#nullable disable annotations

/// <summary>Converts instances of other types to and from theme mode instances.</summary>
[Experimental("WPF0001")]
public class ThemeModeConverter : TypeConverter
{
    /// <summary>Determines whether the converter supports the source type.</summary>
    /// <param name="typeDescriptorContext">The context for this call.</param>
    /// <param name="sourceType">The type being queried for support.</param>
    /// <returns>Whether the source type has the string type code.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF parameter name typeDescriptorContext.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical WPF parameter name typeDescriptorContext.")]
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType) => Type.GetTypeCode(sourceType) == TypeCode.String;

    /// <summary>Determines whether the converter supports the destination type.</summary>
    /// <param name="typeDescriptorContext">The context for this call.</param>
    /// <param name="destinationType">The type being queried for support.</param>
    /// <returns>Whether the destination is a string or instance descriptor.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF parameter name typeDescriptorContext.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical WPF parameter name typeDescriptorContext.")]
    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType) => destinationType == typeof(InstanceDescriptor) || destinationType == typeof(string);

    /// <summary>Converts the source object's string representation to a theme mode.</summary>
    /// <param name="typeDescriptorContext">The context for this call.</param>
    /// <param name="cultureInfo">The culture supplied for this call.</param>
    /// <param name="source">The object to convert.</param>
    /// <returns>The new theme mode.</returns>
    /// <exception cref="NotSupportedException">The source is null.</exception>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF parameter names typeDescriptorContext, cultureInfo, and source.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical WPF parameter names typeDescriptorContext, cultureInfo, and source.")]
    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object source)
    {
        if (source is not null)
        {
            return new ThemeMode(source.ToString());
        }

        throw GetConvertFromException(source);
    }

    /// <summary>Converts a theme mode to the requested type.</summary>
    /// <param name="typeDescriptorContext">The context for this call.</param>
    /// <param name="cultureInfo">The culture supplied for this call.</param>
    /// <param name="value">The theme mode to convert.</param>
    /// <param name="destinationType">The requested destination type.</param>
    /// <returns>The converted string or instance descriptor.</returns>
    /// <exception cref="ArgumentNullException">The destination type is null.</exception>
    /// <exception cref="NotSupportedException">The value or destination type is unsupported.</exception>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF parameter names typeDescriptorContext and cultureInfo.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical WPF parameter names typeDescriptorContext and cultureInfo.")]
    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        if (value is ThemeMode themeMode)
        {
            if (destinationType == typeof(string))
            {
                return themeMode.Value;
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                var constructor = typeof(ThemeMode).GetConstructor([typeof(string)]);
                return new InstanceDescriptor(constructor, new object[] { value });
            }
        }

        throw GetConvertToException(value, destinationType);
    }
}

#nullable restore annotations
