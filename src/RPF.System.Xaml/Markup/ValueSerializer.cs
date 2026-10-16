// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Markup;

/// <summary>Selects serializers for the canonical WPF API using current descriptor metadata.</summary>
internal static partial class ValueSerializerRuntime
{
    /// <summary>Finds the serializer declared for a property or its value type.</summary>
    /// <param name="descriptor">The property being serialized.</param>
    /// <returns>The declared serializer or a supported converter adapter; otherwise null.</returns>
    internal static ValueSerializer? GetSerializerFor(PropertyDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        return DiscoverPropertySerializer(descriptor);
    }

    /// <summary>Finds a property serializer using a context override before ordinary discovery.</summary>
    /// <param name="descriptor">The property being serialized.</param>
    /// <param name="context">Optional serializer selection services.</param>
    /// <returns>The selected serializer, or null when no serializer applies.</returns>
    internal static ValueSerializer? GetSerializerFor(PropertyDescriptor descriptor, IValueSerializerContext? context)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        return context?.GetValueSerializerFor(descriptor) ?? DiscoverPropertySerializer(descriptor);
    }

    /// <summary>Finds the serializer declared for a value type.</summary>
    /// <param name="type">The value type being serialized.</param>
    /// <returns>The declared serializer or a supported converter adapter; otherwise null.</returns>
    internal static ValueSerializer? GetSerializerFor(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return DiscoverTypeSerializer(type);
    }

    /// <summary>Finds a type serializer using a context override before ordinary discovery.</summary>
    /// <param name="type">The value type being serialized.</param>
    /// <param name="context">Optional serializer selection services.</param>
    /// <returns>The selected serializer, or null when no serializer applies.</returns>
    internal static ValueSerializer? GetSerializerFor(Type type, IValueSerializerContext? context)
    {
        ArgumentNullException.ThrowIfNull(type);
        return context?.GetValueSerializerFor(type) ?? DiscoverTypeSerializer(type);
    }
}
