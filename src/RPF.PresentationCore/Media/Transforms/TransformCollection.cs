// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
// Adapted from dotnet/wpf Generated/TransformCollection.cs at 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
#nullable disable annotations
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

/// <summary>Provides a freezable collection of <see cref="Transform"/> objects.</summary>
public sealed class TransformCollection : Animatable, IList, IList<Transform>
{
    /// <summary>Stores the retained transformation entries.</summary>
    private List<Transform> _items = [];

    /// <summary>Tracks collection mutations for enumeration.</summary>
    private uint _version;

    /// <summary>Initializes a new instance of the <see cref="TransformCollection"/> class.</summary>
    public TransformCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TransformCollection"/> class.</summary>
    /// <param name="capacity">The initial capacity.</param>
    public TransformCollection(int capacity) => _items = [with(capacity: Math.Max(0, capacity))];

    /// <summary>Initializes a new instance of the <see cref="TransformCollection"/> class.</summary>
    /// <param name="collection">The transformations to add.</param>
    public TransformCollection(IEnumerable<Transform> collection)
    {
        WritePreamble();
        ArgumentNullException.ThrowIfNull(collection);
        foreach (var item in collection)
        {
            Validate(item);
            OnFreezablePropertyChanged(null, item);
            _items.Add(item);
        }

        WritePostscript();
    }

    /// <summary>Gets the number of transformations.</summary>
    public int Count
    {
        get
        {
            ReadPreamble();
            return _items.Count;
        }
    }

    bool ICollection<Transform>.IsReadOnly
    {
        get
        {
            ReadPreamble();
            return IsFrozen;
        }
    }

    bool IList.IsReadOnly => ((ICollection<Transform>)this).IsReadOnly;

    bool IList.IsFixedSize => ((ICollection<Transform>)this).IsReadOnly;

    bool ICollection.IsSynchronized
    {
        get
        {
            ReadPreamble();
            return IsFrozen || Dispatcher is not null;
        }
    }

    object ICollection.SyncRoot
    {
        get
        {
            ReadPreamble();
            return this;
        }
    }

    /// <summary>Gets or replaces a transformation.</summary>
    /// <param name="index">The position.</param>
    /// <returns>The transformation at the position.</returns>
    public Transform this[int index]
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
    public new TransformCollection Clone() => (TransformCollection)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new TransformCollection CloneCurrentValue() => (TransformCollection)base.CloneCurrentValue();

    /// <summary>Adds a transformation.</summary>
    /// <param name="value">The transformation to add.</param>
    [SuppressMessage("Style", "SST1318", Justification = "The parameter names match the WPF reference API.")]
    public void Add(Transform value)
    {
        Validate(value);
        WritePreamble();
        OnFreezablePropertyChanged(null, value);
        _items.Add(value);
        _version++;
        WritePostscript();
    }

    /// <summary>Removes every transformation.</summary>
    public void Clear()
    {
        WritePreamble();
        var oldItems = _items;
        _items = [with(capacity: oldItems.Capacity)];
        for (var index = oldItems.Count - 1; index >= 0; index--)
        {
            OnFreezablePropertyChanged(oldItems[index], null);
        }

        _version++;
        WritePostscript();
    }

    /// <summary>Determines whether a transformation occurs in the collection.</summary>
    /// <param name="value">The transformation to locate.</param>
    /// <returns>Whether it occurs.</returns>
    [SuppressMessage("Style", "SST1318", Justification = "The parameter names match the WPF reference API.")]
    public bool Contains(Transform value)
    {
        ReadPreamble();
        return _items.Contains(value);
    }

    /// <summary>Copies transformations to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The destination offset.</param>
    [SuppressMessage("Style", "SST1318", Justification = "The parameter names match the WPF reference API.")]
    public void CopyTo(Transform[] array, int index)
    {
        ReadPreamble();
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, array.Length - _items.Count);
        _items.CopyTo(array, index);
    }

    /// <summary>Finds the first matching transformation.</summary>
    /// <param name="value">The transformation to locate.</param>
    /// <returns>The index or -1.</returns>
    [SuppressMessage("Style", "SST1318", Justification = "The parameter names match the WPF reference API.")]
    public int IndexOf(Transform value)
    {
        ReadPreamble();
        return _items.IndexOf(value);
    }

    /// <summary>Inserts a transformation.</summary>
    /// <param name="index">The insertion position.</param>
    /// <param name="value">The transformation to insert.</param>
    [SuppressMessage("Style", "SST1318", Justification = "The parameter names match the WPF reference API.")]
    public void Insert(int index, Transform value)
    {
        Validate(value);
        WritePreamble();
        OnFreezablePropertyChanged(null, value);
        _items.Insert(index, value);
        _version++;
        WritePostscript();
    }

    /// <summary>Removes the first matching transformation.</summary>
    /// <param name="value">The transformation to remove.</param>
    /// <returns>Whether the transformation was removed.</returns>
    [SuppressMessage("Style", "SST1318", Justification = "The parameter names match the WPF reference API.")]
    public bool Remove(Transform value)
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

    /// <summary>Removes the transformation at an index.</summary>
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

    IEnumerator<Transform> IEnumerable<Transform>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<Transform>)this).GetEnumerator();

    int IList.Add(object value)
    {
        var item = Cast(value);
        var index = _items.Count;
        Add(item);
        return index;
    }

    bool IList.Contains(object value) => Contains(value as Transform);

    int IList.IndexOf(object value) => IndexOf(value as Transform);

    void IList.Insert(int index, object value) => Insert(index, Cast(value));

    void IList.Remove(object value)
    {
        _ = Remove(value as Transform);
    }

    void ICollection.CopyTo(Array array, int index)
    {
        ReadPreamble();
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, array.Length - _items.Count);
        if (array.Rank != 1)
        {
            throw new ArgumentException("Input array is not a valid rank.");
        }

        try
        {
            var count = _items.Count;
            for (var i = 0; i < count; i++)
            {
                array.SetValue(_items[i], index + i);
            }
        }
        catch (InvalidCastException exception)
        {
            throw new ArgumentException("Destination array is not compatible with objects within 'TransformCollection'.", exception);
        }
    }

    /// <inheritdoc/>
    internal override void OnInheritanceContextChangedCore(EventArgs args)
    {
        base.OnInheritanceContextChangedCore(args);
        for (var index = 0; index < Count; index++)
        {
            var child = _items[index];
            if (ReferenceEquals(child.InheritanceContext, this))
            {
                child.OnInheritanceContextChanged(args);
            }
        }
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new TransformCollection();

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void CloneCore(Freezable source)
    {
        var collection = (TransformCollection)source;
        base.CloneCore(source);
        CopyItems(collection, currentValue: false, freeze: false);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void CloneCurrentValueCore(Freezable source)
    {
        var collection = (TransformCollection)source;
        base.CloneCurrentValueCore(source);
        CopyItems(collection, currentValue: true, freeze: false);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void GetAsFrozenCore(Freezable source)
    {
        var collection = (TransformCollection)source;
        base.GetAsFrozenCore(source);
        CopyItems(collection, currentValue: false, freeze: true);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        var collection = (TransformCollection)source;
        base.GetCurrentValueAsFrozenCore(source);
        CopyItems(collection, currentValue: true, freeze: true);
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
    /// <param name="value">The transformation to validate.</param>
    private static void Validate(Transform value)
    {
        if (value is not null)
        {
            return;
        }

        throw new ArgumentException("Cannot add null to the collection.");
    }

    /// <summary>Validates an untyped transformation entry.</summary>
    /// <param name="value">The entry to convert.</param>
    /// <returns>The transformation entry.</returns>
    private static Transform Cast(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value as Transform ?? throw new ArgumentException(
            $"Cannot add instance of type '{value.GetType().Name}' to a collection of type 'TransformCollection'. Only items of type 'Transform' are allowed.");
    }

    /// <summary>Clones retained entries according to the requested Freezable copy mode.</summary>
    /// <param name="source">The original collection.</param>
    /// <param name="currentValue">Whether to copy current values.</param>
    /// <param name="freeze">Whether to obtain frozen copies.</param>
    private void CopyItems(TransformCollection source, bool currentValue, bool freeze)
    {
        foreach (var oldItem in _items)
        {
            OnFreezablePropertyChanged(oldItem, null);
        }

        _items.Clear();
        foreach (var item in source._items)
        {
            var copy = (Transform)item.CloneCollectionItem(currentValue, freeze);
            OnFreezablePropertyChanged(null, copy);
            _items.Add(copy);
        }
    }

    /// <summary>Enumerates entries while detecting structural modifications.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "The WPF enumerator contract does not declare equality members.")]
    [SuppressMessage("Style", "SST1490", Justification = "Preserve the WPF enumerator's declared interface list.")]
    public struct Enumerator : IEnumerator, IEnumerator<Transform>
    {
        /// <summary>Marks an enumerator that has passed its final entry.</summary>
        private const int AfterLast = -2;

        /// <summary>Identifies the collection being enumerated.</summary>
        private readonly TransformCollection _list;

        /// <summary>Captures its structural version.</summary>
        private readonly uint _version;

        /// <summary>Tracks the position, with negative one before and negative two after enumeration.</summary>
        private int _index;

        /// <summary>Retains the current entry across collection mutations.</summary>
        private Transform _current;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="list">The collection to enumerate.</param>
        internal Enumerator(TransformCollection list)
        {
            _list = list;
            _version = list._version;
            _index = -1;
            _current = default;
        }

        /// <summary>Gets the current entry.</summary>
        [SuppressMessage("Style", "SST1460", Justification = "Readonly modifiers add metadata absent from the WPF enumerator contract.")]
        public Transform Current
        {
            get
            {
                if (_index > -1)
                {
                    return _current;
                }

                throw new InvalidOperationException(_index == -1 ? "The enumerator has not been started." : "The enumerator has reached the end of the collection.");
            }
        }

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

            throw new InvalidOperationException("The enumerator is not valid because the collection changed.");
        }
    }
}
