// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Projects compiled values when a resource value collection is consumed.</summary>
public partial class ResourceDictionary
{
    /// <summary>Retains a local snapshot while allowing count reads without constructing compiled resources.</summary>
    /// <param name="owner">The dictionary that owns the captured resources.</param>
    /// <param name="entries">The captured raw local entries.</param>
    private sealed class DeferredValuesCollection(ResourceDictionary owner, KeyValuePair<object, object>[] entries) : ICollection, ICollection<object>
    {
        /// <summary>Describes rejected snapshot mutations.</summary>
        private const string ReadOnlyMessage = "Resource value snapshots are read-only.";

        /// <summary>Gets the captured local count without constructing values.</summary>
        public int Count => entries.Length;

        /// <summary>Gets whether the captured collection rejects mutation.</summary>
        public bool IsReadOnly => true;

        /// <summary>Gets whether value construction and enumeration are synchronized.</summary>
        public bool IsSynchronized => false;

        /// <summary>Gets the collection synchronization identity.</summary>
        public object SyncRoot => this;

        /// <summary>Reports whether a projected value equals the requested item.</summary>
        /// <param name="item">The requested resource value.</param>
        /// <returns>Whether a captured resource matches.</returns>
        public bool Contains(object item)
        {
            foreach (var entry in entries)
            {
                if (Equals(owner.ProjectSnapshotValue(entry.Key, entry.Value), item))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Copies projected values to a typed array.</summary>
        /// <param name="array">The destination array.</param>
        /// <param name="arrayIndex">The initial destination index.</param>
        public void CopyTo(object[] array, int arrayIndex) => ((ICollection)this).CopyTo(array, arrayIndex);

        /// <summary>Copies projected values after validating the complete destination shape.</summary>
        /// <param name="array">The destination array.</param>
        /// <param name="index">The initial destination index.</param>
        void ICollection.CopyTo(Array array, int index)
        {
            ArgumentNullException.ThrowIfNull(array);
            if (array.Rank != 1 || array.GetLowerBound(0) != 0)
            {
                throw new ArgumentException("The destination must be a zero-based one-dimensional array.", nameof(array));
            }

            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(index, array.Length);
            if (array.Length - index < entries.Length)
            {
                throw new ArgumentException("The destination does not have enough space for the local values.", nameof(array));
            }

            foreach (var entry in entries)
            {
                array.SetValue(owner.ProjectSnapshotValue(entry.Key, entry.Value), index);
                index++;
            }
        }

        /// <summary>Enumerates captured compiled values as they are requested.</summary>
        /// <returns>The projected resource enumerator.</returns>
        public IEnumerator<object> GetEnumerator() => new DeferredValuesEnumerator(new(owner, entries));

        /// <summary>Enumerates projected values through the canonical collection interface.</summary>
        /// <returns>The projected resource enumerator.</returns>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <summary>Rejects mutation of a captured value collection.</summary>
        /// <param name="item">The unused item.</param>
        void ICollection<object>.Add(object item) => throw new NotSupportedException(ReadOnlyMessage);

        /// <summary>Rejects mutation of a captured value collection.</summary>
        void ICollection<object>.Clear() => throw new NotSupportedException(ReadOnlyMessage);

        /// <summary>Rejects mutation of a captured value collection.</summary>
        /// <param name="item">The unused item.</param>
        /// <returns>Always throws.</returns>
        bool ICollection<object>.Remove(object item) => throw new NotSupportedException(ReadOnlyMessage);
    }

    /// <summary>Advances across compiled entries without inflating their values until Current is read.</summary>
    /// <param name="entries">The retained local entry enumerator.</param>
    private sealed class DeferredValuesEnumerator(EntryEnumerator entries) : IEnumerator<object>
    {
        /// <summary>Gets the constructed value at the current position.</summary>
        public object Current => entries.Value!;

        /// <summary>Advances to the next position without constructing a resource.</summary>
        /// <returns>Whether the new position contains an entry.</returns>
        public bool MoveNext() => entries.MoveNext();

        /// <summary>Restores the position before the first entry.</summary>
        public void Reset() => entries.Reset();

        /// <summary>Releases the enumerator's operation lifetime.</summary>
        public void Dispose() => entries.Dispose();
    }
}
