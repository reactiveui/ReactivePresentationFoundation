// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using MS.Internal.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks descriptors against the native WPF component-model contract.</summary>
public sealed partial class DependencyPropertyDescriptorTests
{
    /// <summary>The qualified component-model name of the first attached test property.</summary>
    private const string TypeKeyFirstName = "TypeKeyOwner.First";

    /// <summary>Attached dependency and component property lookups return the same public descriptor.</summary>
    /// <param name="componentFirst">Whether the component descriptor is converted first.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AttachedLookupPathsShareDescriptor(bool componentFirst)
    {
        TypeDescriptor.Refresh(typeof(TypeKeyTarget));
        var target = new TypeKeyTarget();
        target.SetValue(TypeKeyOwner.FirstProperty, Input);
        var component = TypeDescriptor.GetProperties(target)[TypeKeyFirstName];
        await Assert.That(component).IsNotNull();
        var first = componentFirst
            ? DependencyPropertyDescriptor.FromProperty(component!)
            : DependencyPropertyDescriptor.FromProperty(TypeKeyOwner.FirstProperty, typeof(TypeKeyTarget));
        var second = componentFirst
            ? DependencyPropertyDescriptor.FromProperty(TypeKeyOwner.FirstProperty, typeof(TypeKeyTarget))
            : DependencyPropertyDescriptor.FromProperty(component!);

        await Assert.That(first).IsNotNull();
        await Assert.That(second).IsSameReferenceAs(first);
        await Assert.That(first!.GetValue(target)).IsEqualTo(Input);
        first.SetValue(target, Next);
        await Assert.That(target.GetValue(TypeKeyOwner.FirstProperty)).IsEqualTo(Next);
    }

    /// <summary>Refresh replaces current wrappers while retained component descriptors can be wrapped again.</summary>
    /// <param name="instanceRefresh">Whether to refresh the instance instead of its type.</param>
    /// <param name="staleFirst">Whether to wrap the old component before accessing the current one.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task AttachedLookupPathsAfterRefresh(bool instanceRefresh, bool staleFirst)
    {
        var target = new TypeKeyTarget();
        target.SetValue(TypeKeyOwner.FirstProperty, Input);
        var oldComponent = TypeDescriptor.GetProperties(target)[TypeKeyFirstName]!;
        var oldDescriptor = DependencyPropertyDescriptor.FromProperty(oldComponent)!;
        await Assert.That(DependencyPropertyDescriptor.FromProperty(TypeKeyOwner.FirstProperty, typeof(TypeKeyTarget))).IsSameReferenceAs(oldDescriptor);

        if (instanceRefresh)
        {
            TypeDescriptor.Refresh(target);
        }
        else
        {
            TypeDescriptor.Refresh(typeof(TypeKeyTarget));
        }

        var oldAgain = staleFirst ? DependencyPropertyDescriptor.FromProperty(oldComponent) : null;
        var currentComponent = TypeDescriptor.GetProperties(target)[TypeKeyFirstName]!;
        var current = DependencyPropertyDescriptor.FromProperty(currentComponent)!;
        oldAgain ??= DependencyPropertyDescriptor.FromProperty(oldComponent)!;
        await Assert.That(current).IsNotSameReferenceAs(oldDescriptor);
        await Assert.That(DependencyPropertyDescriptor.FromProperty(TypeKeyOwner.FirstProperty, typeof(TypeKeyTarget))).IsSameReferenceAs(current);
        await Assert.That(oldAgain).IsNotSameReferenceAs(oldDescriptor);
        await Assert.That(oldAgain).IsNotSameReferenceAs(current);
        await Assert.That(DependencyPropertyDescriptor.FromProperty(oldComponent)).IsSameReferenceAs(oldAgain);
        await Assert.That(oldDescriptor.GetValue(target)).IsEqualTo(Input);
        oldDescriptor.SetValue(target, Next);
        await Assert.That(current.GetValue(target)).IsEqualTo(Next);
    }

    /// <summary>An attached adapter's non-public converter remains unavailable through the public wrapper.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedNonPublicConverterReturnsNull()
    {
        var component = DependencyObjectProvider.GetAttachedDescriptor(TypeKeyOwner.ConvertedProperty, typeof(TypeKeyTarget));
        var descriptor = DependencyPropertyDescriptor.FromProperty(TypeKeyOwner.ConvertedProperty, typeof(TypeKeyTarget));
        await Assert.That(descriptor).IsNotNull();
        await Assert.That(component.Converter).IsTypeOf<NestedConverter>();
        await Assert.That(descriptor!.Converter).IsNull();
    }

    /// <summary>Pass-through provider changes retain WPF's attached wrapper identity and refresh behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedLookupPathsFollowProviderChanges()
    {
        var target = new TypeKeyTarget();
        target.SetValue(TypeKeyOwner.FirstProperty, Input);
        _ = TypeDescriptor.GetProperties(target)[TypeKeyFirstName];
        var initial = DependencyPropertyDescriptor.FromProperty(TypeKeyOwner.FirstProperty, typeof(TypeKeyTarget));
        var typeProvider = new PassthroughProvider(TypeDescriptor.GetProvider(typeof(TypeKeyTarget)));
        TypeDescriptor.AddProvider(typeProvider, typeof(TypeKeyTarget));
        try
        {
            var afterAdd = DependencyPropertyDescriptor.FromProperty(TypeKeyOwner.FirstProperty, typeof(TypeKeyTarget));
            await Assert.That(afterAdd).IsNotSameReferenceAs(initial);
            await Assert.That(DependencyPropertyDescriptor.FromProperty(TypeDescriptor.GetProperties(target)[TypeKeyFirstName]!)).IsSameReferenceAs(afterAdd);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(typeProvider, typeof(TypeKeyTarget));
        }

        var beforeInstance = DependencyPropertyDescriptor.FromProperty(TypeKeyOwner.FirstProperty, typeof(TypeKeyTarget));
        var instanceProvider = new PassthroughProvider(TypeDescriptor.GetProvider(target));
        TypeDescriptor.AddProvider(instanceProvider, target);
        try
        {
            await Assert.That(DependencyPropertyDescriptor.FromProperty(TypeKeyOwner.FirstProperty, typeof(TypeKeyTarget))).IsSameReferenceAs(beforeInstance);
            await Assert.That(DependencyPropertyDescriptor.FromProperty(TypeDescriptor.GetProperties(target)[TypeKeyFirstName]!)).IsSameReferenceAs(beforeInstance);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(instanceProvider, target);
        }

        var afterRemove = DependencyPropertyDescriptor.FromProperty(TypeKeyOwner.FirstProperty, typeof(TypeKeyTarget));
        await Assert.That(afterRemove).IsNotSameReferenceAs(beforeInstance);
        await Assert.That(DependencyPropertyDescriptor.FromProperty(TypeDescriptor.GetProperties(target)[TypeKeyFirstName]!)).IsSameReferenceAs(afterRemove);
    }

    /// <summary>Classification and attached adapters distinguish runtime types from equal delegators in either order.</summary>
    /// <param name="delegatorFirst">Whether to populate the caches with the delegator first.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ProjectedTypeCacheKeysFollowTypeOperator(bool delegatorFirst)
    {
        var property = delegatorFirst ? TypeKeyOwner.FirstProperty : TypeKeyOwner.SecondProperty;
        Type runtime = typeof(TypeKeyOwner);
        Type projected = new TypeDelegator(runtime);
        Type equivalentProjection = new TypeDelegator(runtime);
        var first = delegatorFirst ? projected : runtime;
        var second = delegatorFirst ? runtime : projected;

        var firstKind = DependencyObjectProvider.GetKind(property, first);
        var secondKind = DependencyObjectProvider.GetKind(property, second);
        var firstAdapter = DependencyObjectProvider.GetAttachedDescriptor(property, first);
        var secondAdapter = DependencyObjectProvider.GetAttachedDescriptor(property, second);

        await Assert.That(firstKind).IsNotSameReferenceAs(secondKind);
        await Assert.That(firstAdapter).IsNotSameReferenceAs(secondAdapter);
        await Assert.That(DependencyObjectProvider.GetKind(property, equivalentProjection)).IsSameReferenceAs(delegatorFirst ? firstKind : secondKind);
        await Assert.That(DependencyObjectProvider.GetAttachedDescriptor(property, equivalentProjection)).IsSameReferenceAs(delegatorFirst ? firstAdapter : secondAdapter);
    }

    /// <summary>Public attached descriptors retain WPF's projected type identity and directional equality.</summary>
    /// <param name="delegatorFirst">Whether the projected type is queried before its runtime type.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AttachedDescriptorKeysRespectProjectedType(bool delegatorFirst)
    {
        var property = delegatorFirst ? TypeKeyOwner.FirstProperty : TypeKeyOwner.SecondProperty;
        Type runtime = typeof(TypeKeyTarget);
        Type projection = new TypeDelegator(runtime);
        Type equivalent = new TypeDelegator(runtime);
        var first = delegatorFirst ? projection : runtime;
        var second = delegatorFirst ? runtime : projection;
        var firstDescriptor = DependencyPropertyDescriptor.FromProperty(property, first);
        var secondDescriptor = DependencyPropertyDescriptor.FromProperty(property, second);

        await Assert.That(firstDescriptor).IsNotNull();
        await Assert.That(secondDescriptor).IsNotNull();
        await Assert.That(firstDescriptor).IsNotSameReferenceAs(secondDescriptor);
        await Assert.That(firstDescriptor!.ComponentType).IsSameReferenceAs(first);
        await Assert.That(secondDescriptor!.ComponentType).IsSameReferenceAs(second);
        await Assert.That(DependencyPropertyDescriptor.FromProperty(property, equivalent)).IsSameReferenceAs(delegatorFirst ? firstDescriptor : secondDescriptor);
    }

    /// <summary>WPF compares the requested projected type to the cached type, including asymmetric equality.</summary>
    /// <param name="secondEquals">Whether the requested projection accepts the previously cached projection.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AttachedDescriptorKeysUseRequestedTypeEquality(bool secondEquals)
    {
        var property = secondEquals ? TypeKeyOwner.ThirdProperty : TypeKeyOwner.FourthProperty;
        Type first = new DirectionalType(typeof(TypeKeyTarget), !secondEquals);
        Type second = new DirectionalType(typeof(TypeKeyTarget), secondEquals);
        var firstDescriptor = DependencyPropertyDescriptor.FromProperty(property, first);
        var secondDescriptor = DependencyPropertyDescriptor.FromProperty(property, second);

        await Assert.That(firstDescriptor).IsNotNull();
        await Assert.That(secondDescriptor).IsNotNull();
        await Assert.That(ReferenceEquals(firstDescriptor, secondDescriptor)).IsEqualTo(secondEquals);
        if (secondEquals)
        {
            await Assert.That(DependencyPropertyDescriptor.FromProperty(property, first)).IsSameReferenceAs(firstDescriptor);
        }
        else
        {
            await Assert.That(firstDescriptor!.Equals(secondDescriptor)).IsFalse();
            await Assert.That(secondDescriptor!.Equals(firstDescriptor)).IsTrue();
            await Assert.That(firstDescriptor.ComponentType).IsSameReferenceAs(first);
            await Assert.That(secondDescriptor.ComponentType).IsSameReferenceAs(second);
        }
    }

    /// <summary>Supplies independent identities to exercise each cache insertion order.</summary>
    public sealed class TypeKeyOwner : DependencyObject
    {
        /// <summary>The first registration.</summary>
        internal static readonly DependencyProperty FirstProperty = DependencyProperty.RegisterAttached("First", typeof(int), typeof(TypeKeyOwner));

        /// <summary>The second registration.</summary>
        internal static readonly DependencyProperty SecondProperty = DependencyProperty.RegisterAttached("Second", typeof(int), typeof(TypeKeyOwner));

        /// <summary>The third registration.</summary>
        internal static readonly DependencyProperty ThirdProperty = DependencyProperty.RegisterAttached("Third", typeof(int), typeof(TypeKeyOwner));

        /// <summary>The fourth registration.</summary>
        internal static readonly DependencyProperty FourthProperty = DependencyProperty.RegisterAttached("Fourth", typeof(int), typeof(TypeKeyOwner));

        /// <summary>A registration with a nested converter type.</summary>
        internal static readonly DependencyProperty ConvertedProperty = DependencyProperty.RegisterAttached("Converted", typeof(int), typeof(TypeKeyOwner));

        /// <summary>Reads the first attached property.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>The property value.</returns>
        public static int GetFirst(DependencyObject target) => (int)target.GetValue(FirstProperty);

        /// <summary>Reads the second attached property.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>The property value.</returns>
        public static int GetSecond(DependencyObject target) => (int)target.GetValue(SecondProperty);

        /// <summary>Reads the third attached property.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>The property value.</returns>
        public static int GetThird(DependencyObject target) => (int)target.GetValue(ThirdProperty);

        /// <summary>Reads the fourth attached property.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>The property value.</returns>
        public static int GetFourth(DependencyObject target) => (int)target.GetValue(FourthProperty);

        /// <summary>Reads the property with a nested converter.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>The property value.</returns>
        [TypeConverter(typeof(NestedConverter))]
        public static int GetConverted(DependencyObject target) => (int)target.GetValue(ConvertedProperty);
    }

    /// <summary>Provides a derived target for attached-property lookup.</summary>
    public sealed class TypeKeyTarget : DependencyObject;

    /// <summary>A nested converter is not public according to <see cref="Type.IsPublic"/>.</summary>
    public sealed class NestedConverter : TypeConverter;

    /// <summary>A provider that forwards all metadata to the previous provider.</summary>
    /// <param name="parent">The preceding provider.</param>
    private sealed class PassthroughProvider(TypeDescriptionProvider parent) : TypeDescriptionProvider(parent);

    /// <summary>A projected type with deliberately directional equality, as in the WPF reference probe.</summary>
    /// <param name="underlying">The target CLR type.</param>
    /// <param name="equal">The equality result to report for another type.</param>
    private sealed class DirectionalType(Type underlying, bool equal) : TypeDelegator(underlying)
    {
        /// <inheritdoc/>
        public override bool Equals(Type? o) => equal;

        /// <inheritdoc/>
        public override bool Equals(object? o) => equal;

        /// <inheritdoc/>
        public override int GetHashCode() => UnderlyingSystemType.GetHashCode();
    }
}
