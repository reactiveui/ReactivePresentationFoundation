// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Input;

/// <summary>Stores input bindings in registration order.</summary>
public sealed class InputBindingCollection : IList
{
    /// <summary>Stores the bindings using composition.</summary>
    private List<InputBinding>? _items;

    /// <summary>Initializes a new instance of the <see cref="InputBindingCollection"/> class.</summary>
    public InputBindingCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="InputBindingCollection"/> class.</summary>
    /// <param name="inputBindings">The initial bindings.</param>
    public InputBindingCollection(IList? inputBindings)
    {
        if (inputBindings is null || inputBindings.Count <= 0)
        {
            return;
        }

        AddRange(inputBindings);
    }

    /// <summary>Gets the number of bindings.</summary>
    public int Count => _items?.Count ?? 0;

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
        get => _items is not null ? _items[index] : throw new ArgumentOutOfRangeException(nameof(index));
        set
        {
            if (_items is null)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            _items[index] = value;
        }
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
        var binding = RequireBinding(inputBinding);
        _items ??= [with(capacity: 1)];
        _items.Add(binding);
        return 0;
    }

    /// <summary>Adds bindings from a collection.</summary>
    /// <param name="collection">The bindings to append.</param>
    public void AddRange(ICollection collection)
    {
        ArgumentNullException.ThrowIfNull(collection);
        if (collection.Count <= 0)
        {
            return;
        }

        _items ??= [with(capacity: collection.Count)];

        // WPF leaves the source enumerator undisposed, including on a partial failure.
        for (var enumerator = collection.GetEnumerator(); enumerator.MoveNext();)
        {
            var binding = RequireBinding(enumerator.Current);
            _items.Add(binding);
        }
    }

    /// <summary>Inserts a binding at an index.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="inputBinding">The binding to insert.</param>
    public void Insert(int index, InputBinding inputBinding)
    {
        var binding = RequireBinding(inputBinding);
        _items?.Insert(index, binding);
    }

    /// <summary>Removes the first matching binding.</summary>
    /// <param name="inputBinding">The binding to remove.</param>
    public void Remove(InputBinding inputBinding)
    {
        if (inputBinding is null)
        {
            return;
        }

        _items?.Remove(inputBinding);
    }

    /// <summary>Removes a binding by index.</summary>
    /// <param name="index">The registration index.</param>
    public void RemoveAt(int index) => _items?.RemoveAt(index);

    /// <summary>Removes all bindings.</summary>
    public void Clear()
    {
        _items?.Clear();
        _items = null;
    }

    /// <summary>Finds a binding's index.</summary>
    /// <param name="value">The binding to locate.</param>
    /// <returns>The index, or minus one.</returns>
    public int IndexOf(InputBinding value) => _items?.IndexOf(value) ?? -1;

    /// <summary>Checks whether a binding is present.</summary>
    /// <param name="inputBinding">The binding to locate.</param>
    /// <returns>Whether the binding is present.</returns>
    public bool Contains(InputBinding inputBinding) => inputBinding is not null && (_items?.Contains(inputBinding) ?? false);

    /// <summary>Copies bindings to an array.</summary>
    /// <param name="inputBindings">The destination array.</param>
    /// <param name="index">The destination offset.</param>
    public void CopyTo(InputBinding[] inputBindings, int index) => _items?.CopyTo(inputBindings, index);

    /// <summary>Enumerates bindings in registration order.</summary>
    /// <returns>The binding enumerator.</returns>
    public IEnumerator GetEnumerator() => (_items ?? new List<InputBinding>(0)).GetEnumerator();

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
    void ICollection.CopyTo(Array array, int index)
    {
        if (_items is null)
        {
            return;
        }

        ((ICollection)_items).CopyTo(array, index);
    }

    /// <summary>Searches current registrations in last-declared-first order.</summary>
    /// <param name="target">The current route element.</param>
    /// <param name="input">The input event.</param>
    /// <returns>The first matching binding, if any.</returns>
    [SuppressMessage("Style", "RCS1146", Justification = "WPF reads the virtual Gesture property twice, which can be observable.")]
    internal InputBinding? FindMatch(object target, InputEventArgs input)
    {
        for (var index = Count - 1; index >= 0; index--)
        {
            var binding = this[index];
            if (binding.Command is not null && binding.Gesture is not null && binding.Gesture.Matches(target, input))
            {
                return binding;
            }
        }

        return null;
    }

    /// <summary>Rejects values that are not input bindings.</summary>
    /// <param name="value">The candidate binding.</param>
    /// <returns>The validated binding.</returns>
    private static InputBinding RequireBinding(object? value) =>
        value as InputBinding ?? throw new NotSupportedException("Only input bindings are accepted.");
}
