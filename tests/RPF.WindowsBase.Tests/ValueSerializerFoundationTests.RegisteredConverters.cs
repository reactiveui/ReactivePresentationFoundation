// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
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
        AppContext.SetSwitch(ReflectionSwitch, false);
        RegisteredConverterProvider? provider = null;
        try
        {
            TypeDescriptor.RegisterType<RegisteredConverterValue>();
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
            AppContext.SetSwitch(ReflectionSwitch, hadSwitch ? original : RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>A declared converter makes type-level converter discovery eligible.</summary>
    [TypeConverter(typeof(BothConverter))]
    public sealed class RegisteredConverterValue
    {
        /// <summary>Gets or sets the value carried by this fixture.</summary>
        public int Units { get; set; }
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
