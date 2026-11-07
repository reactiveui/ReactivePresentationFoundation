// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if RPF_STRICT_TYPE_DESCRIPTOR
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using RPF;

namespace DescriptorLazyRegistered;

/// <summary>Checks strict registration after the component model has already been initialized.</summary>
[NotInParallel]
public sealed class StrictRegistrationTests
{
    /// <summary>A derived registration initializes the dependency-object provider and exposes its properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedRegistrationAfterComponentModelInitialization()
    {
        TypeDescriptor.RegisterType<object>();
        TypeDescriptor.RegisterType<StrictOwner>();
        RuntimeTypeRegistry.RegisterInitializer(typeof(StrictOwner));
        RuntimeTypeRegistry.RegisterInitializer(typeof(DependencyObject));
        RuntimeTypeRegistry.RegisterInitializer(typeof(System.Windows.Threading.DispatcherObject));
        _ = StrictOwner.ValueProperty;

        var provider = TypeDescriptor.GetProvider(typeof(StrictOwner));
        var properties = TypeDescriptor.GetPropertiesFromRegisteredType(typeof(StrictOwner));
        var descriptor = properties[nameof(StrictOwner.Value)];

        await Assert.That(provider.IsRegisteredType(typeof(DependencyObject))).IsTrue();
        await Assert.That(provider.IsRegisteredType(typeof(StrictOwner))).IsTrue();
        await Assert.That(descriptor).IsNotNull();
        await Assert.That(DependencyPropertyDescriptor.FromProperty(descriptor!)?.DependencyProperty)
            .IsEqualTo(StrictOwner.ValueProperty);
    }

#if RPF_STRICT_PROVIDER_PROBE
    /// <summary>Bootstrap registration is forwarded through an application-provided parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BootstrapUsesExistingProvider()
    {
        TypeDescriptor.RegisterType<object>();
        var provider = new TrackingProvider(TypeDescriptor.GetProvider(typeof(object)));
        TypeDescriptor.AddProvider(provider, typeof(object));
        try
        {
            TypeDescriptor.RegisterType<StrictOwner>();
            await Assert.That(provider.RegisteredDependencyObject).IsTrue();
            await Assert.That(provider.RegisteredOwner).IsTrue();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(object));
        }
    }
#endif

    /// <summary>A registered owner for a dependency property.</summary>
    public sealed class StrictOwner : DependencyObject
    {
        /// <summary>The dependency-property identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(StrictOwner));

        /// <summary>Gets or sets the property value.</summary>
        public int Value
        {
            get => (int)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }
    }

#if RPF_STRICT_PROVIDER_PROBE
    /// <summary>Tracks registrations without bypassing the underlying provider.</summary>
    private sealed class TrackingProvider : TypeDescriptionProvider
    {
        /// <summary>The member contract required by registration.</summary>
        private const DynamicallyAccessedMemberTypes Members = DynamicallyAccessedMemberTypes.PublicConstructors |
            DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.Interfaces |
            DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicMethods |
            DynamicallyAccessedMemberTypes.PublicEvents;

        /// <summary>The existing provider.</summary>
        private readonly TypeDescriptionProvider _parent;

        /// <summary>Initializes a new instance of the <see cref="TrackingProvider"/> class.</summary>
        /// <param name="parent">The existing provider.</param>
        internal TrackingProvider(TypeDescriptionProvider parent)
            : base(parent) => _parent = parent;

        /// <summary>Gets whether the base was registered.</summary>
        internal bool RegisteredDependencyObject { get; private set; }

        /// <summary>Gets whether the owner was registered.</summary>
        internal bool RegisteredOwner { get; private set; }

        /// <inheritdoc/>
        public override void RegisterType<[DynamicallyAccessedMembers(Members)] T>()
        {
            RegisteredDependencyObject |= typeof(T) == typeof(DependencyObject);
            RegisteredOwner |= typeof(T) == typeof(StrictOwner);
            _parent.RegisterType<T>();
        }
    }
#endif
}
#endif
