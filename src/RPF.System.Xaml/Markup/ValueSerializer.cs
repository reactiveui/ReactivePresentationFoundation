// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Markup;

/// <summary>Defines extensible conversion between CLR values and serialization text.</summary>
[SuppressMessage("StyleSharp", "SST1496", Justification = "The WPF API requires an abstract serializer base with virtual, nonabstract conversion members.")]
public abstract partial class ValueSerializer
{
    /// <summary>Initializes a new instance of the <see cref="ValueSerializer"/> class.</summary>
    protected ValueSerializer()
    {
    }

#nullable disable annotations
    /// <summary>Finds the serializer declared for a property or its value type.</summary>
    /// <param name="descriptor">The property being serialized.</param>
    /// <returns>The declared serializer or a supported converter adapter; otherwise null.</returns>
    public static ValueSerializer GetSerializerFor(PropertyDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        return DiscoverPropertySerializer(descriptor);
    }

    /// <summary>Finds a property serializer using a context override before ordinary discovery.</summary>
    /// <param name="descriptor">The property being serialized.</param>
    /// <param name="context">Optional serializer selection services.</param>
    /// <returns>The selected serializer, or null when no serializer applies.</returns>
    public static ValueSerializer GetSerializerFor(PropertyDescriptor descriptor, IValueSerializerContext context)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        return context?.GetValueSerializerFor(descriptor) ?? DiscoverPropertySerializer(descriptor);
    }

    /// <summary>Finds the serializer declared for a value type.</summary>
    /// <param name="type">The value type being serialized.</param>
    /// <returns>The declared serializer or a supported converter adapter; otherwise null.</returns>
    public static ValueSerializer GetSerializerFor(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return DiscoverTypeSerializer(type);
    }

    /// <summary>Finds a type serializer using a context override before ordinary discovery.</summary>
    /// <param name="type">The value type being serialized.</param>
    /// <param name="context">Optional serializer selection services.</param>
    /// <returns>The selected serializer, or null when no serializer applies.</returns>
    public static ValueSerializer GetSerializerFor(Type type, IValueSerializerContext context)
    {
        ArgumentNullException.ThrowIfNull(type);
        return context?.GetValueSerializerFor(type) ?? DiscoverTypeSerializer(type);
    }

    /// <summary>Determines whether this serializer can convert the supplied text.</summary>
    /// <param name="value">The text to inspect.</param>
    /// <param name="context">Optional conversion services.</param>
    /// <returns>False unless a derived serializer supports the conversion.</returns>
    public virtual bool CanConvertFromString(string value, IValueSerializerContext context) => false;

    /// <summary>Determines whether this serializer can convert the supplied value to text.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <param name="context">Optional conversion services.</param>
    /// <returns>False unless a derived serializer supports the conversion.</returns>
    public virtual bool CanConvertToString(object value, IValueSerializerContext context) => false;

    /// <summary>Converts serialization text to a value through a derived implementation.</summary>
    /// <param name="value">The serialization text.</param>
    /// <param name="context">Optional conversion services.</param>
    /// <returns>The converted value.</returns>
    public virtual object ConvertFromString(string value, IValueSerializerContext context) =>
        throw new NotSupportedException("This serializer does not support conversion from text.");

    /// <summary>Converts a value to serialization text through a derived implementation.</summary>
    /// <param name="value">The value to convert.</param>
    /// <param name="context">Optional conversion services.</param>
    /// <returns>The serialization text.</returns>
    public virtual string ConvertToString(object value, IValueSerializerContext context) =>
        throw new NotSupportedException("This serializer does not support conversion to text.");

    /// <summary>Reports additional CLR type references needed to interpret a serialized value.</summary>
    /// <param name="value">The value being serialized.</param>
    /// <param name="context">Optional conversion services.</param>
    /// <returns>An empty sequence unless a derived serializer supplies references.</returns>
    public virtual IEnumerable<Type> TypeReferences(object value, IValueSerializerContext context) => [];

    /// <summary>Creates an error for a derived serializer's unsupported input.</summary>
    /// <param name="value">The unsupported value.</param>
    /// <returns>An exception that the derived serializer may throw.</returns>
    protected Exception GetConvertFromException(object value) =>
        new InvalidOperationException($"A value of type '{value?.GetType().FullName ?? "null"}' cannot be converted from text.");

    /// <summary>Creates an error for a derived serializer's unsupported output.</summary>
    /// <param name="value">The unsupported value.</param>
    /// <param name="destinationType">The requested destination type.</param>
    /// <returns>An exception that the derived serializer may throw.</returns>
    protected Exception GetConvertToException(object value, Type destinationType) =>
        new InvalidOperationException($"A value of type '{value?.GetType().FullName ?? "null"}' cannot be converted to the requested type.");
#nullable restore annotations
}
