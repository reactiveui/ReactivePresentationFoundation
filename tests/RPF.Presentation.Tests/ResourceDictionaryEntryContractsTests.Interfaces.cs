// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace RPF.Presentation.Tests;

/// <summary>Exercises collection dispatch across the canonical and generic views.</summary>
public sealed partial class ResourceDictionaryEntryContractsTests
{
    /// <summary>The resource value used after capturing an earlier snapshot.</summary>
    private const string ReplacementValue = "replacement";

    /// <summary>Read-only flags describe the shared mutable storage through both interfaces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "CA1859", Justification = "The interface properties and mutations are the contract under test.")]
    public async Task CanonicalAndGenericViewsShareMutableStorageAsync()
    {
        var dictionary = new ResourceDictionary();
        IDictionary canonical = dictionary;
        IDictionary<object, object> generic = dictionary;
        await Assert.That(canonical.IsReadOnly || canonical.IsFixedSize || generic.IsReadOnly).IsFalse();
        canonical.Add(EntryKey, StoredValue);
        await Assert.That(generic[EntryKey]).IsEqualTo(StoredValue);
        generic[EntryKey] = ReplacementValue;
        await Assert.That(canonical[EntryKey]).IsEqualTo(ReplacementValue);
        await Assert.That(generic.Remove(EntryKey)).IsTrue();
        await Assert.That(canonical.Contains(EntryKey)).IsFalse();
        canonical.Add(EntryKey, null);
        generic.Clear();
        await Assert.That(canonical.Count).IsEqualTo(0);
    }

    /// <summary>Both enumeration interfaces capture local values independently of later storage mutations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GenericAndNongenericIteratorsKeepIndependentRawSnapshotsAsync()
    {
        var dictionary = new HookDictionary { [EntryKey] = StoredValue };
        using var generic = ((IEnumerable<KeyValuePair<object, object>>)dictionary).GetEnumerator();
        var canonical = ((IEnumerable)dictionary).GetEnumerator();
        dictionary[EntryKey] = ReplacementValue;
        dictionary.Remove(EntryKey);
        await Assert.That(generic.MoveNext()).IsTrue();
        await Assert.That(canonical.MoveNext()).IsTrue();
        await Assert.That(generic.Current.Value).IsEqualTo(StoredValue);
        await Assert.That(((DictionaryEntry)canonical.Current).Value).IsEqualTo(StoredValue);
        await Assert.That(generic.MoveNext() || canonical.MoveNext()).IsFalse();
        await Assert.That(dictionary.Calls).IsEqualTo(0);
        await Assert.That(dictionary.Count).IsEqualTo(0);
    }

    /// <summary>Empty copies and repeated iterator completion keep their documented boundary behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyAndEnumeratorBoundariesRemainStableAsync()
    {
        var dictionary = new ResourceDictionary();
        var destination = new DictionaryEntry[1];
        dictionary.CopyTo(destination, destination.Length);
        ((ICollection)dictionary).CopyTo(Array.Empty<object>(), 0);
        await Assert.That(() => dictionary.CopyTo(destination, destination.Length + 1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => ((ICollection)dictionary).CopyTo(Array.Empty<string>(), 0)).Throws<ArgumentException>();
        var enumerator = dictionary.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsFalse();
        await Assert.That(enumerator.MoveNext()).IsFalse();
        await Assert.That(() => enumerator.Key).Throws<InvalidOperationException>();
        await Assert.That(() => enumerator.Value).Throws<InvalidOperationException>();
        enumerator.Reset();
        await Assert.That(() => enumerator.Entry).Throws<InvalidOperationException>();
        await Assert.That(enumerator.MoveNext()).IsFalse();
    }
}
