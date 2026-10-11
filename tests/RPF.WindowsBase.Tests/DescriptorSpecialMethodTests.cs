// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Preserves native reset/serialization method selection and demand timing.</summary>
[NotInParallel]
public sealed partial class DescriptorSpecialMethodTests
{
    /// <summary>The local assignment.</summary>
    private const int Input = 7;

    /// <summary>The custom reset result.</summary>
    private const int ResetResult = 4;

    /// <summary>The selected derived-parameter overload.</summary>
    private const string Derived = "derived";

    /// <summary>The exact dependency-object overload marker.</summary>
    private const string Exact = "exact";

    /// <summary>Serialization is gated by local state before invoking the custom method, while reset remains custom.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalStateGatesSerializationAndCustomResetRuns()
    {
        var owner = new SpecialOwner();
        var descriptor = DependencyPropertyDescriptor.FromProperty(SpecialOwner.ValueProperty, typeof(SpecialOwner));
        await Assert.That(descriptor.ShouldSerializeValue(owner)).IsFalse();
        await Assert.That(owner.Queries).IsEqualTo(0);
        owner.Value = Input;
        await Assert.That(descriptor.ShouldSerializeValue(owner)).IsFalse();
        await Assert.That(descriptor.CanResetValue(owner)).IsFalse();
        owner.Allow = true;
        await Assert.That(descriptor.ShouldSerializeValue(owner)).IsTrue();
        descriptor.ResetValue(owner);
        await Assert.That(owner.Value).IsEqualTo(ResetResult);
        await Assert.That(owner.Resets).IsEqualTo(1);
    }

    /// <summary>The real native overload order chooses the derived declaration in this owner shape.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedOverloadsRetainNativeSelection()
    {
        var owner = new DerivedTarget();
        owner.SetValue(Overloaded.FooProperty, Input);
        var descriptor = DependencyPropertyDescriptor.FromProperty(Overloaded.FooProperty, typeof(DerivedTarget));
        await Assert.That(descriptor.ShouldSerializeValue(owner)).IsFalse();
        await Assert.That(owner.Queried).IsEqualTo(Derived);
        descriptor.ResetValue(owner);
        await Assert.That(owner.ResetSelection).IsEqualTo(Derived);
    }

    /// <summary>Nonpublic serialization methods fail only after local state demands their lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrivateSpecialMethodsRejectOnlyWhenDemanded()
    {
        var owner = new HiddenOwner();
        var descriptor = DependencyPropertyDescriptor.FromProperty(HiddenOwner.ValueProperty, typeof(HiddenOwner));
        await Assert.That(descriptor.ShouldSerializeValue(owner)).IsFalse();
        await Assert.That(Capture(() => descriptor.ResetValue(owner))).IsTypeOf<InvalidOperationException>();
        owner.Value = Input;
        await Assert.That(Capture(() => descriptor.ShouldSerializeValue(owner))).IsTypeOf<InvalidOperationException>();
        await Assert.That(owner.ResetName).IsEqualTo("ResetValue");
        await Assert.That(owner.SerializeName).IsEqualTo("ShouldSerializeValue");
    }

    /// <summary>Successful lookups retain their original method after the provider changes its reflection type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SpecialMethodsAreCachedIndependently()
    {
        var provider = new MutableReflectionProvider(TypeDescriptor.GetProvider(typeof(CacheOwner)));
        TypeDescriptor.AddProvider(provider, typeof(CacheOwner));
        try
        {
            var target = new DependencyObject();
            var descriptor = DependencyPropertyDescriptor.FromProperty(CacheOwner.FooProperty, typeof(DependencyObject));
            target.SetValue(CacheOwner.FooProperty, Input);
            var firstSerialize = descriptor.ShouldSerializeValue(target);
            var afterFirst = provider.Calls;
            provider.ReflectionOwner = typeof(CacheAlternate);
            var secondSerialize = descriptor.ShouldSerializeValue(target);
            var afterSecond = provider.Calls;
            descriptor.ResetValue(target);
            var firstReset = (int)target.GetValue(CacheOwner.FooProperty);
            var afterReset = provider.Calls;
            provider.ReflectionOwner = typeof(CacheOwner);
            descriptor.ResetValue(target);
            var secondReset = (int)target.GetValue(CacheOwner.FooProperty);

            await Assert.That(firstSerialize).IsFalse();
            await Assert.That(secondSerialize).IsFalse();
            await Assert.That(afterSecond).IsEqualTo(afterFirst);
            await Assert.That(firstReset).IsEqualTo(AlternateReset);
            await Assert.That(secondReset).IsEqualTo(AlternateReset);
            await Assert.That(provider.Calls).IsEqualTo(afterReset);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(CacheOwner));
        }
    }

    /// <summary>Missing convention methods remain absent on a retained descriptor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingSpecialMethodsAreCached()
    {
        var provider = new MutableReflectionProvider(TypeDescriptor.GetProvider(typeof(CacheOwner)));
        TypeDescriptor.AddProvider(provider, typeof(CacheOwner));
        try
        {
            var target = new DependencyObject();
            var descriptor = DependencyPropertyDescriptor.FromProperty(CacheOwner.FooProperty, typeof(DependencyObject));
            provider.ReflectionOwner = typeof(CacheEmpty);
            target.SetValue(CacheOwner.FooProperty, Input);
            var firstSerialize = descriptor.ShouldSerializeValue(target);
            descriptor.ResetValue(target);
            var afterFirst = provider.Calls;
            provider.ReflectionOwner = typeof(CacheOwner);
            target.SetValue(CacheOwner.FooProperty, Input);
            var secondSerialize = descriptor.ShouldSerializeValue(target);
            descriptor.ResetValue(target);

            await Assert.That(firstSerialize).IsTrue();
            await Assert.That(secondSerialize).IsTrue();
            await Assert.That((int)target.GetValue(CacheOwner.FooProperty)).IsEqualTo(0);
            await Assert.That(provider.Calls).IsEqualTo(afterFirst);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(CacheOwner));
        }
    }

    /// <summary>A serialization convention with the wrong return type remains ignored after a provider change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonBooleanSerializationMethodIsCachedAsAbsent()
    {
        var provider = new MutableReflectionProvider(TypeDescriptor.GetProvider(typeof(CacheOwner)));
        TypeDescriptor.AddProvider(provider, typeof(CacheOwner));
        try
        {
            var target = new DependencyObject();
            var descriptor = DependencyPropertyDescriptor.FromProperty(CacheOwner.FooProperty, typeof(DependencyObject));
            target.SetValue(CacheOwner.FooProperty, Input);
            provider.ReflectionOwner = typeof(CacheWrongReturn);
            var first = descriptor.ShouldSerializeValue(target);
            var afterFirst = provider.Calls;
            provider.ReflectionOwner = typeof(CacheOwner);
            var second = descriptor.ShouldSerializeValue(target);

            await Assert.That(first).IsTrue();
            await Assert.That(second).IsTrue();
            await Assert.That(provider.Calls).IsEqualTo(afterFirst);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(CacheOwner));
        }
    }

    /// <summary>A projected Boolean reflection type controls the convention method's return-type check.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SerializationUsesProjectedBooleanType()
    {
        var provider = new BooleanReflectionProvider(TypeDescriptor.GetProvider(typeof(bool))) { ReflectionType = typeof(int) };
        TypeDescriptor.AddProvider(provider, typeof(bool));
        try
        {
            TypeDescriptor.Refresh(typeof(DependencyObject));
            var target = new DependencyObject();
            var descriptor = DependencyPropertyDescriptor.FromProperty(CacheOwner.FooProperty, typeof(DependencyObject));
            target.SetValue(CacheOwner.FooProperty, Input);
            var result = descriptor.ShouldSerializeValue(target);

            await Assert.That(result).IsTrue();
            await Assert.That(provider.Calls).IsGreaterThan(0);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(bool));
            TypeDescriptor.Refresh(typeof(DependencyObject));
        }
    }

    /// <summary>An outer lookup must retain a convention method published by a nested lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantBooleanProjectionRetainsNestedMethod()
    {
        var provider = new BooleanReflectionProvider(TypeDescriptor.GetProvider(typeof(bool))) { ReflectionType = typeof(int) };
        TypeDescriptor.AddProvider(provider, typeof(bool));
        try
        {
            TypeDescriptor.Refresh(typeof(DependencyObject));
            var target = new DependencyObject();
            var descriptor = DependencyPropertyDescriptor.FromProperty(CacheOwner.FooProperty, typeof(DependencyObject));
            target.SetValue(CacheOwner.FooProperty, Input);
            var nested = true;
            provider.OnLookup = () =>
            {
                provider.OnLookup = null;
                provider.ReflectionType = typeof(bool);
                nested = descriptor.ShouldSerializeValue(target);
            };
            var outer = descriptor.ShouldSerializeValue(target);
            var afterLookup = provider.Calls;
            var repeat = descriptor.ShouldSerializeValue(target);

            await Assert.That(nested).IsFalse();
            await Assert.That(outer).IsFalse();
            await Assert.That(repeat).IsFalse();
            await Assert.That(provider.Calls).IsEqualTo(afterLookup);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(bool));
            TypeDescriptor.Refresh(typeof(DependencyObject));
        }
    }

    /// <summary>A projected return type can select a method whose result cannot be cast to Boolean.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProjectedBooleanCanSelectNonBooleanResult()
    {
        var ownerProvider = new MutableReflectionProvider(TypeDescriptor.GetProvider(typeof(CacheOwner)));
        var booleanProvider = new BooleanReflectionProvider(TypeDescriptor.GetProvider(typeof(bool))) { ReflectionType = typeof(int) };
        TypeDescriptor.AddProvider(ownerProvider, typeof(CacheOwner));
        TypeDescriptor.AddProvider(booleanProvider, typeof(bool));
        try
        {
            TypeDescriptor.Refresh(typeof(DependencyObject));
            var target = new DependencyObject();
            var descriptor = DependencyPropertyDescriptor.FromProperty(CacheOwner.FooProperty, typeof(DependencyObject));
            target.SetValue(CacheOwner.FooProperty, Input);
            ownerProvider.ReflectionOwner = typeof(CacheWrongReturn);
            var first = Capture(() => descriptor.ShouldSerializeValue(target));
            var afterFirst = booleanProvider.Calls;
            var second = Capture(() => descriptor.ShouldSerializeValue(target));

            await Assert.That(first).IsTypeOf<InvalidCastException>();
            await Assert.That(second).IsTypeOf<InvalidCastException>();
            await Assert.That(booleanProvider.Calls).IsEqualTo(afterFirst);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(ownerProvider, typeof(CacheOwner));
            TypeDescriptor.RemoveProvider(booleanProvider, typeof(bool));
            TypeDescriptor.Refresh(typeof(DependencyObject));
        }
    }

    /// <summary>A failed Boolean projection leaves convention discovery available for retry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedBooleanProjectionCanRetry()
    {
        var provider = new BooleanReflectionProvider(TypeDescriptor.GetProvider(typeof(bool)));
        TypeDescriptor.AddProvider(provider, typeof(bool));
        try
        {
            TypeDescriptor.Refresh(typeof(DependencyObject));
            var target = new DependencyObject();
            var descriptor = DependencyPropertyDescriptor.FromProperty(CacheOwner.FooProperty, typeof(DependencyObject));
            target.SetValue(CacheOwner.FooProperty, Input);
            provider.OnLookup = static () => throw new InvalidOperationException("projection failed");
            var failure = Capture(() => descriptor.ShouldSerializeValue(target));
            provider.OnLookup = null;
            var result = descriptor.ShouldSerializeValue(target);

            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
            await Assert.That(result).IsFalse();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(bool));
            TypeDescriptor.Refresh(typeof(DependencyObject));
        }
    }

    /// <summary>Unrelated refreshes preserve the shared Boolean type until a dependency-object type refreshes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BooleanProjectionCacheFollowsDependencyObjectRefresh()
    {
        _ = CacheOwner.FooProperty;
        _ = CacheOwner.BarProperty;
        _ = CacheOwner.BazProperty;
        var provider = new BooleanReflectionProvider(TypeDescriptor.GetProvider(typeof(bool))) { ReflectionType = typeof(int) };
        TypeDescriptor.AddProvider(provider, typeof(bool));
        try
        {
            TypeDescriptor.Refresh(typeof(DependencyObject));
            var target = new DependencyObject();
            target.SetValue(CacheOwner.FooProperty, Input);
            target.SetValue(CacheOwner.BarProperty, Input);
            target.SetValue(CacheOwner.BazProperty, Input);
            var firstDescriptor = DependencyPropertyDescriptor.FromProperty(CacheOwner.FooProperty, typeof(DependencyObject));
            var first = firstDescriptor.ShouldSerializeValue(target);
            var initialCalls = provider.Calls;
            provider.ReflectionType = typeof(bool);
            TypeDescriptor.Refresh(typeof(bool));
            var second = DependencyPropertyDescriptor.FromProperty(CacheOwner.BarProperty, typeof(DependencyObject)).ShouldSerializeValue(target);
            var callsAfterUnrelatedRefresh = provider.Calls;
            TypeDescriptor.Refresh(typeof(DependencyObject));
            var third = DependencyPropertyDescriptor.FromProperty(CacheOwner.BazProperty, typeof(DependencyObject)).ShouldSerializeValue(target);
            var retained = firstDescriptor.ShouldSerializeValue(target);

            await Assert.That(first).IsTrue();
            await Assert.That(second).IsTrue();
            await Assert.That(callsAfterUnrelatedRefresh).IsEqualTo(initialCalls);
            await Assert.That(third).IsFalse();
            await Assert.That(provider.Calls).IsGreaterThan(callsAfterUnrelatedRefresh);
            await Assert.That(retained).IsTrue();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(bool));
            TypeDescriptor.Refresh(typeof(DependencyObject));
        }
    }

    /// <summary>Attached methods use the projected dependency-object reflection type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedSpecialMethodsUseProjectedDependencyObjectType()
    {
        var provider = new DependencyObjectReflectionProvider(TypeDescriptor.GetProvider(typeof(DependencyObject))) { ReflectionType = typeof(object) };
        TypeDescriptor.AddProvider(provider, typeof(DependencyObject));
        try
        {
            var target = new DependencyObject();
            var descriptor = DependencyPropertyDescriptor.FromProperty(BroadOwner.FooProperty, typeof(DependencyObject));
            target.SetValue(BroadOwner.FooProperty, Input);
            var serialize = descriptor.ShouldSerializeValue(target);
            descriptor.ResetValue(target);

            await Assert.That(serialize).IsFalse();
            await Assert.That((int)target.GetValue(BroadOwner.FooProperty)).IsEqualTo(AlternateReset);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(DependencyObject));
        }
    }

    /// <summary>A selected narrower convention method rejects an incompatible actual target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProjectedNarrowSpecialMethodsRejectIncompatibleTarget()
    {
        var provider = new DependencyObjectReflectionProvider(TypeDescriptor.GetProvider(typeof(DependencyObject))) { ReflectionType = typeof(DerivedTarget) };
        TypeDescriptor.AddProvider(provider, typeof(DependencyObject));
        try
        {
            TypeDescriptor.Refresh(typeof(DependencyObject));
            var target = new DependencyObject();
            var descriptor = DependencyPropertyDescriptor.FromProperty(NarrowOwner.FooProperty, typeof(DependencyObject));
            target.SetValue(NarrowOwner.FooProperty, Input);
            var serializeFailure = Capture(() => descriptor.ShouldSerializeValue(target));
            var resetFailure = Capture(() => descriptor.ResetValue(target));

            await Assert.That(serializeFailure).IsTypeOf<ArgumentException>();
            await Assert.That(resetFailure).IsTypeOf<ArgumentException>();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(DependencyObject));
            TypeDescriptor.Refresh(typeof(DependencyObject));
        }
    }

    /// <summary>The projected dependency-object type follows the same targeted refresh boundary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DependencyObjectProjectionCacheFollowsDependencyObjectRefresh()
    {
        _ = BroadOwner.FooProperty;
        _ = BroadOwner.BarProperty;
        _ = BroadOwner.BazProperty;
        var provider = new DependencyObjectReflectionProvider(TypeDescriptor.GetProvider(typeof(DependencyObject))) { ReflectionType = typeof(object) };
        TypeDescriptor.AddProvider(provider, typeof(DependencyObject));
        try
        {
            TypeDescriptor.Refresh(typeof(DependencyObject));
            var target = new DependencyObject();
            target.SetValue(BroadOwner.FooProperty, Input);
            target.SetValue(BroadOwner.BarProperty, Input);
            target.SetValue(BroadOwner.BazProperty, Input);
            var firstDescriptor = DependencyPropertyDescriptor.FromProperty(BroadOwner.FooProperty, typeof(DependencyObject));
            var first = firstDescriptor.ShouldSerializeValue(target);
            provider.ReflectionType = typeof(DependencyObject);
            TypeDescriptor.Refresh(typeof(bool));
            var second = DependencyPropertyDescriptor.FromProperty(BroadOwner.BarProperty, typeof(DependencyObject)).ShouldSerializeValue(target);
            TypeDescriptor.Refresh(typeof(DependencyObject));
            var third = DependencyPropertyDescriptor.FromProperty(BroadOwner.BazProperty, typeof(DependencyObject)).ShouldSerializeValue(target);
            var retained = firstDescriptor.ShouldSerializeValue(target);

            await Assert.That(first).IsFalse();
            await Assert.That(second).IsFalse();
            await Assert.That(third).IsTrue();
            await Assert.That(retained).IsFalse();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(DependencyObject));
            TypeDescriptor.Refresh(typeof(DependencyObject));
        }
    }

    /// <summary>A failed nonpublic lookup is retried after the provider changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedSpecialMethodLookupCanRetry()
    {
        var provider = new MutableReflectionProvider(TypeDescriptor.GetProvider(typeof(CacheOwner)));
        TypeDescriptor.AddProvider(provider, typeof(CacheOwner));
        try
        {
            var target = new DependencyObject();
            var descriptor = DependencyPropertyDescriptor.FromProperty(CacheOwner.FooProperty, typeof(DependencyObject));
            provider.ReflectionOwner = typeof(CacheHidden);
            var beforeDemand = provider.Calls;
            var beforeLocal = descriptor.ShouldSerializeValue(target);
            var afterNoLocal = provider.Calls;
            target.SetValue(CacheOwner.FooProperty, Input);
            var serializeFailure = Capture(() => descriptor.ShouldSerializeValue(target));
            var resetFailure = Capture(() => descriptor.ResetValue(target));
            provider.ReflectionOwner = typeof(CacheAlternate);
            var afterRetry = descriptor.ShouldSerializeValue(target);
            descriptor.ResetValue(target);

            await Assert.That(beforeLocal).IsFalse();
            await Assert.That(afterNoLocal).IsEqualTo(beforeDemand);
            await Assert.That(serializeFailure).IsTypeOf<InvalidOperationException>();
            await Assert.That(resetFailure).IsTypeOf<InvalidOperationException>();
            await Assert.That(afterRetry).IsTrue();
            await Assert.That((int)target.GetValue(CacheOwner.FooProperty)).IsEqualTo(AlternateReset);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(CacheOwner));
        }
    }

    /// <summary>Reentrant convention calls observe the method selected before the outer invocation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SpecialMethodCacheIsPublishedBeforeInvocation()
    {
        var provider = new MutableReflectionProvider(TypeDescriptor.GetProvider(typeof(CacheOwner)));
        TypeDescriptor.AddProvider(provider, typeof(CacheOwner));
        try
        {
            var target = new DependencyObject();
            var descriptor = DependencyPropertyDescriptor.FromProperty(CacheOwner.FooProperty, typeof(DependencyObject));
            target.SetValue(CacheOwner.FooProperty, Input);
            var nestedSerialize = true;
            provider.ReflectionOwner = typeof(CacheReentrant);
            CacheReentrant.OnSerialize = () =>
            {
                CacheReentrant.OnSerialize = null;
                provider.ReflectionOwner = typeof(CacheAlternate);
                nestedSerialize = descriptor.ShouldSerializeValue(target);
            };
            var outerSerialize = descriptor.ShouldSerializeValue(target);
            provider.ReflectionOwner = typeof(CacheReentrant);
            CacheReentrant.OnReset = () =>
            {
                CacheReentrant.OnReset = null;
                provider.ReflectionOwner = typeof(CacheAlternate);
                descriptor.ResetValue(target);
            };
            descriptor.ResetValue(target);

            await Assert.That(outerSerialize).IsFalse();
            await Assert.That(nestedSerialize).IsFalse();
            await Assert.That((int)target.GetValue(CacheOwner.FooProperty)).IsEqualTo(0);
        }
        finally
        {
            CacheReentrant.OnSerialize = null;
            CacheReentrant.OnReset = null;
            TypeDescriptor.RemoveProvider(provider, typeof(CacheOwner));
        }
    }

    /// <summary>Captures the observable lookup failure.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The failure, or null after success.</returns>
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
}
