// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Verifies canonical resource entry contracts and explicit generic extensions.</summary>
[NotInParallel]
public sealed partial class ResourceDictionaryEntryContractsTests
{
    /// <summary>The bounded foreign mutation completion time.</summary>
    private const int MutationTimeoutSeconds = 5;

    /// <summary>The local resource key.</summary>
    private const string EntryKey = "entry";

    /// <summary>The raw value stored in resource snapshots.</summary>
    private const string StoredValue = "stored";

    /// <summary>The merged resource key.</summary>
    private const string MergedKey = "merged";

    /// <summary>The actual dynamic resource key.</summary>
    private const string WidthKey = "width";

    /// <summary>The merged consumer width.</summary>
    private const double MergedWidth = 11D;

    /// <summary>The local consumer width.</summary>
    private const double LocalWidth = 22D;

    /// <summary>The number of captured local entries.</summary>
    private const int EntryCount = 2;

    /// <summary>Nongeneric entry storage and null values share the actual resource implementation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "CA1859", Justification = "Intentionally verifies nongeneric interface dispatch.")]
    public async Task CanonicalDictionaryStoresNullAndFindsMergedKeysAsync()
    {
        var dictionary = new ResourceDictionary();
        IDictionary untyped = dictionary;
        untyped.Add(EntryKey, null);
        dictionary.MergedDictionaries.Add(new() { [MergedKey] = "merged value" });
        await Assert.That(untyped.Contains(EntryKey)).IsTrue();
        await Assert.That(untyped[EntryKey]).IsNull();
        await Assert.That(dictionary.Contains(MergedKey)).IsTrue();
        await Assert.That(dictionary.Count).IsEqualTo(1);
        await Assert.That(dictionary.Keys.Count).IsEqualTo(1);
        await Assert.That(dictionary.Values.Count).IsEqualTo(1);
        await Assert.That(dictionary.IsFixedSize || dictionary.IsReadOnly).IsFalse();
        var synchronizationRoot = ((ICollection)dictionary).SyncRoot;
        await Assert.That(ReferenceEquals(synchronizationRoot, ((ICollection)dictionary).SyncRoot)).IsTrue();
        await Assert.That(((ICollection)dictionary).IsSynchronized).IsFalse();
        await Assert.That(() => dictionary.Contains(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => dictionary.Remove(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Enumeration and collection snapshots expose raw local values independently of hooks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NongenericEnumerationIsRawLocalSnapshotAsync()
    {
        var dictionary = new HookDictionary { [EntryKey] = StoredValue, ["null"] = null! };
        dictionary.MergedDictionaries.Add(new() { [MergedKey] = "merged value" });
        var keys = dictionary.Keys;
        var values = dictionary.Values;
        var enumerator = dictionary.GetEnumerator();
        await Assert.That(() => enumerator.Entry).Throws<InvalidOperationException>();
        dictionary.Clear();
        var count = 0;
        var sawNull = false;
        while (enumerator.MoveNext())
        {
            count++;
            sawNull |= enumerator.Value is null;
            await Assert.That(enumerator.Current is DictionaryEntry).IsTrue();
            await Assert.That(Equals(enumerator.Entry.Key, enumerator.Key)).IsTrue();
            await Assert.That(Equals(enumerator.Entry.Value, enumerator.Value)).IsTrue();
        }

        await Assert.That(count).IsEqualTo(EntryCount);
        await Assert.That(sawNull).IsTrue();
        await Assert.That(keys.Count).IsEqualTo(EntryCount);
        await Assert.That(values.Count).IsEqualTo(EntryCount);
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(dictionary.Calls).IsEqualTo(0);
        await Assert.That(() => enumerator.Current).Throws<InvalidOperationException>();
        enumerator.Reset();
        await Assert.That(enumerator.MoveNext()).IsTrue();
    }

    /// <summary>Generic operations remain available without changing canonical overload binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "CA1859", Justification = "The generic extension requires interface dispatch.")]
    public async Task ExplicitGenericExtensionsRetainResultsAndRawEntriesAsync()
    {
        var dictionary = new HookDictionary();
        IDictionary<object, object> generic = dictionary;
        ICollection<KeyValuePair<object, object>> entries = generic;
        entries.Add(new(EntryKey, StoredValue));
        var contains = entries.Contains(new(EntryKey, StoredValue));
        var copied = new KeyValuePair<object, object>[1];
        entries.CopyTo(copied, 0);
        using var enumerator = generic.GetEnumerator();
        var moved = enumerator.MoveNext();
        var current = enumerator.Current;
        var mismatched = entries.Remove(new(EntryKey, "different"));
        var removed = entries.Remove(new(EntryKey, StoredValue));
        generic.Add(EntryKey, "again");
        var byKey = generic.Remove(EntryKey);
        var missing = generic.Remove(EntryKey);
        await Assert.That(contains && moved && removed && byKey).IsTrue();
        await Assert.That(mismatched || missing).IsFalse();
        await Assert.That(copied[0].Value).IsEqualTo(StoredValue);
        await Assert.That(current.Value).IsEqualTo(StoredValue);
        await Assert.That(dictionary.Calls).IsEqualTo(0);
        await Assert.That(generic.Keys.Count + generic.Values.Count).IsEqualTo(0);
        var pairKey = new KeyValuePair<object, object>("key", "part");
        dictionary.Add(pairKey, "pair keyed");
        var pairFound = dictionary.Contains(pairKey);
        dictionary.Remove(pairKey);
        await Assert.That(pairFound).IsTrue();
        await Assert.That(dictionary.Contains(pairKey)).IsFalse();
    }

    /// <summary>CopyTo validates shape, type and capacity and preserves destination offsets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1020", Justification = "Invalid rank requires a multidimensional array.")]
    public async Task CopyToUsesDictionaryEntriesAndValidatesArraysAsync()
    {
        var dictionary = new ResourceDictionary { [EntryKey] = null! };
        var typed = new DictionaryEntry[EntryCount];
        dictionary.CopyTo(typed, 1);
        var boxed = new object[EntryCount];
        ((ICollection)dictionary).CopyTo(boxed, 1);
        await Assert.That(typed[1].Key).IsEqualTo(EntryKey);
        await Assert.That(typed[1].Value).IsNull();
        await Assert.That(boxed[0]).IsNull();
        await Assert.That(boxed[1] is DictionaryEntry).IsTrue();
        await Assert.That(() => dictionary.CopyTo(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => dictionary.CopyTo(typed, -1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => dictionary.CopyTo([], 0)).Throws<ArgumentException>();
        await Assert.That(() => ((ICollection)dictionary).CopyTo(new object[1, 1], 0)).Throws<ArgumentException>();
        var nonzeroLowerBound = Array.CreateInstance(typeof(object), [1], [1]);
        await Assert.That(() => ((ICollection)dictionary).CopyTo(nonzeroLowerBound, 0)).Throws<ArgumentException>();
        await Assert.That(() => ((ICollection)dictionary).CopyTo(new string[1], 0)).Throws<ArgumentException>();
        var incompatible = new KeyValuePair<object, object>[1];
        await Assert.That(() => ((ICollection)dictionary).CopyTo(incompatible, 0)).Throws<ArgumentException>();
    }

    /// <summary>Canonical and generic removals refresh real dynamic resource consumers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovingLocalValuesRevealsMergedAndDefaultValuesAsync()
    {
        var element = new FrameworkElement();
        var merged = new ResourceDictionary { [WidthKey] = MergedWidth };
        element.Resources.MergedDictionaries.Add(merged);
        element.Resources[WidthKey] = LocalWidth;
        element.SetResourceReference(FrameworkElement.WidthProperty, WidthKey);
        var before = element.Width;
        element.Resources.Remove(WidthKey);
        var afterLocal = element.Width;
        var removed = ((IDictionary<object, object>)merged).Remove(WidthKey);
        var afterMerged = element.Width;
        await Assert.That(before).IsEqualTo(LocalWidth);
        await Assert.That(afterLocal).IsEqualTo(MergedWidth);
        await Assert.That(removed).IsTrue();
        await Assert.That(double.IsNaN(afterMerged)).IsTrue();
    }

    /// <summary>Value overrides can wait for a foreign remove without holding resource storage locks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantValueHookAllowsForeignRemovalAsync()
    {
        var dictionary = new HookDictionary { [EntryKey] = StoredValue };
        var removed = false;
        Exception? mutationError = null;
        dictionary.Callback = () =>
        {
            var thread = new Thread(() =>
            {
                try
                {
                    dictionary.Remove(EntryKey);
                    removed = true;
                }
                catch (Exception error)
                {
                    mutationError = error;
                }
            }) { IsBackground = true };
            thread.Start();
            if (thread.Join(TimeSpan.FromSeconds(MutationTimeoutSeconds)))
            {
                return;
            }

            throw new TimeoutException("A resource value hook retained the dictionary lock.");
        };
        var requested = dictionary[EntryKey];
        await Assert.That(mutationError).IsNull();
        await Assert.That(requested).IsEqualTo("requested");
        await Assert.That(removed).IsTrue();
        await Assert.That(dictionary.Contains(EntryKey)).IsFalse();
    }

    /// <summary>Captured enumeration retains its payload while releasing its original dictionary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SnapshotDoesNotRetainOriginalDictionaryAsync()
    {
        var observation = ObserveSnapshot();
        CollectOwners();
        await Assert.That(observation.OwnerReleased).IsTrue();
        await Assert.That(observation.PayloadRetained).IsTrue();
        await Assert.That(observation.Payload.IsAlive).IsFalse();
    }

    /// <summary>Captures storage ownership outside the collection helper's caller.</summary>
    /// <returns>The weak owner, weak payload and active enumerator.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Owner, WeakReference Payload, IDictionaryEnumerator Enumerator) CreateSnapshot()
    {
        var payload = new object();
        var dictionary = new ResourceDictionary { [EntryKey] = payload };
        return (new(dictionary), new(payload), dictionary.GetEnumerator());
    }

    /// <summary>Observes collection with the enumerator still retained.</summary>
    /// <returns>The actual retention observations and weak payload.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (bool OwnerReleased, bool PayloadRetained, WeakReference Payload) ObserveSnapshot()
    {
        var snapshot = CreateSnapshot();
        CollectOwners();
        var result = (!snapshot.Owner.IsAlive, snapshot.Payload.IsAlive, snapshot.Payload);
        GC.KeepAlive(snapshot.Enumerator);
        return result;
    }

    /// <summary>Collects abandoned owners for the controlled lifetime test.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Verifies snapshot lifetimes by collection.")]
    private static void CollectOwners()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Transforms direct requests while leaving collection snapshots raw.</summary>
    private sealed class HookDictionary : ResourceDictionary
    {
        /// <summary>Gets the number of value requests.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets or sets the optional request callback.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
#nullable disable annotations
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
#nullable restore annotations
        {
            Calls++;
            Callback?.Invoke();
            value = "requested";
            canCache = false;
        }
    }
}
