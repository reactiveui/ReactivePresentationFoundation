// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Preserves collection method metadata for registered-only XAML object reading.</summary>
/// <remarks>Register each declared collection type that requires an Add-method lookup when reflection fallback is disabled.</remarks>
public static class XamlCollectionMethodRegistry
{
    /// <summary>Retains registration metadata without preventing collectible types from unloading.</summary>
    private static readonly ConditionalWeakTable<Type, Registration> Types = new();

    /// <summary>Gets whether unregistered method reflection is enabled.</summary>
    [FeatureSwitchDefinition("RPF.XamlCollectionMethodReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL4000",
        Justification = "WPF-compatible reflection remains enabled by default except under Native AOT, where it is disabled by default. Trimmed applications must set " +
            "RPF.XamlCollectionMethodReflectionFallbackEnabled to false at publish time to remove the unrestricted fallback.")]
    public static bool ReflectionFallbackEnabled =>
        AppContext.TryGetSwitch("RPF.XamlCollectionMethodReflectionFallbackEnabled", out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;

    /// <summary>Preserves public method metadata on the exact declared collection type.</summary>
    /// <param name="type">The CLR type exposed by the XAML schema.</param>
    public static void Register([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = Types.TryAdd(type, new(type));
    }

    /// <summary>Checks the collection's public instance methods using the existing lookup rules.</summary>
    /// <param name="type">The declared collection type.</param>
    /// <param name="arity">The number of parameters in an Add method.</param>
    /// <returns>Whether a matching method exists.</returns>
    internal static bool HasAddMethod(Type type, int arity) => ReflectionFallbackEnabled
        ? HasAddMethodWithReflection(type, arity)
        : FindAddMethod(GetRegisteredType(type), arity);

    /// <summary>Finds the type with preserved public method metadata.</summary>
    /// <param name="type">The exact declared collection type.</param>
    /// <returns>The registered type.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)]
    private static Type GetRegisteredType(Type type) => Types.TryGetValue(type, out var registration)
        ? registration.Type
        : throw new InvalidOperationException($"Type '{type}' needs RPF.XamlCollectionMethodRegistry.Register(typeof(T)) before registered-only XAML collection lookup.");

    /// <summary>Uses unrestricted reflection to preserve ordinary WPF behavior.</summary>
    /// <param name="type">The declared collection type.</param>
    /// <param name="arity">The number of parameters in an Add method.</param>
    /// <returns>Whether a matching method exists.</returns>
    [RequiresUnreferencedCode("Collection Add-method discovery requires preserved public methods.")]
    private static bool HasAddMethodWithReflection(Type type, int arity) => FindAddMethod(type, arity);

    /// <summary>Finds an Add method without changing reflection ordering or filtering.</summary>
    /// <param name="type">The type whose public methods are preserved.</param>
    /// <param name="arity">The number of parameters in an Add method.</param>
    /// <returns>Whether a matching method exists.</returns>
    private static bool FindAddMethod([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] Type type, int arity)
    {
        foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public))
        {
            if (method.Name == "Add" && method.GetParameters().Length == arity)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Stores the annotated type with weak-key lifetime.</summary>
    /// <param name="type">The registered collection type.</param>
    private sealed class Registration([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] Type type)
    {
        /// <summary>Gets the preserved type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)]
        internal Type Type { get; } = type;
    }
}
