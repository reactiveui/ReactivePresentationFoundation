// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Converts transforms to and from their WPF text representation.</summary>
public sealed class TransformConverter : TypeConverter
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
                Transform transform => transform.CanSerializeToString(),
                _ => throw new ArgumentException("The conversion context instance must be a Transform.", nameof(context)),
            };

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is null)
        {
            throw GetConvertFromException(value);
        }

        return value is string source
            ? Transform.Parse(source)
            : base.ConvertFrom(context, culture, value);
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (destinationType == typeof(string) && value is Transform transform)
        {
            if (context?.Instance is not null && !transform.CanSerializeToString())
            {
                throw new NotSupportedException("This transform cannot be represented completely as text.");
            }

            return transform.ConvertToString(null, culture);
        }

        return base.ConvertTo(context, culture, value, destinationType!);
    }
}
