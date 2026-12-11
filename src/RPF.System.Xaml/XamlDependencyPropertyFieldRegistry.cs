// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Preserves dependency-property field metadata for registered-only XAML writer lookup.</summary>
/// <remarks>Register the exact runtime owner or attachable property declaring type before lookup.</remarks>
public static class XamlDependencyPropertyFieldRegistry
{
    /// <summary>Retains registrations without independently rooting collectible types.</summary>
    private static readonly ConditionalWeakTable<Type, Registration> Types = new();

    /// <summary>Gets whether unrestricted dependency-property field reflection is enabled.</summary>
    [FeatureSwitchDefinition("RPF.XamlDependencyPropertyFieldReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL4000",
        Justification = "WPF-compatible reflection remains enabled by default except under Native AOT, where it is disabled by default. Trimmed applications must set " +
            "RPF.XamlDependencyPropertyFieldReflectionFallbackEnabled to false at publish time to remove the unrestricted fallback.")]
    public static bool ReflectionFallbackEnabled =>
        AppContext.TryGetSwitch("RPF.XamlDependencyPropertyFieldReflectionFallbackEnabled", out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;

    /// <summary>Preserves public fields on an exact dependency-property owner type.</summary>
    /// <param name="type">The runtime owner or attachable declaring type.</param>
    public static void Register([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = Types.TryAdd(type, new(type));
    }

    /// <summary>Finds a public static field using the writer's original binding flags.</summary>
    /// <param name="type">The exact owner type.</param>
    /// <param name="name">The field name.</param>
    /// <returns>The matching field, or null.</returns>
    internal static FieldInfo? GetField(Type type, string name) => ReflectionFallbackEnabled
        ? GetFieldWithReflection(type, name)
        : FindField(GetRegisteredType(type), name);

    /// <summary>Gets a registered owner with preserved field metadata.</summary>
    /// <param name="type">The exact owner type.</param>
    /// <returns>The registered type.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)]
    private static Type GetRegisteredType(Type type) => Types.TryGetValue(type, out var registration)
        ? registration.Type
        : throw new InvalidOperationException($"Type '{type}' needs RPF.XamlDependencyPropertyFieldRegistry.Register(typeof(T)) before registered-only dependency-property field lookup.");

    /// <summary>Uses unrestricted field lookup.</summary>
    /// <param name="type">The owner type.</param>
    /// <param name="name">The field name.</param>
    /// <returns>The matching field, or null.</returns>
    [RequiresUnreferencedCode("Dependency-property lookup requires preserved public fields.")]
    private static FieldInfo? GetFieldWithReflection(Type type, string name) => FindField(type, name);

    /// <summary>Uses the same overload and flags as the ordinary writer.</summary>
    /// <param name="type">The owner with preserved fields.</param>
    /// <param name="name">The field name.</param>
    /// <returns>The matching field, or null.</returns>
    private static FieldInfo? FindField([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] Type type, string name) =>
        type.GetField(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);

    /// <summary>Stores the annotated type with weak-key lifetime.</summary>
    /// <param name="type">The registered owner type.</param>
    private sealed class Registration([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] Type type)
    {
        /// <summary>Gets the preserved owner type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)]
        internal Type Type { get; } = type;
    }
}
