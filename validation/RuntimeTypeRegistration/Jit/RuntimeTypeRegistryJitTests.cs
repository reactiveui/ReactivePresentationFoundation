// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;

namespace RPF.RuntimeRegistration.Jit.Tests;

/// <summary>Checks that an ordinary untrimmed application keeps dynamic TypeDescriptor and CLR discovery.</summary>
[NotInParallel]
public sealed class RuntimeTypeRegistryJitTests
{
    /// <summary>Records actual constructor execution without observing the owner's static members.</summary>
    private static readonly ConcurrentDictionary<Type, bool> Initialized = new();

    /// <summary>Characterizes .NET registration after ordinary metadata was already inspected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComponentModelDoesNotUpgradePreviouslyInspectedType()
    {
        TypeDescriptor.RegisterType<FreshMetadata>();
        await Assert.That(TypeDescriptor.GetProvider(typeof(FreshMetadata)).IsRegisteredType(typeof(FreshMetadata))).IsTrue();

        _ = TypeDescriptor.GetProperties(typeof(PreviouslyInspectedMetadata));
        TypeDescriptor.RegisterType<PreviouslyInspectedMetadata>();
        await Assert.That(TypeDescriptor.GetProvider(typeof(PreviouslyInspectedMetadata)).IsRegisteredType(typeof(PreviouslyInspectedMetadata))).IsFalse();
        await Assert.That(static () => TypeDescriptor.GetPropertiesFromRegisteredType(typeof(PreviouslyInspectedMetadata)))
            .ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Generated owner method metadata remains available when reflection is disabled after startup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedOwnerMethodsSurviveLateSwitch()
    {
        const string SwitchName = "RPF.ReflectionFallbackEnabled";
        var hadSwitch = AppContext.TryGetSwitch(SwitchName, out var previous);
        AppContext.SetSwitch(SwitchName, false);
        try
        {
            var methods = RuntimeTypeRegistry.GetDeclaredPublicStaticMethods(typeof(LateSwitchOwner));
            await Assert.That(Array.Exists(methods, static method => method.Name == nameof(LateSwitchOwner.GetValue))).IsTrue();
        }
        finally
        {
            AppContext.SetSwitch(SwitchName, hadSwitch ? previous : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>A provider added after startup remains authoritative for an unregistered application type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicallyAddedConverterRemainsAvailableWithoutRegistration()
    {
        await Assert.That(RuntimeTypeRegistry.ReflectionFallbackEnabled).IsTrue();
        await Assert.That(RuntimeTypeRegistry.GetConverter(typeof(DynamicValue))).IsTypeOf<TypeConverter>();
        var provider = TypeDescriptor.AddAttributes(typeof(DynamicValue), new TypeConverterAttribute(typeof(DynamicValueConverter)));
        try
        {
            await Assert.That(RuntimeTypeRegistry.GetConverter(typeof(DynamicValue))).IsTypeOf<DynamicValueConverter>();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(DynamicValue));
        }
    }

    /// <summary>Unregistered private owners still use normal CLR initialization during an ordinary JIT lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnregisteredPrivateOwnerRetainsReflectionInitialization()
    {
        await Assert.That(Initialized.ContainsKey(typeof(LateOwner))).IsFalse();
        RuntimeTypeRegistry.EnsureInitialized(typeof(LateOwner));
        await Assert.That(Initialized.ContainsKey(typeof(LateOwner))).IsTrue();
    }

    /// <summary>Supplies a private value type with no generated or explicit registration.</summary>
    /// <param name="Value">The example value.</param>
    private readonly record struct DynamicValue(int Value);

    /// <summary>A type registered before component metadata is inspected.</summary>
    public sealed class FreshMetadata
    {
        /// <summary>Gets or sets an ordinary property.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>A type inspected before component metadata registration.</summary>
    public sealed class PreviouslyInspectedMetadata
    {
        /// <summary>Gets or sets an ordinary property.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>Supplies the public converter dynamically installed by the test.</summary>
    public sealed class DynamicValueConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);
    }

    /// <summary>Supplies an owner whose constructor can only be discovered through ordinary reflection.</summary>
    private static class LateOwner
    {
        /// <summary>Records actual CLR initialization.</summary>
        static LateOwner() => _ = Initialized.TryAdd(typeof(LateOwner), true);
    }
}
