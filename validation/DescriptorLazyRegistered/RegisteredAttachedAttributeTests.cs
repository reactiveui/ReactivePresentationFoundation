// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows;
using RPF;

namespace DescriptorLazyRegistered;

/// <summary>Checks attached attributes with explicit reflection inputs and provider projections.</summary>
[NotInParallel]
public sealed class RegisteredAttachedAttributeTests
{
    /// <summary>A getter-only property requires its value reflection input and retries after registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetterOnlyAttributesRetryMissingValueInput()
    {
        Prepare(typeof(RetryOwner));
        var descriptor = DependencyPropertyDescriptor.FromProperty(RetryOwner.ValueProperty, typeof(Target));
#if !RPF_DESCRIPTOR_REFLECTION
        await Assert.That(() => descriptor.Attributes).Throws<RuntimeTypeRegistrationException>();
#endif
        RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(RetryValue));
        await Assert.That(((DescriptionAttribute)descriptor.Attributes[typeof(DescriptionAttribute)]!).Description).IsEqualTo("registered value");
        await Assert.That(descriptor.IsReadOnly).IsTrue();
    }

    /// <summary>The current reflection projection supplies attributes while getter attributes take precedence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentProviderProjectionSuppliesAttributesAfterRefresh()
    {
        Prepare(typeof(ProjectedOwner));
        RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(ProjectedValue));
        TypeDescriptor.RegisterType<ProjectedValue>();
        var provider = new ProjectionProvider(TypeDescriptor.GetProvider(typeof(ProjectedValue)), typeof(FirstProjection));
        TypeDescriptor.AddProvider(provider, typeof(ProjectedValue));
        try
        {
            var descriptor = DependencyPropertyDescriptor.FromProperty(ProjectedOwner.ValueProperty, typeof(Target));
            await Assert.That(((DescriptionAttribute)descriptor.Attributes[typeof(DescriptionAttribute)]!).Description).IsEqualTo("first projection");
            await Assert.That(descriptor.Category).IsEqualTo("getter category");
            provider.Projection = typeof(SecondProjection);
            TypeDescriptor.Refresh(typeof(ProjectedValue));
            TypeDescriptor.Refresh(typeof(Target));
            var refreshed = DependencyPropertyDescriptor.FromProperty(ProjectedOwner.ValueProperty, typeof(Target));
            await Assert.That(((DescriptionAttribute)refreshed.Attributes[typeof(DescriptionAttribute)]!).Description).IsEqualTo("second projection");
            await Assert.That(refreshed.Category).IsEqualTo("getter category");
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(ProjectedValue));
            TypeDescriptor.Refresh(typeof(Target));
        }

        var restored = DependencyPropertyDescriptor.FromProperty(ProjectedOwner.ValueProperty, typeof(Target));
        await Assert.That(((DescriptionAttribute)restored.Attributes[typeof(DescriptionAttribute)]!).Description).IsEqualTo("original value");
    }

    /// <summary>The exact provider projection is queried again after an attribute lookup fails.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomTypeProjectionAttributesRetryAfterFailure()
    {
        const int expectedQueriesAfterRetry = 2;
        Prepare(typeof(CustomProjectionOwner));
        RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(CustomProjectionValue));
        TypeDescriptor.RegisterType<CustomProjectionValue>();
        var projection = new AttributeProjection(typeof(CustomProjectionValue));
        var provider = new ProjectionProvider(TypeDescriptor.GetProvider(typeof(CustomProjectionValue)), projection);
        TypeDescriptor.AddProvider(provider, typeof(CustomProjectionValue));
        try
        {
            var descriptor = DependencyPropertyDescriptor.FromProperty(CustomProjectionOwner.ValueProperty, typeof(Target));
            await Assert.That(() => descriptor.Attributes).Throws<InvalidOperationException>();
            await Assert.That(projection.AttributeQueries).IsEqualTo(1);
            await Assert.That(((DescriptionAttribute)descriptor.Attributes[typeof(DescriptionAttribute)]!).Description).IsEqualTo("custom projection");
            await Assert.That(projection.AttributeQueries).IsEqualTo(expectedQueriesAfterRetry);
            _ = descriptor.Attributes;
            await Assert.That(projection.AttributeQueries).IsEqualTo(expectedQueriesAfterRetry);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(CustomProjectionValue));
            TypeDescriptor.Refresh(typeof(Target));
        }
    }

    /// <summary>Registers the framework and owner inputs used by getter discovery.</summary>
    /// <param name="owner">The attached owner.</param>
    private static void Prepare(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors | DynamicallyAccessedMemberTypes.PublicParameterlessConstructor |
            DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicMethods)] Type owner)
    {
        RuntimeTypeRegistry.RegisterInitializer(typeof(DependencyObject));
        RuntimeTypeRegistry.RegisterInitializer(typeof(System.Windows.Threading.DispatcherObject));
        RuntimeTypeRegistry.RegisterInitializer(typeof(Target));
        RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(DependencyObject));
        RuntimeTypeRegistration<Target>.RegisterConverter();
        RuntimeTypeRegistry.RegisterInitializer(owner);
        RuntimeTypeRegistry.RegisterReflectionTypeInput(owner);
        RuntimeTypeRegistry.RegisterPublicMethodLookup(owner);
    }

    /// <summary>A getter-only owner used to retry missing inputs.</summary>
    public static class RetryOwner
    {
        /// <summary>The attached identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("Value", typeof(RetryValue), typeof(RetryOwner));

        /// <summary>Gets the attached value.</summary>
        /// <param name="target">The target.</param>
        /// <returns>The attached value.</returns>
        public static RetryValue GetValue(DependencyObject target) => (RetryValue)target.GetValue(ValueProperty);
    }

    /// <summary>A getter-only owner used with current provider projections.</summary>
    public static class ProjectedOwner
    {
        /// <summary>The attached identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("Value", typeof(ProjectedValue), typeof(ProjectedOwner));

        /// <summary>Gets the attached value.</summary>
        /// <param name="target">The target.</param>
        /// <returns>The attached value.</returns>
        [System.ComponentModel.Category("getter category")]
        public static ProjectedValue GetValue(DependencyObject target) => (ProjectedValue)target.GetValue(ValueProperty);
    }

    /// <summary>A getter-only owner used with a custom type projection.</summary>
    public static class CustomProjectionOwner
    {
        /// <summary>The attached identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("Value", typeof(CustomProjectionValue), typeof(CustomProjectionOwner));

        /// <summary>Gets the attached value.</summary>
        /// <param name="target">The target.</param>
        /// <returns>The attached value.</returns>
        public static CustomProjectionValue GetValue(DependencyObject target) => (CustomProjectionValue)target.GetValue(ValueProperty);
    }

    /// <summary>A value whose attributes are supplied by a custom projection.</summary>
    public sealed class CustomProjectionValue
    {
        /// <summary>Gets or sets the test value.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>A target independent of the attached owners.</summary>
    public sealed class Target : DependencyObject;

    /// <summary>A value requiring explicit reflection input.</summary>
    [Description("registered value")]
    public sealed class RetryValue
    {
        /// <summary>Gets or sets the test value.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>A value whose current reflection projection changes.</summary>
    [Description("original value")]
    public sealed class ProjectedValue
    {
        /// <summary>Gets or sets the test value.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>The first attributed reflection projection.</summary>
    [Description("first projection")]
    [System.ComponentModel.Category("projection category")]
    public sealed class FirstProjection
    {
        /// <summary>Gets or sets the test value.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>The replacement attributed reflection projection.</summary>
    [Description("second projection")]
    [System.ComponentModel.Category("replacement category")]
    public sealed class SecondProjection
    {
        /// <summary>Gets or sets the test value.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>A projection that fails once, then supplies distinct attributes.</summary>
    /// <param name="type">The underlying type.</param>
    private sealed class AttributeProjection(Type type) : TypeDelegator(type)
    {
        /// <summary>Gets the number of attribute queries.</summary>
        internal int AttributeQueries { get; private set; }

        /// <inheritdoc/>
        public override object[] GetCustomAttributes(Type attributeType, bool inherit)
        {
            AttributeQueries++;
            if (AttributeQueries == 1)
            {
                throw new InvalidOperationException("Retry the projection attribute query.");
            }

            Attribute[] attributes = [new DescriptionAttribute("custom projection")];

            // The reflection extension requires an Attribute[] at runtime, while this override returns object[].
            return (object[])(object)attributes;
        }
    }

    /// <summary>Supplies a replaceable reflection projection.</summary>
    /// <param name="parent">The previous provider.</param>
    /// <param name="projection">The initial reflection type.</param>
    private sealed class ProjectionProvider(TypeDescriptionProvider parent, Type projection) : TypeDescriptionProvider(parent)
    {
        /// <summary>Gets or sets the current reflection type.</summary>
        internal Type Projection { get; set; } = projection;

        /// <inheritdoc/>
        public override Type GetReflectionType(Type objectType, object? instance) => Projection;
    }
}
