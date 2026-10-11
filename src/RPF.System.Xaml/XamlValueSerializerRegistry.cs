// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Preserves metadata used by registered-only XAML value serializer discovery.</summary>
/// <remarks>When the RPF.ValueSerializerReflectionFallbackEnabled switch is false, applications must register each
/// serializer type and either register the value type's metadata or supply an attribute reader. Value type registration
/// preserves the metadata required by TypeDescriptor; a supplied reader is responsible for its own provider behavior.</remarks>
public static class XamlValueSerializerRegistry
{
#if !RPF_REGISTERED_TYPES_ONLY
    /// <summary>Set once the general switch has been read for the current generation.</summary>
    private const long GeneralSwitchKnown = 1;

    /// <summary>The cached value of the general switch.</summary>
    private const long GeneralSwitchOn = 2;

    /// <summary>The step that starts a new generation, which discards a value read before a reset.</summary>
    private const long GeneralSwitchGeneration = 4;

#endif

    /// <summary>Retains annotated value types without preventing their unloading.</summary>
    private static readonly ConditionalWeakTable<Type, AttributeType> AttributeTypes = new();

    /// <summary>Retains optional caller-supplied attribute readers without rooting their type keys.</summary>
    private static readonly ConditionalWeakTable<Type, AttributeReader> AttributeReaders = new();

    /// <summary>Serializes replacement and removal without holding a lock across reader callbacks.</summary>
    private static readonly Lock AttributeReaderGate = new();

    /// <summary>Retains annotated serializer types without preventing their unloading.</summary>
    private static readonly ConditionalWeakTable<Type, SerializerType> SerializerTypes = new();

#if !RPF_REGISTERED_TYPES_ONLY
    /// <summary>The generation in the upper bits and the cached general switch in the two lower bits.</summary>
    private static long _generalSwitchState;

#endif

    /// <summary>Gets whether unrestricted serializer reflection discovery is enabled; the general RPF.ReflectionFallbackEnabled switch must also be on.</summary>
    public static bool ReflectionFallbackEnabled => ConverterReflectionFallbackEnabled && FallbackSwitchEnabled;

    /// <summary>Gets whether unrestricted converter reflection discovery is enabled.</summary>
    /// <remarks>The value of RPF.ReflectionFallbackEnabled is read once and kept, so the gate of every registry reads a single switch. A change made with
    /// AppContext.SetSwitch after the first read is not seen by the process.</remarks>
    [FeatureSwitchDefinition("RPF.ReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL4000",
        Justification = "The analyzer accepts no expression that reads a runtime switch as the body of a feature guard. The trimmer replaces the property " +
            "with a constant when RPF.ReflectionFallbackEnabled is set at publish time, which the build assets do for trimmed and Native AOT publishes.")]
#if RPF_REGISTERED_TYPES_ONLY
    public static bool ConverterReflectionFallbackEnabled => false;
#else
    public static bool ConverterReflectionFallbackEnabled
    {
        get
        {
            var state = Volatile.Read(ref _generalSwitchState);
            return (state & GeneralSwitchKnown) != 0 ? (state & GeneralSwitchOn) != 0 : ReadGeneralSwitch(state);
        }
    }
#endif

    /// <summary>Gets the switch of this registry alone, which is on unless dynamic code is unsupported or the application turns it off.</summary>
    [FeatureSwitchDefinition("RPF.ValueSerializerReflectionFallbackEnabled")]
    internal static bool FallbackSwitchEnabled =>
        AppContext.TryGetSwitch("RPF.ValueSerializerReflectionFallbackEnabled", out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;

    /// <summary>Preserves the metadata needed to query the current type descriptor's attributes.</summary>
    /// <param name="type">The exact value type queried for serializer attributes.</param>
    public static void RegisterValueType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = AttributeTypes.TryAdd(type, new(type));
    }

    /// <summary>Registers a trim-safe reader for current serializer attributes on an exact value type.</summary>
    /// <param name="type">The exact value type.</param>
    /// <param name="readAttributes">A reader that returns the current descriptor attributes.</param>
    /// <remarks>
    /// This opt-in reader replaces any prior reader for the same type, takes precedence over descriptor discovery and is
    /// invoked for each lookup. The application must preserve its reader's metadata and implement the provider and
    /// attribute behavior required by its value type. Removing the reader restores the configured discovery path.
    /// </remarks>
    public static void RegisterValueTypeAttributeReader(Type type, Func<AttributeCollection> readAttributes)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(readAttributes);
        lock (AttributeReaderGate)
        {
            AttributeReaders.GetValue(type, static _ => new()).Set(readAttributes);
        }
    }

    /// <summary>Removes a caller-supplied attribute reader for an exact value type.</summary>
    /// <param name="type">The exact value type.</param>
    /// <returns>Whether a reader was removed.</returns>
    public static bool UnregisterValueTypeAttributeReader(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        lock (AttributeReaderGate)
        {
            return AttributeReaders.Remove(type);
        }
    }

    /// <summary>Preserves a serializer's public parameterless constructor.</summary>
    /// <param name="type">The exact serializer type supplied by an attribute or provider.</param>
    public static void RegisterSerializerType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = SerializerTypes.TryAdd(type, new(type));
    }

    /// <summary>Forgets the cached value of the general switch so the next gate reads it again, for tests that change it with AppContext.SetSwitch.</summary>
    internal static void ResetReflectionFallbackCache()
    {
#if !RPF_REGISTERED_TYPES_ONLY
        long observed;
        long next;
        do
        {
            observed = Volatile.Read(ref _generalSwitchState);
            next = (observed & ~(GeneralSwitchGeneration - 1)) + GeneralSwitchGeneration;
        }
        while (Interlocked.CompareExchange(ref _generalSwitchState, next, observed) != observed);
#endif
    }

    /// <summary>Gets a value type carrying preserved attribute metadata.</summary>
    /// <param name="type">The exact requested type.</param>
    /// <returns>The registered type.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    internal static Type GetValueType(Type type) => AttributeTypes.TryGetValue(type, out var entry)
        ? entry.Type
        : throw new InvalidOperationException($"Type '{type}' needs RPF.XamlValueSerializerRegistry.RegisterValueType(typeof(T)) before registered-only serializer discovery.");

    /// <summary>Reads current attributes through an explicit reader or the preserved descriptor path.</summary>
    /// <param name="type">The exact requested value type.</param>
    /// <returns>The attributes for this discovery.</returns>
    internal static AttributeCollection GetValueAttributes(Type type) =>
        TryGetValueAttributes(type, out var attributes) ? attributes : TypeDescriptor.GetAttributes(GetValueType(type));

    /// <summary>Reads current attributes when an explicit reader has been registered.</summary>
    /// <param name="type">The exact requested value type.</param>
    /// <param name="attributes">The attributes produced by the reader.</param>
    /// <returns>Whether a reader was registered.</returns>
    internal static bool TryGetValueAttributes(Type type, [NotNullWhen(true)] out AttributeCollection? attributes)
    {
        if (AttributeReaders.TryGetValue(type, out var entry) && entry.Read is { } read)
        {
            attributes = read() ?? throw new InvalidOperationException($"The registered attribute reader for '{type}' returned null.");
            return true;
        }

        attributes = null;
        return false;
    }

    /// <summary>Gets a serializer type carrying its preserved constructor.</summary>
    /// <param name="type">The exact requested serializer.</param>
    /// <returns>The registered type.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    internal static Type GetSerializerType(Type type) => SerializerTypes.TryGetValue(type, out var entry)
        ? entry.Type
        : throw new InvalidOperationException($"Type '{type}' needs RPF.XamlValueSerializerRegistry.RegisterSerializerType(typeof(T)) before registered-only serializer activation.");

#if !RPF_REGISTERED_TYPES_ONLY
    /// <summary>Reads the general switch and keeps it unless a reset happened meanwhile.</summary>
    /// <param name="observed">The state that was seen before the read.</param>
    /// <returns>Whether the general switch is on.</returns>
    private static bool ReadGeneralSwitch(long observed)
    {
        var enabled = AppContext.TryGetSwitch("RPF.ReflectionFallbackEnabled", out var value) ? value : RuntimeFeature.IsDynamicCodeSupported;
        _ = Interlocked.CompareExchange(ref _generalSwitchState, observed | GeneralSwitchKnown | (enabled ? GeneralSwitchOn : 0), observed);
        return enabled;
    }
#endif

    /// <summary>Stores a value type with the descriptor's metadata requirements.</summary>
    /// <param name="type">The preserved type.</param>
    private sealed class AttributeType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type type)
    {
        /// <summary>Gets the preserved value type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
        internal Type Type { get; } = type;
    }

    /// <summary>Holds an atomically replaceable attribute reader.</summary>
    private sealed class AttributeReader
    {
        /// <summary>The current reader.</summary>
        private Func<AttributeCollection>? _read;

        /// <summary>Gets the current reader.</summary>
        internal Func<AttributeCollection>? Read => Volatile.Read(ref _read);

        /// <summary>Replaces the reader.</summary>
        /// <param name="read">The new reader.</param>
        internal void Set(Func<AttributeCollection> read) => Volatile.Write(ref _read, read);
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
