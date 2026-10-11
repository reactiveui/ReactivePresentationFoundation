// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace DeferredFixture;

/// <summary>Implements only generic list interfaces, with Add explicitly implemented.</summary>
public sealed class GenericOnlyList : IList<GenericOnlyNode>
{
    /// <summary>The storage behind the generic-only interface.</summary>
    private readonly List<GenericOnlyNode> _items = [];

    /// <summary>Gets the number of explicit Add calls.</summary>
    public int AddCalls { get; private set; }

    /// <inheritdoc/>
    public int Count => _items.Count;

    /// <inheritdoc/>
    public bool IsReadOnly => false;

    /// <inheritdoc/>
    public GenericOnlyNode this[int index]
    {
        get => _items[index];
        set => _items[index] = value;
    }

    /// <inheritdoc/>
    void ICollection<GenericOnlyNode>.Add(GenericOnlyNode item)
    {
        AddCalls++;
        _items.Add(item);
    }

    /// <inheritdoc/>
    public void Clear() => _items.Clear();

    /// <inheritdoc/>
    public bool Contains(GenericOnlyNode item) => _items.Contains(item);

    /// <inheritdoc/>
    public void CopyTo(GenericOnlyNode[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    /// <inheritdoc/>
    public IEnumerator<GenericOnlyNode> GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc/>
    public int IndexOf(GenericOnlyNode item) => _items.IndexOf(item);

    /// <inheritdoc/>
    public void Insert(int index, GenericOnlyNode item) => _items.Insert(index, item);

    /// <inheritdoc/>
    public bool Remove(GenericOnlyNode item) => _items.Remove(item);

    /// <inheritdoc/>
    public void RemoveAt(int index) => _items.RemoveAt(index);

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
