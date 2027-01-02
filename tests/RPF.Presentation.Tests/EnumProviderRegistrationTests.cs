// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks registered enum converter provider lifecycle behavior.</summary>
[NotInParallel]
public sealed class EnumProviderRegistrationTests
{
    /// <summary>A provider added after registration receives the enum registration before conversion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LaterForwardingProviderIsRegisteredBeforeEnumConversion()
    {
        const string reflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var hadSwitch = AppContext.TryGetSwitch(reflectionSwitch, out var previous);
        ReflectionFallbackCacheIsolation.SetSwitch(reflectionSwitch, false);
        RegistrationProvider? provider = null;
        try
        {
            RuntimeTypeRegistration<Key>.RegisterConverter();
            provider = new(TypeDescriptor.GetProvider(typeof(Key)));
            TypeDescriptor.AddProvider(provider, typeof(Key));
            var serializer = new KeyValueSerializer();
            await Assert.That(serializer.ConvertFromString("Esc", null!)).IsEqualTo(Key.Escape);
            await Assert.That(provider.Registrations).IsEqualTo(1);
            await Assert.That(serializer.ConvertToString(Key.Escape, null!)).IsEqualTo("Esc");
            await Assert.That(provider.Registrations).IsEqualTo(1);
        }
        finally
        {
            if (provider is not null)
            {
                TypeDescriptor.RemoveProvider(provider, typeof(Key));
            }

            TypeDescriptor.Refresh(typeof(Key));
            ReflectionFallbackCacheIsolation.SetSwitch(reflectionSwitch, hadSwitch ? previous : RuntimeFeature.IsDynamicCodeSupported);
        }

        await Assert.That(new KeyValueSerializer().ConvertToString(Key.Escape, null!)).IsEqualTo("Esc");
    }

    /// <summary>Forwards registration while requiring the callback before registered converter lookup.</summary>
    private sealed class RegistrationProvider : TypeDescriptionProvider
    {
        /// <summary>The provider receiving forwarded registrations.</summary>
        private readonly TypeDescriptionProvider _parent;

        /// <summary>Initializes a new instance of the <see cref="RegistrationProvider"/> class.</summary>
        /// <param name="parent">The previously active provider.</param>
        internal RegistrationProvider(TypeDescriptionProvider parent)
            : base(parent) => _parent = parent;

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
                ? throw new InvalidOperationException("Provider was not registered.")
                : base.GetTypeDescriptorFromRegisteredType(objectType, instance)!;
    }
}
