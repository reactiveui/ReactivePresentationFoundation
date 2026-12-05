// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Collection behavior adapted from dotnet/wpf v10.0.13 FamilyMapCollection.cs.

using System.Collections;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Holds the font family maps of a font family in lookup order.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1600", Justification = "Private collection machinery follows the WPF implementation.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1516", Justification = "Related interface forwarding members are kept together.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1208", Justification = "The branch order follows WPF's collection checks.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "WPF names the public CopyTo parameter index.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1471", Justification = "WPF doubles the backing array capacity.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1107", Justification = "The interface forwarding member follows the WPF operation order.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1502", Justification = "The interface forwarding member follows the WPF operation order.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2001", Justification = "WPF throws ArgumentException for both null and empty targets.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2015", Justification = "The enumerator follows the WPF index progression.")]
public sealed class FontFamilyMapCollection : IList<FontFamilyMap>, IList
{
    private const string ReadOnlyMessage = "The font family map collection is read-only.";
    private const int InitialCapacity = 8;
    private readonly object _owner;
    private FontFamilyMap[] _items;
    private int _count;
    private Action _changed;

    /// <summary>Initializes a new instance of the <see cref="FontFamilyMapCollection"/> class as read-only and empty.</summary>
    internal FontFamilyMapCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FontFamilyMapCollection"/> class for an anonymous family.</summary>
    /// <param name="owner">The composite family owner.</param>
    internal FontFamilyMapCollection(object owner) => _owner = owner;

    /// <summary>Gets the number of maps.</summary>
    public int Count => _count;

    /// <summary>Gets whether the collection is read-only.</summary>
    public bool IsReadOnly => _owner is null;

    /// <summary>Gets or sets a map at the specified index.</summary>
    /// <param name="index">The index of the map.</param>
    /// <returns>The map at the index.</returns>
    public FontFamilyMap this[int index]
    {
        get
        {
            RangeCheck(index);
            return _items[index];
        }

        set
        {
            ArgumentNullException.ThrowIfNull(value);
            VerifyChangeable();
            RangeCheck(index);
            ValidateTarget(value);
            _items[index] = value;
            _changed?.Invoke();
        }
    }

    /// <summary>Adds a map.</summary>
    /// <param name="item">The map to add.</param>
    public void Add(FontFamilyMap item) => Insert(_count, item);

    /// <summary>Removes all maps.</summary>
    public void Clear()
    {
        VerifyChangeable();
        _count = 0;
        _items = null;
        _changed?.Invoke();
    }

    /// <summary>Determines whether the collection contains a map.</summary>
    /// <param name="item">The map to find.</param>
    /// <returns>Whether the map is present.</returns>
    public bool Contains(FontFamilyMap item) => IndexOf(item) >= 0;

    /// <summary>Copies the maps to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The starting index.</param>
    public void CopyTo(FontFamilyMap[] array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        CheckCopyBounds(array.Length, index);
        if (_count != 0)
        {
            Array.Copy(_items, 0, array, index, _count);
        }
    }

    /// <summary>Gets an enumerator over the maps.</summary>
    /// <returns>An enumerator over the maps.</returns>
    public IEnumerator<FontFamilyMap> GetEnumerator() => new MapEnumerator(_items, _count);

    /// <summary>Finds the index of a map.</summary>
    /// <param name="item">The map to find.</param>
    /// <returns>The index, or -1 when absent.</returns>
    public int IndexOf(FontFamilyMap item)
    {
        if (item is not null)
        {
            for (var i = 0; i < _count; i++)
            {
                if (_items[i].Equals(item))
                {
                    return i;
                }
            }
        }

        return -1;
    }

    /// <summary>Inserts a map at an index.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="item">The map to insert.</param>
    public void Insert(int index, FontFamilyMap item)
    {
        ArgumentNullException.ThrowIfNull(item);
        VerifyChangeable();
        if (_count + 1 >= ushort.MaxValue)
        {
            throw new InvalidOperationException("Too many font family maps.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, _count);
        ValidateTarget(item);
        if (_items is null)
        {
            _items = new FontFamilyMap[InitialCapacity];
        }
        else if (_count == _items.Length)
        {
            var replacement = new FontFamilyMap[_count * 2];
            Array.Copy(_items, 0, replacement, 0, index);
            Array.Copy(_items, index, replacement, index + 1, _count - index);
            _items = replacement;
            _items[index] = item;
            _count++;
            _changed?.Invoke();
            return;
        }

        Array.Copy(_items, index, _items, index + 1, _count - index);
        _items[index] = item;
        _count++;
        _changed?.Invoke();
    }

    /// <summary>Removes a map if present.</summary>
    /// <param name="item">The map to remove.</param>
    /// <returns>Whether a map was removed.</returns>
    public bool Remove(FontFamilyMap item)
    {
        VerifyChangeable();
        var index = IndexOf(item);
        if (index < 0)
        {
            return false;
        }

        RemoveAt(index);
        return true;
    }

    /// <summary>Removes a map at the specified index.</summary>
    /// <param name="index">The index of the map.</param>
    public void RemoveAt(int index)
    {
        VerifyChangeable();
        RangeCheck(index);
        _count--;
        Array.Copy(_items, index + 1, _items, index, _count - index);
        _items[_count] = null;
        _changed?.Invoke();
    }

    bool ICollection.IsSynchronized => false;
    object ICollection.SyncRoot => _owner ?? this;
    bool IList.IsFixedSize => IsReadOnly;
    object IList.this[int index] { get => this[index]; set => this[index] = ConvertValue(value); }
    int IList.Add(object value) { var index = _count; Insert(index, ConvertValue(value)); return index; }
    bool IList.Contains(object value) => Contains(value as FontFamilyMap);
    int IList.IndexOf(object value) => IndexOf(value as FontFamilyMap);
    void IList.Insert(int index, object value) => Insert(index, ConvertValue(value));
    void IList.Remove(object value) => Remove(value as FontFamilyMap);
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    void ICollection.CopyTo(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        if (array.Rank != 1)
        {
            throw new ArgumentException("The destination array must be one-dimensional.");
        }

        var elementType = array.GetType().GetElementType();
        if (!elementType!.IsAssignableFrom(typeof(FamilyTypeface)))
        {
            throw new ArgumentException("The destination array has an incompatible element type.");
        }

        CheckCopyBounds(array.Length, index);
        if (_count != 0)
        {
            Array.Copy(_items, 0, array, index, _count);
        }
    }

    /// <summary>Sets the action that runs after the maps changed, which a shared composite font uses to forget what it derived from them.</summary>
    /// <param name="action">The action.</param>
    internal void SetChangedAction(Action action) => _changed = action;

    private static FontFamilyMap ConvertValue(object obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        return obj as FontFamilyMap ?? throw new ArgumentException("The value must be a FontFamilyMap.");
    }

    private static void ValidateTarget(FontFamilyMap item)
    {
        if (string.IsNullOrEmpty(item.Target))
        {
            throw new ArgumentException("The font family map target must be set.");
        }
    }

    private void VerifyChangeable()
    {
        if (IsReadOnly)
        {
            throw new NotSupportedException(ReadOnlyMessage);
        }
    }

    private void RangeCheck(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _count);
    }

    private void CheckCopyBounds(int length, int index)
    {
        if (index >= length || _count > length - index)
        {
            throw new ArgumentException("The destination array is too small.");
        }
    }

    private sealed class MapEnumerator(FontFamilyMap[] items, int count) : IEnumerator<FontFamilyMap>
    {
        private int _index = -1;
        private FontFamilyMap _current;
        public FontFamilyMap Current => _current;
        object IEnumerator.Current => _current ?? throw new InvalidOperationException("The enumerator is not positioned on an item.");
        public bool MoveNext()
        {
            if (_index < count && ++_index < count)
            {
                _current = items[_index];
                return true;
            }

            _current = null;
            return false;
        }

        public void Reset() => _index = -1;
        public void Dispose() { }
    }
}

#nullable restore annotations
