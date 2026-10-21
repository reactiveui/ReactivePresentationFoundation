// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

/// <summary>Provides a freezable collection of <see cref="Geometry"/> objects.</summary>
public sealed class GeometryCollection : Animatable, IList<Geometry>, IList
{
    /// <summary>Stores the retained geometry entries.</summary>
    private readonly List<Geometry> _items = [];

    /// <summary>Tracks collection mutations for enumeration.</summary>
    private uint _version;

    /// <summary>Initializes a new instance of the <see cref="GeometryCollection"/> class.</summary>
    public GeometryCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GeometryCollection"/> class.</summary>
    /// <param name="capacity">The initial capacity.</param>
    public GeometryCollection(int capacity) => _items = [with(capacity: capacity)];

    /// <summary>Initializes a new instance of the <see cref="GeometryCollection"/> class.</summary>
    /// <param name="collection">The geometries to add.</param>
    public GeometryCollection(IEnumerable<Geometry> collection)
    {
        ArgumentNullException.ThrowIfNull(collection);
        foreach (var item in collection)
        {
            Validate(item);
            OnFreezablePropertyChanged(null, item);
            _items.Add(item);
        }
    }

    /// <summary>Gets the number of geometries.</summary>
    public int Count
    {
        get
        {
            ReadPreamble();
            return _items.Count;
        }
    }

    bool ICollection<Geometry>.IsReadOnly => IsFrozen;

    bool IList.IsReadOnly => IsFrozen;

    bool IList.IsFixedSize => IsFrozen;

    bool ICollection.IsSynchronized => IsFrozen || Dispatcher is not null;

    object ICollection.SyncRoot => this;

    /// <summary>Gets or replaces a geometry.</summary>
    /// <param name="index">The position.</param>
    /// <returns>The geometry at the position.</returns>
    public Geometry this[int index]
    {
        get
        {
            ReadPreamble();
            return _items[index];
        }

        set
        {
            Validate(value);
            WritePreamble();
            var old = _items[index];
            if (!ReferenceEquals(old, value))
            {
                OnFreezablePropertyChanged(old, value);
                _items[index] = value;
            }

            _version++;
            WritePostscript();
        }
    }

    object IList.this[int index]
    {
        get => this[index];
        set => this[index] = Cast(value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent copy.</returns>
    public new GeometryCollection Clone() => (GeometryCollection)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new GeometryCollection CloneCurrentValue() => (GeometryCollection)base.CloneCurrentValue();

    /// <summary>Adds a geometry.</summary>
    /// <param name="value">The geometry to add.</param>
    [SuppressMessage("Style", "SST1318", Justification = "The parameter names match the WPF reference API.")]
    public void Add(Geometry value)
    {
        Validate(value);
        WritePreamble();
        OnFreezablePropertyChanged(null, value);
        _items.Add(value);
        _version++;
        WritePostscript();
    }

    /// <summary>Removes every geometry.</summary>
    public void Clear()
    {
        WritePreamble();
        foreach (var item in _items)
        {
            OnFreezablePropertyChanged(item, null);
        }

        _items.Clear();
        _version++;
        WritePostscript();
    }

    /// <summary>Determines whether a geometry occurs in the collection.</summary>
    /// <param name="value">The geometry to locate.</param>
    /// <returns>Whether it occurs.</returns>
    [SuppressMessage("Style", "SST1318", Justification = "The parameter names match the WPF reference API.")]
    public bool Contains(Geometry value)
    {
        ReadPreamble();
        return _items.Contains(value);
    }

    /// <summary>Copies geometries to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The destination offset.</param>
    [SuppressMessage("Style", "SST1318", Justification = "The parameter names match the WPF reference API.")]
    public void CopyTo(Geometry[] array, int index)
    {
        ReadPreamble();
        _items.CopyTo(array, index);
    }

    /// <summary>Finds the first matching geometry.</summary>
    /// <param name="value">The geometry to locate.</param>
    /// <returns>The index or -1.</returns>
    [SuppressMessage("Style", "SST1318", Justification = "The parameter names match the WPF reference API.")]
    public int IndexOf(Geometry value)
    {
        ReadPreamble();
        return _items.IndexOf(value);
    }

    /// <summary>Inserts a geometry.</summary>
    /// <param name="index">The insertion position.</param>
    /// <param name="value">The geometry to insert.</param>
    [SuppressMessage("Style", "SST1318", Justification = "The parameter names match the WPF reference API.")]
    public void Insert(int index, Geometry value)
    {
        Validate(value);
        WritePreamble();
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, _items.Count);
        OnFreezablePropertyChanged(null, value);
        _items.Insert(index, value);
        _version++;
        WritePostscript();
    }

    /// <summary>Removes the first matching geometry.</summary>
    /// <param name="value">The geometry to remove.</param>
    /// <returns>Whether the geometry was removed.</returns>
    [SuppressMessage("Style", "SST1318", Justification = "The parameter names match the WPF reference API.")]
    public bool Remove(Geometry value)
    {
        WritePreamble();
        var index = _items.IndexOf(value);
        if (index < 0)
        {
            return false;
        }

        RemoveAt(index);
        return true;
    }

    /// <summary>Removes the geometry at an index.</summary>
    /// <param name="index">The position to remove.</param>
    public void RemoveAt(int index)
    {
        WritePreamble();
        var old = _items[index];
        OnFreezablePropertyChanged(old, null);
        _items.RemoveAt(index);
        _version++;
        WritePostscript();
    }

    /// <summary>Returns an enumerator over the collection.</summary>
    /// <returns>The enumerator.</returns>
    public Enumerator GetEnumerator()
    {
        ReadPreamble();
        return new(this);
    }

    IEnumerator<Geometry> IEnumerable<Geometry>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<Geometry>)this).GetEnumerator();

    int IList.Add(object value)
    {
        Add(Cast(value));
        return Count - 1;
    }

    bool IList.Contains(object value) => value is Geometry geometry && Contains(geometry);

    int IList.IndexOf(object value) => value is Geometry geometry ? IndexOf(geometry) : -1;

    void IList.Insert(int index, object value) => Insert(index, Cast(value));

    void IList.Remove(object value)
    {
        if (value is not Geometry geometry)
        {
            return;
        }

        _ = Remove(geometry);
    }

    void ICollection.CopyTo(Array array, int index)
    {
        ReadPreamble();
        if (array is Geometry[] geometries)
        {
            _items.CopyTo(geometries, index);
            return;
        }

        ArgumentNullException.ThrowIfNull(array);

        for (var i = 0; i < _items.Count; i++)
        {
            array.SetValue(_items[i], index + i);
        }
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new GeometryCollection();

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void CloneCore(Freezable source)
    {
        base.CloneCore(source);
        CopyItems((GeometryCollection)source, currentValue: false, freeze: false);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void CloneCurrentValueCore(Freezable source)
    {
        base.CloneCurrentValueCore(source);
        CopyItems((GeometryCollection)source, currentValue: true, freeze: false);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void GetAsFrozenCore(Freezable source)
    {
        base.GetAsFrozenCore(source);
        CopyItems((GeometryCollection)source, currentValue: false, freeze: true);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        base.GetCurrentValueAsFrozenCore(source);
        CopyItems((GeometryCollection)source, currentValue: true, freeze: true);
    }

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking)
    {
        if (!base.FreezeCore(isChecking))
        {
            return false;
        }

        foreach (var item in _items)
        {
            if (!Freeze(item, isChecking))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Rejects a null entry.</summary>
    /// <param name="value">The geometry to validate.</param>
    private static void Validate(Geometry value) => ArgumentNullException.ThrowIfNull(value);

    /// <summary>Validates an untyped geometry entry.</summary>
    /// <param name="value">The entry to convert.</param>
    /// <returns>The geometry entry.</returns>
    private static Geometry Cast(object value) => value as Geometry ?? throw new ArgumentException("The collection accepts only geometries.", nameof(value));

    /// <summary>Clones retained entries according to the requested Freezable copy mode.</summary>
    /// <param name="source">The original collection.</param>
    /// <param name="currentValue">Whether to copy current values.</param>
    /// <param name="freeze">Whether to obtain frozen copies.</param>
    private void CopyItems(GeometryCollection source, bool currentValue, bool freeze)
    {
        foreach (var oldItem in _items)
        {
            OnFreezablePropertyChanged(oldItem, null);
        }

        _items.Clear();
        foreach (var item in source._items)
        {
            var copy = (Geometry)item.CloneCollectionItem(currentValue, freeze);
            OnFreezablePropertyChanged(null, copy);
            _items.Add(copy);
        }

        _version++;
    }

    /// <summary>Enumerates entries while detecting structural modifications.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "The WPF enumerator contract does not declare equality members.")]
    [SuppressMessage("Style", "SST1490", Justification = "Preserve the WPF enumerator's declared interface list.")]
    public struct Enumerator : IEnumerator, IEnumerator<Geometry>
    {
        /// <summary>Marks an enumerator that has passed its final entry.</summary>
        private const int AfterLast = -2;

        /// <summary>Identifies the collection being enumerated.</summary>
        private readonly GeometryCollection _list;

        /// <summary>Captures its structural version.</summary>
        private readonly uint _version;

        /// <summary>Tracks the position, with negative one before and negative two after enumeration.</summary>
        private int _index;

        /// <summary>Retains the current entry across collection mutations.</summary>
        private Geometry _current;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="list">The collection to enumerate.</param>
        internal Enumerator(GeometryCollection list)
        {
            _list = list;
            _version = list._version;
            _index = -1;
            _current = default;
        }

        /// <summary>Gets the current entry.</summary>
        [SuppressMessage("Style", "SST1460", Justification = "Readonly modifiers add metadata absent from the WPF enumerator contract.")]
        public Geometry Current => _index > -1 ? _current! : throw new InvalidOperationException("The enumerator has no current entry.");

        [SuppressMessage("Style", "SST1460", Justification = "Readonly modifiers add metadata absent from the WPF enumerator contract.")]
        object IEnumerator.Current => Current;

        /// <summary>Advances to the next entry.</summary>
        /// <returns>Whether an entry is available.</returns>
        public bool MoveNext()
        {
            CheckVersion();
            if (_index > AfterLast && _index < _list._items.Count - 1)
            {
                _index++;
                _current = _list._items[_index];
                return true;
            }

            _index = AfterLast;
            return false;
        }

        /// <summary>Returns the enumerator to its initial position.</summary>
        public void Reset()
        {
            CheckVersion();
            _index = -1;
        }

        [SuppressMessage("Style", "SST1460", Justification = "Preserve the WPF Dispose metadata without an IsReadOnly attribute.")]
        void IDisposable.Dispose()
        {
        }

        /// <summary>Checks collection access and its captured version.</summary>
        private void CheckVersion()
        {
            _list.ReadPreamble();
            if (_version == _list._version)
            {
                return;
            }

            throw new InvalidOperationException("The collection changed during enumeration.");
        }
    }
}
