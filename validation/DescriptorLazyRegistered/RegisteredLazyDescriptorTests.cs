// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using RPF;

namespace DescriptorLazyRegistered;

/// <summary>Checks direct descriptor lookup with reflection fallback disabled.</summary>
[NotInParallel]
public sealed class RegisteredLazyDescriptorTests
{
    /// <summary>The provider's projected value.</summary>
    private const int ProjectedValue = 37;

    /// <summary>The value written through the fallback CLR descriptor.</summary>
    private const int Replacement = 42;

    /// <summary>The first registered fallback category.</summary>
    private const string FirstCategory = "first fallback";

    /// <summary>The replacement fallback category.</summary>
    private const string SecondCategory = "second fallback";

    /// <summary>A registered provider is consulted only when the lazy descriptor is used.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LazyDirectDescriptorUsesRegisteredProperties()
    {
        RuntimeTypeRegistry.RegisterInitializer(typeof(Owner));
        RuntimeTypeRegistry.RegisterInitializer(typeof(DependencyObject));
        RuntimeTypeRegistry.RegisterInitializer(typeof(System.Windows.Threading.DispatcherObject));
        RuntimeTypeRegistration<Owner>.RegisterConverter();
        _ = Owner.ValueProperty;
        var provider = new RegisteredProvider(TypeDescriptor.GetProvider(typeof(Owner)));
        TypeDescriptor.AddProvider(provider, typeof(Owner));
        try
        {
            var descriptor = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner));
            var before = provider.PropertyCalls;
            var owner = new Owner();
            var value = descriptor.GetValue(owner);

            await Assert.That(RuntimeTypeRegistry.ReflectionFallbackEnabled).IsFalse();
            await Assert.That(before).IsEqualTo(0);
            await Assert.That(provider.PropertyCalls).IsEqualTo(1);
            await Assert.That(value).IsEqualTo(ProjectedValue);
            await Assert.That(owner.Reads).IsEqualTo(0);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(Owner));
        }
    }

    /// <summary>A hidden property needs a registered fallback and retries it after registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenDirectPropertyUsesRegisteredFallback()
    {
        RuntimeTypeRegistry.RegisterInitializer(typeof(HiddenOwner));
        RuntimeTypeRegistry.RegisterInitializer(typeof(DependencyObject));
        RuntimeTypeRegistry.RegisterInitializer(typeof(System.Windows.Threading.DispatcherObject));
        RuntimeTypeRegistration<HiddenOwner>.RegisterConverter();
        _ = HiddenOwner.ValueProperty;
        var provider = new RegisteredProvider(TypeDescriptor.GetProvider(typeof(HiddenOwner))) { HideValue = true };
        TypeDescriptor.AddProvider(provider, typeof(HiddenOwner));
        try
        {
            var descriptor = DependencyPropertyDescriptor.FromProperty(HiddenOwner.ValueProperty, typeof(HiddenOwner));
            var owner = new HiddenOwner();
            var missing = Capture(() => descriptor.GetValue(owner));
            RuntimeTypeRegistry.RegisterDirectPropertyDescriptor(typeof(HiddenOwner), nameof(HiddenOwner.Value), static () => null!);
            var invalidFactory = Capture(() => descriptor.GetValue(owner));
            RuntimeTypeRegistry.RegisterDirectPropertyDescriptor(typeof(HiddenOwner), nameof(HiddenOwner.Value), static () => new HiddenDescriptor(FirstCategory));
            descriptor.SetValue(owner, Replacement);
            var current = descriptor.GetValue(owner);
            RuntimeTypeRegistry.RegisterDirectPropertyDescriptor(typeof(HiddenOwner), nameof(HiddenOwner.Value), static () => new HiddenDescriptor(SecondCategory));
            TypeDescriptor.Refresh(typeof(HiddenOwner));
            var next = DependencyPropertyDescriptor.FromProperty(HiddenOwner.ValueProperty, typeof(HiddenOwner));

            await Assert.That(missing).IsTypeOf<RuntimeTypeRegistrationException>();
            await Assert.That(invalidFactory).IsTypeOf<InvalidOperationException>();
            await Assert.That(current).IsEqualTo(Replacement);
            await Assert.That(owner.Reads).IsEqualTo(1);
            await Assert.That(owner.Writes).IsEqualTo(1);
            await Assert.That(descriptor.Category).IsEqualTo(FirstCategory);
            await Assert.That(next.Category).IsEqualTo(SecondCategory);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(HiddenOwner));
        }
    }

    /// <summary>Fallback registrations reject incomplete identities and factories.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectPropertyRegistrationValidatesArguments()
    {
        await Assert.That(static () => RuntimeTypeRegistry.RegisterDirectPropertyDescriptor(null!, nameof(HiddenOwner.Value), static () => new HiddenDescriptor(FirstCategory)))
            .Throws<ArgumentNullException>();
        await Assert.That(static () => RuntimeTypeRegistry.RegisterDirectPropertyDescriptor(typeof(HiddenOwner), string.Empty, static () => new HiddenDescriptor(FirstCategory)))
            .Throws<ArgumentException>();
        await Assert.That(static () => RuntimeTypeRegistry.RegisterDirectPropertyDescriptor(typeof(HiddenOwner), nameof(HiddenOwner.Value), null!))
            .Throws<ArgumentNullException>();
    }

    /// <summary>Captures a failing registered lookup.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The exception, if any.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>The directly registered dependency-property owner.</summary>
    public sealed class Owner : DependencyObject
    {
        /// <summary>The dependency-property identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(Owner));

        /// <summary>Gets the number of CLR getter calls.</summary>
        public int Reads { get; private set; }

        /// <summary>Gets or sets the property.</summary>
        public int Value
        {
            get
            {
                Reads++;
                return (int)GetValue(ValueProperty);
            }

            set => SetValue(ValueProperty, value);
        }
    }

    /// <summary>An independently registered owner whose property is hidden by its provider.</summary>
    public sealed class HiddenOwner : DependencyObject
    {
        /// <summary>The dependency-property identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(HiddenOwner));

        /// <summary>Gets the number of CLR reads.</summary>
        public int Reads { get; private set; }

        /// <summary>Gets the number of CLR writes.</summary>
        public int Writes { get; private set; }

        /// <summary>Gets or sets the property through its CLR wrapper.</summary>
        public int Value
        {
            get
            {
                Reads++;
                return (int)GetValue(ValueProperty);
            }

            set
            {
                Writes++;
                SetValue(ValueProperty, value);
            }
        }
    }

    /// <summary>Tracks registered-type property queries through the existing provider chain.</summary>
    private sealed class RegisteredProvider : TypeDescriptionProvider
    {
        /// <summary>The member contract required by the provider registration method.</summary>
        private const DynamicallyAccessedMemberTypes Members = DynamicallyAccessedMemberTypes.PublicConstructors |
            DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.Interfaces |
            DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicMethods |
            DynamicallyAccessedMemberTypes.PublicEvents;

        /// <summary>The preceding provider.</summary>
        private readonly TypeDescriptionProvider _parent;

        /// <summary>Initializes a new instance of the <see cref="RegisteredProvider"/> class.</summary>
        /// <param name="parent">The preceding provider.</param>
        internal RegisteredProvider(TypeDescriptionProvider parent)
            : base(parent) => _parent = parent;

        /// <summary>Gets the number of registered property queries.</summary>
        internal int PropertyCalls { get; private set; }

        /// <summary>Gets or sets whether the provider hides the direct value.</summary>
        internal bool HideValue { get; set; }

        /// <inheritdoc/>
        public override void RegisterType<[DynamicallyAccessedMembers(Members)] T>() => _parent.RegisterType<T>();

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object? instance) =>
            new RegisteredDescription(base.GetTypeDescriptorFromRegisteredType(objectType, instance)!, this);

        /// <summary>Counts registered-property enumeration.</summary>
        /// <param name="parent">The underlying descriptor.</param>
        /// <param name="provider">The observing provider.</param>
        private sealed class RegisteredDescription(ICustomTypeDescriptor parent, RegisteredProvider provider) : CustomTypeDescriptor(parent)
        {
            /// <inheritdoc/>
            public override PropertyDescriptorCollection GetPropertiesFromRegisteredType()
            {
                provider.PropertyCalls++;
                List<PropertyDescriptor> properties = [];
                foreach (PropertyDescriptor property in base.GetPropertiesFromRegisteredType())
                {
                    if (provider.HideValue && property.Name == nameof(Owner.Value))
                    {
                        continue;
                    }

                    properties.Add(property.Name == nameof(Owner.Value) ? new ProjectedDescriptor(property) : property);
                }

                return new(properties.ToArray(), true);
            }
        }

        /// <summary>Projects a value independently of the framework property.</summary>
        /// <param name="inner">The registered underlying property.</param>
        private sealed class ProjectedDescriptor(PropertyDescriptor inner) : PropertyDescriptor(inner)
        {
            /// <inheritdoc/>
            public override Type ComponentType => inner.ComponentType;

            /// <inheritdoc/>
            public override Type PropertyType => inner.PropertyType;

            /// <inheritdoc/>
            public override bool IsReadOnly => inner.IsReadOnly;

            /// <inheritdoc/>
            public override object? GetValue(object? component) => ProjectedValue;

            /// <inheritdoc/>
            public override void SetValue(object? component, object? value) => inner.SetValue(component, value);

            /// <inheritdoc/>
            public override bool CanResetValue(object component) => inner.CanResetValue(component);

            /// <inheritdoc/>
            public override void ResetValue(object component) => inner.ResetValue(component);

            /// <inheritdoc/>
            public override bool ShouldSerializeValue(object component) => inner.ShouldSerializeValue(component);
        }
    }

    /// <summary>A registered descriptor preserving the hidden owner's CLR accessors.</summary>
    /// <param name="category">The category to expose.</param>
    private sealed class HiddenDescriptor(string category) : PropertyDescriptor(nameof(HiddenOwner.Value), null)
    {
        /// <inheritdoc/>
        public override Type ComponentType => typeof(HiddenOwner);

        /// <inheritdoc/>
        public override Type PropertyType => typeof(int);

        /// <inheritdoc/>
        public override bool IsReadOnly => false;

        /// <inheritdoc/>
        public override string Category => category;

        /// <inheritdoc/>
        public override object GetValue(object? component) => ((HiddenOwner)component!).Value;

        /// <inheritdoc/>
        public override void SetValue(object? component, object? value) => ((HiddenOwner)component!).Value = (int)value!;

        /// <inheritdoc/>
        public override bool CanResetValue(object component) => false;

        /// <inheritdoc/>
        public override void ResetValue(object component) { }

        /// <inheritdoc/>
        public override bool ShouldSerializeValue(object component) => true;
    }
}
