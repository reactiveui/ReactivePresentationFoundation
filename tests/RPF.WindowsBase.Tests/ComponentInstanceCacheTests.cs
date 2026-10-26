// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native per-instance metadata cache ownership independently of dependency-property values.</summary>
[NotInParallel]
public sealed class ComponentInstanceCacheTests
{
    /// <summary>The caller-owned cache key.</summary>
    private const string MarkerKey = "marker";

    /// <summary>A stable cache value.</summary>
    private const string MarkerValue = "cached";

    /// <summary>Mutable objects obtain independent stable Hashtables without public local-value entries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutableCacheIsSparseAndPerInstance()
    {
        var provider = TypeDescriptor.GetProvider(typeof(DependencyObject));
        var owner = new DependencyObject();
        var cache = provider.GetCache(owner)!;
        await Assert.That(cache.GetType()).IsEqualTo(typeof(Hashtable));
        await Assert.That(cache.Count).IsEqualTo(0);
        await Assert.That(provider.GetCache(owner)).IsSameReferenceAs(cache);
        await Assert.That(ReferenceEquals(cache, provider.GetCache(new DependencyObject()))).IsFalse();
        cache[MarkerKey] = owner;
        await Assert.That(provider.GetCache(owner)![MarkerKey]).IsSameReferenceAs(owner);
        await Assert.That(owner.GetLocalValueEnumerator().Count).IsEqualTo(0);
    }

    /// <summary>Sealing preserves an existing table without allocating a missing one, including on another thread.</summary>
    /// <param name="primed">Whether a cache exists before freezing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SealedCacheRetainsNativeAvailability(bool primed)
    {
        var provider = TypeDescriptor.GetProvider(typeof(DependencyObject));
        var owner = new CacheFreezable();
        var existing = primed ? provider.GetCache(owner) : null;
        owner.Freeze();
        var cache = provider.GetCache(owner);
        await Assert.That(cache).IsSameReferenceAs(existing);
        var crossThread = await Task.Run(() => provider.GetCache(owner));
        await Assert.That(crossThread).IsSameReferenceAs(existing);
        if (primed)
        {
            await Assert.That(cache).IsNotNull();
            cache![MarkerKey] = MarkerValue;
            await Assert.That(provider.GetCache(owner)![MarkerKey]).IsEqualTo(MarkerValue);
        }
        else
        {
            await Assert.That(cache).IsNull();
        }
    }

    /// <summary>Neither mutable nor frozen clone families inherit the source's auxiliary cache.</summary>
    /// <param name="current">Whether to use the current-value clone family.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CloneCachesHaveIndependentOwnership(bool current)
    {
        var provider = TypeDescriptor.GetProvider(typeof(DependencyObject));
        var source = new CacheFreezable();
        var sourceCache = provider.GetCache(source)!;
        sourceCache[MarkerKey] = source;
        var clone = current ? source.CloneCurrentValue() : source.Clone();
        var cloneCache = provider.GetCache(clone)!;
        await Assert.That(ReferenceEquals(sourceCache, cloneCache)).IsFalse();
        await Assert.That(cloneCache.Count).IsEqualTo(0);
        var frozen = current ? source.GetCurrentValueAsFrozen() : source.GetAsFrozen();
        await Assert.That(provider.GetCache(frozen)).IsNull();
        await Assert.That(sourceCache[MarkerKey]).IsSameReferenceAs(source);
    }

    /// <summary>Component refresh retains the per-instance dictionary and unrelated caller-owned entries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshDoesNotReplaceInstanceCache()
    {
        var provider = TypeDescriptor.GetProvider(typeof(DependencyObject));
        var owner = new DependencyObject();
        var cache = provider.GetCache(owner)!;
        cache[MarkerKey] = MarkerValue;
        _ = TypeDescriptor.GetProperties(owner);
        TypeDescriptor.Refresh(owner);
        await Assert.That(provider.GetCache(owner)).IsSameReferenceAs(cache);
        await Assert.That(cache[MarkerKey]).IsEqualTo(MarkerValue);
    }

    /// <summary>Null uses the base failure, while foreign and associated proxies do not gain dependency-object caches.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonDependencyObjectsUseBaseCacheRoute()
    {
        var provider = TypeDescriptor.GetProvider(typeof(DependencyObject));
        await Assert.That(() => provider.GetCache(null!)).Throws<ArgumentNullException>();
        await Assert.That(provider.GetCache(typeof(DependencyObject))).IsNull();
        var proxy = new object();
        await Assert.That(provider.GetCache(proxy)).IsNull();
        var owner = new DependencyObject();
        TypeDescriptor.CreateAssociation(proxy, owner);
        try
        {
            await Assert.That(provider.GetCache(proxy)).IsNull();
            await Assert.That(provider.GetCache(owner)).IsNotNull();
        }
        finally
        {
            TypeDescriptor.RemoveAssociation(proxy, owner);
        }
    }

    /// <summary>A Freezable with no component queries in its construction or freeze hooks.</summary>
    private sealed class CacheFreezable : Freezable
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new CacheFreezable();
    }
}
