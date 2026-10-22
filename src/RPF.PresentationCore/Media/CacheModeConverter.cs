// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Converts cache modes to and from their WPF text representation.</summary>
public sealed class CacheModeConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType != typeof(string)
            ? base.CanConvertTo(context, destinationType)
            : context?.Instance switch
            {
                null => true,
                CacheMode cacheMode => cacheMode.CanSerializeToString(),
                _ => throw new ArgumentException("The conversion context instance must be a CacheMode.", nameof(context)),
            };

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is null)
        {
            throw GetConvertFromException(value);
        }

        return value is string source
            ? CacheMode.Parse(source)
            : base.ConvertFrom(context, culture, value);
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (destinationType == typeof(string) && value is CacheMode cacheMode)
        {
            if (context?.Instance is not null && !cacheMode.CanSerializeToString())
            {
                throw new NotSupportedException("This cache mode cannot be represented completely as text.");
            }

            return cacheMode.ConvertToString(null, culture);
        }

        return base.ConvertTo(context, culture, value, destinationType!);
    }
}
