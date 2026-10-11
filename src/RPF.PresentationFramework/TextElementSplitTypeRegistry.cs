// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Documents;

namespace RPF;

/// <summary>Preserves constructors used to split text elements in registered-only applications.</summary>
/// <remarks>The RPF generator registers discoverable custom <see cref="Run"/> and <see cref="Span"/> types;
/// register other exact runtime types before editing can split them. Registration does not construct the type.</remarks>
public static class TextElementSplitTypeRegistry
{
    /// <summary>Retains exact type registrations without preventing collectible types from unloading.</summary>
    private static readonly ConditionalWeakTable<Type, RegisteredType> Types = new();

    /// <summary>Registers built-in split types without running their constructors.</summary>
    static TextElementSplitTypeRegistry()
    {
        Register(typeof(Run));
        Register(typeof(Span));
        Register(typeof(Bold));
        Register(typeof(Italic));
        Register(typeof(Underline));
        Register(typeof(Hyperlink));
    }

    /// <summary>Preserves the public parameterless constructor of an exact text element type.</summary>
    /// <param name="type">The runtime type that may need to be split.</param>
    public static void Register([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = Types.TryAdd(type, new(type));
    }

    /// <summary>Constructs the exact runtime type using WPF's activator semantics.</summary>
    /// <param name="type">The type of the element being split.</param>
    /// <returns>The newly constructed element.</returns>
    internal static object? Create(Type type) => RuntimeTypeRegistry.ReflectionFallbackEnabled
        ? CreateWithReflection(type)
        : Activator.CreateInstance(GetRegisteredType(type));

    /// <summary>Checks registered-only constructor availability without constructing or modifying an element.</summary>
    /// <param name="type">The exact type that an edit will split.</param>
    internal static void VerifyCanSplit(Type type)
    {
        if (RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            return;
        }

        _ = GetRegisteredType(type);
    }

    /// <summary>Constructs a text element through the reflection-enabled path.</summary>
    /// <param name="type">The runtime type being split.</param>
    /// <returns>The new instance.</returns>
    [RequiresUnreferencedCode("The text element's public parameterless constructor might have been trimmed.")]
    private static object? CreateWithReflection(Type type) => Activator.CreateInstance(type);

    /// <summary>Gets constructor metadata for the exact registered runtime type.</summary>
    /// <param name="type">The runtime type being split.</param>
    /// <returns>The registered type.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    private static Type GetRegisteredType(Type type) => Types.TryGetValue(type, out var registration)
        ? registration.Type
        : throw new RuntimeTypeRegistrationException($"Type '{type}' needs RPF.TextElementSplitTypeRegistry.Register(typeof(T)) before registered-only text splitting.");

    /// <summary>Stores the preserved constructor metadata.</summary>
    /// <param name="type">The registered type.</param>
    private sealed class RegisteredType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type type)
    {
        /// <summary>Gets the exact registered type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
        internal Type Type { get; } = type;
    }
}
