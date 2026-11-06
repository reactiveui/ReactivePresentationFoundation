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

    /// <summary>Weak framework hooks for restoring registrations after provider changes.</summary>
    private static WeakReference<Action<Type>>[] _providerRegistrationHooks = [];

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

        foreach (var hook in Volatile.Read(ref _providerRegistrationHooks))
        {
            if (hook.TryGetTarget(out var ensure))
            {
                ensure(type);
            }
        }

        return TypeDescriptor.GetConverterFromRegisteredType(type);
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
}
