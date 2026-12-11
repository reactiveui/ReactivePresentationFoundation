// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Preserves method metadata for registered-only XAML serialization queries.</summary>
/// <remarks>Register each member's exact declaring type when RPF.XamlShouldSerializeReflectionFallbackEnabled is false.</remarks>
public static class XamlShouldSerializeRegistry
{
    /// <summary>Retains registered types without preventing collectible assemblies from unloading.</summary>
    private static readonly ConditionalWeakTable<Type, Registration> Types = new();

    /// <summary>Gets whether unrestricted reflection remains enabled.</summary>
    [FeatureSwitchDefinition("RPF.XamlShouldSerializeReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL4000",
        Justification = "WPF-compatible reflection remains enabled by default except under Native AOT, where it is disabled by default. Trimmed applications must set " +
            "RPF.XamlShouldSerializeReflectionFallbackEnabled to false at publish time to remove the unrestricted fallback.")]
    public static bool ReflectionFallbackEnabled =>
        AppContext.TryGetSwitch("RPF.XamlShouldSerializeReflectionFallbackEnabled", out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;

    /// <summary>Preserves the public and nonpublic methods used by XAML serialization.</summary>
    /// <param name="type">The exact declaring type of the XAML member.</param>
    public static void Register([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = Types.TryAdd(type, new(type));
    }

    /// <summary>Finds the method using the caller's original binding rules.</summary>
    /// <param name="type">The declaring type.</param>
    /// <param name="name">The method name.</param>
    /// <param name="flags">The original binding flags.</param>
    /// <param name="arguments">The parameter types.</param>
    /// <returns>The matching method, or null.</returns>
    internal static MethodInfo? GetMethod(Type type, string name, BindingFlags flags, Type[] arguments)
    {
        if (type is null)
        {
            // Preserve the instance-call failure when a custom member has no declaring type.
            _ = type!.Name;
        }

        return ReflectionFallbackEnabled ? GetMethodWithReflection(type, name, flags, arguments) : GetRegisteredType(type).GetMethod(name, flags, null, arguments, null);
    }

    /// <summary>Gets the registered type and its preserved method metadata.</summary>
    /// <param name="type">The exact declaring type.</param>
    /// <returns>The registered type.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods)]
    private static Type GetRegisteredType(Type type) => Types.TryGetValue(type, out var registration)
        ? registration.Type
        : throw new InvalidOperationException($"Type '{type}' needs RPF.XamlShouldSerializeRegistry.Register(typeof(T)) before registered-only XAML serialization lookup.");

    /// <summary>Performs the ordinary unrestricted lookup.</summary>
    /// <param name="type">The declaring type.</param>
    /// <param name="name">The method name.</param>
    /// <param name="flags">The original binding flags.</param>
    /// <param name="arguments">The parameter types.</param>
    /// <returns>The matching method, or null.</returns>
    [RequiresUnreferencedCode("ShouldSerialize discovery requires preserved public and nonpublic methods.")]
    private static MethodInfo? GetMethodWithReflection(Type type, string name, BindingFlags flags, Type[] arguments) =>
        type.GetMethod(name, flags, null, arguments, null);

    /// <summary>Stores an annotated type with weak-key lifetime.</summary>
    /// <param name="type">The registered declaring type.</param>
    private sealed class Registration([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods)] Type type)
    {
        /// <summary>Gets the preserved type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods)]
        internal Type Type { get; } = type;
    }
}
