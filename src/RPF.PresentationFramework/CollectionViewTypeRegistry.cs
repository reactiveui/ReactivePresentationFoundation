// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Preserves metadata for registered-only collection view item inference and construction.</summary>
/// <remarks>
/// Set the RPF.CollectionViewReflectionFallbackEnabled switch to false to require exact source type
/// registrations for interface discovery and exact item type registrations for parameterless AddNew.
/// Trimmed and Native AOT applications must disable the fallback at publish time.
/// The source generator registers directly constructed sources passed to ListCollectionView and ordinary
/// list sources passed to GetDefaultView or assigned to CollectionViewSource.Source, ItemsControl.ItemsSource,
/// Binding.Source or framework DataContext properties, along with statically identifiable candidate item constructors.
/// It can follow stable local initializers and aliases when their identity is provable. Reassignment, capture, reference
/// escape, other sources and runtime item types can require explicit registration. Collection contents remain mutable,
/// and item property discovery uses its own metadata registrations.
/// </remarks>
public static class CollectionViewTypeRegistry
{
    /// <summary>Retains registered collection interfaces without preventing type unloading.</summary>
    private static readonly ConditionalWeakTable<Type, CollectionType> CollectionTypes = new();

    /// <summary>Retains registered item constructors without preventing type unloading.</summary>
    private static readonly ConditionalWeakTable<Type, ItemType> ItemTypes = new();

    /// <summary>Gets whether unregistered collection interfaces and item constructors can be inspected.</summary>
    [FeatureSwitchDefinition("RPF.CollectionViewReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL4000",
        Justification = "WPF-compatible reflection remains enabled by default except under Native AOT, where it is disabled by default. Trimmed applications must set " +
            "RPF.CollectionViewReflectionFallbackEnabled to false at publish time so the toolchain removes the unregistered reflection path.")]
    public static bool ReflectionFallbackEnabled =>
        AppContext.TryGetSwitch("RPF.CollectionViewReflectionFallbackEnabled", out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;

    /// <summary>Preserves the interfaces of an exact source collection type.</summary>
    /// <param name="type">The concrete collection type.</param>
    public static void RegisterCollectionType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = CollectionTypes.TryAdd(type, new(type));
    }

    /// <summary>Preserves the public parameterless constructor of an exact item type, when present.</summary>
    /// <param name="type">The inferred item type, including a type supplied by a custom type provider.</param>
    public static void RegisterItemType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = ItemTypes.TryAdd(type, new(type));
    }

    /// <summary>Finds an IEnumerable{T} item type on the source type.</summary>
    /// <param name="sourceType">The concrete source type.</param>
    /// <returns>The generic item type, or null.</returns>
    internal static Type? ResolveGenericItemType(Type sourceType) => ReflectionFallbackEnabled
        ? ResolveGenericItemTypeWithReflection(sourceType)
        : ResolveGenericItemType(GetCollectionType(sourceType).GetInterfaces());

    /// <summary>Finds the inferred item type's public parameterless constructor.</summary>
    /// <param name="itemType">The inferred item type.</param>
    /// <returns>The public parameterless constructor, or null.</returns>
    internal static ConstructorInfo? ResolveItemConstructor(Type itemType) => ReflectionFallbackEnabled
        ? ResolveItemConstructorWithReflection(itemType)
        : GetItemType(itemType).GetConstructor(Type.EmptyTypes);

    /// <summary>Finds an IEnumerable{T} item type without registration.</summary>
    /// <param name="sourceType">The concrete source type.</param>
    /// <returns>The generic item type, or null.</returns>
    [RequiresUnreferencedCode("The source type's interfaces might have been trimmed.")]
    private static Type? ResolveGenericItemTypeWithReflection(Type sourceType) =>
        ResolveGenericItemType(sourceType.GetInterfaces());

    /// <summary>Finds an IEnumerable{T} item type in the source type's interface order.</summary>
    /// <param name="interfaces">The interfaces implemented by the concrete source type.</param>
    /// <returns>The generic item type, or null.</returns>
    private static Type? ResolveGenericItemType(Type[] interfaces)
    {
        foreach (var contract in interfaces)
        {
            if (contract.Name == "IEnumerable`1" && contract.GetGenericArguments() is [var itemType])
            {
                if (typeof(ICustomTypeProvider).IsAssignableFrom(itemType))
                {
                    break;
                }

                if (itemType != typeof(object))
                {
                    return itemType;
                }
            }
        }

        return null;
    }

    /// <summary>Finds a public parameterless constructor without registration.</summary>
    /// <param name="itemType">The inferred item type.</param>
    /// <returns>The public parameterless constructor, or null.</returns>
    [RequiresUnreferencedCode("The item type's constructor might have been trimmed.")]
    private static ConstructorInfo? ResolveItemConstructorWithReflection(Type itemType) =>
        itemType.GetConstructor(Type.EmptyTypes);

    /// <summary>Gets an exact collection type with its interfaces preserved.</summary>
    /// <param name="type">The concrete collection type.</param>
    /// <returns>The registered collection type.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)]
    private static Type GetCollectionType(Type type) => CollectionTypes.TryGetValue(type, out var registration)
        ? registration.Type
        : throw new InvalidOperationException($"Type '{type}' needs RPF.CollectionViewTypeRegistry.RegisterCollectionType(typeof(T)) before registered-only collection view item inference.");

    /// <summary>Gets an exact item type with its public parameterless constructor preserved.</summary>
    /// <param name="type">The inferred item type.</param>
    /// <returns>The registered item type.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    private static Type GetItemType(Type type) => ItemTypes.TryGetValue(type, out var registration)
        ? registration.Type
        : throw new InvalidOperationException($"Type '{type}' needs RPF.CollectionViewTypeRegistry.RegisterItemType(typeof(T)) before registered-only collection view item construction.");

    /// <summary>Stores a source type with its interfaces preserved.</summary>
    /// <param name="type">The preserved collection type.</param>
    private sealed class CollectionType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] Type type)
    {
        /// <summary>Gets the preserved collection type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)]
        internal Type Type { get; } = type;
    }

    /// <summary>Stores an item type with its public parameterless constructor preserved.</summary>
    /// <param name="type">The preserved item type.</param>
    private sealed class ItemType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type type)
    {
        /// <summary>Gets the preserved item type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
        internal Type Type { get; } = type;
    }
}
