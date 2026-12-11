// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Media.Effects;

namespace RPF;

/// <summary>Preserves constructors used when cloning custom shader effects in trimmed applications.</summary>
/// <remarks>Register each exact effect type and disable RPF.ShaderEffectReflectionFallbackEnabled for Native AOT publication.</remarks>
public static class ShaderEffectTypeRegistry
{
    /// <summary>Stores preserved constructor metadata without preventing type unloading.</summary>
    private static readonly ConditionalWeakTable<Type, RegisteredType> Types = new();

    /// <summary>Gets whether cloning can use unregistered constructor metadata; it also needs <see cref="RuntimeTypeRegistry.ReflectionFallbackEnabled"/>.</summary>
    [FeatureSwitchDefinition("RPF.ShaderEffectReflectionFallbackEnabled")]
    public static bool ReflectionFallbackEnabled =>
        AppContext.TryGetSwitch("RPF.ShaderEffectReflectionFallbackEnabled", out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;

    /// <summary>Preserves public and nonpublic parameterless constructors of an exact shader effect type.</summary>
    /// <param name="type">The concrete effect type to preserve.</param>
    public static void Register([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.NonPublicConstructors)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (!typeof(ShaderEffect).IsAssignableFrom(type) || type.IsAbstract)
        {
            throw new ArgumentException("The registered type must be a concrete shader effect.", nameof(type));
        }

        _ = Types.TryAdd(type, new(type));
    }

    /// <summary>Constructs a clone target using preserved constructor metadata.</summary>
    /// <param name="type">The exact source effect type.</param>
    /// <returns>The clone target.</returns>
    internal static ShaderEffect Create(Type type) => RuntimeTypeRegistry.ReflectionFallbackEnabled && ReflectionFallbackEnabled
        ? CreateWithReflection(type)
        : (ShaderEffect)Activator.CreateInstance(GetRegisteredType(type), nonPublic: true)!;

    /// <summary>Constructs an unregistered clone target.</summary>
    /// <param name="type">The exact source effect type.</param>
    /// <returns>The clone target.</returns>
    [RequiresUnreferencedCode("The shader effect's parameterless constructor might have been trimmed.")]
    private static ShaderEffect CreateWithReflection(Type type) => (ShaderEffect)Activator.CreateInstance(type, nonPublic: true)!;

    /// <summary>Retrieves an exact registered effect type.</summary>
    /// <param name="type">The source effect type.</param>
    /// <returns>The preserved type.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.NonPublicConstructors)]
    private static Type GetRegisteredType(Type type) => Types.TryGetValue(type, out var registration)
        ? registration.Type
        : throw new InvalidOperationException($"Type '{type}' needs RPF.ShaderEffectTypeRegistry.Register(typeof(T)) before registered-only shader effect cloning.");

    /// <summary>Retains annotated constructor metadata.</summary>
    /// <param name="type">The preserved effect type.</param>
    private sealed class RegisteredType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.NonPublicConstructors)] Type type)
    {
        /// <summary>Gets the preserved type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.NonPublicConstructors)]
        internal Type Type { get; } = type;
    }
}
