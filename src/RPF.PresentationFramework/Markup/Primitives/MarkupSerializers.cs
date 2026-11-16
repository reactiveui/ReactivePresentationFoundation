// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Xaml;
using System.Xaml.Internal;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Finds the value serializers of the markup writer, adapting type converters of types that declare no serializer.</summary>
internal static class MarkupSerializers
{
    /// <summary>Gets the serializer of a type.</summary>
    /// <param name="type">The type.</param>
    /// <param name="context">The context that may supply a serializer, or null.</param>
    /// <returns>The serializer, or null when the type cannot be converted to and from text.</returns>
    internal static ValueSerializer GetSerializerFor(Type type, IValueSerializerContext context) =>
        ValueSerializer.GetSerializerFor(type, context) ?? ValueSerializerRuntime.GetConverterSerializer(XamlRegisteredConverter.GetConverter(type, null));

    /// <summary>Gets the serializer of a property.</summary>
    /// <param name="descriptor">The property descriptor.</param>
    /// <param name="context">The context that may supply a serializer, or null.</param>
    /// <returns>The serializer, or null when the property cannot be converted to and from text.</returns>
    internal static ValueSerializer GetSerializerFor(PropertyDescriptor descriptor, IValueSerializerContext context) =>
        ValueSerializer.GetSerializerFor(descriptor, context) ?? ValueSerializerRuntime.GetConverterSerializer(XamlRegisteredConverter.GetConverter(descriptor));
}
