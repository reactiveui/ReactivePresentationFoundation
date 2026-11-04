// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides canonical nongeneric resource collection contracts and explicit generic extensions.</summary>
public partial class ResourceDictionary
{
    /// <summary>Gets whether the dictionary has a fixed size.</summary>
    public bool IsFixedSize => false;

    /// <summary>Gets whether compound operations and user overrides are synchronized.</summary>
    bool ICollection.IsSynchronized => false;

    /// <summary>Gets the existing storage synchronization object.</summary>
    object ICollection.SyncRoot => GetStorageSyncRoot();

    /// <summary>Gets the generic extension's local key snapshot.</summary>
    ICollection<object> IDictionary<object, object>.Keys => (ICollection<object>)Keys;

    /// <summary>Gets the generic extension's local value snapshot.</summary>
    ICollection<object> IDictionary<object, object>.Values => (ICollection<object>)Values;

    /// <summary>Reports whether the key resolves without invoking a resource value hook.</summary>
    /// <param name="key">The requested key.</param>
    /// <returns>Whether a local or merged resource exists.</returns>
#nullable disable annotations
    public bool Contains(object key)
#nullable restore annotations
        => ContainsKey(key);

    /// <summary>Removes a local entry through the generic extension.</summary>
    /// <param name="key">The resource key.</param>
    /// <returns>Whether a local entry was removed.</returns>
    bool IDictionary<object, object>.Remove(object key) => RemoveCore(key);

    /// <summary>Enumerates a raw local snapshot through the generic extension.</summary>
    /// <returns>The stable entry enumerator.</returns>
    IEnumerator<KeyValuePair<object, object>> IEnumerable<KeyValuePair<object, object>>.GetEnumerator()
    {
        var entries = GetEntriesSnapshot();
        return HasDeferredEntries(entries)
            ? new EntryEnumerator(this, entries)
            : ((IEnumerable<KeyValuePair<object, object>>)entries).GetEnumerator();
    }

    /// <summary>Copies raw local entries to a dictionary-entry array.</summary>
    /// <param name="array">The zero-based destination array.</param>
    /// <param name="arrayIndex">The first destination index.</param>
#nullable disable annotations
    public void CopyTo(DictionaryEntry[] array, int arrayIndex)
#nullable restore annotations
        => CopyEntriesTo(array, arrayIndex, nameof(arrayIndex));

    /// <summary>Copies raw local dictionary entries through the canonical collection interface.</summary>
    /// <param name="array">The zero-based one-dimensional destination array.</param>
    /// <param name="index">The first destination index.</param>
    void ICollection.CopyTo(Array array, int index) => CopyEntriesTo(array, index, nameof(index));

    /// <summary>Removes a local entry and preserves the generic interface's result.</summary>
    /// <param name="key">The resource key.</param>
    /// <returns>Whether an entry was removed.</returns>
    private bool RemoveCore(object key)
    {
        bool removed;
        var publish = false;
        using (var storage = LockStorage())
        {
            ThrowIfReadOnly();
            removed = storage.Values.Remove(key);
            if (removed)
            {
                publish = _gate.RecordMutation();
            }
        }

        if (removed)
        {
            PublishMutation(publish, this, key);
        }

        return removed;
    }

    /// <summary>Removes a captured entry only while its exact accepted value still owns the local key.</summary>
    /// <param name="key">The captured resource key.</param>
    /// <param name="value">The accepted value captured after resource and equality callbacks.</param>
    /// <returns>Whether the captured local entry was removed.</returns>
    private bool RemoveCapturedEntry(object key, object value)
    {
        bool removed;
        var publish = false;
        using (var storage = LockStorage())
        {
            ThrowIfReadOnly();
            removed = storage.Values.TryGetValue(key, out var accepted) && ReferenceEquals(accepted, value) && storage.Values.Remove(key);
            if (removed)
            {
                publish = _gate.RecordMutation();
            }
        }

        if (removed)
        {
            PublishMutation(publish, this, key);
        }

        return removed;
    }

    /// <summary>Validates and captures storage before invoking any compiled resource factories.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The first destination index.</param>
    /// <param name="indexParameterName">The calling contract's index parameter name.</param>
    private void CopyEntriesTo(Array array, int index, string indexParameterName)
    {
        ArgumentNullException.ThrowIfNull(array);
        if (array.Rank != 1 || array.GetLowerBound(0) != 0)
        {
            throw new ArgumentException("The destination must be a zero-based one-dimensional array.", nameof(array));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(index, indexParameterName);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, array.Length, indexParameterName);
        var snapshot = GetEntriesSnapshot();
        if (array.Length - index < snapshot.Length)
        {
            throw new ArgumentException("The destination does not have enough space for the local entries.", nameof(array));
        }

        if (array is DictionaryEntry[] entries)
        {
            foreach (var entry in snapshot)
            {
                entries[index] = new(entry.Key, ProjectSnapshotValue(entry.Key, entry.Value));
                index++;
            }

            return;
        }

        if (array is not object[] objects || !array.GetType().GetElementType()!.IsAssignableFrom(typeof(DictionaryEntry)))
        {
            throw new ArgumentException("The destination cannot contain dictionary entries.", nameof(array));
        }

        foreach (var entry in snapshot)
        {
            objects[index] = new DictionaryEntry(entry.Key, ProjectSnapshotValue(entry.Key, entry.Value));
            index++;
        }
    }

    /// <summary>Enumerates a local snapshot, retaining the definition owner only for compiled entries.</summary>
    /// <param name="owner">The owner used only when a captured compiled value needs construction.</param>
    /// <param name="entries">The captured local entries.</param>
    private sealed class EntryEnumerator(ResourceDictionary? owner, KeyValuePair<object, object>[] entries) : IDictionaryEnumerator, IEnumerator<KeyValuePair<object, object>>
    {
        /// <summary>Stores the current position in the snapshot.</summary>
        private int _index = -1;

        /// <summary>Gets the current dictionary entry.</summary>
        public DictionaryEntry Entry
        {
            get
            {
                if ((uint)_index >= (uint)entries.Length)
                {
                    throw new InvalidOperationException("The enumerator is not positioned on an entry.");
                }

                var entry = entries[_index];
                return new(entry.Key, owner is null ? entry.Value : owner.ProjectSnapshotValue(entry.Key, entry.Value));
            }
        }

        /// <summary>Gets the current raw key.</summary>
        public object Key => GetRawEntry().Key;

        /// <summary>Gets the current raw value.</summary>
        public object? Value => Entry.Value;

        /// <summary>Gets the boxed current dictionary entry.</summary>
        public object Current => Entry;

        /// <summary>Gets the projected generic dictionary entry at the current position.</summary>
        KeyValuePair<object, object> IEnumerator<KeyValuePair<object, object>>.Current
        {
            get
            {
                var entry = Entry;
                return new(entry.Key, entry.Value!);
            }
        }

        /// <summary>Releases the snapshot enumerator's operation lifetime.</summary>
        public void Dispose() { }

        /// <summary>Moves to the next captured entry.</summary>
        /// <returns>Whether the new position contains an entry.</returns>
        public bool MoveNext()
        {
            if (_index < entries.Length)
            {
                _index++;
            }

            return _index < entries.Length;
        }

        /// <summary>Restores the position before the first captured entry.</summary>
        public void Reset() => _index = -1;

        /// <summary>Reads the captured position without constructing its resource value.</summary>
        /// <returns>The raw current entry.</returns>
        private KeyValuePair<object, object> GetRawEntry()
        {
            if ((uint)_index >= (uint)entries.Length)
            {
                throw new InvalidOperationException("The enumerator is not positioned on an entry.");
            }

            return entries[_index];
        }
    }
}
