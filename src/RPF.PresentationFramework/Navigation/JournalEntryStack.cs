// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace System.Windows.Navigation;

/// <summary>Holds journal entries with the nearest entry exposed first.</summary>
internal sealed class JournalEntryStack : IEnumerable, INotifyCollectionChanged
{
    /// <summary>The maximum number of entries exposed to journal menus.</summary>
    internal const int MaxMenuEntries = 9;

    /// <summary>Stores the entries with the nearest entry last.</summary>
    private readonly List<JournalEntry> _items = [];

    /// <inheritdoc/>
    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    /// <summary>Gets the number of entries.</summary>
    internal int Count => _items.Count;

    /// <inheritdoc/>
    public IEnumerator GetEnumerator()
    {
        for (var i = _items.Count - 1; i >= 0; i--)
        {
            yield return _items[i];
        }
    }

    /// <summary>Gets the nearest entry.</summary>
    /// <returns>The nearest entry, or null when empty.</returns>
    internal JournalEntry? Peek() => _items.Count == 0 ? null : _items[^1];

    /// <summary>Gets whether an entry is in the stack.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns><see langword="true"/> when the entry is present.</returns>
    internal bool Contains(JournalEntry entry) => _items.Contains(entry);

    /// <summary>Adds an entry as the nearest entry.</summary>
    /// <param name="entry">The entry.</param>
    internal void Push(JournalEntry entry)
    {
        _items.Add(entry);
        RaiseChanged();
    }

    /// <summary>Removes the nearest entry.</summary>
    /// <returns>The removed entry, or null when empty.</returns>
    internal JournalEntry? Pop()
    {
        if (_items.Count == 0)
        {
            return null;
        }

        var entry = _items[^1];
        _items.RemoveAt(_items.Count - 1);
        RaiseChanged();
        return entry;
    }

    /// <summary>Removes a specific entry.</summary>
    /// <param name="entry">The entry.</param>
    internal void Remove(JournalEntry entry)
    {
        if (!_items.Remove(entry))
        {
            return;
        }

        RaiseChanged();
    }

    /// <summary>Removes every entry.</summary>
    internal void Clear()
    {
        if (_items.Count == 0)
        {
            return;
        }

        _items.Clear();
        RaiseChanged();
    }

    /// <summary>Creates a view that exposes at most <see cref="MaxMenuEntries"/> nearest entries.</summary>
    /// <returns>The limited view.</returns>
    internal IEnumerable GetLimitedJournalEntryStackEnumerable() => new LimitedView(this);

    /// <summary>Raises the collection reset notification.</summary>
    private void RaiseChanged() => CollectionChanged?.Invoke(this, new(NotifyCollectionChangedAction.Reset));

    /// <summary>Exposes the nearest entries of a stack.</summary>
    /// <param name="source">The wrapped stack.</param>
    private sealed class LimitedView(JournalEntryStack source) : IEnumerable, INotifyCollectionChanged
    {
        /// <inheritdoc/>
        public event NotifyCollectionChangedEventHandler? CollectionChanged
        {
            add => source.CollectionChanged += value;
            remove => source.CollectionChanged -= value;
        }

        /// <inheritdoc/>
        public IEnumerator GetEnumerator()
        {
            var count = 0;
            foreach (var entry in source)
            {
                if (count == MaxMenuEntries)
                {
                    yield break;
                }

                count++;
                yield return entry;
            }
        }
    }
}
