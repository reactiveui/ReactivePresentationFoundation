// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace RPF.RuntimeRegistration.Tests;

/// <summary>Checks registered converter discovery across TypeDescriptor provider changes.</summary>
[NotInParallel]
public sealed class ProviderLifecycleTests
{
    /// <summary>A provider installed before registration remains visible and its removal restores the underlying provider.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProviderInstalledBeforeRegistrationRemainsVisible()
    {
        var converter = new TypeConverter();
        var provider = new ProbeProvider(converter);
        TypeDescriptor.AddProvider(provider, typeof(EarlyProviderValue));
        try
        {
            RuntimeTypeRegistration<EarlyProviderValue>.RegisterConverter();
            await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverter(typeof(EarlyProviderValue)), converter)).IsTrue();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(EarlyProviderValue));
        }

        await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverter(typeof(EarlyProviderValue)), converter)).IsFalse();
        await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverterForInstance(new EarlyProviderValue()), converter)).IsFalse();
    }

    /// <summary>An instance provider affects only its instance and removal restores type-level discovery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InstanceProviderOverridesOnlyItsInstance()
    {
        RuntimeTypeRegistration<InstanceProviderValue>.RegisterConverter();
        var first = new InstanceProviderValue();
        var second = new InstanceProviderValue();
        var converter = new TypeConverter();
        var provider = new ProbeProvider(converter);
        TypeDescriptor.AddProvider(provider, first);
        try
        {
            await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverterForInstance(first), converter)).IsTrue();
            await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverterForInstance(second), converter)).IsFalse();
            await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverter(typeof(InstanceProviderValue)), converter)).IsFalse();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, first);
        }

        await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverterForInstance(first), converter)).IsFalse();
    }

    /// <summary>Instance lookup restores registration when removal reveals an unregistered type provider.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InstanceLookupRestoresUnderlyingTypeRegistration()
    {
        var value = new EarlyInstanceValue();
        var converter = new TypeConverter();
        var provider = new ProbeProvider(converter);
        TypeDescriptor.AddProvider(provider, typeof(EarlyInstanceValue));
        try
        {
            RuntimeTypeRegistration<EarlyInstanceValue>.RegisterConverter();
            await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverterForInstance(value), converter)).IsTrue();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(EarlyInstanceValue));
        }

        await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverterForInstance(value), converter)).IsFalse();
    }

    /// <summary>Isolates type registration from other tests.</summary>
    private sealed class EarlyProviderValue
    {
        /// <summary>Gets or sets a property retained by the default descriptor.</summary>
        public int Value { get; set; }
    }

    /// <summary>Isolates instance lookup following removal of an earlier type provider.</summary>
    private sealed class EarlyInstanceValue
    {
        /// <summary>Gets or sets a property retained by the default descriptor.</summary>
        public int Value { get; set; }
    }

    /// <summary>Isolates instance-provider behavior from other tests.</summary>
    private sealed class InstanceProviderValue
    {
        /// <summary>Gets or sets a property retained by the default descriptor.</summary>
        public int Value { get; set; }
    }

    /// <summary>Returns a supplied converter through registered and ordinary descriptor APIs.</summary>
    /// <param name="converter">The supplied converter.</param>
    private sealed class ProbeProvider(TypeConverter converter) : TypeDescriptionProvider
    {
        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptor(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.AllConstructors | DynamicallyAccessedMemberTypes.AllEvents |
                DynamicallyAccessedMemberTypes.AllFields | DynamicallyAccessedMemberTypes.AllMethods | DynamicallyAccessedMemberTypes.AllNestedTypes |
                DynamicallyAccessedMemberTypes.AllProperties | DynamicallyAccessedMemberTypes.Interfaces)] Type objectType,
            object? instance) => GetTypeDescriptorFromRegisteredType(objectType, instance);

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object? instance) => new ProbeDescriptor(converter);

        /// <inheritdoc/>
        public override bool IsRegisteredType(Type type) => true;
    }

    /// <summary>Exposes a converter through both descriptor APIs.</summary>
    /// <param name="converter">The supplied converter.</param>
    private sealed class ProbeDescriptor(TypeConverter converter) : CustomTypeDescriptor
    {
        /// <inheritdoc/>
        [RequiresUnreferencedCode("Matches the TypeDescriptor virtual method contract.")]
        public override TypeConverter GetConverter() => converter;

        /// <inheritdoc/>
        public override TypeConverter GetConverterFromRegisteredType() => converter;
    }
}
