// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Input;

/// <summary>Stores input bindings in registration order.</summary>
public sealed class InputBindingCollection : IList
{
    /// <summary>Stores the bindings using composition.</summary>
    private readonly List<InputBinding> _items = [];

    /// <summary>Initializes a new instance of the <see cref="InputBindingCollection"/> class.</summary>
    public InputBindingCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="InputBindingCollection"/> class.</summary>
    /// <param name="inputBindings">The initial bindings.</param>
    public InputBindingCollection(IList? inputBindings)
    {
        if (inputBindings is null)
        {
            return;
        }

        AddRange(inputBindings);
    }

    /// <summary>Gets the number of bindings.</summary>
    public int Count => _items.Count;

    /// <summary>Gets a value indicating whether the collection is read-only.</summary>
    public bool IsReadOnly => false;

    /// <summary>Gets a value indicating whether the collection has a fixed size.</summary>
    public bool IsFixedSize => false;

    /// <summary>Gets a value indicating whether access is synchronized.</summary>
    public bool IsSynchronized => false;

    /// <summary>Gets the synchronization root.</summary>
    public object SyncRoot => this;

    /// <summary>Gets or sets a binding at its registration index.</summary>
    /// <param name="index">The registration index.</param>
    /// <returns>The binding.</returns>
    public InputBinding this[int index]
    {
        get => _items[index];
        set => _items[index] = RequireBinding(value);
    }

    /// <inheritdoc/>
    object? IList.this[int index]
    {
        get => this[index];
        set => this[index] = RequireBinding(value);
    }

    /// <summary>Adds a binding.</summary>
    /// <param name="inputBinding">The binding to append.</param>
    /// <returns>Zero, matching the WPF collection contract.</returns>
    public int Add(InputBinding inputBinding)
    {
        _items.Add(RequireBinding(inputBinding));
        return 0;
    }

    /// <summary>Adds bindings from a collection.</summary>
    /// <param name="collection">The bindings to append.</param>
    public void AddRange(ICollection collection)
    {
        ArgumentNullException.ThrowIfNull(collection);
        foreach (var value in collection)
        {
            _ = Add(RequireBinding(value));
        }
    }

    /// <summary>Inserts a binding at an index.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="inputBinding">The binding to insert.</param>
    public void Insert(int index, InputBinding inputBinding) => _items.Insert(index, RequireBinding(inputBinding));

    /// <summary>Removes the first matching binding.</summary>
    /// <param name="inputBinding">The binding to remove.</param>
    public void Remove(InputBinding inputBinding) => _items.Remove(inputBinding);

    /// <summary>Removes a binding by index.</summary>
    /// <param name="index">The registration index.</param>
    public void RemoveAt(int index) => _items.RemoveAt(index);

    /// <summary>Removes all bindings.</summary>
    public void Clear() => _items.Clear();

    /// <summary>Finds a binding's index.</summary>
    /// <param name="value">The binding to locate.</param>
    /// <returns>The index, or minus one.</returns>
    public int IndexOf(InputBinding value) => _items.IndexOf(value);

    /// <summary>Checks whether a binding is present.</summary>
    /// <param name="inputBinding">The binding to locate.</param>
    /// <returns>Whether the binding is present.</returns>
    public bool Contains(InputBinding inputBinding) => _items.Contains(inputBinding);

    /// <summary>Copies bindings to an array.</summary>
    /// <param name="inputBindings">The destination array.</param>
    /// <param name="index">The destination offset.</param>
    public void CopyTo(InputBinding[] inputBindings, int index) => _items.CopyTo(inputBindings, index);

    /// <summary>Enumerates bindings in registration order.</summary>
    /// <returns>The binding enumerator.</returns>
    public IEnumerator GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc/>
    int IList.Add(object? value) => Add(RequireBinding(value));

    /// <inheritdoc/>
    void IList.Insert(int index, object? value) => Insert(index, RequireBinding(value));

    /// <inheritdoc/>
    bool IList.Contains(object? value) => value is InputBinding binding && Contains(binding);

    /// <inheritdoc/>
    int IList.IndexOf(object? value) => value is InputBinding binding ? IndexOf(binding) : -1;

    /// <inheritdoc/>
    void IList.Remove(object? value)
    {
        if (value is not InputBinding binding)
        {
            return;
        }

        Remove(binding);
    }

    /// <inheritdoc/>
    void ICollection.CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);

    /// <summary>Captures registrations before callbacks can edit the collection.</summary>
    /// <returns>The binding snapshot.</returns>
    internal InputBinding[] Snapshot() => _items.ToArray();

    /// <summary>Rejects values that are not input bindings.</summary>
    /// <param name="value">The candidate binding.</param>
    /// <returns>The validated binding.</returns>
    private static InputBinding RequireBinding(object? value) =>
        value as InputBinding ?? throw new NotSupportedException("Only input bindings are accepted.");
}
