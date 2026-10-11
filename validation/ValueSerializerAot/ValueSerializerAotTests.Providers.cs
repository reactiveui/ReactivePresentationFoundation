// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Markup;
using RPF;
using RPF.ValueSerializerAot.ExternalTypes;

namespace RPF.ValueSerializerAot.Tests;

/// <summary>Exercises current-provider registration for standalone converter discovery.</summary>
public sealed partial class ValueSerializerAotTests
{
    /// <summary>A new provider is registered, failed registration can retry, and removal restores lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StandaloneConverterRegistrationTracksProviderChanges()
    {
        const int expectedRegistrations = 2;
        XamlValueSerializerRegistration<ExternalProviderValue>.RegisterConverter();
        var provider = new RetryingProvider(TypeDescriptor.GetProvider(typeof(ExternalProviderValue)));
        TypeDescriptor.AddProvider(provider, typeof(ExternalProviderValue));
        try
        {
            await Assert.That(static () => ValueSerializer.GetSerializerFor(typeof(ExternalProviderValue))).Throws<InvalidOperationException>();
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(ExternalProviderValue))).IsNotNull();
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(ExternalProviderValue))).IsNotNull();
            await Assert.That(provider.Registrations).IsEqualTo(expectedRegistrations);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(ExternalProviderValue));
        }

        await Assert.That(ValueSerializer.GetSerializerFor(typeof(ExternalProviderValue))).IsNotNull();
    }

    /// <summary>A provider can reenter serializer discovery without recursively registering itself.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StandaloneConverterRegistrationAllowsReentry()
    {
        var provider = new ReentrantProvider(TypeDescriptor.GetProvider(typeof(ExternalReentrantValue)));
        TypeDescriptor.AddProvider(provider, typeof(ExternalReentrantValue));
        try
        {
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(ExternalReentrantValue))).IsNotNull();
            await Assert.That(provider.Observed).IsNotNull();
            await Assert.That(provider.Registrations).IsEqualTo(1);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(ExternalReentrantValue));
        }
    }

    /// <summary>JIT-generated enum registration is available to a later provider.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnumConverterRegistrationTracksProviderOnDynamicRuntime()
    {
        const int expectedRegistrations = 2;
        if (!RuntimeFeature.IsDynamicCodeSupported)
        {
            await Assert.That(RuntimeFeature.IsDynamicCodeSupported).IsFalse();
            return;
        }

        var provider = new RetryingProvider(TypeDescriptor.GetProvider(typeof(ExternalChoice)));
        TypeDescriptor.AddProvider(provider, typeof(ExternalChoice));
        try
        {
            await Assert.That(static () => ValueSerializer.GetSerializerFor(typeof(ExternalChoice))).Throws<InvalidOperationException>();
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(ExternalChoice))).IsNotNull();
            await Assert.That(provider.Registrations).IsEqualTo(expectedRegistrations);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(ExternalChoice));
        }
    }

    /// <summary>Requires explicit registration and fails its first attempt.</summary>
    private sealed class RetryingProvider : TypeDescriptionProvider
    {
        /// <summary>The previous type provider.</summary>
        private readonly TypeDescriptionProvider _parent;

        /// <summary>Initializes a new instance of the <see cref="RetryingProvider"/> class.</summary>
        /// <param name="parent">The previous type provider.</param>
        internal RetryingProvider(TypeDescriptionProvider parent)
            : base(parent) => _parent = parent;

        /// <summary>Gets the number of registration attempts.</summary>
        internal int Registrations { get; private set; }

        /// <inheritdoc/>
        public override bool IsRegisteredType(Type type) => Registrations > 1;

        /// <inheritdoc/>
        public override void RegisterType<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields |
                DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicProperties |
                DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicEvents)] T>()
        {
            Registrations++;
            if (Registrations == 1)
            {
                throw new InvalidOperationException("provider registration failed");
            }

            _parent.RegisterType<T>();
        }
    }

    /// <summary>Reenters serializer discovery during its first registration callback.</summary>
    /// <param name="parent">The previous provider.</param>
    private sealed class ReentrantProvider(TypeDescriptionProvider parent) : TypeDescriptionProvider(parent)
    {
        /// <summary>Whether its registration callback has completed.</summary>
        private bool _registered;

        /// <summary>Gets the registration count.</summary>
        internal int Registrations { get; private set; }

        /// <summary>Gets the serializer observed during registration.</summary>
        internal ValueSerializer? Observed { get; private set; }

        /// <inheritdoc/>
        public override bool IsRegisteredType(Type type) => _registered;

        /// <inheritdoc/>
        public override void RegisterType<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields |
                DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicProperties |
                DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicEvents)] T>()
        {
            Registrations++;
            Observed = ValueSerializer.GetSerializerFor(typeof(ExternalReentrantValue));
            _registered = true;
        }

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object? instance) => new ReentrantDescriptor();
    }

    /// <summary>Provides a registered converter for the reentrant provider.</summary>
    private sealed class ReentrantDescriptor : CustomTypeDescriptor
    {
        /// <inheritdoc/>
        public override TypeConverter GetConverterFromRegisteredType() => new ExternalConverter();
    }
}
