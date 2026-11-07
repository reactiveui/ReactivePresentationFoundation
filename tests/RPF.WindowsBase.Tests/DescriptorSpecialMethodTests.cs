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
