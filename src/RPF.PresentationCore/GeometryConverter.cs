// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Media;

/// <summary>Converts geometries to and from path markup strings.</summary>
public sealed class GeometryConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
        destinationType != typeof(string)
            ? base.CanConvertTo(context, destinationType)
            : context?.Instance switch
            {
                null => true,
                Geometry geometry => geometry.CanSerializeToString(),
                _ => throw new ArgumentException("The conversion context instance must be a Geometry.", nameof(context)),
            };

    /// <inheritdoc/>
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
        value is string text ? Geometry.Parse(text) : base.ConvertFrom(context, culture, value);

    /// <inheritdoc/>
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        if (value is Geometry geometry && destinationType == typeof(string))
        {
            if (context?.Instance is not null && !geometry.CanSerializeToString())
            {
                throw new NotSupportedException("Cannot convert to type.");
            }

            return geometry.ToString(culture);
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }
}
