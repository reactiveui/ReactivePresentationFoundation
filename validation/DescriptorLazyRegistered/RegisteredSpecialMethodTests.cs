// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using RPF;

namespace DescriptorLazyRegistered;

/// <summary>Checks registered convention methods without reflection fallback.</summary>
[NotInParallel]
public sealed class RegisteredSpecialMethodTests
{
    /// <summary>A non-default property value.</summary>
    private const int InitialValue = 12;

    /// <summary>The direct reset convention value.</summary>
    private const int PublicResetValue = 91;

    /// <summary>The inherited reset convention value.</summary>
    private const int BaseResetValue = 73;

    /// <summary>The attached reset convention value.</summary>
    private const int AttachedResetValue = 65;

    /// <summary>The expected count of attempted projected lookups.</summary>
    private const int ProjectedLookupCount = 2;

    /// <summary>A type with no conventions retains ordinary dependency-property behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoConventionsUseDefaultBehavior()
    {
        Prepare();
        RuntimeTypeRegistry.RegisterInitializer(typeof(EmptyOwner));
        RuntimeTypeRegistration<EmptyOwner>.RegisterConverter();
        RuntimeTypeRegistry.RegisterSpecialMethodInput(typeof(EmptyOwner));
        RuntimeTypeRegistry.RegisterNoSpecialMethods(typeof(EmptyOwner));
        var owner = new EmptyOwner { Value = InitialValue };
        var descriptor = DependencyPropertyDescriptor.FromProperty(EmptyOwner.ValueProperty, typeof(EmptyOwner));
        await Assert.That(descriptor.ShouldSerializeValue(owner)).IsTrue();
        descriptor.ResetValue(owner);
        await Assert.That(owner.Value).IsEqualTo(0);
    }

    /// <summary>Registration failures are delayed until a convention is needed and remain retryable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectMethodsRetryAfterRegistration()
    {
        Prepare();
        RuntimeTypeRegistry.RegisterInitializer(typeof(PublicOwner));
        RuntimeTypeRegistration<PublicOwner>.RegisterConverter();
        var owner = new PublicOwner();
        var descriptor = DependencyPropertyDescriptor.FromProperty(PublicOwner.ValueProperty, typeof(PublicOwner));
        await Assert.That(descriptor.ShouldSerializeValue(owner)).IsFalse();
        owner.Value = InitialValue;
        await Assert.That(() => descriptor.ShouldSerializeValue(owner)).Throws<RuntimeTypeRegistrationException>();
        RuntimeTypeRegistry.RegisterSpecialMethodInput(typeof(PublicOwner));
        await Assert.That(() => descriptor.ShouldSerializeValue(owner)).Throws<RuntimeTypeRegistrationException>();
        RuntimeTypeRegistry.RegisterSpecialMethodLookup(typeof(PublicOwner));
        await Assert.That(descriptor.ShouldSerializeValue(owner)).IsFalse();
        await Assert.That(owner.SerializeCalls).IsEqualTo(1);
        descriptor.ResetValue(owner);
        await Assert.That(owner.ResetCalls).IsEqualTo(1);
        await Assert.That(owner.Value).IsEqualTo(PublicResetValue);
    }

    /// <summary>Private methods produce WPF errors only when the corresponding operation is used.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrivateMethodsFailWhenNeeded()
    {
        Prepare();
        RuntimeTypeRegistry.RegisterInitializer(typeof(PrivateOwner));
        RuntimeTypeRegistration<PrivateOwner>.RegisterConverter();
        RuntimeTypeRegistry.RegisterSpecialMethodInput(typeof(PrivateOwner));
        RuntimeTypeRegistry.RegisterSpecialMethodLookup(typeof(PrivateOwner));
        var owner = new PrivateOwner();
        var descriptor = DependencyPropertyDescriptor.FromProperty(PrivateOwner.ValueProperty, typeof(PrivateOwner));
        await Assert.That(descriptor.ShouldSerializeValue(owner)).IsFalse();
        owner.Value = InitialValue;
        await Assert.That(() => descriptor.ShouldSerializeValue(owner)).Throws<InvalidOperationException>();
        await Assert.That(() => descriptor.ShouldSerializeValue(owner)).Throws<InvalidOperationException>();
        await Assert.That(() => descriptor.ResetValue(owner)).Throws<InvalidOperationException>();
        await Assert.That(owner.Value).IsEqualTo(InitialValue);
        await Assert.That(owner.SerializeName).IsEqualTo("ShouldSerializeValue");
        await Assert.That(owner.ResetName).IsEqualTo("ResetValue");
    }

    /// <summary>Public instance conventions inherited from a registered base remain discoverable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InheritedPublicMethodsAreInvoked()
    {
        Prepare();
        RuntimeTypeRegistry.RegisterInitializer(typeof(DerivedOwner));
        RuntimeTypeRegistry.RegisterInitializer(typeof(BaseOwner));
        RuntimeTypeRegistration<BaseOwner>.RegisterConverter();
        RuntimeTypeRegistration<DerivedOwner>.RegisterConverter();
        RuntimeTypeRegistry.RegisterSpecialMethodInput(typeof(BaseOwner));
        RuntimeTypeRegistry.RegisterSpecialMethodLookup(typeof(BaseOwner));
        RuntimeTypeRegistry.RegisterSpecialMethodInput(typeof(DerivedOwner));
        RuntimeTypeRegistry.RegisterSpecialMethodLookup(typeof(DerivedOwner));
        var owner = new DerivedOwner { Value = InitialValue };
        var descriptor = DependencyPropertyDescriptor.FromProperty(BaseOwner.ValueProperty, typeof(DerivedOwner));
        await Assert.That(descriptor.ShouldSerializeValue(owner)).IsFalse();
        descriptor.ResetValue(owner);
        await Assert.That(owner.ResetCalls).IsEqualTo(1);
        await Assert.That(owner.Value).IsEqualTo(BaseResetValue);
    }

    /// <summary>Attached conventions receive the actual target through their static signatures.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedMethodsUseDependencyObjectParameter()
    {
        Prepare();
        RuntimeTypeRegistry.RegisterInitializer(typeof(Target));
        RuntimeTypeRegistration<Target>.RegisterConverter();
        RuntimeTypeRegistry.RegisterPublicMethodLookup(typeof(AttachedOwner));
        RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(AttachedOwner));
        RuntimeTypeRegistry.RegisterSpecialMethodInput(typeof(AttachedOwner));
        RuntimeTypeRegistry.RegisterSpecialMethodLookup(typeof(AttachedOwner));
        var target = new Target();
        target.SetValue(AttachedOwner.ValueProperty, InitialValue);
        var descriptor = DependencyPropertyDescriptor.FromProperty(AttachedOwner.ValueProperty, typeof(Target));
        await Assert.That(descriptor.IsAttached).IsTrue();
        await Assert.That(descriptor.ShouldSerializeValue(target)).IsFalse();
        descriptor.ResetValue(target);
        await Assert.That(target.ResetCalls).IsEqualTo(1);
        await Assert.That(target.GetValue(AttachedOwner.ValueProperty)).IsEqualTo(AttachedResetValue);
    }

    /// <summary>An exact provider projection must be registered and transient lookup failures can be retried.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProjectedMethodsRequireExactRegistrationAndRetry()
    {
        Prepare();
        RuntimeTypeRegistry.RegisterInitializer(typeof(ProjectedOwner));
        RuntimeTypeRegistration<ProjectedOwner>.RegisterConverter();
        RuntimeTypeRegistry.RegisterSpecialMethodInput(typeof(ProjectedOwner));
        RuntimeTypeRegistry.RegisterSpecialMethodLookup(typeof(ProjectedOwner));
        var owner = new ProjectedOwner { Value = InitialValue };
        var descriptor = DependencyPropertyDescriptor.FromProperty(ProjectedOwner.ValueProperty, typeof(ProjectedOwner));
        var projection = new MethodProjection(typeof(ProjectedOwner));
        var provider = new ProjectionProvider(TypeDescriptor.GetProvider(typeof(ProjectedOwner)), projection);
        TypeDescriptor.AddProvider(provider, typeof(ProjectedOwner));
        try
        {
            await Assert.That(() => descriptor.ShouldSerializeValue(owner)).Throws<RuntimeTypeRegistrationException>();
            RuntimeTypeRegistry.RegisterSpecialMethodLookup(projection);
            projection.Fail = true;
            await Assert.That(() => descriptor.ShouldSerializeValue(owner)).Throws<InvalidOperationException>();
            projection.Fail = false;
            await Assert.That(descriptor.ShouldSerializeValue(owner)).IsFalse();
            await Assert.That(projection.Calls).IsEqualTo(ProjectedLookupCount);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(ProjectedOwner));
        }
    }

    /// <summary>Registration rejects null identities.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistrationsRejectNull()
    {
        await Assert.That(static () => RuntimeTypeRegistry.RegisterSpecialMethodInput(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => RuntimeTypeRegistry.RegisterSpecialMethodLookup(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Registers framework initializers required by registered descriptor lookup.</summary>
    private static void Prepare()
    {
        RuntimeTypeRegistry.RegisterInitializer(typeof(DependencyObject));
        RuntimeTypeRegistry.RegisterInitializer(typeof(System.Windows.Threading.DispatcherObject));
    }

    /// <summary>An owner supplying static attached conventions.</summary>
    public static class AttachedOwner
    {
        /// <summary>The attached identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("Value", typeof(int), typeof(AttachedOwner));

        /// <summary>Gets the attached value.</summary>
        /// <param name="target">The target.</param>
        /// <returns>The local value.</returns>
        public static int GetValue(DependencyObject target) => (int)target.GetValue(ValueProperty);

        /// <summary>Rejects attached serialization for a nonzero value.</summary>
        /// <param name="target">The target.</param>
        /// <returns>Whether the value is zero.</returns>
        public static bool ShouldSerializeValue(DependencyObject target) => GetValue(target) == 0;

        /// <summary>Resets the supplied target.</summary>
        /// <param name="target">The target.</param>
        public static void ResetValue(DependencyObject target)
        {
            ((Target)target).ResetCalls++;
            target.SetValue(ValueProperty, AttachedResetValue);
        }
    }

    /// <summary>An owner with no reset or serialization conventions.</summary>
    public sealed class EmptyOwner : DependencyObject
    {
        /// <summary>The property identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(EmptyOwner));

        /// <summary>Gets or sets the value.</summary>
        public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    }

    /// <summary>An owner exposing public instance convention methods.</summary>
    public sealed class PublicOwner : DependencyObject
    {
        /// <summary>The property identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(PublicOwner));

        /// <summary>Gets or sets the value.</summary>
        public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>Gets the serialization call count.</summary>
        public int SerializeCalls { get; private set; }

        /// <summary>Gets the reset call count.</summary>
        public int ResetCalls { get; private set; }

        /// <summary>Counts calls and rejects serialization.</summary>
        /// <returns>Whether the value is zero.</returns>
        public bool ShouldSerializeValue()
        {
            SerializeCalls++;
            return Value == 0;
        }

        /// <summary>Resets using the convention instead of clearing the local value.</summary>
        public void ResetValue()
        {
            ResetCalls++;
            Value = PublicResetValue;
        }
    }

    /// <summary>An owner with invalid private conventions.</summary>
    public sealed class PrivateOwner : DependencyObject
    {
        /// <summary>The property identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(PrivateOwner));

        /// <summary>Gets or sets the value.</summary>
        public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>Gets the deliberately private serialization convention name.</summary>
        public string SerializeName => nameof(ShouldSerializeValue);

        /// <summary>Gets the deliberately private reset convention name.</summary>
        public string ResetName => nameof(ResetValue);

        /// <summary>The invalid serialization convention.</summary>
        /// <returns>Whether the value is zero.</returns>
        private bool ShouldSerializeValue() => Value == 0;

        /// <summary>The invalid reset convention.</summary>
        private void ResetValue() => Value = 0;
    }

    /// <summary>A base owner supplying inherited conventions.</summary>
    public class BaseOwner : DependencyObject
    {
        /// <summary>The property identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(BaseOwner));

        /// <summary>Gets or sets the value.</summary>
        public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>Gets the reset call count.</summary>
        public int ResetCalls { get; private set; }

        /// <summary>Rejects serialization.</summary>
        /// <returns>Whether the value is zero.</returns>
        public bool ShouldSerializeValue() => Value == 0;

        /// <summary>Resets through an inherited convention.</summary>
        public void ResetValue()
        {
            ResetCalls++;
            Value = BaseResetValue;
        }
    }

    /// <summary>A derived component retaining its base property wrapper.</summary>
    public sealed class DerivedOwner : BaseOwner;

    /// <summary>An attached-property target.</summary>
    public sealed class Target : DependencyObject
    {
        /// <summary>Gets or sets the observed reset count.</summary>
        public int ResetCalls { get; set; }
    }

    /// <summary>An owner whose reflection type is projected by a provider.</summary>
    public sealed class ProjectedOwner : DependencyObject
    {
        /// <summary>The property identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(ProjectedOwner));

        /// <summary>Gets or sets the value.</summary>
        public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>Rejects serialization through the projected method.</summary>
        /// <returns>Whether the value is zero.</returns>
        public bool ShouldSerializeValue() => Value == 0;
    }

    /// <summary>A reflection projection with a transient convention lookup failure.</summary>
    /// <param name="underlying">The runtime owner.</param>
    private sealed class MethodProjection(Type underlying) : TypeDelegator(underlying)
    {
        /// <summary>Gets or sets whether method lookup fails.</summary>
        internal bool Fail { get; set; }

        /// <summary>Gets the method lookup count.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        protected override MethodInfo? GetMethodImpl(string name, BindingFlags bindingAttr, Binder? binder, CallingConventions callConvention, Type[]? types, ParameterModifier[]? modifiers)
        {
            Calls++;
            return Fail ? throw new InvalidOperationException("Transient convention lookup failure.") : base.GetMethodImpl(name, bindingAttr, binder, callConvention, types, modifiers);
        }
    }

    /// <summary>Supplies an exact custom reflection type.</summary>
    /// <param name="parent">The previous provider.</param>
    /// <param name="projection">The projected type.</param>
    private sealed class ProjectionProvider(TypeDescriptionProvider parent, Type projection) : TypeDescriptionProvider(parent)
    {
        /// <inheritdoc/>
        public override Type GetReflectionType(Type objectType, object? instance) => projection;
    }
}
