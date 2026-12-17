// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks that every registry fallback also needs the general reflection switch, which is the one feature guard of the framework.</summary>
[NotInParallel]
public sealed class ReflectionFallbackGeneralSwitchTests
{
    /// <summary>The switch that turns every reflection fallback off.</summary>
    private const string GeneralSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The number of rounds read before measuring.</summary>
    private const int WarmupRounds = 4;

    /// <summary>The number of measured rounds.</summary>
    private const int MeasuredRounds = 1000;

    /// <summary>A registry fallback is on only while both its own switch and the general switch are on.</summary>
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
    public async Task RegistryFallbackNeedsItsOwnSwitchAndTheGeneralSwitch(string name)
    {
        var hadOwn = AppContext.TryGetSwitch(name, out var previousOwn);
        var hadGeneral = AppContext.TryGetSwitch(GeneralSwitch, out var previousGeneral);
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(name, true);
            ReflectionFallbackCacheIsolation.SetSwitch(GeneralSwitch, true);
            await Assert.That(Read(name)).IsTrue();

            ReflectionFallbackCacheIsolation.SetSwitch(GeneralSwitch, false);
            await Assert.That(Read(name)).IsFalse();

            ReflectionFallbackCacheIsolation.SetSwitch(GeneralSwitch, true);
            ReflectionFallbackCacheIsolation.SetSwitch(name, false);
            await Assert.That(Read(name)).IsFalse();

            ReflectionFallbackCacheIsolation.SetSwitch(GeneralSwitch, false);
            await Assert.That(Read(name)).IsFalse();
        }
        finally
        {
            // The runtime cannot unset a switch; the value that the default would give is restored.
            ReflectionFallbackCacheIsolation.SetSwitch(name, hadOwn ? previousOwn : RuntimeFeature.IsDynamicCodeSupported);
            ReflectionFallbackCacheIsolation.SetSwitch(GeneralSwitch, hadGeneral ? previousGeneral : RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>The general switch decides the converter guard that the registries delegate to.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterGuardFollowsTheGeneralSwitch()
    {
        var hadGeneral = AppContext.TryGetSwitch(GeneralSwitch, out var previousGeneral);
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(GeneralSwitch, false);
            await Assert.That(XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled).IsFalse();
            ReflectionFallbackCacheIsolation.SetSwitch(GeneralSwitch, true);
            await Assert.That(XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled).IsTrue();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(GeneralSwitch, hadGeneral ? previousGeneral : RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>The general switch is read once and kept until the cache is reset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneralSwitchIsReadOnceUntilReset()
    {
        var hadGeneral = AppContext.TryGetSwitch(GeneralSwitch, out var previousGeneral);
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(GeneralSwitch, true);
            await Assert.That(XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled).IsTrue();

            // A change that bypasses the helper is not seen until the cache is reset.
            AppContext.SetSwitch(GeneralSwitch, false);
            await Assert.That(XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled).IsTrue();
            ReflectionFallbackCacheIsolation.Reset();
            await Assert.That(XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled).IsFalse();

            AppContext.SetSwitch(GeneralSwitch, true);
            await Assert.That(XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled).IsFalse();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(GeneralSwitch, hadGeneral ? previousGeneral : RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Reading the gate of every registry does not allocate.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistryGatesDoNotAllocate()
    {
        var open = 0;
        for (var warmup = 0; warmup < WarmupRounds; warmup++)
        {
            open += ReadAllGates();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var iteration = 0; iteration < MeasuredRounds; iteration++)
        {
            open += ReadAllGates();
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        await Assert.That(allocated).IsEqualTo(0L);
        await Assert.That(open).IsGreaterThanOrEqualTo(0);
    }

    /// <summary>Reads the gate of every registry once.</summary>
    /// <returns>The number of open gates.</returns>
    private static int ReadAllGates() =>
        Open(XamlSchemaMemberRegistry.ReflectionFallbackEnabled) +
        Open(XamlCollectionSchemaRegistry.ReflectionFallbackEnabled) +
        Open(XamlCollectionMethodRegistry.ReflectionFallbackEnabled) +
        Open(XamlDependencyPropertyFieldRegistry.ReflectionFallbackEnabled) +
        Open(XamlDictionaryEntryRegistry.ReflectionFallbackEnabled) +
        Open(XamlPrivateAccessTypeRegistry.ReflectionFallbackEnabled) +
        Open(XamlShouldSerializeRegistry.ReflectionFallbackEnabled) +
        Open(XamlAttributeTypeNameRegistry.ReflectionFallbackEnabled) +
        Open(XamlValueSerializerRegistry.ReflectionFallbackEnabled) +
        Open(CollectionViewTypeRegistry.ReflectionFallbackEnabled);

    /// <summary>Counts an open gate.</summary>
    /// <param name="value">The gate.</param>
    /// <returns>One when the gate is open, otherwise zero.</returns>
    private static int Open(bool value) => value ? 1 : 0;

    /// <summary>Reads the property of the registry that owns a switch.</summary>
    /// <param name="name">The switch name.</param>
    /// <returns>The value of the property.</returns>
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
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null),
    };
}
