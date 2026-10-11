// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Specialized;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the observable dictionary behavior inherited from WPF's namescope.</summary>
public sealed class NameScopeDictionaryContractTests
{
    /// <summary>The first registered test key.</summary>
    private const string FirstKey = "First";

    /// <summary>The second registered test key.</summary>
    private const string SecondKey = "Second";

    /// <summary>The argument message used when a pair key is null.</summary>
    private const string NullKeyMessage = "Value cannot be null. Object reference: 'item.Key'. (Parameter 'item')";

    /// <summary>The argument message used when a pair value is null.</summary>
    private const string NullValueMessage = "Value cannot be null. Object reference: 'item.Value'. (Parameter 'item')";

    /// <summary>Verifies key and value accessors are null until storage is allocated and then return snapshots.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeysAndValuesReturnCanonicalSnapshotsAsync()
    {
        var scope = new NameScope();
        await Assert.That(scope.Keys).IsNull();
        await Assert.That(scope.Values).IsNull();

        var first = new object();
        scope.Add(FirstKey, first);
        var keys = scope.Keys!;
        var values = scope.Values!;
        scope.Add(SecondKey, new());
        _ = scope.Remove(FirstKey);

        await Assert.That(keys.Count).IsEqualTo(1);
        await Assert.That(keys.Contains(FirstKey)).IsTrue();
        await Assert.That(values.Count).IsEqualTo(1);
        var snapshotValue = values.GetEnumerator();
        _ = snapshotValue.MoveNext();
        await Assert.That(ReferenceEquals(snapshotValue.Current, first)).IsTrue();
        await Assert.That(scope.Keys!.Contains(SecondKey)).IsTrue();
        scope.Clear();
        await Assert.That(scope.Keys).IsNull();
        await Assert.That(scope.Values).IsNull();

        scope.Add(FirstKey, first);
        _ = scope.Remove(FirstKey);
        await Assert.That(scope.Keys!.Count).IsEqualTo(0);
        await Assert.That(scope.Values!.Count).IsEqualTo(0);
        scope.Clear();
        await Assert.That(scope.Keys).IsNull();
        await Assert.That(scope.Values).IsNull();
    }

    /// <summary>Verifies collection pair membership checks only the key and rejects a null key.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PairContainsIgnoresValueAsync()
    {
        var scope = new NameScope { { FirstKey, new() } };
        await Assert.That(scope.Contains(new(FirstKey, null!))).IsTrue();
        await Assert.That(scope.Contains(new(SecondKey, null!))).IsFalse();
        var failure = Capture(() => scope.Contains(default));
        await Assert.That(failure is ArgumentException).IsTrue();
        await Assert.That(failure!.Message).IsEqualTo(NullKeyMessage);
        await Assert.That(((ArgumentException)failure!).ParamName).IsEqualTo("item");
    }

    /// <summary>Verifies pair removal compares value references, while pair add validates key before value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PairRemovalUsesReferenceIdentityAndAddUsesCanonicalValidationAsync()
    {
        var scope = new NameScope();
        var value = new EqualValue();
        scope.Add(FirstKey, value);
        var equalButDistinct = new EqualValue();
        await Assert.That(scope.Remove(new KeyValuePair<string, object>(FirstKey, equalButDistinct))).IsFalse();
        await Assert.That(equalButDistinct.EqualityCalls).IsEqualTo(0);
        await Assert.That(value.EqualityCalls).IsEqualTo(0);
        await Assert.That(scope.Remove(new KeyValuePair<string, object>(FirstKey, null!))).IsFalse();
        await Assert.That(scope.Remove(new KeyValuePair<string, object>(FirstKey, value))).IsTrue();

        var empty = new NameScope();
        var nullKeyFailure = Capture(() => empty.Add(default));
        await Assert.That(nullKeyFailure is ArgumentException).IsTrue();
        await Assert.That(nullKeyFailure!.Message).IsEqualTo(NullKeyMessage);
        await Assert.That(((ArgumentException)nullKeyFailure!).ParamName).IsEqualTo("item");
        var nullValueFailure = Capture(() => empty.Add(new(FirstKey, null!)));
        await Assert.That(nullValueFailure is ArgumentException).IsTrue();
        await Assert.That(nullValueFailure!.Message).IsEqualTo(NullValueMessage);
        await Assert.That(((ArgumentException)nullValueFailure!).ParamName).IsEqualTo("item");
        var removeFailure = Capture(() => empty.Remove(default(KeyValuePair<string, object>)));
        await Assert.That(removeFailure is ArgumentException).IsTrue();
        await Assert.That(removeFailure!.Message).IsEqualTo(NullKeyMessage);
        await Assert.That(((ArgumentException)removeFailure!).ParamName).IsEqualTo("item");
    }

    /// <summary>Verifies dictionary key and value null validation follows WPF parameter ordering.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyAndValueNullValidationUsesCanonicalOrderAsync()
    {
        var scope = new NameScope();
        var indexerFailure = Capture(() => scope[null!] = null!);
        await Assert.That(indexerFailure is ArgumentNullException).IsTrue();
        await Assert.That(((ArgumentNullException)indexerFailure!).ParamName).IsEqualTo("key");

        var addFailure = Capture(() => scope.Add(null!, null!));
        await Assert.That(addFailure is ArgumentNullException).IsTrue();
        await Assert.That(((ArgumentNullException)addFailure!).ParamName).IsEqualTo("key");

        var indexerValueFailure = Capture(() => scope[FirstKey] = null!);
        await Assert.That(indexerValueFailure is ArgumentNullException).IsTrue();
        await Assert.That(((ArgumentNullException)indexerValueFailure!).ParamName).IsEqualTo("value");

        var addValueFailure = Capture(() => scope.Add(FirstKey, null!));
        await Assert.That(addValueFailure is ArgumentNullException).IsTrue();
        await Assert.That(((ArgumentNullException)addValueFailure!).ParamName).IsEqualTo("scopedElement");
    }

    /// <summary>Verifies CopyTo skips all validation before storage allocation and uses array assignment afterward.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CopyToUsesCanonicalEmptyAndPopulatedBehaviorAsync()
    {
        var scope = new NameScope();
        scope.CopyTo(null!, -1);
        scope.Add(FirstKey, new());
        await Assert.That(() => scope.CopyTo(null!, 0)).Throws<NullReferenceException>();
        await Assert.That(() => scope.CopyTo([], -1)).Throws<IndexOutOfRangeException>();
        await Assert.That(() => scope.CopyTo([], 0)).Throws<IndexOutOfRangeException>();

        var array = new KeyValuePair<string, object>[1];
        scope.CopyTo(array, 0);
        await Assert.That(array[0].Key).IsEqualTo(FirstKey);
        _ = scope.Remove(FirstKey);
        scope.CopyTo(null!, -1);
    }

    /// <summary>Verifies enumeration uses the same underlying order as snapshots and copies.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnumerationAndSnapshotsShareStorageOrderAsync()
    {
        var scope = new NameScope { { FirstKey, new() }, { SecondKey, new() } };
        List<KeyValuePair<string, object>> entries = [.. (IEnumerable<KeyValuePair<string, object>>)scope];

        var enumeratedKeys = new List<string>();
        var enumeratedValues = new List<object>();
        foreach (KeyValuePair<string, object> entry in (IEnumerable)scope)
        {
            enumeratedKeys.Add(entry.Key);
            enumeratedValues.Add(entry.Value);
        }

        List<string> snapshotKeys = [.. scope.Keys!];
        List<object> snapshotValues = [.. scope.Values!];

        await Assert.That(snapshotKeys.Count).IsEqualTo(entries.Count);
        await Assert.That(snapshotValues.Count).IsEqualTo(entries.Count);
        for (var index = 0; index < entries.Count; index++)
        {
            await Assert.That(snapshotKeys[index]).IsEqualTo(enumeratedKeys[index]);
            await Assert.That(ReferenceEquals(snapshotValues[index], enumeratedValues[index])).IsTrue();
        }
    }

    /// <summary>Verifies storage ordering before and after HybridDictionary promotes to a hash table.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnumerationMatchesCanonicalHybridDictionaryAsync()
    {
        const int promotedCount = 12;
        var scope = new NameScope();
        HybridDictionary canonical = new();
        for (var index = 0; index < promotedCount; index++)
        {
            var key = $"Name{index}";
            var value = new object();
            scope.Add(key, value);
            canonical.Add(key, value);
            var actual = ((IEnumerable<KeyValuePair<string, object>>)scope).GetEnumerator();
            foreach (DictionaryEntry expected in canonical)
            {
                await Assert.That(actual.MoveNext()).IsTrue();
                await Assert.That(actual.Current.Key).IsEqualTo((string)expected.Key);
                await Assert.That(ReferenceEquals(actual.Current.Value, expected.Value)).IsTrue();
            }

            await Assert.That(actual.MoveNext()).IsFalse();
        }
    }

    /// <summary>Verifies enumerators preserve unallocated defaults and retain storage across Clear.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnumeratorRetainsCanonicalStorageBehaviorAsync()
    {
        var scope = new NameScope();
        using var unallocated = ((IEnumerable<KeyValuePair<string, object>>)scope).GetEnumerator();
        await Assert.That(unallocated.Current.Key).IsNull();
        await Assert.That(unallocated.Current.Value).IsNull();
        await Assert.That(unallocated.MoveNext()).IsFalse();
        unallocated.Reset();
        scope.Add(FirstKey, new());
        await Assert.That(unallocated.MoveNext()).IsFalse();

        using var allocated = ((IEnumerable<KeyValuePair<string, object>>)scope).GetEnumerator();
        await Assert.That(() => _ = allocated.Current).Throws<InvalidOperationException>();
        scope.Clear();
        await Assert.That(allocated.MoveNext()).IsTrue();
        await Assert.That(allocated.Current.Key).IsEqualTo(FirstKey);
        await Assert.That(allocated.MoveNext()).IsFalse();
        await Assert.That(() => _ = allocated.Current).Throws<InvalidOperationException>();
        allocated.Reset();
        await Assert.That(allocated.MoveNext()).IsTrue();
    }

    /// <summary>Captures an exception so its exact type, message, and parameter can be checked.</summary>
    /// <param name="action">The operation expected to fail.</param>
    /// <returns>The captured exception, or null if the operation succeeded.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error)
        {
            return error;
        }

        return null;
    }

    /// <summary>Provides equality semantics that would expose value-based pair removal.</summary>
    private sealed class EqualValue
    {
        /// <summary>Gets the number of equality callbacks.</summary>
        internal int EqualityCalls { get; private set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            EqualityCalls++;
            return true;
        }

        /// <inheritdoc/>
        public override int GetHashCode() => 0;
    }
}
