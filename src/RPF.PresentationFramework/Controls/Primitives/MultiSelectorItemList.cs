// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;

namespace System.Windows.Controls.Primitives;

/// <summary>Exposes the selected items of a <see cref="MultiSelector"/> as an <see cref="IList"/> whose changes go through the selector.</summary>
internal sealed class MultiSelectorItemList : IList
{
    /// <summary>Stores the selector that owns the selection.</summary>
    private readonly MultiSelector _owner;

    /// <summary>Stores the selected items in selection order.</summary>
    private readonly List<object> _items = [];

    /// <summary>Initializes a new instance of the <see cref="MultiSelectorItemList"/> class.</summary>
    /// <param name="owner">The selector that owns the selection.</param>
    internal MultiSelectorItemList(MultiSelector owner) => _owner = owner;

    /// <inheritdoc/>
    public int Count => _items.Count;

    /// <inheritdoc/>
    public bool IsReadOnly => false;

    /// <inheritdoc/>
    public bool IsFixedSize => false;

    /// <inheritdoc/>
    public bool IsSynchronized => false;

    /// <inheritdoc/>
    public object SyncRoot => ((ICollection)_items).SyncRoot;

    /// <inheritdoc/>
#nullable disable annotations
    public object this[int index]
    {
        get => _items[index];
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            var previous = _items[index];
            _owner.ChangeSelectedItems([value], [previous]);
        }
    }

    /// <inheritdoc/>
    public int Add(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        _owner.ChangeSelectedItems([value], null);
        return _items.IndexOf(value);
    }

    /// <inheritdoc/>
    public void Clear() => _owner.ChangeSelectedItems(null, [.. _items]);

    /// <inheritdoc/>
    public bool Contains(object value) => value is not null && _items.Contains(value);

    /// <inheritdoc/>
    public int IndexOf(object value) => value is null ? -1 : _items.IndexOf(value);

    /// <inheritdoc/>
    public void Insert(int index, object value) => Add(value);

    /// <inheritdoc/>
    public void Remove(object value)
    {
        if (value is null || !_items.Contains(value))
        {
            return;
        }

        _owner.ChangeSelectedItems(null, [value]);
    }
#nullable restore annotations

    /// <inheritdoc/>
    public void RemoveAt(int index) => _owner.ChangeSelectedItems(null, [_items[index]]);

    /// <inheritdoc/>
    public void CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);

    /// <inheritdoc/>
    public IEnumerator GetEnumerator() => _items.GetEnumerator();

    /// <summary>Gets the backing list that the selector updates directly.</summary>
    /// <returns>The backing list.</returns>
    internal List<object> GetBackingList() => _items;
}
