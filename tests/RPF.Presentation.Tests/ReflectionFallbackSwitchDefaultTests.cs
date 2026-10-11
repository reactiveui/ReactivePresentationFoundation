// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks that an opt-in reflection fallback follows the support for dynamic code until a switch decides it.</summary>
[NotInParallel]
public sealed class ReflectionFallbackSwitchDefaultTests
{
    /// <summary>Without a switch the fallback is on exactly when dynamic code is supported; an explicit switch decides in both directions.</summary>
    /// <param name="name">The switch name of the registry.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("RPF.XamlSchemaMemberReflectionFallbackEnabled")]
    [Arguments("RPF.XamlCollectionSchemaReflectionFallbackEnabled")]
    [Arguments("RPF.XamlCollectionMethodReflectionFallbackEnabled")]
    [Arguments("RPF.XamlDependencyPropertyFieldReflectionFallbackEnabled")]
    [Arguments("RPF.XamlDictionaryEntryReflectionFallbackEnabled")]
    [Arguments("RPF.XamlPrivateAccessReflectionFallbackEnabled")]
    [Arguments("RPF.XamlShouldSerializeReflectionFallbackEnabled")]
    [Arguments("RPF.XamlAttributeTypeNameReflectionFallbackEnabled")]
    [Arguments("RPF.ValueSerializerReflectionFallbackEnabled")]
    [Arguments("RPF.CollectionViewReflectionFallbackEnabled")]
    [Arguments("RPF.ShaderEffectReflectionFallbackEnabled")]
    public async Task UnsetSwitchFollowsDynamicCodeSupportAndAnExplicitSwitchDecides(string name)
    {
        var hadSwitch = AppContext.TryGetSwitch(name, out var previous);
        try
        {
            if (!hadSwitch)
            {
                await Assert.That(Read(name)).IsEqualTo(RuntimeFeature.IsDynamicCodeSupported);
            }

            ReflectionFallbackCacheIsolation.SetSwitch(name, false);
            await Assert.That(Read(name)).IsFalse();
            ReflectionFallbackCacheIsolation.SetSwitch(name, true);
            await Assert.That(Read(name)).IsTrue();
        }
        finally
        {
            // The runtime cannot unset a switch; the value that the default would give is restored.
            ReflectionFallbackCacheIsolation.SetSwitch(name, hadSwitch ? previous : RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Reads the guard property of the registry that owns a switch.</summary>
    /// <param name="name">The switch name.</param>
    /// <returns>The value of the guard property.</returns>
    private static bool Read(string name) => name switch
    {
        "RPF.XamlSchemaMemberReflectionFallbackEnabled" => XamlSchemaMemberRegistry.ReflectionFallbackEnabled,
        "RPF.XamlCollectionSchemaReflectionFallbackEnabled" => XamlCollectionSchemaRegistry.ReflectionFallbackEnabled,
        "RPF.XamlCollectionMethodReflectionFallbackEnabled" => XamlCollectionMethodRegistry.ReflectionFallbackEnabled,
        "RPF.XamlDependencyPropertyFieldReflectionFallbackEnabled" => XamlDependencyPropertyFieldRegistry.ReflectionFallbackEnabled,
        "RPF.XamlDictionaryEntryReflectionFallbackEnabled" => XamlDictionaryEntryRegistry.ReflectionFallbackEnabled,
        "RPF.XamlPrivateAccessReflectionFallbackEnabled" => XamlPrivateAccessTypeRegistry.ReflectionFallbackEnabled,
        "RPF.XamlShouldSerializeReflectionFallbackEnabled" => XamlShouldSerializeRegistry.ReflectionFallbackEnabled,
        "RPF.XamlAttributeTypeNameReflectionFallbackEnabled" => XamlAttributeTypeNameRegistry.ReflectionFallbackEnabled,
        "RPF.ValueSerializerReflectionFallbackEnabled" => XamlValueSerializerRegistry.ReflectionFallbackEnabled,
        "RPF.CollectionViewReflectionFallbackEnabled" => CollectionViewTypeRegistry.ReflectionFallbackEnabled,
        "RPF.ShaderEffectReflectionFallbackEnabled" => ShaderEffectTypeRegistry.ReflectionFallbackEnabled,
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null),
    };
}
