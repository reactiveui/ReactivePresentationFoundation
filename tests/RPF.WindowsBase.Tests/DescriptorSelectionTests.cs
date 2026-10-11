// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native raw classification, reflection indirection and ignore-type metadata fallback.</summary>
[NotInParallel]
public sealed class DescriptorSelectionTests
{
    /// <summary>Ignore-type lookup preserves attached metadata when the target has no CLR wrapper.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingTargetWrapperUsesAttachedMetadata()
    {
        _ = MismatchedOwner.ValueProperty;
        await Assert.That(DependencyPropertyDescriptor.FromProperty(MismatchedOwner.ValueProperty, typeof(MismatchedOwner))).IsNull();
        var descriptor = DependencyPropertyDescriptor.FromName(nameof(MismatchedOwner.Value), typeof(MismatchedOwner), typeof(Target), true)!;
        await Assert.That(descriptor.IsAttached).IsFalse();
        await Assert.That(descriptor.ComponentType).IsEqualTo(typeof(Target));
        await Assert.That(descriptor.IsReadOnly).IsTrue();
        await Assert.That(DependencyPropertyDescriptor.FromName(nameof(MismatchedOwner.Value), typeof(MismatchedOwner), typeof(MismatchedOwner), true))
            .IsSameReferenceAs(descriptor);
    }

    /// <summary>Native attached method selection admits value parameter subtypes without routing storage through the setter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompatibleSetterParameterRetainsNativeStorage()
    {
        var descriptor = DependencyPropertyDescriptor.FromProperty(AccessorOwner.NarrowProperty, typeof(Target))!;
        await Assert.That(descriptor.IsReadOnly).IsFalse();
        var target = new Target();
        descriptor.SetValue(target, 1);
        await Assert.That(target.GetValue(AccessorOwner.NarrowProperty)).IsEqualTo(1);
        await Assert.That(AccessorOwner.SetterCalls).IsEqualTo(0);
    }

    /// <summary>Direct classification uses the actual target CLR property rather than its substituted reflection shape.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReflectionShapeCannotPromoteMismatchedPropertyToDirect()
    {
        _ = MismatchedOwner.ValueProperty;
        var provider = new ReflectionMapping(TypeDescriptor.GetProvider(typeof(MismatchedOwner)), typeof(MismatchedOwner), typeof(Shape));
        TypeDescriptor.AddProvider(provider, typeof(MismatchedOwner));
        try
        {
            await Assert.That(DependencyPropertyDescriptor.FromProperty(MismatchedOwner.ValueProperty, typeof(MismatchedOwner))).IsNull();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(MismatchedOwner));
        }
    }

    /// <summary>Attached getter matching honors the dependency-object reflection type and refreshes after provider removal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetterMatchingUsesMappedDependencyObjectType()
    {
        _ = AccessorOwner.ValueProperty;
        var provider = new ReflectionMapping(TypeDescriptor.GetProvider(typeof(DependencyObject)), typeof(DependencyObject), typeof(Target));
        TypeDescriptor.AddProvider(provider, typeof(DependencyObject));
        try
        {
            await Assert.That(DependencyPropertyDescriptor.FromProperty(AccessorOwner.ValueProperty, typeof(Target))).IsNull();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(DependencyObject));
        }

        await Assert.That(DependencyPropertyDescriptor.FromProperty(AccessorOwner.ValueProperty, typeof(Target))).IsNotNull();
    }

    /// <summary>Public accessor shapes used by the native selector.</summary>
    public static class AccessorOwner
    {
        /// <summary>The object-valued registration with a narrower setter parameter.</summary>
        public static readonly DependencyProperty NarrowProperty = DependencyProperty.RegisterAttached("Narrow", typeof(object), typeof(AccessorOwner));

        /// <summary>The ordinary dependency-object getter registration.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("Value", typeof(int), typeof(AccessorOwner));

        /// <summary>Gets the number of CLR setter invocations.</summary>
        public static int SetterCalls { get; private set; }

        /// <summary>Gets the object-valued property.</summary>
        /// <param name="owner">The actual target.</param>
        /// <returns>The stored value.</returns>
        public static object GetNarrow(DependencyObject owner) => owner.GetValue(NarrowProperty);

        /// <summary>Sets the legal narrowed CLR projection.</summary>
        /// <param name="owner">The actual target.</param>
        /// <param name="value">The projected value.</param>
        public static void SetNarrow(DependencyObject owner, string value)
        {
            SetterCalls++;
            owner.SetValue(NarrowProperty, value);
        }

        /// <summary>Gets the ordinary attached property.</summary>
        /// <param name="owner">The actual target.</param>
        /// <returns>The stored value.</returns>
        public static int GetValue(DependencyObject owner) => (int)owner.GetValue(ValueProperty);
    }

    /// <summary>A registered owner with an intentionally mismatched CLR property type.</summary>
    public sealed class MismatchedOwner : DependencyObject
    {
        /// <summary>The integer dependency identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(MismatchedOwner));

        /// <summary>Gets the independent string CLR projection.</summary>
        public string Value => "projection";
    }

    /// <summary>A target without the registered owner's Value wrapper.</summary>
    public sealed class Target : DependencyObject
    {
        /// <summary>Gets an ordinary unrelated component property.</summary>
        public int Other => 0;
    }

    /// <summary>An alternate reflection shape with a matching integer property.</summary>
    public sealed class Shape
    {
        /// <summary>Gets the artificial matching property.</summary>
        public int Value => 0;
    }

    /// <summary>Substitutes only a selected reflection type while composing ordinary component metadata.</summary>
    /// <param name="parent">The preceding provider.</param>
    /// <param name="original">The selected actual type.</param>
    /// <param name="reflection">The substituted reflection shape.</param>
    private sealed class ReflectionMapping(TypeDescriptionProvider parent, Type original, Type reflection) : TypeDescriptionProvider(parent)
    {
        /// <inheritdoc/>
        public override Type GetReflectionType(Type objectType, object? instance) => objectType == original ? reflection : base.GetReflectionType(objectType, instance);
    }
}
