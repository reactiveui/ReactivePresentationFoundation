// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks framework identity and custom provider composition against native observations.</summary>
public sealed partial class DependencyPropertyDescriptorTests
{
    /// <summary>The application's additional descriptor projection.</summary>
    private const int ProjectionOffset = 100;

    /// <summary>The initial projected result.</summary>
    private const int ProjectedDefault = 101;

    /// <summary>The replacement projected result.</summary>
    private const int ProjectedNext = 102;

    /// <summary>The custom category independent of attributes.</summary>
    private const string CustomCategory = "CustomCategory";

    /// <summary>The custom description independent of attributes.</summary>
    private const string CustomDescription = "CustomDescription";

    /// <summary>The custom display name independent of attributes.</summary>
    private const string CustomDisplay = "CustomDisplay";

    /// <summary>The descendant's independently registered default.</summary>
    private const int ShadowDefault = 11;

    /// <summary>Registered component-model queries retain dependency-property identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredPropertiesRetainDependencyPropertyIdentity()
    {
        _ = RegisteredOwner.ValueProperty;
        var temporaryProvider = new ProjectedProvider(TypeDescriptor.GetProvider(typeof(RegisteredOwner)));
        TypeDescriptor.AddProvider(temporaryProvider, typeof(RegisteredOwner));
        TypeDescriptor.RemoveProvider(temporaryProvider, typeof(RegisteredOwner));
        TypeDescriptor.Refresh(typeof(RegisteredOwner));
        TypeDescriptor.RegisterType<RegisteredOwner>();
        await Assert.That(TypeDescriptor.GetProvider(typeof(RegisteredOwner)).IsRegisteredType(typeof(RegisteredOwner))).IsTrue();
        var owner = new RegisteredOwner();
        var property = TypeDescriptor.GetPropertiesFromRegisteredType(owner)[nameof(RegisteredOwner.Value)];
        await Assert.That(property).IsNotNull();
        var descriptor = DependencyPropertyDescriptor.FromProperty(property!);
        await Assert.That(descriptor).IsNotNull();
        await Assert.That(descriptor!.DependencyProperty).IsSameReferenceAs(RegisteredOwner.ValueProperty);
        await Assert.That(property!.GetValue(owner)).IsEqualTo(Default);
        await Assert.That(owner.GetterCalls).IsEqualTo(0);
        var typeProperty = TypeDescriptor.GetPropertiesFromRegisteredType(typeof(RegisteredOwner))[nameof(RegisteredOwner.Value)];
        await Assert.That(typeProperty).IsNotNull();
        await Assert.That(DependencyPropertyDescriptor.FromProperty(typeProperty!)!.DependencyProperty).IsSameReferenceAs(RegisteredOwner.ValueProperty);
        await Assert.That(TypeDescriptor.GetPropertiesFromRegisteredType(owner)[nameof(RegisteredOwner.GetterCalls)]).IsNotNull();
        await Assert.That(TypeDescriptor.GetConverterFromRegisteredType(owner).GetType()).IsEqualTo(TypeDescriptor.GetConverter(owner).GetType());
        var direct = new MS.Internal.ComponentModel.DependencyObjectProvider().GetTypeDescriptorFromRegisteredType(typeof(RegisteredOwner), owner);
        var directProperty = direct.GetPropertiesFromRegisteredType()[nameof(RegisteredOwner.Value)];
        await Assert.That(directProperty).IsNotNull();
        await Assert.That(DependencyPropertyDescriptor.FromProperty(directProperty!)!.DependencyProperty).IsSameReferenceAs(RegisteredOwner.ValueProperty);
    }

    /// <summary>Ordinary descriptors cannot claim a dependency property by matching its name and type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnmarkedComponentDescriptorsRemainOrdinary()
    {
        await Assert.That(DependencyPropertyDescriptor.FromProperty(new OrdinaryDescriptor())).IsNull();
        var synthetic = TypeDescriptor.CreateProperty(typeof(Owner), nameof(Owner.Value), typeof(int));
        await Assert.That(DependencyPropertyDescriptor.FromProperty(synthetic)).IsNull();
    }

    /// <summary>The framework marker survives valid custom wrappers while underlying reads stay in DP storage.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkedWrappersDelegateWithoutCallingClrGetters()
    {
        _ = Owner.ValueProperty;
        var raw = TypeDescriptor.GetProperties(typeof(Owner))[nameof(Owner.Value)]!;
        await Assert.That(raw.GetType().FullName).IsEqualTo("MS.Internal.ComponentModel.DependencyObjectPropertyDescriptor");
        await Assert.That(TypeDescriptor.GetProperties(typeof(Owner))[nameof(Owner.Value)]).IsSameReferenceAs(raw);
        var wrapped = new ProjectedDescriptor(raw);
        var descriptor = DependencyPropertyDescriptor.FromProperty(wrapped);
        var owner = new Owner();
        await Assert.That(descriptor.GetValue(owner)).IsEqualTo(ProjectedDefault);
        await Assert.That(wrapped.Reads).IsEqualTo(1);
        await Assert.That(owner.GetterCalls).IsEqualTo(0);
        await Assert.That(descriptor.SupportsChangeEvents).IsFalse();
        await Assert.That(descriptor.Category).IsEqualTo(CustomCategory);
        await Assert.That(descriptor.Description).IsEqualTo(CustomDescription);
        await Assert.That(descriptor.DisplayName).IsEqualTo(CustomDisplay);
        await Assert.That(descriptor.DesignTimeOnly).IsTrue();
        await Assert.That(descriptor.IsBrowsable).IsFalse();
        await Assert.That(descriptor.IsLocalizable).IsTrue();
    }

    /// <summary>Refresh adds and removes an application's provider without changing the native underlying read path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ApplicationProviderRefreshRetainsItsOperations()
    {
        _ = Owner.ValueProperty;
        var provider = new ProjectedProvider(TypeDescriptor.GetProvider(typeof(Owner)));
        var owner = new Owner();
        TypeDescriptor.AddProvider(provider, typeof(Owner));
        try
        {
            TypeDescriptor.Refresh(typeof(Owner));
            var descriptor = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner));
            owner.SetValue(Owner.ValueProperty, DerivedDefault);
            await Assert.That(descriptor.GetValue(owner)).IsEqualTo(ProjectedNext);
            await Assert.That(descriptor.SupportsChangeEvents).IsFalse();
            await Assert.That(owner.GetterCalls).IsEqualTo(0);
            await Assert.That(DependencyPropertyDescriptor.FromProperty(new OrdinaryDescriptor())).IsNull();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(Owner));
            TypeDescriptor.Refresh(typeof(Owner));
        }

        var restored = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner));
        await Assert.That(restored.GetValue(owner)).IsEqualTo(DerivedDefault);
        await Assert.That(restored.SupportsChangeEvents).IsTrue();
        await Assert.That(owner.GetterCalls).IsEqualTo(0);
    }

    /// <summary>Property filtering sees the authoritative merged default instead of filtering out the raw CLR wrapper first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FiltersObserveMergedDependencyMetadata()
    {
        _ = Owner.ValueProperty;
        var matches = TypeDescriptor.GetProperties(typeof(Owner), [new DefaultValueAttribute(Default)]);
        await Assert.That(matches[nameof(Owner.Value)]).IsNotNull();
        var excluded = TypeDescriptor.GetProperties(typeof(Owner), [new DefaultValueAttribute(Final)]);
        await Assert.That(excluded[nameof(Owner.Value)]).IsNull();
    }

    /// <summary>The requested descendant selects its own registration despite inheriting the original CLR wrapper.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DescendantRegistrationUsesRequestedType()
    {
        var property = TypeDescriptor.GetProperties(typeof(ShadowOwner))[nameof(Owner.Value)]!;
        var descriptor = DependencyPropertyDescriptor.FromProperty(property);
        var owner = new ShadowOwner();
        await Assert.That(descriptor.DependencyProperty).IsSameReferenceAs(ShadowOwner.ValueProperty);
        await Assert.That(descriptor.ComponentType).IsEqualTo(typeof(Owner));
        await Assert.That(descriptor.Metadata.DefaultValue).IsEqualTo(ShadowDefault);
        await Assert.That(descriptor.GetValue(owner)).IsEqualTo(ShadowDefault);
        await Assert.That(owner.GetterCalls).IsEqualTo(0);
    }

    /// <summary>A separate owner for registered component-model queries.</summary>
    public sealed class RegisteredOwner : System.Windows.DependencyObject
    {
        /// <summary>The registered dependency property.</summary>
        public static readonly System.Windows.DependencyProperty ValueProperty = System.Windows.DependencyProperty.Register(nameof(Value), typeof(int), typeof(RegisteredOwner), new(Default));

        /// <summary>Gets the number of CLR reads.</summary>
        public int GetterCalls { get; private set; }

        /// <summary>Gets or sets the dependency value.</summary>
        public int Value
        {
            get
            {
                GetterCalls++;
                return (int)GetValue(ValueProperty);
            }

            set => SetValue(ValueProperty, value);
        }
    }

    /// <summary>A descendant registration sharing the inherited CLR property name.</summary>
    public sealed class ShadowOwner : Owner
    {
        /// <summary>The distinct descendant identity.</summary>
        public static new readonly System.Windows.DependencyProperty ValueProperty = System.Windows.DependencyProperty.Register(nameof(Value), typeof(int), typeof(ShadowOwner), new(ShadowDefault));
    }

    /// <summary>An ordinary property with a deliberately matching DP shape and no framework identity.</summary>
    private sealed class OrdinaryDescriptor() : PropertyDescriptor(nameof(Owner.Value), null)
    {
        /// <inheritdoc/>
        public override Type ComponentType => typeof(Owner);

        /// <inheritdoc/>
        public override Type PropertyType => typeof(int);

        /// <inheritdoc/>
        public override bool IsReadOnly => true;

        /// <inheritdoc/>
        public override object GetValue(object? component) => Final;

        /// <inheritdoc/>
        public override void SetValue(object? component, object? value) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override bool CanResetValue(object component) => false;

        /// <inheritdoc/>
        public override void ResetValue(object component) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override bool ShouldSerializeValue(object component) => false;
    }

    /// <summary>A legitimate wrapper whose inherited attributes preserve the framework registration.</summary>
    /// <param name="inner">The marked property.</param>
    private sealed class ProjectedDescriptor(PropertyDescriptor inner) : PropertyDescriptor(inner)
    {
        /// <inheritdoc/>
        public override Type ComponentType => inner.ComponentType;

        /// <inheritdoc/>
        public override Type PropertyType => inner.PropertyType;

        /// <inheritdoc/>
        public override bool IsReadOnly => inner.IsReadOnly;

        /// <inheritdoc/>
        public override bool SupportsChangeEvents => false;

        /// <inheritdoc/>
        public override string Category => CustomCategory;

        /// <inheritdoc/>
        public override string Description => CustomDescription;

        /// <inheritdoc/>
        public override string DisplayName => CustomDisplay;

        /// <inheritdoc/>
        public override bool DesignTimeOnly => true;

        /// <inheritdoc/>
        public override bool IsBrowsable => false;

        /// <inheritdoc/>
        public override bool IsLocalizable => true;

        /// <summary>Gets the number of projected reads.</summary>
        internal int Reads { get; private set; }

        /// <inheritdoc/>
        public override object GetValue(object? component)
        {
            Reads++;
            return (int)inner.GetValue(component)! + ProjectionOffset;
        }

        /// <inheritdoc/>
        public override void SetValue(object? component, object? value) => inner.SetValue(component, value);

        /// <inheritdoc/>
        public override bool CanResetValue(object component) => inner.CanResetValue(component);

        /// <inheritdoc/>
        public override void ResetValue(object component) => inner.ResetValue(component);

        /// <inheritdoc/>
        public override bool ShouldSerializeValue(object component) => inner.ShouldSerializeValue(component);
    }

    /// <summary>An application provider that wraps the marked base descriptor.</summary>
    /// <param name="parent">The preceding framework provider.</param>
    private sealed class ProjectedProvider(TypeDescriptionProvider parent) : TypeDescriptionProvider(parent)
    {
        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object? instance) =>
            new Description(base.GetTypeDescriptor(objectType, instance)!);

        /// <summary>The application-specific view of the preceding provider's properties.</summary>
        /// <param name="parent">The marked base descriptor.</param>
        private sealed class Description(ICustomTypeDescriptor parent) : CustomTypeDescriptor(parent)
        {
            /// <inheritdoc/>
            public override PropertyDescriptorCollection GetProperties() => GetProperties(null);

            /// <inheritdoc/>
            public override PropertyDescriptorCollection GetProperties(Attribute[]? attributes)
            {
                List<PropertyDescriptor> result = [];
                foreach (PropertyDescriptor property in base.GetProperties(attributes))
                {
                    result.Add(property.Name == nameof(Owner.Value) ? new ProjectedDescriptor(property) : property);
                }

                return new(result.ToArray(), true);
            }
        }
    }
}
