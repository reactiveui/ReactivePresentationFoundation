// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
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

    /// <summary>A missing CLR-wrapper registration leaves dependency-property classification retryable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectClassificationRetriesAfterPropertyRegistration()
    {
        RuntimeTypeRegistry.RegisterInitializer(typeof(LateRegisteredOwner));
        RuntimeTypeRegistry.RegisterInitializer(typeof(DependencyObject));
        RuntimeTypeRegistry.RegisterInitializer(typeof(System.Windows.Threading.DispatcherObject));
        _ = LateRegisteredOwner.ValueProperty;

        var missing = Capture(static () => DependencyPropertyDescriptor.FromProperty(LateRegisteredOwner.ValueProperty, typeof(LateRegisteredOwner)));
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(LateRegisteredOwner));
        var descriptor = DependencyPropertyDescriptor.FromProperty(LateRegisteredOwner.ValueProperty, typeof(LateRegisteredOwner));

        await Assert.That(missing).IsTypeOf<RuntimeTypeRegistrationException>();
        await Assert.That(descriptor).IsNotNull();
        await Assert.That(descriptor!.DependencyProperty).IsSameReferenceAs(LateRegisteredOwner.ValueProperty);
        await Assert.That(descriptor.IsAttached).IsFalse();
    }

    /// <summary>Foreign owner classification distinguishes missing metadata from an absent wrapper.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignClassificationRetriesAfterOwnerRegistration()
    {
        RuntimeTypeRegistry.RegisterInitializer(typeof(ForeignTarget));
        RuntimeTypeRegistry.RegisterInitializer(typeof(DependencyObject));
        RuntimeTypeRegistry.RegisterInitializer(typeof(System.Windows.Threading.DispatcherObject));
        RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(ForeignOwner));
        RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(HiddenForeignOwner));
        _ = ForeignOwner.ValueProperty;
        _ = HiddenForeignOwner.ValueProperty;

        var missingMethods = Capture(static () => DependencyPropertyDescriptor.FromProperty(ForeignOwner.ValueProperty, typeof(ForeignTarget)));
        RuntimeTypeRegistry.RegisterPublicMethodLookup(typeof(ForeignOwner));
        RuntimeTypeRegistry.RegisterPublicMethodLookup(typeof(HiddenForeignOwner));
        var missing = Capture(static () => DependencyPropertyDescriptor.FromProperty(ForeignOwner.ValueProperty, typeof(ForeignTarget)));
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(ForeignOwner));
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(HiddenForeignOwner));
        var exposed = DependencyPropertyDescriptor.FromProperty(ForeignOwner.ValueProperty, typeof(ForeignTarget));
        var hidden = DependencyPropertyDescriptor.FromProperty(HiddenForeignOwner.ValueProperty, typeof(ForeignTarget));
        var provider = typeof(DependencyPropertyDescriptor).Assembly.GetType("MS.Internal.ComponentModel.DependencyObjectProvider")!;
        var lookup = provider.GetMethod("GetAttachedDescriptor", BindingFlags.Static | BindingFlags.NonPublic)!;
        var component = (PropertyDescriptor)lookup.Invoke(null, [ForeignOwner.ValueProperty, typeof(ForeignTarget)])!;

        await Assert.That(missingMethods).IsTypeOf<RuntimeTypeRegistrationException>();
        await Assert.That(missing).IsTypeOf<RuntimeTypeRegistrationException>();
        await Assert.That(exposed).IsNotNull();
        await Assert.That(exposed!.IsAttached).IsTrue();
        await Assert.That(DependencyPropertyDescriptor.FromProperty(component)).IsSameReferenceAs(exposed);
        await Assert.That(hidden).IsNull();
    }

    /// <summary>Equal custom Type objects require their own registration and retain their lookup behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExactPropertyLookupRetainsCustomTypeIdentity()
    {
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(CustomProjectionTarget));
        var projected = new HidingType(typeof(CustomProjectionTarget));
        var lookup = typeof(RuntimeTypeRegistry).GetMethod("GetPublicPropertyOfType", BindingFlags.Static | BindingFlags.NonPublic)!;
        var missing = Capture(() => lookup.Invoke(null, [projected, nameof(CustomProjectionTarget.Value), typeof(int)]));
        RuntimeTypeRegistry.RegisterPropertyLookup(projected);
        var hidden = lookup.Invoke(null, [projected, nameof(CustomProjectionTarget.Value), typeof(int)]);
        var ordinary = lookup.Invoke(null, [typeof(CustomProjectionTarget), nameof(CustomProjectionTarget.Value), typeof(int)]);

        await Assert.That(projected.Equals(typeof(CustomProjectionTarget))).IsTrue();
        await Assert.That((missing as TargetInvocationException)?.InnerException).IsTypeOf<RuntimeTypeRegistrationException>();
        await Assert.That(hidden).IsNull();
        await Assert.That(ordinary).IsNotNull();
        await Assert.That(projected.Calls).IsEqualTo(1);
    }

    /// <summary>Attached accessor discovery honors the exact projected type and retries provider failures.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedMethodLookupUsesProjectedTypeAndRetries()
    {
        const int ExpectedCalls = 2;
        RuntimeTypeRegistry.RegisterInitializer(typeof(ForeignTarget));
        RuntimeTypeRegistry.RegisterInitializer(typeof(DependencyObject));
        RuntimeTypeRegistry.RegisterInitializer(typeof(System.Windows.Threading.DispatcherObject));
        RuntimeTypeRegistration<ProjectedAccessorOwner>.RegisterConverter();
        _ = ProjectedAccessorOwner.ValueProperty;
        var projected = new ProjectedMethodType(typeof(ProjectedAccessorOwner));
        var provider = new ReflectionProjectionProvider(TypeDescriptor.GetProvider(typeof(ProjectedAccessorOwner)), projected);
        TypeDescriptor.AddProvider(provider, typeof(ProjectedAccessorOwner));
        try
        {
            var missing = Capture(static () => DependencyPropertyDescriptor.FromProperty(ProjectedAccessorOwner.ValueProperty, typeof(ForeignTarget)));
            RuntimeTypeRegistry.RegisterPublicMethodLookup(projected);
            projected.Throw = true;
            var failure = Capture(static () => DependencyPropertyDescriptor.FromProperty(ProjectedAccessorOwner.ValueProperty, typeof(ForeignTarget)));
            projected.Throw = false;
            var descriptor = DependencyPropertyDescriptor.FromProperty(ProjectedAccessorOwner.ValueProperty, typeof(ForeignTarget));

            await Assert.That(missing).IsTypeOf<RuntimeTypeRegistrationException>();
            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
            await Assert.That(descriptor).IsNotNull();
            await Assert.That(descriptor!.IsAttached).IsTrue();
            await Assert.That(projected.Calls).IsEqualTo(ExpectedCalls);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(ProjectedAccessorOwner));
        }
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

    /// <summary>A direct owner registered after its first classification attempt.</summary>
    public sealed class LateRegisteredOwner : DependencyObject
    {
        /// <summary>The dependency-property identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(LateRegisteredOwner));

        /// <summary>Gets or sets the property.</summary>
        public int Value
        {
            get => (int)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }
    }

    /// <summary>A target unrelated to the foreign registrations.</summary>
    public sealed class ForeignTarget : DependencyObject;

    /// <summary>An owner whose public wrapper exposes a foreign registration.</summary>
    public sealed class ForeignOwner : DependencyObject
    {
        /// <summary>The dependency-property identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(ForeignOwner));

        /// <summary>Gets or sets the property.</summary>
        public int Value
        {
            get => (int)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }
    }

    /// <summary>An owner without a public wrapper or attached getter.</summary>
    public sealed class HiddenForeignOwner : DependencyObject
    {
        /// <summary>The dependency-property identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(HiddenForeignOwner));
    }

    /// <summary>A runtime type with public property metadata.</summary>
    public sealed class CustomProjectionTarget
    {
        /// <summary>Gets the property.</summary>
        public int Value => 0;
    }

    /// <summary>Provides an attached getter discovered through a projected reflection type.</summary>
    public sealed class ProjectedAccessorOwner : DependencyObject
    {
        /// <summary>The attached dependency property.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("Value", typeof(int), typeof(ProjectedAccessorOwner));

        /// <summary>Reads the attached value.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>The value stored on the target.</returns>
        public static int GetValue(DependencyObject target) => (int)target.GetValue(ValueProperty);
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

    /// <summary>A reflection type whose method lookup can fail transiently.</summary>
    /// <param name="underlying">The wrapped runtime type.</param>
    private sealed class ProjectedMethodType(Type underlying) : TypeDelegator(underlying)
    {
        /// <summary>Gets the number of method lookup attempts.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets or sets whether method lookup fails.</summary>
        internal bool Throw { get; set; }

        /// <inheritdoc/>
        public override MethodInfo[] GetMethods(BindingFlags bindingAttr)
        {
            Calls++;
            return Throw ? throw new InvalidOperationException("Transient projected lookup failure.") : base.GetMethods(bindingAttr);
        }
    }

    /// <summary>Returns an exact provider-projected reflection type for one owner.</summary>
    /// <param name="parent">The previous provider.</param>
    /// <param name="reflectionType">The projected type.</param>
    private sealed class ReflectionProjectionProvider(TypeDescriptionProvider parent, Type reflectionType) : TypeDescriptionProvider(parent)
    {
        /// <inheritdoc/>
        public override Type GetReflectionType(Type objectType, object? instance) => reflectionType;
    }

    /// <summary>A custom type that hides a property despite comparing equal to its runtime type.</summary>
    /// <param name="underlying">The wrapped runtime type.</param>
    private sealed class HidingType(Type underlying) : TypeDelegator(underlying)
    {
        /// <summary>Gets the number of exact property lookups.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        protected override PropertyInfo? GetPropertyImpl(string name, BindingFlags bindingAttr, Binder? binder, Type? returnType, Type[]? types, ParameterModifier[]? modifiers)
        {
            Calls++;
            return null;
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
