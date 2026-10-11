// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Registers exact types used for dependency-property convention methods.</summary>
public static partial class RuntimeTypeRegistry
{
    /// <summary>Retains types accepted by the current reflection provider.</summary>
    private static readonly ConditionalWeakTable<Type, SpecialMethodInputType> SpecialMethodInputs = new();

    /// <summary>Retains exact provider-projected types and their convention methods.</summary>
    private static readonly ConditionalWeakTable<Type, SpecialMethodLookupType> SpecialMethodTypes = new();

    /// <summary>Retains exact types known not to contain convention methods.</summary>
    private static readonly ConditionalWeakTable<Type, object> EmptySpecialMethodTypes = new();

    /// <summary>Preserves an input type for provider-sensitive convention-method lookup.</summary>
    /// <param name="type">The exact owner or component type passed to its type-description provider.</param>
    public static void RegisterSpecialMethodInput(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = SpecialMethodInputs.TryAdd(type, new(type));
    }

    /// <summary>Preserves convention methods on an exact provider-projected reflection type.</summary>
    /// <param name="type">The reflection type returned by the current provider.</param>
    /// <remarks>Register subsequent provider projections as well. Nonpublic methods are retained so their WPF errors occur when the method is needed.</remarks>
    public static void RegisterSpecialMethodLookup(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = SpecialMethodTypes.TryAdd(type, new(type));
    }

    /// <summary>Registers an exact reflection type known to have no reset or serialization convention methods.</summary>
    /// <param name="type">The exact reflection type.</param>
    /// <remarks>
    /// The type must have no instance methods with zero parameters named with the Reset or ShouldSerialize
    /// prefix, including inherited methods, and no declared static methods with either prefix and one parameter.
    /// A full method registration takes precedence if both registrations are supplied.
    /// </remarks>
    public static void RegisterNoSpecialMethods(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = EmptySpecialMethodTypes.TryAdd(type, new());
    }

    /// <summary>Asks the current provider for its reflection type without caching the projection.</summary>
    /// <param name="type">The owner or component type.</param>
    /// <returns>The registered projected type with method metadata preserved, or null when no conventions exist.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods)]
    internal static Type? GetSpecialMethodReflectionType(Type type)
    {
        if (!SpecialMethodInputs.TryGetValue(type, out var input))
        {
            throw new RuntimeTypeRegistrationException($"Type '{type}' needs RPF.RuntimeTypeRegistry.RegisterSpecialMethodInput(type) for convention-method lookup.");
        }

        var projection = TypeDescriptor.GetReflectionType(input.Type);
        if (SpecialMethodTypes.TryGetValue(projection, out var lookup))
        {
            return lookup.Type;
        }

        return EmptySpecialMethodTypes.TryGetValue(projection, out _)
            ? null
            : throw new RuntimeTypeRegistrationException(
                $"Reflection type '{projection}' needs RPF.RuntimeTypeRegistry.RegisterSpecialMethodLookup(type) or RegisterNoSpecialMethods(type) for convention-method lookup.");
    }

    /// <summary>Stores preservation metadata for a provider input.</summary>
    /// <param name="type">The exact input type.</param>
    private sealed class SpecialMethodInputType(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)] Type type)
    {
        /// <summary>Gets the preserved input.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)]
        internal Type Type { get; } = type;
    }

    /// <summary>Stores preservation metadata for a provider projection.</summary>
    /// <param name="type">The exact projected type.</param>
    private sealed class SpecialMethodLookupType(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods)] Type type)
    {
        /// <summary>Gets the preserved projection.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods)]
        internal Type Type { get; } = type;
    }
}
