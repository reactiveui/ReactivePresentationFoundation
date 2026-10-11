// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks registered component metadata through application provider chains.</summary>
public sealed partial class DependencyPropertyDescriptorTests
{
    /// <summary>Type and instance providers retain their projections and the underlying dependency identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredProvidersPreserveTypeAndInstanceMetadata()
    {
        _ = ForwardedOwner.ValueProperty;
        var owner = new ForwardedOwner();
        var typeProvider = new RegisteredProjectionProvider(TypeDescriptor.GetProvider(typeof(ForwardedOwner)));
        TypeDescriptor.AddProvider(typeProvider, typeof(ForwardedOwner));
        try
        {
            TypeDescriptor.RegisterType<ForwardedOwner>();
            await Assert.That(typeProvider.Registrations).IsEqualTo(1);
            var property = TypeDescriptor.GetPropertiesFromRegisteredType(owner)[nameof(ForwardedOwner.Value)]!;
            await Assert.That(property.GetValue(owner)).IsEqualTo(ProjectedDefault);
            await Assert.That(DependencyPropertyDescriptor.FromProperty(property)!.DependencyProperty).IsSameReferenceAs(ForwardedOwner.ValueProperty);

            var instanceProvider = new RegisteredProjectionProvider(TypeDescriptor.GetProvider(owner));
            TypeDescriptor.AddProvider(instanceProvider, owner);
            try
            {
                property = TypeDescriptor.GetPropertiesFromRegisteredType(owner)[nameof(ForwardedOwner.Value)]!;
                await Assert.That(property.GetValue(owner)).IsEqualTo(ProjectedDefault + ProjectionOffset);
                await Assert.That(DependencyPropertyDescriptor.FromProperty(property)!.DependencyProperty).IsSameReferenceAs(ForwardedOwner.ValueProperty);
            }
            finally
            {
                TypeDescriptor.RemoveProvider(instanceProvider, owner);
            }

            property = TypeDescriptor.GetPropertiesFromRegisteredType(owner)[nameof(ForwardedOwner.Value)]!;
            await Assert.That(property.GetValue(owner)).IsEqualTo(ProjectedDefault);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(typeProvider, typeof(ForwardedOwner));
        }

        var restored = TypeDescriptor.GetPropertiesFromRegisteredType(owner)[nameof(ForwardedOwner.Value)]!;
        await Assert.That(restored.GetValue(owner)).IsEqualTo(Default);
        await Assert.That(DependencyPropertyDescriptor.FromProperty(restored)!.DependencyProperty).IsSameReferenceAs(ForwardedOwner.ValueProperty);
    }

    /// <summary>A separate dependency-property owner for provider-chain tests.</summary>
    public sealed class ForwardedOwner : DependencyObject
    {
        /// <summary>The dependency-property identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(ForwardedOwner), new(Default));

        /// <summary>Gets or sets the stored value.</summary>
        public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    }

    /// <summary>An application provider that explicitly forwards registration and projects registered properties.</summary>
    private sealed class RegisteredProjectionProvider : TypeDescriptionProvider
    {
        /// <summary>The preceding provider.</summary>
        private readonly TypeDescriptionProvider _parent;

        /// <summary>Initializes a new instance of the <see cref="RegisteredProjectionProvider"/> class.</summary>
        /// <param name="parent">The preceding provider.</param>
        internal RegisteredProjectionProvider(TypeDescriptionProvider parent)
            : base(parent) => _parent = parent;

        /// <summary>Gets the number of registrations forwarded.</summary>
        internal int Registrations { get; private set; }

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
        public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object? instance) => new Description(base.GetTypeDescriptor(objectType, instance)!);

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object? instance) =>
            new Description(base.GetTypeDescriptorFromRegisteredType(objectType, instance)!);

        /// <summary>Projects the registered property collection.</summary>
        /// <param name="parent">The preceding descriptor.</param>
        private sealed class Description(ICustomTypeDescriptor parent) : CustomTypeDescriptor(parent)
        {
            /// <inheritdoc/>
            public override PropertyDescriptorCollection GetPropertiesFromRegisteredType()
            {
                List<PropertyDescriptor> result = [];
                foreach (PropertyDescriptor property in base.GetPropertiesFromRegisteredType())
                {
                    result.Add(property.Name == nameof(ForwardedOwner.Value) ? new ProjectedDescriptor(property) : property);
                }

                return new(result.ToArray(), true);
            }
        }
    }
}
