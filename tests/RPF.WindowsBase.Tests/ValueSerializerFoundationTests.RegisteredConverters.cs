// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Tests converter discovery with reflection fallback disabled.</summary>
public sealed partial class ValueSerializerFoundationTests
{
    /// <summary>The runtime switch controlling unregistered reflection.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>Registered discovery observes the current provider and propagates its failures.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task RegisteredConverterDiscoveryUsesCurrentProvider()
    {
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        RegisteredConverterProvider? provider = null;
        try
        {
            TypeDescriptor.RegisterType<RegisteredConverterValue>();
            RPF.XamlValueSerializerRegistry.RegisterValueType(typeof(RegisteredConverterValue));
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(RegisteredConverterValue))).IsNotNull();
            provider = new(TypeDescriptor.GetProvider(typeof(RegisteredConverterValue)));
            TypeDescriptor.AddProvider(provider, typeof(RegisteredConverterValue));
            var serializer = ValueSerializer.GetSerializerFor(typeof(RegisteredConverterValue));
            await Assert.That(serializer).IsNotNull();
            await Assert.That(provider.Calls).IsEqualTo(1);
            provider.Converter = new FromOnlyConverter();
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(RegisteredConverterValue))).IsNull();
            var error = new InvalidOperationException("registered converter");
            provider.Error = error;
            await Assert.That(ReferenceEquals(Capture(static () => ValueSerializer.GetSerializerFor(typeof(RegisteredConverterValue))), error)).IsTrue();
            provider.Error = null;
            provider.Converter = new BothConverter();
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(RegisteredConverterValue))).IsNotNull();
        }
        finally
        {
            if (provider is not null)
            {
                TypeDescriptor.RemoveProvider(provider, typeof(RegisteredConverterValue));
            }

            TypeDescriptor.Refresh(typeof(RegisteredConverterValue));
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, hadSwitch ? original : RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>A later provider is registered before its converter is requested.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task ReplacementProviderReceivesConverterRegistration()
    {
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        RegistrationRequiredProvider? provider = null;
        try
        {
            RuntimeTypeRegistration<ProviderRegistrationValue>.RegisterConverter();
            RPF.XamlValueSerializerRegistry.RegisterValueType(typeof(ProviderRegistrationValue));
            provider = new(TypeDescriptor.GetProvider(typeof(ProviderRegistrationValue)));
            TypeDescriptor.AddProvider(provider, typeof(ProviderRegistrationValue));
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(ProviderRegistrationValue))).IsNotNull();
            await Assert.That(provider.Registrations).IsEqualTo(1);
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(ProviderRegistrationValue))).IsNotNull();
            await Assert.That(provider.Registrations).IsEqualTo(1);
        }
        finally
        {
            if (provider is not null)
            {
                TypeDescriptor.RemoveProvider(provider, typeof(ProviderRegistrationValue));
            }

            TypeDescriptor.Refresh(typeof(ProviderRegistrationValue));
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, hadSwitch ? original : RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Has declared converter metadata for a later provider.</summary>
    [TypeConverter(typeof(BothConverter))]
    public sealed class ProviderRegistrationValue
    {
        /// <summary>Gets or sets the fixture value.</summary>
        public int Units { get; set; }
    }

    /// <summary>A declared converter makes type-level converter discovery eligible.</summary>
    [TypeConverter(typeof(BothConverter))]
    public sealed class RegisteredConverterValue
    {
        /// <summary>Gets or sets the value carried by this fixture.</summary>
        public int Units { get; set; }
    }

    /// <summary>Requires its own registration before serving a registered converter.</summary>
    private sealed class RegistrationRequiredProvider : TypeDescriptionProvider
    {
        /// <summary>The previous provider.</summary>
        private readonly TypeDescriptionProvider _parent;

        /// <summary>Initializes a new instance of the <see cref="RegistrationRequiredProvider"/> class.</summary>
        /// <param name="parent">The previous provider.</param>
        public RegistrationRequiredProvider(TypeDescriptionProvider parent)
            : base(parent) => _parent = parent;

        /// <summary>Gets the number of registration callbacks.</summary>
        public int Registrations { get; private set; }

        /// <inheritdoc/>
        public override bool IsRegisteredType(Type type) => Registrations != 0;

        /// <inheritdoc/>
        public override void RegisterType<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields |
                DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicProperties |
                DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicEvents)] T>()
        {
            Registrations++;
            _parent.RegisterType<T>();
        }

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object? instance) =>
            new RegistrationRequiredDescriptor(base.GetTypeDescriptorFromRegisteredType(objectType, instance)!, this);

        /// <summary>Rejects converter access until the owning provider is registered.</summary>
        /// <param name="descriptor">The preceding descriptor.</param>
        /// <param name="owner">The provider to check.</param>
        private sealed class RegistrationRequiredDescriptor(ICustomTypeDescriptor descriptor, RegistrationRequiredProvider owner) : CustomTypeDescriptor(descriptor)
        {
            /// <inheritdoc/>
            public override TypeConverter GetConverterFromRegisteredType() =>
                owner.Registrations == 0 ? throw new InvalidOperationException("Provider was not registered.") : new BothConverter();
        }
    }

    /// <summary>Projects a changing converter from the registered descriptor.</summary>
    /// <param name="parent">The previous provider.</param>
    private sealed class RegisteredConverterProvider(TypeDescriptionProvider parent) : TypeDescriptionProvider(parent)
    {
        /// <summary>Gets or sets the converter returned by the provider.</summary>
        public TypeConverter Converter { get; set; } = new BothConverter();

        /// <summary>Gets or sets an optional converter lookup error.</summary>
        public Exception? Error { get; set; }

        /// <summary>Gets the number of registered converter requests.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object? instance) =>
            new RegisteredConverterDescriptor(base.GetTypeDescriptorFromRegisteredType(objectType, instance)!, this);

        /// <summary>Forwards metadata while overriding registered converter discovery.</summary>
        /// <param name="descriptor">The underlying descriptor.</param>
        /// <param name="owner">The controlling provider.</param>
        private sealed class RegisteredConverterDescriptor(ICustomTypeDescriptor descriptor, RegisteredConverterProvider owner) : CustomTypeDescriptor(descriptor)
        {
            /// <inheritdoc/>
            public override TypeConverter GetConverterFromRegisteredType()
            {
                owner.Calls++;
                if (owner.Error is { } error)
                {
                    throw error;
                }

                return owner.Converter;
            }
        }
    }
}
