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
    object ICollection.SyncRoot => _gate;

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
        => ((IEnumerable<KeyValuePair<object, object>>)GetEntriesSnapshot()).GetEnumerator();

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
        lock (_gate)
        {
            ThrowIfReadOnly();
            removed = _values.Remove(key);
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

    /// <summary>Copies under the storage lock without an intermediate snapshot or value callbacks.</summary>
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
        lock (_gate)
        {
            if (array.Length - index < _values.Count)
            {
                throw new ArgumentException("The destination does not have enough space for the local entries.", nameof(array));
            }

            if (array is DictionaryEntry[] entries)
            {
                foreach (var entry in _values)
                {
                    entries[index] = new(entry.Key, entry.Value);
                    index++;
                }

                return;
            }

            if (array is not object[] objects || !array.GetType().GetElementType()!.IsAssignableFrom(typeof(DictionaryEntry)))
            {
                throw new ArgumentException("The destination cannot contain dictionary entries.", nameof(array));
            }

            foreach (var entry in _values)
            {
                objects[index] = new DictionaryEntry(entry.Key, entry.Value);
                index++;
            }
        }
    }

    /// <summary>Enumerates a raw local snapshot without retaining the dictionary or its storage lock.</summary>
    /// <param name="entries">The captured local entries.</param>
    private sealed class EntryEnumerator(KeyValuePair<object, object>[] entries) : IDictionaryEnumerator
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
                return new(entry.Key, entry.Value);
            }
        }

        /// <summary>Gets the current raw key.</summary>
        public object Key => Entry.Key;

        /// <summary>Gets the current raw value.</summary>
        public object? Value => Entry.Value;

        /// <summary>Gets the boxed current dictionary entry.</summary>
        public object Current => Entry;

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
    }
}
