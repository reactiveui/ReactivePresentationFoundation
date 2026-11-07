// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 FamilyTypefaceCollection.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;
using SC = System.Collections;

namespace System.Windows.Media;

#nullable disable

/// <summary>Stores a font family's typefaces in lookup order.</summary>
public sealed class FamilyTypefaceCollection : IList<FamilyTypeface>, SC.IList
{
    /// <summary>The capacity allocated for the first inserted face.</summary>
    private const int InitialCapacity = 2;

    /// <summary>The factor used when occupied storage reaches capacity.</summary>
    private const int CapacityGrowthFactor = 2;

    /// <summary>The physical typeface collection wrapped by a read-only view, when present.</summary>
    private readonly ICollection<Typeface> _innerList;

    /// <summary>The mutable collection's storage, allocated on its first insertion.</summary>
    private FamilyTypeface[] _items;

    /// <summary>The number of occupied storage slots.</summary>
    private int _count;

    /// <summary>Initializes a new instance of the <see cref="FamilyTypefaceCollection"/> class.</summary>
    internal FamilyTypefaceCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FamilyTypefaceCollection"/> class as a read-only view.</summary>
    /// <param name="innerList">The physical typefaces.</param>
    internal FamilyTypefaceCollection(ICollection<Typeface> innerList)
    {
        _innerList = innerList;
        _count = innerList.Count;
    }

    /// <summary>Gets the number of typefaces in the collection.</summary>
    public int Count => _count;

    /// <summary>Gets a value indicating whether the collection is read-only.</summary>
    public bool IsReadOnly => _innerList is not null;

    /// <inheritdoc/>
    bool SC.ICollection.IsSynchronized => false;

    /// <inheritdoc/>
    object SC.ICollection.SyncRoot => this;

    /// <inheritdoc/>
    bool SC.IList.IsFixedSize => IsReadOnly;

    /// <summary>Gets or sets the typeface at the specified index.</summary>
    /// <param name="index">The zero-based lookup index.</param>
    /// <returns>The typeface at the index.</returns>
    public FamilyTypeface this[int index]
    {
        get => GetItem(index);
        set => SetItem(index, value);
    }

    /// <inheritdoc/>
    object SC.IList.this[int index]
    {
        get => GetItem(index);
        set => SetItem(index, ConvertValue(value));
    }

    /// <summary>Returns an enumerator that reads the collection as it changes.</summary>
    /// <returns>A fresh typeface enumerator.</returns>
    public IEnumerator<FamilyTypeface> GetEnumerator() => new Enumerator(this);

    /// <inheritdoc/>
    SC.IEnumerator SC.IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Adds a typeface to the end of the collection.</summary>
    /// <param name="item">The typeface to add.</param>
    public void Add(FamilyTypeface item) => InsertItem(_count, item);

    /// <summary>Removes all typefaces from the collection.</summary>
    public void Clear() => ClearItems();

    /// <summary>Determines whether an equal typeface belongs to the collection.</summary>
    /// <param name="item">The typeface to find.</param>
    /// <returns>Whether a face has equal style, weight and stretch.</returns>
    public bool Contains(FamilyTypeface item) => FindItem(item) >= 0;

    /// <summary>Copies the typefaces into a destination array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The first destination index.</param>
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves the genuine WPF public parameter name.")]
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the genuine WPF public parameter name.")]
    public void CopyTo(FamilyTypeface[] array, int index) => CopyItems(array, index);

    /// <inheritdoc/>
    void SC.ICollection.CopyTo(Array array, int index) => CopyItems(array, index);

    /// <summary>Removes the first typeface with equal style, weight and stretch.</summary>
    /// <param name="item">The typeface to find.</param>
    /// <returns>Whether a matching face was removed.</returns>
    public bool Remove(FamilyTypeface item)
    {
        VerifyChangeable();
        var index = FindItem(item);
        if (index < 0)
        {
            return false;
        }

        RemoveAt(index);
        return true;
    }

    /// <summary>Finds the first typeface with equal style, weight and stretch.</summary>
    /// <param name="item">The typeface to find.</param>
    /// <returns>The first matching index, or minus one.</returns>
    public int IndexOf(FamilyTypeface item) => FindItem(item);

    /// <summary>Inserts a typeface at the specified position.</summary>
    /// <param name="index">The zero-based insertion index.</param>
    /// <param name="item">The typeface to insert.</param>
    public void Insert(int index, FamilyTypeface item) => InsertItem(index, item);

    /// <summary>Removes the typeface at the specified position.</summary>
    /// <param name="index">The zero-based removal index.</param>
    public void RemoveAt(int index) => RemoveItem(index);

    /// <inheritdoc/>
    int SC.IList.Add(object value) => InsertItem(_count, ConvertValue(value));

    /// <inheritdoc/>
    bool SC.IList.Contains(object value) => FindItem(value as FamilyTypeface) >= 0;

    /// <inheritdoc/>
    int SC.IList.IndexOf(object value) => FindItem(value as FamilyTypeface);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves the genuine WPF explicit interface parameter name.")]
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the genuine WPF explicit interface parameter name.")]
    void SC.IList.Insert(int index, object item) => InsertItem(index, ConvertValue(item));

    /// <inheritdoc/>
    void SC.IList.Remove(object value)
    {
        VerifyChangeable();
        var index = FindItem(value as FamilyTypeface);
        if (index < 0)
        {
            return;
        }

        RemoveItem(index);
    }

    /// <summary>Converts an object before validating an insertion or assignment index.</summary>
    /// <param name="obj">The supplied value.</param>
    /// <returns>The converted typeface.</returns>
    private static FamilyTypeface ConvertValue(object obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        return obj as FamilyTypeface ?? throw new ArgumentException(FamilyTypefaceCollectionResources.Format(
            FamilyTypefaceCollectionResources.CannotConvertType,
            obj.GetType(),
            typeof(FamilyTypeface)));
    }

    /// <summary>Validates, grows storage and inserts a unique typeface.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="item">The nonnull typeface.</param>
    /// <returns>The inserted index.</returns>
    private int InsertItem(int index, FamilyTypeface item)
    {
        ArgumentNullException.ThrowIfNull(item);
        VerifyChangeable();
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Count);
        if (FindItem(item) >= 0)
        {
            throw new ArgumentException(FamilyTypefaceCollectionResources.CompositeFont_DuplicateTypeface);
        }

        if (_items is null)
        {
            _items = new FamilyTypeface[InitialCapacity];
        }
        else if (_count == _items.Length)
        {
            var items = new FamilyTypeface[_count * CapacityGrowthFactor];
            for (var i = 0; i < index; ++i)
            {
                items[i] = _items[i];
            }

            for (var i = index; i < _count; ++i)
            {
                items[i + 1] = _items[i];
            }

            _items = items;
        }
        else if (index < _count)
        {
            for (var i = _count - 1; i >= index; --i)
            {
                _items[i + 1] = _items[i];
            }
        }

        _items[index] = item;
        _count++;
        return index;
    }

    /// <summary>Gets a typeface after validating its index.</summary>
    /// <param name="index">The lookup index.</param>
    /// <returns>The stored typeface.</returns>
    private FamilyTypeface GetItem(int index)
    {
        RangeCheck(index);
        InitializeItemsFromInnerList();
        return _items[index];
    }

    /// <summary>Assigns a nonnull typeface, allowing equal differentiators at other indices.</summary>
    /// <param name="index">The assignment index.</param>
    /// <param name="item">The replacement typeface.</param>
    private void SetItem(int index, FamilyTypeface item)
    {
        ArgumentNullException.ThrowIfNull(item);
        VerifyChangeable();
        RangeCheck(index);
        _items[index] = item;
    }

    /// <summary>Releases the storage and returns the collection to its empty state.</summary>
    private void ClearItems()
    {
        VerifyChangeable();
        _count = 0;
        _items = null;
    }

    /// <summary>Removes an indexed typeface, shifts its successors and releases the tail reference.</summary>
    /// <param name="index">The removal index.</param>
    private void RemoveItem(int index)
    {
        VerifyChangeable();
        RangeCheck(index);
        _count--;
        for (var i = index; i < _count; ++i)
        {
            _items[i] = _items[i + 1];
        }

        _items[_count] = null;
    }

    /// <summary>Searches current mutable typeface values in lookup order.</summary>
    /// <param name="item">The sought typeface.</param>
    /// <returns>The first matching index, or minus one.</returns>
    private int FindItem(FamilyTypeface item)
    {
        InitializeItemsFromInnerList();
        if (_count != 0 && item is not null)
        {
            for (var i = 0; i < _count; ++i)
            {
                if (GetItem(i).Equals(item))
                {
                    return i;
                }
            }
        }

        return -1;
    }

    /// <summary>Creates physical definitions when the read-only view is first accessed.</summary>
    [SuppressMessage("Style", "SST2015", Justification = "WPF fills the captured physical typefaces in enumeration order.")]
    private void InitializeItemsFromInnerList()
    {
        if (_innerList is null || _items is not null)
        {
            return;
        }

        var items = new FamilyTypeface[_count];
        var index = 0;
        foreach (var face in _innerList)
        {
            items[index++] = new(face);
        }

        _items = items;
    }

    /// <summary>Rejects a change to a physical-family view.</summary>
    [SuppressMessage("Style", "RCS1208", Justification = "The explicit guard matches WPF's read-only check.")]
    private void VerifyChangeable()
    {
        if (IsReadOnly)
        {
            throw new NotSupportedException("The object is marked 'Read Only'.");
        }
    }

    /// <summary>Validates an existing item's index using the canonical BCL helpers.</summary>
    /// <param name="index">The existing item's index.</param>
    private void RangeCheck(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _count);
    }

    /// <summary>Validates the destination in canonical order before delegating nonempty copies.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The first destination index.</param>
    private void CopyItems(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        if (array.Rank != 1)
        {
            throw new ArgumentException(FamilyTypefaceCollectionResources.Collection_CopyTo_ArrayCannotBeMultidimensional);
        }

        var elementType = array.GetType().GetElementType();
        if (!elementType.IsAssignableFrom(typeof(FamilyTypeface)))
        {
            throw new ArgumentException(FamilyTypefaceCollectionResources.Format(
                FamilyTypefaceCollectionResources.CannotConvertType,
                typeof(FamilyTypeface[]),
                elementType));
        }

        if (index >= array.Length)
        {
            throw new ArgumentException(FamilyTypefaceCollectionResources.Format(
                FamilyTypefaceCollectionResources.Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength,
                nameof(index),
                nameof(array)));
        }

        if (_count > array.Length - index)
        {
            throw new ArgumentException(FamilyTypefaceCollectionResources.Format(
                FamilyTypefaceCollectionResources.Collection_CopyTo_NumberOfElementsExceedsArrayLength,
                index,
                nameof(array)));
        }

        if (_count == 0)
        {
            return;
        }

        InitializeItemsFromInnerList();
        Array.Copy(_items, 0, array, index, _count);
    }

    /// <summary>Enumerates the live collection without version checks or a storage snapshot.</summary>
    private sealed class Enumerator : IEnumerator<FamilyTypeface>
    {
        /// <summary>The live collection.</summary>
        private readonly FamilyTypefaceCollection _list;

        /// <summary>The most recently visited index.</summary>
        private int _index;

        /// <summary>The most recently visited object, including stale values after reset.</summary>
        private FamilyTypeface _current;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> class.</summary>
        /// <param name="list">The live collection.</param>
        internal Enumerator(FamilyTypefaceCollection list)
        {
            _list = list;
            _index = -1;
        }

        /// <inheritdoc/>
        public FamilyTypeface Current => _current;

        /// <inheritdoc/>
        object SC.IEnumerator.Current => _current ??
            throw new InvalidOperationException(FamilyTypefaceCollectionResources.Enumerator_VerifyContext);

        /// <inheritdoc/>
        public bool MoveNext()
        {
            var count = _list.Count;
            if (_index < count)
            {
                _index++;
                if (_index < count)
                {
                    _current = _list[_index];
                    return true;
                }
            }

            _current = null;
            return false;
        }

        /// <inheritdoc/>
        void SC.IEnumerator.Reset() => _index = -1;

        /// <inheritdoc/>
        public void Dispose()
        {
        }
    }
}
