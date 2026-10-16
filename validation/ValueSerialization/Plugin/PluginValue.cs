// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace ValueSerializerPlugin;

/// <summary>A genuinely collectible application value with type-form serializer metadata.</summary>
[ValueSerializer(typeof(PluginSerializer))]
public sealed record PluginValue(int Units);

/// <summary>Exercises assembly-qualified names in the actual collectible load context.</summary>
[ValueSerializer("ValueSerializerPlugin.PluginSerializer, ValueSerializer.Plugin")]
public sealed record NamedValue(int Units);

/// <summary>Exercises a genuine unresolved nonempty serializer name.</summary>
[ValueSerializer("ValueSerializerPlugin.MissingSerializer, ValueSerializer.Plugin")]
public sealed record UnresolvedValue(int Units);

/// <summary>Performs real invariant conversion of the plugin's own CLR value.</summary>
public class PluginSerializer : ValueSerializer
{
    /// <inheritdoc/>
    public override bool CanConvertFromString(string? value, IValueSerializerContext? context) => int.TryParse(value, out _);

    /// <inheritdoc/>
    public override bool CanConvertToString(object? value, IValueSerializerContext? context) => value is PluginValue;

    /// <inheritdoc/>
    public override object ConvertFromString(string? value, IValueSerializerContext? context) => new PluginValue(int.Parse(value ?? throw new FormatException(), CultureInfo.InvariantCulture));

    /// <inheritdoc/>
    public override string ConvertToString(object? value, IValueSerializerContext? context) =>
        value is PluginValue item ? item.Units.ToString(CultureInfo.InvariantCulture) : throw GetConvertToException(value, typeof(string));
}

/// <summary>Exercises a declared converter owned by the same collectible application.</summary>
[TypeConverter(typeof(PluginConverter))]
public sealed record ConvertedValue(int Units);

/// <summary>Performs conversion without retaining any context through a global cache.</summary>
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
