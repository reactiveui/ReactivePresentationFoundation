// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows;

#nullable disable annotations

/// <summary>Converts stroke collections to and from the Ink Serialized Format. This platform does not read or write that format, so conversions throw.</summary>
public class StrokeCollectionConverter : TypeConverter
{
    /// <summary>The message for a conversion, which this platform does not support.</summary>
    private const string FormatMessage = "Ink Serialized Format is not supported on this platform.";

    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
        sourceType == typeof(byte[]) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(byte[]) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc/>
    /// <exception cref="NotSupportedException">Thrown for the Ink Serialized Format, which this platform does not support.</exception>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value) =>
        value is byte[] ? throw new NotSupportedException(FormatMessage) : base.ConvertFrom(context, culture, value);

    /// <inheritdoc/>
    /// <exception cref="NotSupportedException">Thrown for the Ink Serialized Format, which this platform does not support.</exception>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType) =>
        destinationType == typeof(byte[]) ? throw new NotSupportedException(FormatMessage) : base.ConvertTo(context, culture, value, destinationType);

    /// <inheritdoc/>
    public override bool GetStandardValuesSupported(ITypeDescriptorContext context) => false;
}

#nullable restore annotations
