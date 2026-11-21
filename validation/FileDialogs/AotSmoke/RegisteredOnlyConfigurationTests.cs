// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.FileDialogs.AotSmoke;

/// <summary>Checks the optional combined Native AOT registration configuration.</summary>
public sealed class RegisteredOnlyConfigurationTests
{
    /// <summary>Checks the selected smoke configuration's runtime switches.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredOnlySwitchesAreConfigured()
    {
#if RPF_REGISTERED_ONLY_SMOKE
        string[] disabled =
        [
            "RPF.ReflectionFallbackEnabled",
            "RPF.CollectionViewReflectionFallbackEnabled",
            "RPF.XamlArrayDynamicCodeFallbackEnabled",
            "RPF.XamlAttributeTypeNameReflectionFallbackEnabled",
            "RPF.XamlWriterAttributeReflectionFallbackEnabled",
            "RPF.XamlCollectionMethodReflectionFallbackEnabled",
            "RPF.XamlCollectionSchemaReflectionFallbackEnabled",
            "RPF.XamlDependencyPropertyFieldReflectionFallbackEnabled",
            "RPF.XamlDictionaryEntryReflectionFallbackEnabled",
            "RPF.XamlPrivateAccessReflectionFallbackEnabled",
            "RPF.XamlSchemaMemberReflectionFallbackEnabled",
            "RPF.XamlSchemaDynamicCodeFallbackEnabled",
            "RPF.XamlSchemaReflectionFallbackEnabled",
            "RPF.XamlShouldSerializeReflectionFallbackEnabled",
            "RPF.XamlValueConverterReflectionFallbackEnabled",
            "RPF.ValueSerializerReflectionFallbackEnabled",
        ];
        foreach (var name in disabled)
        {
            await Assert.That(AppContext.TryGetSwitch(name, out var enabled) && !enabled).IsTrue();
        }

        await Assert.That(AppContext.TryGetSwitch("System.ComponentModel.TypeDescriptor.RequireRegisteredTypes", out var strict) && strict).IsTrue();
#else
        await Assert.That(AppContext.TryGetSwitch("RPF.XamlSchemaMemberReflectionFallbackEnabled", out _)).IsFalse();
        await Assert.That(AppContext.TryGetSwitch("RPF.XamlPrivateAccessReflectionFallbackEnabled", out _)).IsFalse();
        await Assert.That(AppContext.TryGetSwitch("RPF.XamlAttributeTypeNameReflectionFallbackEnabled", out _)).IsFalse();
#endif
    }
}
