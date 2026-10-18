// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Input;

/// <summary>Stores command gestures in registration order.</summary>
public sealed class InputGestureCollection : IList
{
    /// <summary>Stores the gestures using composition.</summary>
    private readonly List<InputGesture> _items = [];

    /// <summary>Stores whether mutation has been prohibited.</summary>
    private bool _isReadOnly;

    /// <summary>Initializes a new instance of the <see cref="InputGestureCollection"/> class.</summary>
    public InputGestureCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="InputGestureCollection"/> class.</summary>
    /// <param name="inputGestures">The initial gestures.</param>
    public InputGestureCollection(IList? inputGestures)
    {
        if (inputGestures is null)
        {
            return;
        }

        AddRange(inputGestures);
    }

    /// <summary>Gets the number of gestures.</summary>
    public int Count => _items.Count;

    /// <summary>Gets a value indicating whether the collection is read-only.</summary>
    public bool IsReadOnly => _isReadOnly;

    /// <summary>Gets a value indicating whether the collection has a fixed size.</summary>
    public bool IsFixedSize => IsReadOnly;

    /// <summary>Gets a value indicating whether access is synchronized.</summary>
    public bool IsSynchronized => false;

    /// <summary>Gets the synchronization root.</summary>
    public object SyncRoot => this;

    /// <summary>Gets or sets a gesture at its registration index.</summary>
    /// <param name="index">The registration index.</param>
    /// <returns>The gesture.</returns>
    public InputGesture this[int index]
    {
        get => _items[index];
        set
        {
            VerifyMutable();
            _items[index] = RequireGesture(value);
        }
    }

    /// <inheritdoc/>
    object? IList.this[int index]
    {
        get => this[index];
        set => this[index] = RequireGesture(value);
    }

    /// <summary>Adds a gesture.</summary>
    /// <param name="inputGesture">The gesture to append.</param>
    /// <returns>Zero, matching the WPF collection contract.</returns>
    public int Add(InputGesture inputGesture)
    {
        VerifyMutable();
        ArgumentNullException.ThrowIfNull(inputGesture);
        _items.Add(inputGesture);
        return 0;
    }

    /// <summary>Adds gestures from a collection.</summary>
    /// <param name="collection">The gestures to append.</param>
    public void AddRange(ICollection collection)
    {
        VerifyMutable();
        ArgumentNullException.ThrowIfNull(collection);
        foreach (var value in collection)
        {
            _ = Add(RequireGesture(value));
        }
    }

    /// <summary>Inserts a gesture at an index.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="inputGesture">The gesture to insert.</param>
    public void Insert(int index, InputGesture inputGesture)
    {
        VerifyMutable();
        _items.Insert(index, RequireGesture(inputGesture));
    }

    /// <summary>Removes the first matching gesture.</summary>
    /// <param name="inputGesture">The gesture to remove.</param>
    public void Remove(InputGesture inputGesture)
    {
        VerifyMutable();
        ArgumentNullException.ThrowIfNull(inputGesture);
        _ = _items.Remove(inputGesture);
    }

    /// <summary>Removes a gesture by index.</summary>
    /// <param name="index">The registration index.</param>
    public void RemoveAt(int index)
    {
        VerifyMutable();
        _items.RemoveAt(index);
    }

    /// <summary>Removes all gestures.</summary>
    public void Clear()
    {
        VerifyMutable();
        _items.Clear();
    }

    /// <summary>Prohibits further changes to the collection.</summary>
    public void Seal() => _isReadOnly = true;

    /// <summary>Finds a gesture's index.</summary>
    /// <param name="value">The gesture to locate.</param>
    /// <returns>The index, or minus one.</returns>
    public int IndexOf(InputGesture value) => _items.IndexOf(value);

    /// <summary>Checks whether a gesture is present.</summary>
    /// <param name="inputGesture">The gesture to locate.</param>
    /// <returns>Whether the gesture is present.</returns>
    public bool Contains(InputGesture inputGesture) => _items.Contains(inputGesture);

    /// <summary>Copies gestures to an array.</summary>
    /// <param name="inputGestures">The destination array.</param>
    /// <param name="index">The destination offset.</param>
    public void CopyTo(InputGesture[] inputGestures, int index) => _items.CopyTo(inputGestures, index);

    /// <summary>Enumerates gestures in registration order.</summary>
    /// <returns>The gesture enumerator.</returns>
    public IEnumerator GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc/>
    int IList.Add(object? value) => Add(RequireGesture(value));

    /// <inheritdoc/>
    void IList.Insert(int index, object? value) => Insert(index, RequireGesture(value));

    /// <inheritdoc/>
    bool IList.Contains(object? value) => value is InputGesture gesture && Contains(gesture);

    /// <inheritdoc/>
    int IList.IndexOf(object? value) => value is InputGesture gesture ? IndexOf(gesture) : -1;

    /// <inheritdoc/>
    void IList.Remove(object? value)
    {
        VerifyMutable();
        if (value is not InputGesture gesture)
        {
            return;
        }

        Remove(gesture);
    }

    /// <inheritdoc/>
    void ICollection.CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);

    /// <summary>Captures registrations before callbacks can edit the collection.</summary>
    /// <returns>The gesture snapshot.</returns>
    internal InputGesture[] Snapshot() => _items.ToArray();

    /// <summary>Rejects values that are not command gestures.</summary>
    /// <param name="value">The candidate gesture.</param>
    /// <returns>The validated gesture.</returns>
    private static InputGesture RequireGesture(object? value) =>
        value as InputGesture ?? throw new NotSupportedException("Only command gestures are accepted.");

    /// <summary>Rejects mutations after the collection has been sealed.</summary>
    private void VerifyMutable()
    {
        if (!IsReadOnly)
        {
            return;
        }

        throw new NotSupportedException("The input gesture collection is read-only.");
    }
}
