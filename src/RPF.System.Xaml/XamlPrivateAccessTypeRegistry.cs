// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Registers exact types used by XAML private-access grants.</summary>
/// <remarks>When RPF.XamlPrivateAccessReflectionFallbackEnabled is false, register each private-access type before the writer needs elevated access.
/// The caller must keep collectible types alive for as long as their registrations are needed.</remarks>
public static class XamlPrivateAccessTypeRegistry
{
    /// <summary>Retains type names while allowing collectible assemblies to unload.</summary>
    private static readonly ConditionalWeakTable<Assembly, TypeNames> Assemblies = new();

    /// <summary>Gets whether private-access types may be resolved through assembly reflection.</summary>
    [FeatureSwitchDefinition("RPF.XamlPrivateAccessReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL4000",
        Justification = "WPF-compatible private-access reflection remains enabled by default except under Native AOT, where it is disabled by default. Trimmed applications must disable " +
            "RPF.XamlPrivateAccessReflectionFallbackEnabled at publish time and register the required types.")]
    public static bool ReflectionFallbackEnabled =>
        AppContext.TryGetSwitch("RPF.XamlPrivateAccessReflectionFallbackEnabled", out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;

    /// <summary>Registers a type in its declaring assembly.</summary>
    /// <param name="type">The exact type named in a private-access grant.</param>
    public static void Register(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        var name = type.FullName ?? throw new ArgumentException("A private-access type must have a full name.", nameof(type));
        var names = Assemblies.GetValue(type.Assembly, static _ => new());
        lock (names.Gate)
        {
            if (names.Types.TryGetValue(name, out var existing))
            {
                if (existing.TryGetType(out var previous) && previous == type)
                {
                    return;
                }

                throw new InvalidOperationException($"The private-access name '{name}' in '{type.Assembly}' is already registered or retired.");
            }

            names.Types[name] = new(type);
        }
    }

    /// <summary>Resolves a private-access type in the exact configured assembly.</summary>
    /// <param name="assembly">The configured access assembly.</param>
    /// <param name="name">The exact CLR type name.</param>
    /// <returns>The resolved type.</returns>
    internal static Type Resolve(Assembly assembly, string name) => ReflectionFallbackEnabled
        ? ResolveWithReflection(assembly, name)
        : ResolveRegistered(assembly, name);

    /// <summary>Uses the normal WPF-compatible assembly lookup.</summary>
    /// <param name="assembly">The configured access assembly.</param>
    /// <param name="name">The exact CLR type name.</param>
    /// <returns>The resolved type.</returns>
    [RequiresUnreferencedCode("Private-access type lookup requires the named type to be preserved.")]
    private static Type ResolveWithReflection(Assembly assembly, string name) => assembly.GetType(name, throwOnError: true)!;

    /// <summary>Uses a type explicitly registered in its own assembly.</summary>
    /// <param name="assembly">The configured access assembly.</param>
    /// <param name="name">The exact CLR type name.</param>
    /// <returns>The registered type.</returns>
    private static Type ResolveRegistered(Assembly assembly, string name)
    {
        if (Assemblies.TryGetValue(assembly, out var names))
        {
            lock (names.Gate)
            {
                if (names.Types.TryGetValue(name, out var registration) && registration.TryGetType(out var type))
                {
                    return type;
                }
            }
        }

        throw new InvalidOperationException($"Register private-access type '{name}' in '{assembly}' with RPF.XamlPrivateAccessTypeRegistry.Register before registered-only lookup.");
    }

    /// <summary>Holds type names for one assembly.</summary>
    private sealed class TypeNames
    {
        /// <summary>Gets the lock protecting the registered names.</summary>
        internal Lock Gate { get; } = new();

        /// <summary>Gets the exact CLR names and their types.</summary>
        internal Dictionary<string, Registration> Types { get; } = [];
    }

    /// <summary>Retains noncollectible types and references collectible types weakly.</summary>
    private sealed class Registration
    {
        /// <summary>The permanently available type, when it is not collectible.</summary>
        private readonly Type? _type;

        /// <summary>The collectible type, if any.</summary>
        private readonly WeakReference<Type>? _collectible;

        /// <summary>Initializes a new instance of the <see cref="Registration"/> class.</summary>
        /// <param name="type">The exact registered type.</param>
        internal Registration(Type type)
        {
            if (type.IsCollectible)
            {
                _collectible = new(type);
            }
            else
            {
                _type = type;
            }
        }

        /// <summary>Finds the type if its collectible lifetime has not ended.</summary>
        /// <param name="type">The registered type, if alive.</param>
        /// <returns>Whether the type remains available.</returns>
        internal bool TryGetType([NotNullWhen(true)] out Type? type)
        {
            type = _type;
            return type is not null || (_collectible?.TryGetTarget(out type) == true);
        }
    }
}
