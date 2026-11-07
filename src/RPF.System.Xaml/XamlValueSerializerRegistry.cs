// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Preserves metadata used by registered-only XAML value serializer discovery.</summary>
/// <remarks>When the RPF.ValueSerializerReflectionFallbackEnabled switch is false, applications must register both the
/// value type and each serializer type supplied by its attributes or providers. Value type registration preserves all
/// metadata required by TypeDescriptor attribute discovery.</remarks>
public static class XamlValueSerializerRegistry
{
    /// <summary>Retains annotated value types without preventing their unloading.</summary>
    private static readonly ConditionalWeakTable<Type, AttributeType> AttributeTypes = new();

    /// <summary>Retains annotated serializer types without preventing their unloading.</summary>
    private static readonly ConditionalWeakTable<Type, SerializerType> SerializerTypes = new();

    /// <summary>Gets whether unrestricted serializer reflection discovery is enabled.</summary>
    [FeatureSwitchDefinition("RPF.ValueSerializerReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
    public static bool ReflectionFallbackEnabled =>
        !AppContext.TryGetSwitch("RPF.ValueSerializerReflectionFallbackEnabled", out var enabled) || enabled;

    /// <summary>Gets whether unrestricted converter reflection discovery is enabled.</summary>
    [FeatureSwitchDefinition("RPF.ReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
#if RPF_REGISTERED_TYPES_ONLY
    public static bool ConverterReflectionFallbackEnabled => false;
#else
    public static bool ConverterReflectionFallbackEnabled =>
        AppContext.TryGetSwitch("RPF.ReflectionFallbackEnabled", out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
#endif

    /// <summary>Preserves the metadata needed to query the current type descriptor's attributes.</summary>
    /// <param name="type">The exact value type queried for serializer attributes.</param>
    public static void RegisterValueType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = AttributeTypes.TryAdd(type, new(type));
    }

    /// <summary>Preserves a serializer's public parameterless constructor.</summary>
    /// <param name="type">The exact serializer type supplied by an attribute or provider.</param>
    public static void RegisterSerializerType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = SerializerTypes.TryAdd(type, new(type));
    }

    /// <summary>Gets a value type carrying preserved attribute metadata.</summary>
    /// <param name="type">The exact requested type.</param>
    /// <returns>The registered type.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    internal static Type GetValueType(Type type) => AttributeTypes.TryGetValue(type, out var entry)
        ? entry.Type
        : throw new InvalidOperationException($"Type '{type}' needs RPF.XamlValueSerializerRegistry.RegisterValueType(typeof(T)) before registered-only serializer discovery.");

    /// <summary>Gets a serializer type carrying its preserved constructor.</summary>
    /// <param name="type">The exact requested serializer.</param>
    /// <returns>The registered type.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    internal static Type GetSerializerType(Type type) => SerializerTypes.TryGetValue(type, out var entry)
        ? entry.Type
        : throw new InvalidOperationException($"Type '{type}' needs RPF.XamlValueSerializerRegistry.RegisterSerializerType(typeof(T)) before registered-only serializer activation.");

    /// <summary>Stores a value type with the descriptor's metadata requirements.</summary>
    /// <param name="type">The preserved type.</param>
    private sealed class AttributeType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type type)
    {
        /// <summary>Gets the preserved value type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
        internal Type Type { get; } = type;
    }

    /// <summary>Stores a serializer type with its constructor preserved.</summary>
    /// <param name="type">The preserved type.</param>
    private sealed class SerializerType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type type)
    {
        /// <summary>Gets the preserved serializer type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
        internal Type Type { get; } = type;
    }
}
