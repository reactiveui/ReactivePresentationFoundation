// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Controls;

namespace RPF;

/// <summary>Preserves the constructors that a header row presenter uses to create the floating header of a dragged column header in registered-only applications.</summary>
/// <remarks>WPF creates the floating header with <see cref="Activator"/> from the type of the dragged header. Without reflection, register each derived
/// header type before a column that holds one is reordered; an unregistered type then gets a <see cref="GridViewColumnHeader"/> floating header
/// that takes the default style key of the dragged header.</remarks>
public static class GridViewColumnHeaderTypeRegistry
{
    /// <summary>Retains registrations without preventing collectible types from unloading.</summary>
    private static readonly ConditionalWeakTable<Type, RegisteredType> Types = new();

    /// <summary>Preserves the public parameterless constructor of an exact column header type.</summary>
    /// <param name="type">The type of a column header that can be dragged.</param>
    public static void Register([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (!typeof(GridViewColumnHeader).IsAssignableFrom(type))
        {
            throw new ArgumentException($"Type '{type}' is not a {nameof(GridViewColumnHeader)}.", nameof(type));
        }

        _ = Types.TryAdd(type, new(type));
    }

    /// <summary>Creates a header of the exact type with the semantics of the activator of WPF.</summary>
    /// <param name="type">The type of the dragged header.</param>
    /// <returns>The new header, or null when the type is not registered and reflection is off.</returns>
    /// <exception cref="ArgumentException">The type has no public parameterless constructor.</exception>
    internal static GridViewColumnHeader? Create(Type type)
    {
        if (type == typeof(GridViewColumnHeader))
        {
            return new();
        }

        if (RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            return CreateWithReflection(type);
        }

        return Types.TryGetValue(type, out var registration) ? CreateRegistered(registration.Type) : null;
    }

    /// <summary>Creates a header from preserved constructor metadata.</summary>
    /// <param name="type">The registered type.</param>
    /// <returns>The new header.</returns>
    private static GridViewColumnHeader? CreateRegistered([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type type)
    {
        try
        {
            return Activator.CreateInstance(type) as GridViewColumnHeader;
        }
        catch (MissingMethodException exception)
        {
            throw MissingConstructor(type, exception);
        }
    }

    /// <summary>Creates a header through the reflection-enabled path.</summary>
    /// <param name="type">The type of the dragged header.</param>
    /// <returns>The new header.</returns>
    [RequiresUnreferencedCode("The column header's public parameterless constructor might have been trimmed.")]
    private static GridViewColumnHeader? CreateWithReflection(Type type)
    {
        try
        {
            return Activator.CreateInstance(type) as GridViewColumnHeader;
        }
        catch (MissingMethodException exception)
        {
            throw MissingConstructor(type, exception);
        }
    }

    /// <summary>Builds the exception that WPF throws when the header type cannot be constructed.</summary>
    /// <param name="type">The type of the dragged header.</param>
    /// <param name="inner">The construction failure.</param>
    /// <returns>The exception.</returns>
    private static ArgumentException MissingConstructor(Type type, MissingMethodException inner) =>
        new($"'{type}' does not have a parameterless constructor. GridViewHeaderRowPresenter needs the constructor to create a floating header during column reorder operation.", inner);

    /// <summary>Stores the preserved constructor metadata.</summary>
    /// <param name="type">The registered type.</param>
    private sealed class RegisteredType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type type)
    {
        /// <summary>Gets the exact registered type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
        internal Type Type { get; } = type;
    }
}
