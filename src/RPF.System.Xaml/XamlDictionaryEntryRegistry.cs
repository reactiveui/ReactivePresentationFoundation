// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Preserves fallback property metadata for XAML dictionary entries.</summary>
/// <remarks>When RPF.XamlDictionaryEntryReflectionFallbackEnabled is false, register each entry type
/// whose Key or Value member is not supplied by the XAML schema.</remarks>
public static class XamlDictionaryEntryRegistry
{
    /// <summary>Retains registered metadata without preventing collectible types from unloading.</summary>
    private static readonly ConditionalWeakTable<Type, Registration> Types = new();

    /// <summary>Gets whether unregistered property reflection is enabled.</summary>
    [FeatureSwitchDefinition("RPF.XamlDictionaryEntryReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL4000",
        Justification = "WPF-compatible reflection remains enabled by default except under Native AOT, where it is disabled by default. Trimmed applications must set " +
            "RPF.XamlDictionaryEntryReflectionFallbackEnabled to false at publish time to remove the unrestricted fallback.")]
    public static bool ReflectionFallbackEnabled =>
        AppContext.TryGetSwitch("RPF.XamlDictionaryEntryReflectionFallbackEnabled", out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;

    /// <summary>Preserves an entry type's public properties for registered-only lookup.</summary>
    /// <param name="type">The exact underlying type supplied by the XAML schema.</param>
    public static void Register([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = Types.TryAdd(type, new(type));
    }

    /// <summary>Finds a fallback property without changing the ordinary reflection lookup.</summary>
    /// <param name="type">The schema's underlying type.</param>
    /// <param name="name">The requested property name.</param>
    /// <returns>The public property, or null if absent.</returns>
    internal static PropertyInfo? GetProperty(Type type, string name)
    {
        if (type is null)
        {
            // Preserve the existing instance-call failure for a schema with no underlying type.
            _ = type!.Name;
        }

        return ReflectionFallbackEnabled ? GetPropertyWithReflection(type, name) : GetRegisteredType(type).GetProperty(name);
    }

    /// <summary>Finds the exact type with preserved public-property metadata.</summary>
    /// <param name="type">The schema's underlying type.</param>
    /// <returns>The registered type.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)]
    private static Type GetRegisteredType(Type type) => Types.TryGetValue(type, out var registration)
        ? registration.Type
        : throw new InvalidOperationException($"Type '{type}' needs RPF.XamlDictionaryEntryRegistry.Register(typeof(T)) before registered-only XAML dictionary-entry lookup.");

    /// <summary>Performs the WPF-compatible unrestricted lookup.</summary>
    /// <param name="type">The schema's underlying type.</param>
    /// <param name="name">The property name.</param>
    /// <returns>The public property, or null if absent.</returns>
    [RequiresUnreferencedCode("Dictionary-entry fallback lookup requires preserved public properties.")]
    private static PropertyInfo? GetPropertyWithReflection(Type type, string name) => type.GetProperty(name);

    /// <summary>Stores an annotated type.</summary>
    /// <param name="type">The registered type.</param>
    private sealed class Registration([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type)
    {
        /// <summary>Gets the preserved type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)]
        internal Type Type { get; } = type;
    }
}
