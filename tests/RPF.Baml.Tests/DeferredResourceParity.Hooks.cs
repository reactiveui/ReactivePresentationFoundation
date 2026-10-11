// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;

namespace RPF.Baml.Tests;

/// <summary>Checks dictionary override behavior for compiled deferred entries.</summary>
public sealed partial class DeferredResourceParityTests
{
    /// <summary>A hook may replace an entry without constructing its serialized value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HookCanReplaceDeferredValueWithoutCallingBaseAsync()
    {
        DeferredFixture.Payload.Constructions = 0;
        var hook = new DeferredHookDictionary();
        var dictionary = LoadDictionary(existing: hook);
        var first = dictionary[PayloadKey];
        var second = dictionary[PayloadKey];

        await Assert.That(ReferenceEquals(first, hook.HookValue)).IsTrue();
        await Assert.That(ReferenceEquals(second, hook.HookValue)).IsTrue();
        await Assert.That(hook.Calls).IsEqualTo(Two);
        await Assert.That(DeferredFixture.Payload.Constructions).IsEqualTo(0);
    }

    /// <summary>A cacheable hook result replaces even a reentrant removal or assignment.</summary>
    /// <param name="remove">Whether the callback removes instead of replacing the entry.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CacheableHookResultWinsOverReentrantMutationAsync(bool remove)
    {
        DeferredFixture.Payload.Constructions = 0;
        var hook = new DeferredHookDictionary { Mutate = true, RemoveEntry = remove, Cache = true };
        var dictionary = LoadDictionary(existing: hook);
        var first = dictionary[PayloadKey];
        var exists = dictionary.Contains(PayloadKey);
        var second = dictionary[PayloadKey];

        await Assert.That(exists).IsTrue();
        await Assert.That(ReferenceEquals(first, hook.HookValue)).IsTrue();
        await Assert.That(ReferenceEquals(second, hook.HookValue)).IsTrue();
        await Assert.That(DeferredFixture.Payload.Constructions).IsEqualTo(0);
    }

    /// <summary>The generic dictionary extension removes the value cached by a deferred-entry hook.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GenericPairRemovalMatchesCachedHookValueAsync()
    {
        DeferredFixture.Payload.Constructions = 0;
        var hook = new DeferredHookDictionary { Cache = true };
        var dictionary = LoadDictionary(existing: hook);
        var result = dictionary[PayloadKey];
        ICollection<KeyValuePair<object, object>> entries = dictionary;
        var removed = entries.Remove(new(PayloadKey, result));

        await Assert.That(ReferenceEquals(result, hook.HookValue)).IsTrue();
        await Assert.That(removed).IsTrue();
        await Assert.That(dictionary.Contains(PayloadKey)).IsFalse();
        await Assert.That(DeferredFixture.Payload.Constructions).IsEqualTo(0);
    }

    /// <summary>Pair removal matches the cached value when a hook returns an equal distinct instance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GenericPairRemovalAcceptsEqualProjectedHookValueAsync()
    {
        DeferredFixture.Payload.Constructions = 0;
        var hook = new EqualHookDictionary();
        var dictionary = LoadDictionary(existing: hook);
        var first = dictionary[PayloadKey];
        ICollection<KeyValuePair<object, object>> entries = dictionary;
        var removed = entries.Remove(new(PayloadKey, hook.Second));

        await Assert.That(ReferenceEquals(first, hook.First)).IsTrue();
        await Assert.That(ReferenceEquals(hook.First, hook.Second)).IsFalse();
        await Assert.That(removed).IsTrue();
        await Assert.That(dictionary.Contains(PayloadKey)).IsFalse();
        await Assert.That(DeferredFixture.Payload.Constructions).IsEqualTo(0);
    }

    /// <summary>Returns distinct but value-equal cacheable hook values.</summary>
    private sealed class EqualHookDictionary : ResourceDictionary
    {
        /// <summary>Counts hook invocations.</summary>
        private int _calls;

        /// <summary>Gets the first value.</summary>
        internal object First { get; } = new EqualHookValue();

        /// <summary>Gets the second value.</summary>
        internal object Second { get; } = new EqualHookValue();

        /// <inheritdoc/>
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
        {
            value = _calls == 0 ? First : Second;
            _calls++;
            canCache = true;
        }
    }

    /// <summary>A distinct instance with value equality for hook projection checks.</summary>
    private sealed class EqualHookValue
    {
        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is EqualHookValue;

        /// <inheritdoc/>
        public override int GetHashCode() => 0;
    }

    /// <summary>Can replace a deferred value or mutate its entry from the lookup callback.</summary>
    private sealed class DeferredHookDictionary : ResourceDictionary
    {
        /// <summary>Gets the returned hook value.</summary>
        internal object HookValue { get; } = new();

        /// <summary>Gets or sets whether the first callback mutates the entry.</summary>
        internal bool Mutate { get; set; }

        /// <summary>Gets or sets whether mutation removes the entry.</summary>
        internal bool RemoveEntry { get; set; }

        /// <summary>Gets or sets whether the hook result may be cached.</summary>
        internal bool Cache { get; set; }

        /// <summary>Gets the number of callbacks.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
        {
            Calls++;
            if (Mutate && Calls > 1)
            {
                base.OnGettingValue(key, ref value, out canCache);
                return;
            }

            if (Mutate)
            {
                if (RemoveEntry)
                {
                    Remove(key);
                }
                else
                {
                    this[key] = new();
                }
            }

            value = HookValue;
            canCache = Cache;
        }
    }
}
