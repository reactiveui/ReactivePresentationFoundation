// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows;

#nullable disable annotations

/// <summary>Stores the actions that an event trigger runs, in order.</summary>
public sealed class TriggerActionCollection : IList<TriggerAction>, IList
{
    /// <summary>Stores the actions in insertion order.</summary>
    private readonly List<TriggerAction> _items;

    /// <summary>Initializes a new instance of the <see cref="TriggerActionCollection"/> class.</summary>
    public TriggerActionCollection()
    {
        _items = [];
    }

    /// <summary>Initializes a new instance of the <see cref="TriggerActionCollection"/> class with the given capacity.</summary>
    /// <param name="initialSize">The initial capacity.</param>
    public TriggerActionCollection(int initialSize)
    {
        _items = [with(capacity: initialSize)];
    }

    /// <inheritdoc/>
    public int Count => _items.Count;

    /// <inheritdoc/>
    public bool IsReadOnly => false;

    /// <inheritdoc/>
    public TriggerAction this[int index]
    {
        get => _items[index];
        set => _items[index] = ValidateAction(value);
    }

    /// <inheritdoc/>
    public void Add(TriggerAction item) => _items.Add(ValidateAction(item));

    /// <inheritdoc/>
    public void Clear() => _items.Clear();

    /// <inheritdoc/>
    public bool Contains(TriggerAction item) => _items.Contains(item);

    /// <inheritdoc/>
    public void CopyTo(TriggerAction[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    /// <inheritdoc/>
    public IEnumerator<TriggerAction> GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc/>
    public int IndexOf(TriggerAction item) => _items.IndexOf(item);

    /// <inheritdoc/>
    public void Insert(int index, TriggerAction item) => _items.Insert(index, ValidateAction(item));

    /// <inheritdoc/>
    public bool Remove(TriggerAction item) => _items.Remove(item);

    /// <inheritdoc/>
    public void RemoveAt(int index) => _items.RemoveAt(index);

    /// <inheritdoc/>
    bool ICollection.IsSynchronized => false;

    /// <inheritdoc/>
    object ICollection.SyncRoot => ((ICollection)_items).SyncRoot;

    /// <inheritdoc/>
    bool IList.IsFixedSize => false;

    /// <inheritdoc/>
    object IList.this[int index]
    {
        get => _items[index];
        set => this[index] = ValidateAction(value);
    }

    /// <inheritdoc/>
    int IList.Add(object value)
    {
        Add(ValidateAction(value));
        return _items.Count - 1;
    }

    /// <inheritdoc/>
    bool IList.Contains(object value) => value is TriggerAction action && Contains(action);

    /// <inheritdoc/>
    int IList.IndexOf(object value) => value is TriggerAction action ? IndexOf(action) : -1;

    /// <inheritdoc/>
    void IList.Insert(int index, object value) => Insert(index, ValidateAction(value));

    /// <inheritdoc/>
    void IList.Remove(object value) => _ = value is TriggerAction action && Remove(action);

    /// <inheritdoc/>
    void ICollection.CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Rejects null and non-action values before they enter the collection.</summary>
    /// <param name="value">The value being added or replaced.</param>
    /// <returns>The validated action.</returns>
    private static TriggerAction ValidateAction(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value as TriggerAction ?? throw new ArgumentException("The value must be a TriggerAction.", nameof(value));
    }
}

#nullable restore annotations
