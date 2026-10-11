// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Generic;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Holds the row groups of a table in order.</summary>
public sealed class TableRowGroupCollection : IList<TableRowGroup>, IList
{
    /// <summary>Stores the row groups of the collection.</summary>
    private readonly List<TableRowGroup> _items = [];

    /// <summary>Stores the table that owns the collection, so each row group can report its table.</summary>
    private readonly Table _owner;

    /// <summary>Initializes a new instance of the <see cref="TableRowGroupCollection"/> class.</summary>
    /// <param name="owner">The table that owns the row groups.</param>
    internal TableRowGroupCollection(Table owner)
    {
        _owner = owner;
    }

    /// <summary>Gets or sets the number of row groups the collection can hold before it grows.</summary>
    public int Capacity
    {
        get => _items.Capacity;
        set => _items.Capacity = value;
    }

    /// <summary>Gets the number of row groups in the collection.</summary>
    public int Count => _items.Count;

    /// <summary>Gets whether the collection is read-only, which it never is.</summary>
    public bool IsReadOnly => false;

    /// <summary>Gets whether the collection is synchronized, which it never is.</summary>
    public bool IsSynchronized => false;

    /// <summary>Gets the object that synchronizes access to the collection.</summary>
    public object SyncRoot => _items;

    /// <summary>Gets or sets the row groups at an index.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The item at the index.</returns>
    public TableRowGroup this[int index]
    {
        get => _items[index];
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _ = _items[index].SetParentWithoutNotification(null);
            _items[index] = value;
            _ = value.SetParentWithoutNotification(_owner);
        }
    }

    /// <summary>Adds an item to the end of the collection.</summary>
    /// <param name="item">The item to add.</param>
    public void Add(TableRowGroup item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Add(item);
        _ = item.SetParentWithoutNotification(_owner);
    }

    /// <summary>Removes every item from the collection.</summary>
    public void Clear()
    {
        foreach (var item in _items)
        {
            _ = item.SetParentWithoutNotification(null);
        }

        _items.Clear();
    }

    /// <summary>Reports whether the collection holds an item.</summary>
    /// <param name="item">The item to find.</param>
    /// <returns>Whether the item is in the collection.</returns>
    public bool Contains(TableRowGroup item) => _items.Contains(item);

    /// <summary>Copies the items to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The index in the array to start at.</param>
    public void CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);

    /// <summary>Copies the items to an array of the item type.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The index in the array to start at.</param>
    public void CopyTo(TableRowGroup[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    /// <summary>Finds the index of an item.</summary>
    /// <param name="item">The item to find.</param>
    /// <returns>The zero-based index, or -1 when the item is not in the collection.</returns>
    public int IndexOf(TableRowGroup item) => _items.IndexOf(item);

    /// <summary>Inserts an item at an index.</summary>
    /// <param name="index">The zero-based index to insert at.</param>
    /// <param name="item">The item to insert.</param>
    public void Insert(int index, TableRowGroup item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Insert(index, item);
        _ = item.SetParentWithoutNotification(_owner);
    }

    /// <summary>Removes the first occurrence of an item.</summary>
    /// <param name="item">The item to remove.</param>
    /// <returns>Whether the item was removed.</returns>
    public bool Remove(TableRowGroup item)
    {
        if (!_items.Remove(item))
        {
            return false;
        }

        _ = item.SetParentWithoutNotification(null);
        return true;
    }

    /// <summary>Removes the item at an index.</summary>
    /// <param name="index">The zero-based index of the item to remove.</param>
    public void RemoveAt(int index)
    {
        var item = _items[index];
        _items.RemoveAt(index);
        _ = item.SetParentWithoutNotification(null);
    }

    /// <summary>Removes a range of items.</summary>
    /// <param name="index">The zero-based index of the first item to remove.</param>
    /// <param name="count">The number of items to remove.</param>
    public void RemoveRange(int index, int count)
    {
        for (var offset = index; offset < index + count; offset++)
        {
            _ = _items[offset].SetParentWithoutNotification(null);
        }

        _items.RemoveRange(index, count);
    }

    /// <summary>Returns an enumerator over the items.</summary>
    /// <returns>The enumerator.</returns>
    public IEnumerator<TableRowGroup> GetEnumerator() => _items.GetEnumerator();

    /// <summary>Releases the unused capacity of the collection.</summary>
    public void TrimToSize() => _items.TrimExcess();

    /// <inheritdoc/>
    bool IList.IsFixedSize => false;

    /// <inheritdoc/>
    bool IList.IsReadOnly => false;

    /// <inheritdoc/>
    object IList.this[int index]
    {
        get => _items[index];
        set => this[index] = (TableRowGroup)value;
    }

    /// <inheritdoc/>
    int IList.Add(object value)
    {
        Add((TableRowGroup)value);
        return Count - 1;
    }

    /// <inheritdoc/>
    void IList.Clear() => Clear();

    /// <inheritdoc/>
    bool IList.Contains(object value) => value is TableRowGroup item && Contains(item);

    /// <inheritdoc/>
    int IList.IndexOf(object value) => value is TableRowGroup item ? IndexOf(item) : -1;

    /// <inheritdoc/>
    void IList.Insert(int index, object value) => Insert(index, (TableRowGroup)value);

    /// <inheritdoc/>
    void IList.Remove(object value) => _ = value is TableRowGroup item && Remove(item);

    /// <inheritdoc/>
    void IList.RemoveAt(int index) => RemoveAt(index);

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

#nullable restore annotations
