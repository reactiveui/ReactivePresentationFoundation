// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Provides explicit fallback descriptors for direct properties hidden by a provider.</summary>
public static partial class RuntimeTypeRegistry
{
    /// <summary>Retains registered factories without preventing component type unloading.</summary>
    private static readonly ConditionalWeakTable<Type, ConcurrentDictionary<string, Func<PropertyDescriptor>>> DirectPropertyFactories = new();

    /// <summary>Registers a fallback for a direct property hidden from registered-type property enumeration.</summary>
    /// <param name="componentType">The exact component type used to resolve the direct property.</param>
    /// <param name="propertyName">The case-sensitive property name.</param>
    /// <param name="factory">Creates a descriptor with the desired CLR property behavior.</param>
    /// <remarks>
    /// This additive registration is used only when reflection fallback is disabled and the current provider omits
    /// the direct property. The factory should describe the named property and accept the specified component type.
    /// It may run repeatedly or concurrently for an unresolved wrapper, and may be replaced for later lookups.
    /// </remarks>
    public static void RegisterDirectPropertyDescriptor(Type componentType, string propertyName, Func<PropertyDescriptor> factory)
    {
        ArgumentNullException.ThrowIfNull(componentType);
        ArgumentException.ThrowIfNullOrEmpty(propertyName);
        ArgumentNullException.ThrowIfNull(factory);
        DirectPropertyFactories.GetValue(componentType, static _ => new(StringComparer.Ordinal))[propertyName] = factory;
    }

    /// <summary>Creates the exact registered fallback without holding registry synchronization across application code.</summary>
    /// <param name="componentType">The component type being queried.</param>
    /// <param name="propertyName">The direct property name.</param>
    /// <returns>The descriptor supplied by the registered factory.</returns>
    internal static PropertyDescriptor CreateRegisteredDirectPropertyDescriptor(Type componentType, string propertyName)
    {
        if (!DirectPropertyFactories.TryGetValue(componentType, out var factories) || !factories.TryGetValue(propertyName, out var factory))
        {
            throw new RuntimeTypeRegistrationException(
                $"Type '{componentType}' needs RPF.RuntimeTypeRegistry.RegisterDirectPropertyDescriptor for hidden property '{propertyName}' when reflection fallback is disabled.");
        }

        return factory() ?? throw new InvalidOperationException("A registered direct property descriptor factory returned null.");
    }
}
