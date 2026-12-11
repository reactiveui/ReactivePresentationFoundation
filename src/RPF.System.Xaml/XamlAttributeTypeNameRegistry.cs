// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Registers exact type-name lookups used by XAML metadata attributes.</summary>
/// <remarks>When RPF.XamlAttributeTypeNameReflectionFallbackEnabled is false, register each requested name and
/// lookup context before use. A null result records an intentionally unresolved name. Registrations retain their
/// context assemblies and result types for the lifetime of the process.</remarks>
public static class XamlAttributeTypeNameRegistry
{
    /// <summary>Protects registrations and lookups.</summary>
    private static readonly Lock Gate = new();

    /// <summary>Registered results keyed by exact name and fallback assembly.</summary>
    private static readonly Dictionary<(string Name, Assembly? Context), Type?> Types = [];

    /// <summary>Gets whether unregistered attribute names may use runtime reflection.</summary>
    [FeatureSwitchDefinition("RPF.XamlAttributeTypeNameReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL4000",
        Justification = "WPF-compatible type-name reflection remains enabled by default except under Native AOT, where it is disabled by default. Trimmed applications must disable " +
            "RPF.XamlAttributeTypeNameReflectionFallbackEnabled at publish time and register the required lookups.")]
    public static bool ReflectionFallbackEnabled =>
        AppContext.TryGetSwitch("RPF.XamlAttributeTypeNameReflectionFallbackEnabled", out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;

    /// <summary>Registers the result of one exact attribute-name lookup.</summary>
    /// <param name="name">The exact name supplied by the metadata attribute.</param>
    /// <param name="context">The type's fallback assembly, or null for a lookup without one.</param>
    /// <param name="result">The resolved type, or null when the name is intentionally unresolved.</param>
    public static void Register(string name, Assembly? context, Type? result)
    {
        ArgumentNullException.ThrowIfNull(name);
        lock (Gate)
        {
            var key = (name, context);
            if (Types.TryGetValue(key, out var existing))
            {
                if (existing == result)
                {
                    return;
                }

                throw new InvalidOperationException($"The XAML attribute type name '{name}' is already registered for this context.");
            }

            Types.Add(key, result);
        }
    }

    /// <summary>Resolves an attribute name without an assembly fallback.</summary>
    /// <param name="name">The exact metadata name.</param>
    /// <returns>The resolved type, or null when the name is unresolved.</returns>
    internal static Type? Resolve(string name) => ReflectionFallbackEnabled
        ? ResolveWithReflection(name)
        : ResolveRegistered(name, null);

    /// <summary>Uses an explicitly registered lookup result.</summary>
    /// <param name="name">The exact metadata name.</param>
    /// <param name="context">The fallback assembly, if applicable.</param>
    /// <returns>The registered result.</returns>
    internal static Type? ResolveRegistered(string name, Assembly? context)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (name.Length == 0)
        {
            return null;
        }

        lock (Gate)
        {
            if (Types.TryGetValue((name, context), out var result))
            {
                return result;
            }
        }

        throw new InvalidOperationException($"Register XAML attribute type name '{name}' for its lookup context before registered-only lookup.");
    }

    /// <summary>Uses WPF-compatible runtime type-name lookup.</summary>
    /// <param name="name">The exact metadata name.</param>
    /// <returns>The resolved type, or null when the name is unresolved.</returns>
    [RequiresUnreferencedCode("Attribute type-name lookup requires the named type to be preserved.")]
    private static Type? ResolveWithReflection(string name) => Type.GetType(name, false);
}
