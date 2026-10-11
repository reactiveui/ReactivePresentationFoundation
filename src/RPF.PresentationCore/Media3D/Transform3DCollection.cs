// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace System.Windows.Media.Media3D;

/// <summary>Provides an owned, freezable collection of Transform3D values.</summary>
public sealed class Transform3DCollection : Animatable, IList<Transform3D>, System.Collections.IList
{
    /// <summary>Selects cloning of base values.</summary>
    private const int BaseClone = 0;

    /// <summary>Selects cloning of current values.</summary>
    private const int CurrentClone = 1;

    /// <summary>Selects freezing of base values.</summary>
    private const int FrozenBaseClone = 2;

    /// <summary>Selects freezing of current values.</summary>
    private const int FrozenCurrentClone = 3;

    /// <summary>Stores the owned values.</summary>
    private readonly List<Transform3D> _items;

    /// <summary>Counts modifications for enumerator validation.</summary>
    private int _version;

    /// <summary>Initializes a new instance of the <see cref="Transform3DCollection"/> class.</summary>
    public Transform3DCollection()
        : this(0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Transform3DCollection"/> class with the requested capacity.</summary>
    /// <param name="capacity">The initial capacity.</param>
    public Transform3DCollection(int capacity) => _items = [with(capacity: capacity)];

    /// <summary>Initializes a new instance of the <see cref="Transform3DCollection"/> class from supplied values.</summary>
    /// <param name="collection">The initial values.</param>
    public Transform3DCollection(IEnumerable<Transform3D> collection)
        : this()
    {
        ArgumentNullException.ThrowIfNull(collection);
        foreach (var item in collection)
        {
            Add(item);
        }
    }

    /// <summary>Gets the number of values.</summary>
    public int Count
    {
        get
        {
            ReadPreamble();
            return _items.Count;
        }
    }

    bool ICollection<Transform3D>.IsReadOnly => IsFrozen;

    bool System.Collections.IList.IsReadOnly => IsFrozen;

    bool System.Collections.IList.IsFixedSize => IsFrozen;

    bool System.Collections.ICollection.IsSynchronized => IsFrozen;

    object System.Collections.ICollection.SyncRoot => this;

    /// <summary>Gets or sets the value at the supplied index.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The indexed value.</returns>
    public Transform3D this[int index]
    {
        get
        {
            ReadPreamble();
            return _items[index];
        }

        set
        {
            WritePreamble();
            ArgumentNullException.ThrowIfNull(value);
            value.VerifyAccess();
            var previous = _items[index];
            OnFreezablePropertyChanged(previous, value);
            _items[index] = value;
            _version++;
            WritePostscript();
        }
    }

    object? System.Collections.IList.this[int index]
    {
        get => this[index];
        set => this[index] = Cast(value);
    }

    /// <summary>Adds a value.</summary>
    /// <param name="item">The value to add.</param>
    public void Add(Transform3D item) => Insert(Count, item);

    /// <summary>Inserts a value at the supplied index.</summary>
    /// <param name="index">The zero-based insertion index.</param>
    /// <param name="item">The value to insert.</param>
    public void Insert(int index, Transform3D item)
    {
        WritePreamble();
        ArgumentNullException.ThrowIfNull(item);
        item.VerifyAccess();
        if ((uint)index > (uint)_items.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        OnFreezablePropertyChanged(null, item);
        _items.Insert(index, item);
        _version++;
        WritePostscript();
    }

    /// <summary>Removes a value.</summary>
    /// <param name="item">The value to remove.</param>
    /// <returns>Whether the value was present.</returns>
    public bool Remove(Transform3D item)
    {
        WritePreamble();
        var index = _items.IndexOf(item);
        if (index < 0)
        {
            return false;
        }

        RemoveAt(index);
        return true;
    }

    /// <summary>Removes the value at the supplied index.</summary>
    /// <param name="index">The zero-based index.</param>
    public void RemoveAt(int index)
    {
        WritePreamble();
        var previous = _items[index];
        OnFreezablePropertyChanged(previous, null);
        _items.RemoveAt(index);
        _version++;
        WritePostscript();
    }

    /// <summary>Removes every value.</summary>
    public void Clear()
    {
        WritePreamble();
        foreach (var previous in _items)
        {
            OnFreezablePropertyChanged(previous, null);
        }

        _items.Clear();
        _version++;
        WritePostscript();
    }

    /// <summary>Determines whether the value is present.</summary>
    /// <param name="item">The value to find.</param>
    /// <returns>Whether the value is present.</returns>
    public bool Contains(Transform3D item)
    {
        ReadPreamble();
        return _items.Contains(item);
    }

    /// <summary>Finds the first matching value.</summary>
    /// <param name="item">The value to find.</param>
    /// <returns>The first matching index, or negative one.</returns>
    public int IndexOf(Transform3D item)
    {
        ReadPreamble();
        return _items.IndexOf(item);
    }

    /// <summary>Copies the values into an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The starting destination index.</param>
    public void CopyTo(Transform3D[] array, int arrayIndex)
    {
        ReadPreamble();
        _items.CopyTo(array, arrayIndex);
    }

    /// <summary>Enumerates values while checking access and modifications.</summary>
    /// <returns>The collection enumerator.</returns>
    public Enumerator GetEnumerator()
    {
        ReadPreamble();
        return new(this);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The mutable copy.</returns>
    public new Transform3DCollection Clone() => (Transform3DCollection)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The mutable copy.</returns>
    public new Transform3DCollection CloneCurrentValue() => (Transform3DCollection)base.CloneCurrentValue();

    int System.Collections.IList.Add(object? value)
    {
        Add(Cast(value));
        return Count - 1;
    }

    void System.Collections.IList.Insert(int index, object? value) => Insert(index, Cast(value));

    bool System.Collections.IList.Contains(object? value) => value is Transform3D item && Contains(item);

    int System.Collections.IList.IndexOf(object? value) => value is Transform3D item ? IndexOf(item) : -1;

    void System.Collections.IList.Remove(object? value)
    {
        WritePreamble();
        if (value is not Transform3D item)
        {
            return;
        }

        _ = Remove(item);
    }

    void System.Collections.ICollection.CopyTo(Array array, int index)
    {
        ReadPreamble();
        ((System.Collections.ICollection)_items).CopyTo(array, index);
    }

    IEnumerator<Transform3D> IEnumerable<Transform3D>.GetEnumerator() => GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => ((IEnumerable<Transform3D>)this).GetEnumerator();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new Transform3DCollection();

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyItems((Transform3DCollection)sourceFreezable, BaseClone);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyItems((Transform3DCollection)sourceFreezable, CurrentClone);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyItems((Transform3DCollection)sourceFreezable, FrozenBaseClone);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyItems((Transform3DCollection)sourceFreezable, FrozenCurrentClone);
    }

    /// <summary>Validates and unboxes a value from the non-generic collection interface.</summary>
    /// <param name="value">The supplied value.</param>
    /// <returns>The typed value.</returns>
    private static Transform3D Cast(object? value) => value is Transform3D item ? item : throw new ArgumentException("The collection value has the wrong type.", nameof(value));

    /// <summary>Copies owned values during a graph clone.</summary>
    /// <param name="source">The source collection.</param>
    /// <param name="mode">The graph cloning mode.</param>
    private void CopyItems(Transform3DCollection source, int mode)
    {
        foreach (var sourceItem in source._items)
        {
            var item = (Transform3D)(mode switch
            {
                BaseClone => sourceItem.Clone(),
                CurrentClone => sourceItem.CloneCurrentValue(),
                FrozenBaseClone => sourceItem.GetAsFrozen(),
                _ => sourceItem.GetCurrentValueAsFrozen(),
            });
            OnFreezablePropertyChanged(null, item);
            _items.Add(item);
        }
    }

    /// <summary>Enumerates values and rejects concurrent modifications.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1005",
        Justification = "The public WPF Transform3DCollection.Enumerator contract implements IEnumerator without equality members or IEquatable.")]
    public struct Enumerator : IEnumerator<Transform3D>
    {
        /// <summary>Identifies the enumerated collection.</summary>
        private readonly Transform3DCollection _owner;

        /// <summary>Captures the collection modification version.</summary>
        private readonly int _version;

        /// <summary>Tracks the current position.</summary>
        private int _index;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="owner">The collection to enumerate.</param>
        internal Enumerator(Transform3DCollection owner)
        {
            _owner = owner;
            _version = owner._version;
            _index = -1;
        }

        /// <summary>Gets the current value.</summary>
        public readonly Transform3D Current
        {
            get
            {
                Check();
                if ((uint)_index >= (uint)_owner._items.Count)
                {
                    throw new InvalidOperationException("The enumerator has no current value.");
                }

                return _owner._items[_index];
            }
        }

        readonly object System.Collections.IEnumerator.Current => Current;

        /// <summary>Moves to the next value.</summary>
        /// <returns>Whether another value is available.</returns>
        public bool MoveNext()
        {
            Check();
            if (_index < _owner._items.Count)
            {
                _index++;
            }

            return _index < _owner._items.Count;
        }

        /// <summary>Resets the enumerator before the first value.</summary>
        public void Reset()
        {
            Check();
            _index = -1;
        }

        /// <summary>Releases no resources; the enumerator only references its collection.</summary>
        readonly void IDisposable.Dispose()
        {
        }

        /// <summary>Checks initialization, thread access, and the modification version.</summary>
        private readonly void Check()
        {
            if (_owner is null)
            {
                throw new InvalidOperationException("The enumerator is uninitialized.");
            }

            _owner.ReadPreamble();
            if (_owner._version == _version)
            {
                return;
            }

            throw new InvalidOperationException("The collection changed during enumeration.");
        }
    }
}
