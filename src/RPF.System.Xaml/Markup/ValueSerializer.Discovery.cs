// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows.Markup;
using RPF;

namespace System.Xaml.Internal;

/// <summary>Discovers current serializer metadata without adding a global RPF cache.</summary>
internal static partial class ValueSerializerRuntime
{
    /// <summary>Finds current type metadata on every lookup so providers can change it.</summary>
    /// <param name="type">The requested value type.</param>
    /// <returns>The selected serializer, if supported.</returns>
    private static ValueSerializer? DiscoverTypeSerializer(Type type)
    {
        var attributes = GetAttributes(type);
        var serializer = FindAttribute<ValueSerializerAttribute>(attributes);
        return serializer is not null
            ? ConstructSerializer(serializer, nameof(type))
            : DiscoverConverterSerializer(type, attributes);
    }

    /// <summary>Applies property and type serializer metadata before converter metadata.</summary>
    /// <param name="descriptor">The requested property.</param>
    /// <returns>The selected serializer, if supported.</returns>
    private static ValueSerializer? DiscoverPropertySerializer(PropertyDescriptor descriptor)
    {
        var attributes = descriptor.Attributes;
        if (FindAttribute<ValueSerializerAttribute>(attributes) is { } serializer)
        {
            return ConstructSerializer(serializer, nameof(descriptor));
        }

        var type = descriptor.PropertyType;
        var typeAttributes = GetAttributes(type);
        if (FindAttribute<ValueSerializerAttribute>(typeAttributes) is { } typeSerializer)
        {
            return ConstructSerializer(typeSerializer, nameof(descriptor));
        }

        return HasConverterAttribute(attributes)
            ? AdaptConverter(XamlRegisteredConverter.GetConverter(descriptor))
            : DiscoverConverterSerializer(type, typeAttributes);
    }

    /// <summary>Distinguishes actual attributes from a collection indexer's synthesized default.</summary>
    /// <typeparam name="T">The requested attribute type.</typeparam>
    /// <param name="attributes">The current descriptor attributes.</param>
    /// <returns>The first actual matching attribute, or null.</returns>
    private static T? FindAttribute<T>(AttributeCollection attributes)
        where T : Attribute
    {
        for (var index = 0; index < attributes.Count; index++)
        {
            if (attributes[index] is T attribute)
            {
                return attribute;
            }
        }

        return null;
    }

    /// <summary>Requires explicit nonempty converter metadata rather than intrinsic converter lookup.</summary>
    /// <param name="attributes">The current descriptor attributes.</param>
    /// <returns>Whether a converter is explicitly declared.</returns>
    private static bool HasConverterAttribute(AttributeCollection attributes) =>
        FindAttribute<TypeConverterAttribute>(attributes) is { ConverterTypeName.Length: > 0 };

    /// <summary>Supplies built-in string and date serializers or a qualified declared converter.</summary>
    /// <param name="type">The requested value type.</param>
    /// <param name="attributes">The already selected type metadata.</param>
    /// <returns>The selected serializer, if supported.</returns>
    private static ValueSerializer? DiscoverConverterSerializer(Type type, AttributeCollection attributes)
    {
        if (type == typeof(string))
        {
            return StringValueSerializer.Instance;
        }

        if (type == typeof(DateTime))
        {
            return DateTimeValueSerializer.Instance;
        }

        return HasConverterAttribute(attributes) ? AdaptConverter(XamlRegisteredConverter.GetConverter(type, null)) : null;
    }

    /// <summary>Qualifies conversion through capability checks without performing a conversion.</summary>
    /// <param name="converter">The declared converter.</param>
    /// <returns>An adapter only when both string directions are supported.</returns>
    private static TypeConverterValueSerializer? AdaptConverter(TypeConverter converter) =>
        converter.CanConvertTo(null, typeof(string)) && converter.CanConvertFrom(null, typeof(string))
            ? new TypeConverterValueSerializer(converter)
            : null;

    /// <summary>Activates an attributed serializer while preserving intentional null suppression.</summary>
    /// <param name="attribute">The actual serializer declaration.</param>
    /// <param name="argument">The public discovery argument responsible for invalid metadata.</param>
    /// <returns>A fresh declared serializer, or null for an explicit null declaration.</returns>
    private static ValueSerializer? ConstructSerializer(ValueSerializerAttribute attribute, string argument)
    {
        var type = ReadSerializerType(attribute);
        if (type is null)
        {
            if (!string.IsNullOrEmpty(attribute.ValueSerializerTypeName))
            {
                throw new TypeLoadException($"The attributed serializer '{attribute.ValueSerializerTypeName}' could not be resolved.");
            }

            return null;
        }

        if (!typeof(ValueSerializer).IsAssignableFrom(type) || type.IsAbstract || type.ContainsGenericParameters || GetConstructor(type) is not { } constructor)
        {
            throw new ArgumentException("An attributed serializer must be a concrete ValueSerializer with a public parameterless constructor.", argument);
        }

        try
        {
            return (ValueSerializer)constructor.Invoke(null);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is { } failure)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
            throw;
        }
    }

    /// <summary>Accounts for the BCL attribute's intentionally null serializer declaration.</summary>
    /// <param name="attribute">The existing BCL attribute.</param>
    /// <returns>The serializer type, including the documented null suppression case.</returns>
    private static Type? ReadSerializerType(ValueSerializerAttribute attribute) => attribute.ValueSerializerType;

    /// <summary>Reads current type metadata through the selected discovery path.</summary>
    /// <param name="type">The value type.</param>
    /// <returns>The current provider's attributes.</returns>
    private static AttributeCollection GetAttributes(Type type) => XamlValueSerializerRegistry.TryGetValueAttributes(type, out var attributes)
        ? attributes
        : GetAttributesWithoutReader(type);

    /// <summary>Reads descriptor attributes when no explicit reader is registered.</summary>
    /// <param name="type">The value type.</param>
    /// <returns>The current provider's attributes.</returns>
    private static AttributeCollection GetAttributesWithoutReader(Type type) => XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled && XamlValueSerializerRegistry.FallbackSwitchEnabled
        ? GetAttributesWithReflection(type)
        : XamlValueSerializerRegistry.GetValueAttributes(type);

    /// <summary>Reads type attributes using unrestricted reflection discovery.</summary>
    /// <param name="type">The value type.</param>
    /// <returns>The current provider's attributes.</returns>
    [RequiresUnreferencedCode("Serializer discovery requires the value type's attributes.")]
    private static AttributeCollection GetAttributesWithReflection(Type type) => TypeDescriptor.GetAttributes(type);

    /// <summary>Finds the selected serializer's public parameterless constructor.</summary>
    /// <param name="type">The serializer type.</param>
    /// <returns>The constructor, or null if absent.</returns>
    private static ConstructorInfo? GetConstructor(Type type) => XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled && XamlValueSerializerRegistry.FallbackSwitchEnabled
        ? GetConstructorWithReflection(type)
        : XamlValueSerializerRegistry.GetSerializerType(type).GetConstructor(Type.EmptyTypes);

    /// <summary>Finds a serializer constructor using unrestricted reflection discovery.</summary>
    /// <param name="type">The serializer type.</param>
    /// <returns>The constructor, or null if absent.</returns>
    [RequiresUnreferencedCode("Serializer activation requires a public parameterless constructor.")]
    private static ConstructorInfo? GetConstructorWithReflection(Type type) => type.GetConstructor(Type.EmptyTypes);
}
