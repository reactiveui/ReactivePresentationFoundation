// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Type-level attribute discovery for XAML writing.</summary>
internal static class XamlWriterAttributeRegistry
{
    /// <summary>Gets whether the XAML writer asks for TypeDescriptor attribute discovery when reflection is available.</summary>
    /// <remarks>Discovery also needs <see cref="RuntimeTypeRegistry.ReflectionFallbackEnabled"/>, which the build assets turn off for trimmed and Native AOT publishes.</remarks>
    [FeatureSwitchDefinition("RPF.XamlWriterAttributeReflectionFallbackEnabled")]
    internal static bool ReflectionFallbackEnabled =>
        AppContext.TryGetSwitch("RPF.XamlWriterAttributeReflectionFallbackEnabled", out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;

    /// <summary>Gets current type-level attributes using the configured discovery path.</summary>
    /// <param name="type">The type whose attributes are requested, or null.</param>
    /// <returns>The current type-level attributes.</returns>
    internal static AttributeCollection GetAttributesForType(Type? type)
    {
        if (RuntimeTypeRegistry.ReflectionFallbackEnabled && ReflectionFallbackEnabled)
        {
            return GetAttributesWithReflection(type);
        }

        if (type is null)
        {
            return new(null!);
        }

        _ = RuntimeTypeRegistry.EnsureRegisteredConverterProvider(type);
        return TypeDescriptor.GetProvider(type).GetTypeDescriptorFromRegisteredType(type)!.GetAttributes();
    }

    /// <summary>Gets type-level attributes using the ordinary TypeDescriptor path.</summary>
    /// <param name="type">The type whose attributes are requested, or null.</param>
    /// <returns>The current type-level attributes.</returns>
    [RequiresUnreferencedCode("TypeDescriptor attribute discovery requires the type's preserved members and interfaces.")]
    private static AttributeCollection GetAttributesWithReflection(Type? type) => TypeDescriptor.GetAttributes(type!);
}
