// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace System.Xaml;

/// <summary>Resolves converters without caching application provider results.</summary>
internal static class XamlRegisteredConverter
{
    /// <summary>Serializes hook updates without holding a lock during provider callbacks.</summary>
    private static readonly Lock ProviderRegistrationLock = new();

    /// <summary>Retains standalone callbacks without independently rooting their type keys.</summary>
    private static readonly ConditionalWeakTable<Type, ConverterRegistration> Registrations = new();

    /// <summary>Weak framework hooks for restoring registrations after provider changes.</summary>
    private static WeakReference<Action<Type>>[] _providerRegistrationHooks = [];

    /// <summary>Weak framework hooks that report whether they own a type registration.</summary>
    private static WeakReference<Func<Type, bool>>[] _ownedProviderRegistrationHooks = [];

    /// <summary>Tracks types currently being registered on this thread across all registration owners.</summary>
    [ThreadStatic]
    private static HashSet<Type>? _registeringTypes;

    /// <summary>Gets whether ordinary reflection discovery is available.</summary>
    [FeatureSwitchDefinition("RPF.ReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
#if RPF_REGISTERED_TYPES_ONLY
    private static bool ReflectionFallbackEnabled => false;
#else
    private static bool ReflectionFallbackEnabled =>
        AppContext.TryGetSwitch("RPF.ReflectionFallbackEnabled", out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
#endif

    /// <summary>Gets a property descriptor's converter using the supported discovery path.</summary>
    /// <param name="descriptor">The descriptor providing property-level metadata.</param>
    /// <returns>The descriptor's current converter.</returns>
    internal static TypeConverter GetConverter(PropertyDescriptor descriptor) =>
        ReflectionFallbackEnabled ? descriptor.Converter : descriptor.ConverterFromRegisteredType;

    /// <summary>Gets a current converter using the schema's registration when required.</summary>
    /// <param name="type">The conversion target.</param>
    /// <param name="schema">The optional registered schema type.</param>
    /// <returns>The current converter.</returns>
    internal static TypeConverter GetConverter(Type type, IXamlRegisteredConverter? schema)
    {
        if (ReflectionFallbackEnabled)
        {
            return TypeDescriptor.GetConverter(type);
        }

        if (schema is not null)
        {
            return schema.GetRegisteredConverter();
        }

        EnsureProviderRegistered(type, includeHooks: true);
        return TypeDescriptor.GetConverterFromRegisteredType(type);
    }

    /// <summary>Registers a standalone converter type and its provider lifecycle callback.</summary>
    /// <typeparam name="T">The exact type whose converter may be requested.</typeparam>
    internal static void RegisterConverter<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields |
            DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicProperties |
            DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicEvents)] T>()
    {
        _ = Registrations.GetValue(typeof(T), static type => new(type, static provider => provider.RegisterType<T>()));
        EnsureProviderRegistered(typeof(T), includeHooks: false);
    }

    /// <summary>Runs the framework's initial typed registration under the shared reentry guard.</summary>
    /// <typeparam name="T">The exact type whose current provider is being registered.</typeparam>
    internal static void RegisterFrameworkConverter<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields |
            DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicProperties |
            DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicEvents)] T>()
    {
        var type = typeof(T);
        var registering = _registeringTypes ??= [];
        if (!registering.Add(type))
        {
            return;
        }

        try
        {
            TypeDescriptor.RegisterType<T>();
        }
        finally
        {
            _ = registering.Remove(type);
        }
    }

    /// <summary>Installs a weak framework hook that reports ownership of each registration.</summary>
    /// <param name="ensure">The framework's provider registration callback.</param>
    internal static void SetOwnedProviderRegistrationHook(Func<Type, bool> ensure)
    {
        lock (ProviderRegistrationLock)
        {
            var hooks = new List<WeakReference<Func<Type, bool>>>(_ownedProviderRegistrationHooks.Length + 1);
            foreach (var hook in _ownedProviderRegistrationHooks)
            {
                if (hook.TryGetTarget(out var target))
                {
                    if (ReferenceEquals(target, ensure))
                    {
                        return;
                    }

                    hooks.Add(new(target));
                }
            }

            hooks.Add(new(ensure));
            Volatile.Write(ref _ownedProviderRegistrationHooks, [.. hooks]);
        }
    }

    /// <summary>Installs a framework's registered-provider lifecycle hook without retaining its load context.</summary>
    /// <param name="ensure">The non-reflective provider registration check.</param>
    internal static void SetProviderRegistrationHook(Action<Type> ensure)
    {
        lock (ProviderRegistrationLock)
        {
            var hooks = new List<WeakReference<Action<Type>>>(_providerRegistrationHooks.Length + 1);
            foreach (var hook in _providerRegistrationHooks)
            {
                if (hook.TryGetTarget(out var target))
                {
                    if (ReferenceEquals(target, ensure))
                    {
                        return;
                    }

                    hooks.Add(hook);
                }
            }

            hooks.Add(new(ensure));
            Volatile.Write(ref _providerRegistrationHooks, [.. hooks]);
        }
    }

    /// <summary>Coordinates framework and standalone registration for the same exact type.</summary>
    /// <param name="type">The type whose current provider may need registration.</param>
    /// <param name="includeHooks">Whether to invoke general framework lookup hooks.</param>
    private static void EnsureProviderRegistered(Type type, bool includeHooks)
    {
        var registering = _registeringTypes ??= [];
        if (!registering.Add(type))
        {
            return;
        }

        try
        {
            EnsureProviderRegisteredCore(type, includeHooks);
        }
        finally
        {
            _ = registering.Remove(type);
        }
    }

    /// <summary>Invokes the current registration owner and optional general hooks.</summary>
    /// <param name="type">The type whose provider may need registration.</param>
    /// <param name="includeHooks">Whether to invoke general framework lookup hooks.</param>
    private static void EnsureProviderRegisteredCore(Type type, bool includeHooks)
    {
        var owned = false;
        foreach (var hook in Volatile.Read(ref _ownedProviderRegistrationHooks))
        {
            if (hook.TryGetTarget(out var ensure))
            {
                owned |= ensure(type);
            }
        }

        if (includeHooks)
        {
            foreach (var hook in Volatile.Read(ref _providerRegistrationHooks))
            {
                if (hook.TryGetTarget(out var ensure))
                {
                    ensure(type);
                }
            }
        }

        if (owned || !Registrations.TryGetValue(type, out var registration))
        {
            return;
        }

        registration.EnsureProviderRegistered();
    }

    /// <summary>Retains a typed provider callback for one exact type.</summary>
    /// <param name="type">The registered type.</param>
    /// <param name="register">The typed provider callback.</param>
    private sealed class ConverterRegistration(Type type, Action<TypeDescriptionProvider> register)
    {
        /// <summary>Registers the current provider without holding a registry lock during callbacks.</summary>
        internal void EnsureProviderRegistered()
        {
            var provider = TypeDescriptor.GetProvider(type);
            if (provider.IsRegisteredType(type))
            {
                return;
            }

            register(provider);
        }
    }
}
