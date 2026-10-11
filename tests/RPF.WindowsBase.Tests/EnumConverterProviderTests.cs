// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks enum converter registration against application-supplied providers.</summary>
[NotInParallel]
public sealed class EnumConverterProviderTests
{
    /// <summary>An enum reserved for the instance-provider case.</summary>
    private enum InstanceChoice
    {
        /// <summary>A sample value.</summary>
        First,
    }

    /// <summary>An enum reserved for the existing-provider case.</summary>
    private enum TypeChoice
    {
        /// <summary>A sample value.</summary>
        First,
    }

    /// <summary>A provider installed before registration remains in the converter lookup chain.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExistingTypeProviderReceivesRegistration()
    {
        const string reflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var hadSwitch = AppContext.TryGetSwitch(reflectionSwitch, out var previous);
        ReflectionFallbackCacheIsolation.SetSwitch(reflectionSwitch, false);
        var provider = new ConverterProvider(TypeDescriptor.GetProvider(typeof(TypeChoice)));
        TypeDescriptor.AddProvider(provider, typeof(TypeChoice));
        try
        {
            RuntimeTypeRegistration<TypeChoice>.RegisterConverter();
            await Assert.That(provider.Registrations).IsEqualTo(1);
            await Assert.That(RuntimeTypeRegistry.GetConverter(typeof(TypeChoice))).IsSameReferenceAs(provider.Converter);
            await Assert.That(provider.Registrations).IsEqualTo(1);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(TypeChoice));
            TypeDescriptor.Refresh(typeof(TypeChoice));
            ReflectionFallbackCacheIsolation.SetSwitch(reflectionSwitch, hadSwitch ? previous : RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>An instance provider added after registration is registered and used for that instance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LaterInstanceProviderReceivesRegistration()
    {
        const string reflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var hadSwitch = AppContext.TryGetSwitch(reflectionSwitch, out var previous);
        ReflectionFallbackCacheIsolation.SetSwitch(reflectionSwitch, false);
        object value = InstanceChoice.First;
        ConverterProvider? provider = null;
        try
        {
            RuntimeTypeRegistration<InstanceChoice>.RegisterConverter();
            provider = new(TypeDescriptor.GetProvider(value));
            TypeDescriptor.AddProvider(provider, value);
            await Assert.That(RuntimeTypeRegistry.GetConverterForInstance(value)).IsSameReferenceAs(provider.Converter);
            await Assert.That(provider.Registrations).IsEqualTo(1);
            await Assert.That(RuntimeTypeRegistry.GetConverterForInstance(value)).IsSameReferenceAs(provider.Converter);
            await Assert.That(provider.Registrations).IsEqualTo(1);
        }
        finally
        {
            if (provider is not null)
            {
                TypeDescriptor.RemoveProvider(provider, value);
            }

            TypeDescriptor.Refresh(typeof(InstanceChoice));
            ReflectionFallbackCacheIsolation.SetSwitch(reflectionSwitch, hadSwitch ? previous : RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>A provider which must receive registration before exposing its converter.</summary>
    private sealed class ConverterProvider : TypeDescriptionProvider
    {
        /// <summary>The previously installed provider.</summary>
        private readonly TypeDescriptionProvider _parent;

        /// <summary>Initializes a new instance of the <see cref="ConverterProvider"/> class.</summary>
        /// <param name="parent">The previous provider.</param>
        internal ConverterProvider(TypeDescriptionProvider parent)
            : base(parent) => _parent = parent;

        /// <summary>Gets the converter exposed by this provider.</summary>
        internal TypeConverter Converter { get; } = new();

        /// <summary>Gets the number of typed registration callbacks.</summary>
        internal int Registrations { get; private set; }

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
            Registrations == 0
                ? throw new InvalidOperationException("The provider was not registered.")
                : new ConverterDescriptor(base.GetTypeDescriptorFromRegisteredType(objectType, instance)!, Converter);
    }

    /// <summary>Overrides the converter while retaining the wrapped descriptor's other metadata.</summary>
    /// <param name="parent">The wrapped descriptor.</param>
    /// <param name="converter">The application-supplied converter.</param>
    private sealed class ConverterDescriptor(ICustomTypeDescriptor parent, TypeConverter converter) : CustomTypeDescriptor(parent)
    {
        /// <inheritdoc/>
        public override TypeConverter GetConverterFromRegisteredType() => converter;
    }
}
