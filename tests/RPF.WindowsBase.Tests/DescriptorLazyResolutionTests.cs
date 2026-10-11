// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the demand loading of direct dependency-property descriptors.</summary>
[NotInParallel]
public sealed class DescriptorLazyResolutionTests
{
    /// <summary>The value used by the CLR fallback test.</summary>
    private const int Replacement = 17;

    /// <summary>The expected number of repeated operations.</summary>
    private const int RepeatedCount = 2;

    /// <summary>The number of independent lazy member calls exercised together.</summary>
    private const int MemberCount = 3;

    /// <summary>The first provider's projected category.</summary>
    private const string FirstCategory = "first";

    /// <summary>The second provider's projected category.</summary>
    private const string SecondCategory = "second";

    /// <summary>The custom editor result.</summary>
    private const string EditorTag = "test editor";

    /// <summary>Lookup publishes a descriptor before an application provider can reenter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectLookupDefersProviderAndAllowsReentry()
    {
        _ = Owner.ValueProperty;
        var provider = new InspectingProvider(TypeDescriptor.GetProvider(typeof(Owner)));
        TypeDescriptor.AddProvider(provider, typeof(Owner));
        try
        {
            DependencyPropertyDescriptor? nested = null;
            var entered = false;
            provider.OnProperties = () =>
            {
                if (entered)
                {
                    return;
                }

                entered = true;
                nested = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner));
            };
            var descriptor = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner));
            var name = descriptor.Name;
            var componentType = descriptor.ComponentType;
            var propertyType = descriptor.PropertyType;
            var isAttached = descriptor.IsAttached;
            var metadata = descriptor.Metadata;
            var text = descriptor.ToString();
            var duringLookup = provider.Calls;
            var isReadOnly = descriptor.IsReadOnly;

            await Assert.That(duringLookup).IsEqualTo(0);
            await Assert.That(provider.Calls).IsEqualTo(1);
            await Assert.That(entered).IsTrue();
            await Assert.That(nested).IsSameReferenceAs(descriptor);
            await Assert.That(isReadOnly).IsFalse();
            await Assert.That(name).IsEqualTo(nameof(Owner.Value));
            await Assert.That(componentType).IsEqualTo(typeof(Owner));
            await Assert.That(propertyType).IsEqualTo(typeof(int));
            await Assert.That(isAttached).IsFalse();
            await Assert.That(metadata).IsNotNull();
            await Assert.That(text).IsEqualTo(name);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(Owner));
        }
    }

    /// <summary>An unresolved shell sees a later provider, while a resolved shell retains its original descriptor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshRetainsResolvedShellAndUpdatesUnresolvedShell()
    {
        _ = Owner.ValueProperty;
        var firstProvider = new InspectingProvider(TypeDescriptor.GetProvider(typeof(Owner))) { Category = FirstCategory };
        TypeDescriptor.AddProvider(firstProvider, typeof(Owner));
        try
        {
            var resolved = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner));
            var firstCategory = resolved.Category;
            TypeDescriptor.Refresh(typeof(Owner));
            var unresolved = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner));
            TypeDescriptor.RemoveProvider(firstProvider, typeof(Owner));
            var secondProvider = new InspectingProvider(TypeDescriptor.GetProvider(typeof(Owner))) { Category = SecondCategory };
            TypeDescriptor.AddProvider(secondProvider, typeof(Owner));
            try
            {
                var latest = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner));
                var retainedCategory = resolved.Category;
                var unresolvedCategory = unresolved.Category;
                var latestCategory = latest.Category;

                await Assert.That(firstCategory).IsEqualTo(FirstCategory);
                await Assert.That(retainedCategory).IsEqualTo(FirstCategory);
                await Assert.That(unresolvedCategory).IsEqualTo(SecondCategory);
                await Assert.That(latestCategory).IsEqualTo(SecondCategory);
                await Assert.That(resolved).IsNotSameReferenceAs(unresolved);
                await Assert.That(unresolved).IsNotSameReferenceAs(latest);
                await Assert.That(firstProvider.Calls).IsEqualTo(1);
                await Assert.That(secondProvider.Calls).IsEqualTo(RepeatedCount);
            }
            finally
            {
                TypeDescriptor.RemoveProvider(secondProvider, typeof(Owner));
            }
        }
        finally
        {
            TypeDescriptor.RemoveProvider(firstProvider, typeof(Owner));
        }
    }

    /// <summary>A failed provider lookup does not permanently poison the direct shell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProviderFailureCanBeRetried()
    {
        _ = Owner.ValueProperty;
        var provider = new InspectingProvider(TypeDescriptor.GetProvider(typeof(Owner))) { Fail = true };
        TypeDescriptor.AddProvider(provider, typeof(Owner));
        try
        {
            var descriptor = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner));
            var failure = Capture(() => _ = descriptor.IsReadOnly);
            provider.Fail = false;
            var name = descriptor.DisplayName;

            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
            await Assert.That(name).IsEqualTo(nameof(Owner.Value));
            await Assert.That(provider.Calls).IsEqualTo(RepeatedCount);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(Owner));
        }
    }

    /// <summary>A hidden component descriptor falls back to the CLR wrapper and remains resolved after refresh.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenPropertyFallsBackToClrDescriptor()
    {
        _ = Owner.ValueProperty;
        var provider = new InspectingProvider(TypeDescriptor.GetProvider(typeof(Owner))) { Hide = true };
        TypeDescriptor.AddProvider(provider, typeof(Owner));
        try
        {
            var owner = new Owner();
            var descriptor = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner));
            var initial = descriptor.GetValue(owner);
            descriptor.SetValue(owner, Replacement);
            var canReset = descriptor.CanResetValue(owner);
            descriptor.ResetValue(owner);
            provider.Hide = false;
            TypeDescriptor.Refresh(typeof(Owner));
            var after = descriptor.GetValue(owner);

            await Assert.That(initial).IsEqualTo(0);
            await Assert.That(after).IsEqualTo(Replacement);
            await Assert.That(canReset).IsFalse();
            await Assert.That(owner.Reads).IsEqualTo(RepeatedCount);
            await Assert.That(owner.Writes).IsEqualTo(1);
            await Assert.That(provider.Calls).IsEqualTo(1);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(Owner));
        }
    }

    /// <summary>The ignore-type cache survives refresh before and after resolving a direct shell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IgnorePropertyTypeShellSurvivesRefresh()
    {
        _ = IgnoreOwner.ValueProperty;
        var firstProvider = new InspectingProvider(TypeDescriptor.GetProvider(typeof(IgnoreOwner))) { Category = FirstCategory };
        TypeDescriptor.AddProvider(firstProvider, typeof(IgnoreOwner));
        try
        {
            var shell = DependencyPropertyDescriptor.FromName(nameof(IgnoreOwner.Value), typeof(IgnoreOwner), typeof(IgnoreOwner), true);
            TypeDescriptor.RemoveProvider(firstProvider, typeof(IgnoreOwner));
            var secondProvider = new InspectingProvider(TypeDescriptor.GetProvider(typeof(IgnoreOwner))) { Category = SecondCategory };
            TypeDescriptor.AddProvider(secondProvider, typeof(IgnoreOwner));
            try
            {
                var beforeResolution = DependencyPropertyDescriptor.FromName(nameof(IgnoreOwner.Value), typeof(IgnoreOwner), typeof(IgnoreOwner), true);
                var resolvedCategory = shell.Category;
                TypeDescriptor.RemoveProvider(secondProvider, typeof(IgnoreOwner));
                var afterResolution = DependencyPropertyDescriptor.FromName(nameof(IgnoreOwner.Value), typeof(IgnoreOwner), typeof(IgnoreOwner), true);
                var retainedCategory = shell.Category;

                await Assert.That(beforeResolution).IsSameReferenceAs(shell);
                await Assert.That(afterResolution).IsSameReferenceAs(shell);
                await Assert.That(resolvedCategory).IsEqualTo(SecondCategory);
                await Assert.That(retainedCategory).IsEqualTo(SecondCategory);
                await Assert.That(firstProvider.Calls).IsEqualTo(0);
                await Assert.That(secondProvider.Calls).IsEqualTo(1);
            }
            finally
            {
                TypeDescriptor.RemoveProvider(secondProvider, typeof(IgnoreOwner));
            }
        }
        finally
        {
            TypeDescriptor.RemoveProvider(firstProvider, typeof(IgnoreOwner));
        }
    }

    /// <summary>Converter, editor and child-property calls can each trigger and use lazy delegation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LazyShellDelegatesConverterEditorAndChildren()
    {
        _ = Owner.ValueProperty;
        var provider = new InspectingProvider(TypeDescriptor.GetProvider(typeof(Owner))) { Category = FirstCategory };
        TypeDescriptor.AddProvider(provider, typeof(Owner));
        try
        {
            var owner = new Owner();
            var converterDescriptor = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner));
            var converter = converterDescriptor.Converter;
            TypeDescriptor.Refresh(typeof(Owner));
            var editorDescriptor = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner));
            var editor = editorDescriptor.GetEditor(typeof(object));
            TypeDescriptor.Refresh(typeof(Owner));
            var childDescriptor = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner));
            var children = childDescriptor.GetChildProperties(owner, null);

            await Assert.That(converter).IsTypeOf<Int32Converter>();
            await Assert.That(editor).IsEqualTo(EditorTag);
            await Assert.That(children.Count).IsEqualTo(0);
            await Assert.That(provider.Calls).IsEqualTo(MemberCount);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(Owner));
        }
    }

    /// <summary>A null converter from an application descriptor is not replaced by a framework converter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullProviderConverterPropagatesWpfFailure()
    {
        _ = Owner.ValueProperty;
        var provider = new InspectingProvider(TypeDescriptor.GetProvider(typeof(Owner))) { Category = FirstCategory, NullConverter = true };
        TypeDescriptor.AddProvider(provider, typeof(Owner));
        try
        {
            var descriptor = DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty, typeof(Owner));
            var failure = Capture(() => _ = descriptor.Converter);

            await Assert.That(failure).IsTypeOf<NullReferenceException>();
            await Assert.That(provider.Calls).IsEqualTo(1);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(Owner));
        }
    }

    /// <summary>Captures a provider failure without changing the descriptor's lifecycle.</summary>
    /// <param name="action">The operation to execute.</param>
    /// <returns>The exception, if one was thrown.</returns>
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

    /// <summary>An owner with a direct dependency-property wrapper.</summary>
    public sealed class Owner : DependencyObject
    {
        /// <summary>The dependency-property identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(Owner));

        /// <summary>Gets the number of CLR property reads.</summary>
        public int Reads { get; private set; }

        /// <summary>Gets the number of CLR property writes.</summary>
        public int Writes { get; private set; }

        /// <summary>Gets or sets the value.</summary>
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

    /// <summary>A distinct owner for the separate ignore-property-type cache.</summary>
    public sealed class IgnoreOwner : DependencyObject
    {
        /// <summary>The dependency-property identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(IgnoreOwner));

        /// <summary>Gets or sets the value.</summary>
        public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    }

    /// <summary>Observes and optionally reenters provider enumeration.</summary>
    /// <param name="parent">The preceding provider.</param>
    private sealed class InspectingProvider(TypeDescriptionProvider parent) : TypeDescriptionProvider(parent)
    {
        /// <summary>Gets or sets the property enumeration callback.</summary>
        internal Action? OnProperties { get; set; }

        /// <summary>Gets or sets whether enumeration throws.</summary>
        internal bool Fail { get; set; }

        /// <summary>Gets or sets whether the direct property is hidden.</summary>
        internal bool Hide { get; set; }

        /// <summary>Gets or sets whether the projected converter is null.</summary>
        internal bool NullConverter { get; set; }

        /// <summary>Gets or sets an optional projected category.</summary>
        internal string? Category { get; set; }

        /// <summary>Gets the number of property enumerations.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object? instance) =>
            new Description(base.GetTypeDescriptor(objectType, instance)!, this);

        /// <summary>Intercepts the provider's property collection.</summary>
        /// <param name="parent">The preceding descriptor.</param>
        /// <param name="owner">The provider whose callbacks are observed.</param>
        private sealed class Description(ICustomTypeDescriptor parent, InspectingProvider owner) : CustomTypeDescriptor(parent)
        {
            /// <inheritdoc/>
            public override PropertyDescriptorCollection GetProperties() => GetProperties(null);

            /// <inheritdoc/>
            public override PropertyDescriptorCollection GetProperties(Attribute[]? attributes)
            {
                owner.Calls++;
                owner.OnProperties?.Invoke();
                if (owner.Fail)
                {
                    throw new InvalidOperationException("provider failure");
                }

                List<PropertyDescriptor> properties = [];
                foreach (PropertyDescriptor property in base.GetProperties(attributes))
                {
                    if (property.Name != nameof(Owner.Value))
                    {
                        properties.Add(property);
                    }
                    else if (!owner.Hide)
                    {
                        properties.Add(owner.Category is { } category ? new CategoryDescriptor(property, category, owner.NullConverter) : property);
                    }
                }

                return new(properties.ToArray(), true);
            }
        }

        /// <summary>Projects one category while retaining the underlying property behavior.</summary>
        /// <param name="inner">The original property.</param>
        /// <param name="category">The category to expose.</param>
        /// <param name="nullConverter">Whether the projected converter is null.</param>
        private sealed class CategoryDescriptor(PropertyDescriptor inner, string category, bool nullConverter) : PropertyDescriptor(inner)
        {
            /// <inheritdoc/>
            public override Type ComponentType => inner.ComponentType;

            /// <inheritdoc/>
            public override Type PropertyType => inner.PropertyType;

            /// <inheritdoc/>
            public override bool IsReadOnly => inner.IsReadOnly;

            /// <inheritdoc/>
            public override string Category => category;

            /// <inheritdoc/>
            public override TypeConverter Converter => nullConverter ? null! : new Int32Converter();

            /// <inheritdoc/>
            public override object? GetEditor(Type editorBaseType) => EditorTag;

            /// <inheritdoc/>
            public override PropertyDescriptorCollection GetChildProperties(object? instance, Attribute[]? filter) => new([], true);

            /// <inheritdoc/>
            public override object? GetValue(object? component) => inner.GetValue(component);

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
}
