// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Generic;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Holds the font family maps of a font family. The collection is read-only, so its items cannot be changed.</summary>
public sealed class FontFamilyMapCollection : IList<FontFamilyMap>, IList
{
    /// <summary>The message for a change to the read-only collection.</summary>
    private const string ReadOnlyMessage = "The font family map collection is read-only.";

    /// <summary>Stores the font family maps.</summary>
    private readonly List<FontFamilyMap> _items = [];

    /// <summary>Initializes a new instance of the <see cref="FontFamilyMapCollection"/> class with no maps.</summary>
    internal FontFamilyMapCollection()
    {
    }

    /// <summary>Gets the number of maps in the collection.</summary>
    public int Count => _items.Count;

    /// <summary>Gets whether the collection is read-only, which it always is.</summary>
    public bool IsReadOnly => true;

    /// <summary>Gets the map at an index. Setting it is not supported.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The map at the index.</returns>
    public FontFamilyMap this[int index]
    {
        get => _items[index];
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            throw new NotSupportedException(ReadOnlyMessage);
        }
    }

    /// <summary>Adds a map. The collection is read-only, so this is not supported.</summary>
    /// <param name="item">The map to add.</param>
    public void Add(FontFamilyMap item)
    {
        ArgumentNullException.ThrowIfNull(item);
        throw new NotSupportedException(ReadOnlyMessage);
    }

    /// <summary>Removes every map. The collection is read-only, so this is not supported.</summary>
    public void Clear() => throw new NotSupportedException(ReadOnlyMessage);

    /// <summary>Reports whether the collection holds a map.</summary>
    /// <param name="item">The map to find.</param>
    /// <returns>Whether the map is in the collection.</returns>
    public bool Contains(FontFamilyMap item) => _items.Contains(item);

    /// <summary>Copies the maps to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The index in the array to start at.</param>
    public void CopyTo(FontFamilyMap[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    /// <summary>Returns an enumerator over the maps.</summary>
    /// <returns>The enumerator.</returns>
    public IEnumerator<FontFamilyMap> GetEnumerator() => _items.GetEnumerator();

    /// <summary>Finds the index of a map.</summary>
    /// <param name="item">The map to find.</param>
    /// <returns>The zero-based index, or -1 when the map is not in the collection.</returns>
    public int IndexOf(FontFamilyMap item) => _items.IndexOf(item);

    /// <summary>Inserts a map. The collection is read-only, so this is not supported.</summary>
    /// <param name="index">The zero-based index to insert at.</param>
    /// <param name="item">The map to insert.</param>
    public void Insert(int index, FontFamilyMap item)
    {
        ArgumentNullException.ThrowIfNull(item);
        throw new NotSupportedException(ReadOnlyMessage);
    }

    /// <summary>Removes a map. The collection is read-only, so this is not supported.</summary>
    /// <param name="item">The map to remove.</param>
    /// <returns>False when the map is not in the collection. Otherwise the collection is read-only, so this is not supported.</returns>
    public bool Remove(FontFamilyMap item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!_items.Contains(item))
        {
            return false;
        }

        throw new NotSupportedException(ReadOnlyMessage);
    }

    /// <summary>Removes the map at an index. The collection is read-only, so this is not supported.</summary>
    /// <param name="index">The zero-based index of the map to remove.</param>
    public void RemoveAt(int index) => throw new NotSupportedException(ReadOnlyMessage);

    /// <summary>Gets whether the collection is synchronized, which it is not.</summary>
    bool ICollection.IsSynchronized => false;

    /// <summary>Gets the object that synchronizes access to the collection.</summary>
    object ICollection.SyncRoot => ((ICollection)_items).SyncRoot;

    /// <summary>Copies the maps to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The index in the array to start at.</param>
    void ICollection.CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);

    /// <summary>Gets whether the collection has a fixed size, which it always has.</summary>
    bool IList.IsFixedSize => true;

    /// <summary>Gets the map at an index. Setting it is not supported.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The map at the index.</returns>
    object IList.this[int index]
    {
        get => _items[index];
        set => this[index] = (FontFamilyMap)value;
    }

    /// <summary>Adds a map. The collection is read-only, so this is not supported.</summary>
    /// <param name="value">The map to add.</param>
    /// <returns>Never returns, because the collection is read-only.</returns>
    int IList.Add(object value)
    {
        Add((FontFamilyMap)value);
        return Count - 1;
    }

    /// <summary>Reports whether the collection holds a map.</summary>
    /// <param name="value">The map to find.</param>
    /// <returns>Whether the map is in the collection.</returns>
    bool IList.Contains(object value) => value is FontFamilyMap map && Contains(map);

    /// <summary>Finds the index of a map.</summary>
    /// <param name="value">The map to find.</param>
    /// <returns>The zero-based index, or -1 when the map is not in the collection.</returns>
    int IList.IndexOf(object value) => value is FontFamilyMap map ? IndexOf(map) : -1;

    /// <summary>Inserts a map. The collection is read-only, so this is not supported.</summary>
    /// <param name="index">The zero-based index to insert at.</param>
    /// <param name="value">The map to insert.</param>
    void IList.Insert(int index, object value) => Insert(index, (FontFamilyMap)value);

    /// <summary>Removes a map. The collection is read-only, so this is not supported.</summary>
    /// <param name="value">The map to remove.</param>
    void IList.Remove(object value) => Remove((FontFamilyMap)value);

    /// <summary>Removes the map at an index. The collection is read-only, so this is not supported.</summary>
    /// <param name="index">The zero-based index of the map to remove.</param>
    void IList.RemoveAt(int index) => RemoveAt(index);

    /// <summary>Returns an enumerator over the maps.</summary>
    /// <returns>The enumerator.</returns>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

#nullable restore annotations
