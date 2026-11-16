// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/MarkupWriter.cs.
using System.Collections;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>A list whose enumeration order honors predecessor constraints, computed by a depth-first topological sort.</summary>
/// <typeparam name="TKey">The key type.</typeparam>
/// <typeparam name="TValue">The value type.</typeparam>
internal sealed class PartiallyOrderedList<TKey, TValue> : IEnumerable<TValue>
    where TValue : class
{
    /// <summary>The link value of an entry that has not been visited.</summary>
    private const int Unseen = -1;

    /// <summary>The link value of an entry that is being visited.</summary>
    private const int InDepthFirstSearch = -2;

    /// <summary>The entries in insertion order.</summary>
    private readonly List<Entry> _entries = [];

    /// <summary>The head of the linear order.</summary>
    private int _firstIndex = Unseen;

    /// <summary>The index of the most recently ordered entry.</summary>
    private int _lastIndex;

    /// <inheritdoc/>
    public IEnumerator<TValue> GetEnumerator()
    {
        if (_firstIndex < 0)
        {
            TopologicalSort();
        }

        // Place holders that only carry ordering constraints have no value and are skipped.
        var index = _firstIndex;
        while (index >= 0)
        {
            var entry = _entries[index];
            if (entry.Value is not null)
            {
                yield return entry.Value;
            }

            index = entry.Link;
        }
    }

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Adds a value, replacing the place holder or earlier value of the same key.</summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The value.</param>
    internal void Add(TKey key, TValue value)
    {
        var entry = new Entry(key, value);
        var existingIndex = _entries.IndexOf(entry);
        if (existingIndex < 0)
        {
            _entries.Add(entry);
            return;
        }

        entry.Predecessors = _entries[existingIndex].Predecessors;
        _entries[existingIndex] = entry;
    }

    /// <summary>Requires one key to be enumerated after another.</summary>
    /// <param name="predecessor">The key that comes first.</param>
    /// <param name="key">The key that comes later.</param>
    internal void SetOrder(TKey predecessor, TKey key)
    {
        var predIndex = GetEntryIndex(predecessor);
        var keyIndex = GetEntryIndex(key);
        var keyEntry = _entries[keyIndex];
        keyEntry.Predecessors ??= [];
        keyEntry.Predecessors.Add(predIndex);
        _firstIndex = Unseen;
    }

    /// <summary>Gets the index of the entry of a key, adding a place holder when there is none.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The index.</returns>
    private int GetEntryIndex(TKey key)
    {
        var entry = new Entry(key, null);
        var result = _entries.IndexOf(entry);
        if (result >= 0)
        {
            return result;
        }

        _entries.Add(entry);
        return _entries.Count - 1;
    }

    /// <summary>Computes a linear order that is consistent with the constraints.</summary>
    private void TopologicalSort()
    {
        _firstIndex = Unseen;
        _lastIndex = Unseen;
        foreach (var entry in _entries)
        {
            entry.Link = Unseen;
        }

        for (var i = 0; i < _entries.Count; ++i)
        {
            DepthFirstSearch(i);
        }
    }

    /// <summary>Visits the predecessors of an entry and then appends the entry to the order.</summary>
    /// <param name="index">The index of the entry.</param>
    private void DepthFirstSearch(int index)
    {
        if (_entries[index].Link != Unseen)
        {
            return;
        }

        _entries[index].Link = InDepthFirstSearch;
        if (_entries[index].Predecessors is { } predecessors)
        {
            foreach (var predIndex in predecessors)
            {
                DepthFirstSearch(predIndex);
            }
        }

        if (_lastIndex == Unseen)
        {
            _firstIndex = index;
        }
        else
        {
            _entries[_lastIndex].Link = index;
        }

        _lastIndex = index;
    }

    /// <summary>One keyed value and the entries that must precede it.</summary>
    private sealed class Entry
    {
        /// <summary>Initializes a new instance of the <see cref="Entry"/> class.</summary>
        /// <param name="key">The key.</param>
        /// <param name="value">The value, or null for a place holder.</param>
        internal Entry(TKey key, TValue value)
        {
            Key = key;
            Value = value;
        }

        /// <summary>Gets the key.</summary>
        internal TKey Key { get; }

        /// <summary>Gets the value, or null for a place holder.</summary>
        internal TValue Value { get; }

        /// <summary>Gets or sets the indexes of the entries that must come first.</summary>
        internal List<int> Predecessors { get; set; }

        /// <summary>Gets or sets the next index in the topological order, or a search state marker.</summary>
        internal int Link { get; set; }

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is Entry other && EqualityComparer<TKey>.Default.Equals(other.Key, Key);

        /// <inheritdoc/>
        public override int GetHashCode() => Key.GetHashCode();
    }
}
