// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Runtime.CompilerServices;

namespace System.Windows.Controls.Ribbon;

/// <summary>
/// A set that does not keep its items alive: an item that is collected leaves the set. WPF's ribbon has a set of its own for this; here
/// the weak table of the runtime holds the items, which also makes it safe to change the set while it is enumerated.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
internal sealed class WeakHashSet<T> : IEnumerable<T>
    where T : class
{
    /// <summary>The value every item is stored with; only the keys of the table matter.</summary>
    private static readonly object Present = new();

    /// <summary>The items, held weakly.</summary>
    private readonly ConditionalWeakTable<T, object> _items = [];

    /// <summary>Gets the number of items that are still alive.</summary>
    internal int Count
    {
        get
        {
            var count = 0;
            foreach (var unused in _items)
            {
                count++;
            }

            return count;
        }
    }

    /// <inheritdoc/>
    public IEnumerator<T> GetEnumerator()
    {
        foreach (var item in _items)
        {
            yield return item.Key;
        }
    }

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Adds an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True when the item was not in the set.</returns>
    internal bool Add(T item) => _items.TryAdd(item, Present);

    /// <summary>Removes an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True when the item was in the set.</returns>
    internal bool Remove(T item) => _items.Remove(item);

    /// <summary>Checks whether an item is in the set.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True when the item is in the set.</returns>
    internal bool Contains(T item) => _items.TryGetValue(item, out _);

    /// <summary>Removes every item.</summary>
    internal void Clear() => _items.Clear();
}
