// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Input;

/// <summary>Stores command bindings in registration order.</summary>
public sealed class CommandBindingCollection : IList
{
    /// <summary>Stores the bindings using composition.</summary>
    private readonly List<CommandBinding> _items = [];

    /// <summary>Initializes a new instance of the <see cref="CommandBindingCollection"/> class.</summary>
    public CommandBindingCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CommandBindingCollection"/> class.</summary>
    /// <param name="commandBindings">The initial bindings.</param>
    public CommandBindingCollection(IList? commandBindings)
    {
        if (commandBindings is null)
        {
            return;
        }

        AddRange(commandBindings);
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
    public CommandBinding this[int index]
    {
        get => _items[index];
        set => _items[index] = value ?? throw new NotSupportedException("Only command bindings are accepted.");
    }

    /// <inheritdoc/>
    object? IList.this[int index]
    {
        get => this[index];
        set => this[index] = RequireBinding(value);
    }

    /// <summary>Adds a binding.</summary>
    /// <param name="commandBinding">The binding to append.</param>
    /// <returns>Zero, matching the WPF collection contract.</returns>
    public int Add(CommandBinding commandBinding)
    {
        _items.Add(RequireBinding(commandBinding));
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
    /// <param name="commandBinding">The binding to insert.</param>
    public void Insert(int index, CommandBinding commandBinding) => _items.Insert(index, RequireBinding(commandBinding));

    /// <summary>Removes the first matching binding.</summary>
    /// <param name="commandBinding">The binding to remove.</param>
    public void Remove(CommandBinding commandBinding) => _items.Remove(commandBinding);

    /// <summary>Removes a binding by index.</summary>
    /// <param name="index">The registration index.</param>
    public void RemoveAt(int index) => _items.RemoveAt(index);

    /// <summary>Removes all bindings.</summary>
    public void Clear() => _items.Clear();

    /// <summary>Finds a binding's index.</summary>
    /// <param name="value">The binding to locate.</param>
    /// <returns>The index, or minus one.</returns>
    public int IndexOf(CommandBinding value) => _items.IndexOf(value);

    /// <summary>Checks whether a binding is present.</summary>
    /// <param name="commandBinding">The binding to locate.</param>
    /// <returns>Whether the binding is present.</returns>
    public bool Contains(CommandBinding commandBinding) => _items.Contains(commandBinding);

    /// <summary>Copies bindings to an array.</summary>
    /// <param name="commandBindings">The destination array.</param>
    /// <param name="index">The destination offset.</param>
    public void CopyTo(CommandBinding[] commandBindings, int index) => _items.CopyTo(commandBindings, index);

    /// <summary>Enumerates bindings in registration order.</summary>
    /// <returns>The binding enumerator.</returns>
    public IEnumerator GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc/>
    int IList.Add(object? value) => Add(RequireBinding(value));

    /// <inheritdoc/>
    void IList.Insert(int index, object? value) => Insert(index, RequireBinding(value));

    /// <inheritdoc/>
    bool IList.Contains(object? value) => value is CommandBinding binding && Contains(binding);

    /// <inheritdoc/>
    int IList.IndexOf(object? value) => value is CommandBinding binding ? IndexOf(binding) : -1;

    /// <inheritdoc/>
    void IList.Remove(object? value)
    {
        if (value is not CommandBinding binding)
        {
            return;
        }

        Remove(binding);
    }

    /// <inheritdoc/>
    void ICollection.CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);

    /// <summary>Captures registrations before callbacks can edit the collection.</summary>
    /// <returns>The binding snapshot.</returns>
    internal CommandBinding[] Snapshot() => _items.ToArray();

    /// <summary>Rejects values that are not command bindings.</summary>
    /// <param name="value">The candidate binding.</param>
    /// <returns>The validated binding.</returns>
    private static CommandBinding RequireBinding(object? value) =>
        value as CommandBinding ?? throw new NotSupportedException("Only command bindings are accepted.");
}
