// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace ValueSerializerPlugin;

/// <summary>Supplies a metadata-only control without referencing any RPF assembly.</summary>
[Description("Actual collectible BCL-only attributes")]
public sealed record PluginValue(int Units);

/// <summary>Supplies an independent BCL converter without any serializer dependency.</summary>
[TypeConverter(typeof(PluginConverter))]
public sealed record ConvertedValue(int Units);

/// <summary>Converts the BCL-only plugin's real value.</summary>
public class PluginConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(string);

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => new ConvertedValue(int.Parse((string)value, culture));

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
        value is ConvertedValue item ? item.Units.ToString(culture) : throw new InvalidOperationException();
}
