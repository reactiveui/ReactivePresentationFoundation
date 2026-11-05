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
    /// <summary>Gets whether ordinary reflection discovery is available.</summary>
    [FeatureSwitchDefinition("RPF.ReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
#if RPF_REGISTERED_TYPES_ONLY
    private static bool ReflectionFallbackEnabled => false;
#else
    private static bool ReflectionFallbackEnabled =>
        AppContext.TryGetSwitch("RPF.ReflectionFallbackEnabled", out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
#endif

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

        return schema is null ? TypeDescriptor.GetConverterFromRegisteredType(type) : schema.GetRegisteredConverter();
    }
}
