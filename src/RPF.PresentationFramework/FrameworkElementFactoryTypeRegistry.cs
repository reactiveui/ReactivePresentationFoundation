// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Preserves constructors used by framework element factories in registered-only applications.</summary>
/// <remarks>Register each exact factory element type before constructing a template when
/// <see cref="RuntimeTypeRegistry.ReflectionFallbackEnabled"/> is false.</remarks>
public static class FrameworkElementFactoryTypeRegistry
{
    /// <summary>Retains registrations without preventing collectible types from unloading.</summary>
    private static readonly ConditionalWeakTable<Type, RegisteredType> Types = new();

    /// <summary>Preserves the public parameterless constructor of an exact factory element type.</summary>
    /// <param name="type">The type supplied to the factory.</param>
    public static void Register([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = Types.TryAdd(type, new(type));
    }

    /// <summary>Creates an element using the same activator semantics as the reflection path.</summary>
    /// <param name="type">The factory element type.</param>
    /// <returns>The newly constructed element.</returns>
    internal static object? Create(Type type) => RuntimeTypeRegistry.ReflectionFallbackEnabled
        ? CreateWithReflection(type)
        : Activator.CreateInstance(GetRegisteredType(type));

    /// <summary>Creates an element without registered constructor metadata.</summary>
    /// <param name="type">The factory element type.</param>
    /// <returns>The newly constructed element.</returns>
    [RequiresUnreferencedCode("The factory element's public parameterless constructor might have been trimmed.")]
    private static object? CreateWithReflection(Type type) => Activator.CreateInstance(type);

    /// <summary>Retrieves preserved metadata for an exact registered type.</summary>
    /// <param name="type">The factory element type.</param>
    /// <returns>The registered type.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    private static Type GetRegisteredType(Type type) => Types.TryGetValue(type, out var registration)
        ? registration.Type
        : throw new InvalidOperationException($"Type '{type}' needs RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(T)) before registered-only template construction.");

    /// <summary>Stores the preserved type.</summary>
    /// <param name="type">The registered element type.</param>
    private sealed class RegisteredType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type type)
    {
        /// <summary>Gets the preserved type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
        internal Type Type { get; } = type;
    }
}
