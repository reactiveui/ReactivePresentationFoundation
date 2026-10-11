// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/DependencyPropertyValueSerializer.cs.
using System.Windows.Markup;

#nullable disable
namespace System.Windows;

/// <summary>Converts a dependency property to and from its owner qualified name, such as <c>Button.Width</c>.</summary>
internal sealed class DependencyPropertyValueSerializer : ValueSerializer
{
    /// <inheritdoc/>
    public override bool CanConvertToString(object value, IValueSerializerContext context) => GetTypeSerializer(context) is not null;

    /// <inheritdoc/>
    public override bool CanConvertFromString(string value, IValueSerializerContext context) => GetTypeSerializer(context) is not null;

    /// <inheritdoc/>
    public override string ConvertToString(object value, IValueSerializerContext context)
    {
        if (value is not DependencyProperty property || GetTypeSerializer(context) is not { } typeSerializer)
        {
            throw GetConvertToException(value, typeof(string));
        }

        return $"{typeSerializer.ConvertToString(property.OwnerType, context)}.{property.Name}";
    }

    /// <inheritdoc/>
    public override IEnumerable<Type> TypeReferences(object value, IValueSerializerContext context) =>
        value is DependencyProperty property ? [property.OwnerType] : base.TypeReferences(value, context);

    /// <inheritdoc/>
    public override object ConvertFromString(string value, IValueSerializerContext context)
    {
        var typeSerializer = GetTypeSerializer(context);
        var dotIndex = value.IndexOf('.', StringComparison.Ordinal);
        if (typeSerializer is null || dotIndex < 0)
        {
            throw GetConvertFromException(value);
        }

        // WPF cuts the type name one character short, which never resolves; the full text before the dot is used here.
        var ownerType = typeSerializer.ConvertFromString(value[..dotIndex], context) as Type;
        return ownerType is null ? throw GetConvertFromException(value) : DependencyProperty.FromName(value[(dotIndex + 1)..], ownerType);
    }

    /// <summary>Gets the serializer that writes and reads type names.</summary>
    /// <param name="context">The serializer context.</param>
    /// <returns>The type serializer, or null when there is none.</returns>
    private static ValueSerializer GetTypeSerializer(IValueSerializerContext context) => GetSerializerFor(typeof(Type), context);
}
