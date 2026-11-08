// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using RPF;

namespace DescriptorLazyRegistered;

/// <summary>Checks registered attached-accessor inputs and current provider projections.</summary>
[NotInParallel]
public sealed class RegisteredAccessorProjectionTests
{
    /// <summary>Getter discovery does not require the setter value input, and failed lookups retry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetterAndSetterInputsAreIndependentAndRetryable()
    {
        Prepare();
        RuntimeTypeRegistry.RegisterInitializer(typeof(InputOwner));
        RuntimeTypeRegistry.RegisterPublicMethodLookup(typeof(InputOwner));
        var property = InputOwner.ValueProperty;
        await Assert.That(() => DependencyPropertyDescriptor.FromProperty(property, typeof(Target))).Throws<RuntimeTypeRegistrationException>();
        RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(InputOwner));
        var descriptor = DependencyPropertyDescriptor.FromProperty(property, typeof(Target));
        await Assert.That(descriptor).IsNotNull();
        await Assert.That(descriptor.IsAttached).IsTrue();
        await Assert.That(() => descriptor.IsReadOnly).Throws<RuntimeTypeRegistrationException>();
        RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(InputValue));
        await Assert.That(descriptor.IsReadOnly).IsFalse();
    }

    /// <summary>Exact projected method registrations retry and value projections affect setter matching.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentProjectionsRequireExactMethodRegistration()
    {
        Prepare();
        RuntimeTypeRegistry.RegisterInitializer(typeof(ProjectedOwner));
        RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(ProjectedOwner));
        RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(ProjectedValue));
        RuntimeTypeRegistry.RegisterPublicMethodLookup(typeof(ProjectedOwner));
        TypeDescriptor.RegisterType<ProjectedOwner>();
        TypeDescriptor.RegisterType<ProjectedValue>();
        await Assert.That(new ProjectedOwner().Name).IsEqualTo("projected owner");
        var property = ProjectedOwner.ValueProperty;
        var projection = new MethodProjection(typeof(ProjectedOwner));
        var ownerProvider = new ProjectionProvider(TypeDescriptor.GetProvider(typeof(ProjectedOwner)), projection);
        var valueProvider = new ProjectionProvider(TypeDescriptor.GetProvider(typeof(ProjectedValue)), typeof(string));
        TypeDescriptor.AddProvider(ownerProvider, typeof(ProjectedOwner));
        try
        {
            await Assert.That(() => DependencyPropertyDescriptor.FromProperty(property, typeof(Target))).Throws<RuntimeTypeRegistrationException>();
            RuntimeTypeRegistry.RegisterPublicMethodLookup(projection);
            projection.Fail = true;
            await Assert.That(() => DependencyPropertyDescriptor.FromProperty(property, typeof(Target))).Throws<InvalidOperationException>();
            projection.Fail = false;
            var descriptor = DependencyPropertyDescriptor.FromProperty(property, typeof(Target));
            await Assert.That(descriptor).IsNotNull();
            await Assert.That(projection.Calls > 0).IsTrue();
            await Assert.That(descriptor.IsReadOnly).IsFalse();
            TypeDescriptor.AddProvider(valueProvider, typeof(ProjectedValue));
            try
            {
                TypeDescriptor.Refresh(typeof(ProjectedValue));
                TypeDescriptor.Refresh(typeof(Target));
                var projectedDescriptor = DependencyPropertyDescriptor.FromProperty(property, typeof(Target));
                await Assert.That(projectedDescriptor.IsReadOnly).IsTrue();
            }
            finally
            {
                TypeDescriptor.RemoveProvider(valueProvider, typeof(ProjectedValue));
            }

            TypeDescriptor.Refresh(typeof(Target));
            await Assert.That(DependencyPropertyDescriptor.FromProperty(property, typeof(Target)).IsReadOnly).IsFalse();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(ownerProvider, typeof(ProjectedOwner));
        }
    }

    /// <summary>Registers framework metadata used by attached descriptor discovery.</summary>
    private static void Prepare()
    {
        RuntimeTypeRegistry.RegisterInitializer(typeof(DependencyObject));
        RuntimeTypeRegistry.RegisterInitializer(typeof(System.Windows.Threading.DispatcherObject));
        RuntimeTypeRegistry.RegisterInitializer(typeof(Target));
        RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(DependencyObject));
        RuntimeTypeRegistration<Target>.RegisterConverter();
    }

    /// <summary>An attached owner used for input registration retry.</summary>
    public static class InputOwner
    {
        /// <summary>The attached identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("Value", typeof(InputValue), typeof(InputOwner));

        /// <summary>Gets the attached value.</summary>
        /// <param name="target">The target.</param>
        /// <returns>The attached value.</returns>
        public static InputValue GetValue(DependencyObject target) => (InputValue)target.GetValue(ValueProperty);

        /// <summary>Sets the attached value.</summary>
        /// <param name="target">The target.</param>
        /// <param name="value">The value.</param>
        public static void SetValue(DependencyObject target, InputValue value) => target.SetValue(ValueProperty, value);
    }

    /// <summary>An attached owner used for exact projection registration.</summary>
    public sealed class ProjectedOwner
    {
        /// <summary>The attached identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("Value", typeof(ProjectedValue), typeof(ProjectedOwner));

        /// <summary>Gets a marker for the registered owner type.</summary>
        public string Name => "projected owner";

        /// <summary>Gets the attached value.</summary>
        /// <param name="target">The target.</param>
        /// <returns>The attached value.</returns>
        public static ProjectedValue GetValue(DependencyObject target) => (ProjectedValue)target.GetValue(ValueProperty);

        /// <summary>Sets the attached value.</summary>
        /// <param name="target">The target.</param>
        /// <param name="value">The value.</param>
        public static void SetValue(DependencyObject target, ProjectedValue value) => target.SetValue(ValueProperty, value);
    }

    /// <summary>A target independent of attached owners.</summary>
    public sealed class Target : DependencyObject;

    /// <summary>A value with independently registered setter input.</summary>
    public sealed class InputValue
    {
        /// <summary>Gets or sets the test value.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>A value whose provider changes its setter signature projection.</summary>
    public sealed class ProjectedValue
    {
        /// <summary>Gets or sets the test value.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>A method projection with a retryable lookup failure.</summary>
    /// <param name="underlying">The reflected owner.</param>
    private sealed class MethodProjection(Type underlying) : TypeDelegator(underlying)
    {
        /// <summary>Gets or sets whether lookup fails.</summary>
        internal bool Fail { get; set; }

        /// <summary>Gets the number of method lookups.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        public override MethodInfo[] GetMethods(BindingFlags bindingAttr)
        {
            Calls++;
            return Fail ? throw new InvalidOperationException("Transient accessor lookup failure.") : base.GetMethods(bindingAttr);
        }
    }

    /// <summary>Supplies a provider-specific reflection projection.</summary>
    /// <param name="parent">The previous provider.</param>
    /// <param name="projection">The current reflection type.</param>
    private sealed class ProjectionProvider(TypeDescriptionProvider parent, Type projection) : TypeDescriptionProvider(parent)
    {
        /// <inheritdoc/>
        public override Type GetReflectionType(Type objectType, object? instance) => projection;
    }
}
