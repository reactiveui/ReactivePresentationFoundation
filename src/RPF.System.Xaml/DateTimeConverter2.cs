// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable disable
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace System.Xaml.Replacements;

/// <summary>Adapts XAML date serialization to a type converter.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "XamlValueConverter instantiates this canonical internal converter through reflection.")]
internal sealed class DateTimeConverter2 : TypeConverter
{
    /// <summary>Stores the serializer.</summary>
    private readonly DateTimeValueSerializer _serializer = new();

    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value) => value is string { Length: 0 }
        ? default(DateTime)
        : _serializer.ConvertFromString(value as string, null);

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType) => destinationType == typeof(string) &&
         value is DateTime ? _serializer.ConvertToString(value, null) : base.ConvertTo(context, culture, value, destinationType);
}
