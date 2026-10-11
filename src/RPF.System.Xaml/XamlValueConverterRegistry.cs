// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Preserves converter constructors for registered-only XAML converter activation.</summary>
/// <remarks>When the RPF.XamlValueConverterReflectionFallbackEnabled switch is false, register each exact converter
/// type before its XAML converter descriptor creates an instance.</remarks>
public static class XamlValueConverterRegistry
{
    /// <summary>Retains annotated converter types without preventing their unloading.</summary>
    private static readonly ConditionalWeakTable<Type, ConverterType> ConverterTypes = new();

    /// <summary>Gets whether unrestricted converter construction is enabled.</summary>
    /// <remarks>It is also off while RPF.ReflectionFallbackEnabled is off, which the build assets set for trimming and Native AOT publication.</remarks>
    [FeatureSwitchDefinition("RPF.XamlValueConverterReflectionFallbackEnabled")]
    public static bool ReflectionFallbackEnabled =>
        XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled &&
        (!AppContext.TryGetSwitch("RPF.XamlValueConverterReflectionFallbackEnabled", out var enabled) || enabled);

    /// <summary>Preserves the public constructors of an exact converter type.</summary>
    /// <param name="type">The converter implementation type.</param>
    public static void Register([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = ConverterTypes.TryAdd(type, new(type));
    }

    /// <summary>Creates a converter using its registered constructor metadata.</summary>
    /// <param name="type">The requested converter type.</param>
    /// <returns>The newly constructed instance.</returns>
    internal static object? CreateInstance(Type type) =>
        System.Xaml.XamlFrameworkConverters.TryCreate(type, out var instance) ? instance : Activator.CreateInstance(GetRegisteredType(type), null);

    /// <summary>Gets a converter type with its public constructors preserved.</summary>
    /// <param name="type">The requested converter type.</param>
    /// <returns>The registered type.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    internal static Type GetRegisteredType(Type type) => ConverterTypes.TryGetValue(type, out var entry)
        ? entry.Type
        : throw new InvalidOperationException($"Type '{type}' needs RPF.XamlValueConverterRegistry.Register(typeof(T)) before registered-only XAML converter activation.");

    /// <summary>Stores a converter type with its constructor metadata.</summary>
    /// <param name="type">The preserved type.</param>
    private sealed class ConverterType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type type)
    {
        /// <summary>Gets the preserved converter type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        internal Type Type { get; } = type;
    }
}
