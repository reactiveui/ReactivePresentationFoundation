// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Provides an owned, freezable collection of GeneralTransform values.</summary>
public sealed class GeneralTransformCollection : Animatable, IList<GeneralTransform>, System.Collections.IList
{
    /// <summary>Selects cloning of base values.</summary>
    private const int BaseClone = 0;

    /// <summary>Selects cloning of current values.</summary>
    private const int CurrentClone = 1;

    /// <summary>Selects freezing of base values.</summary>
    private const int FrozenBaseClone = 2;

    /// <summary>Selects freezing of current values.</summary>
    private const int FrozenCurrentClone = 3;

    /// <summary>Explains that collection values must be non-null.</summary>
    private const string NullValueMessage = "The collection cannot contain null.";

    /// <summary>Stores the owned values.</summary>
    private readonly List<GeneralTransform> _items;

    /// <summary>Counts modifications for enumerator validation.</summary>
    private int _version;

    /// <summary>Initializes a new instance of the <see cref="GeneralTransformCollection"/> class.</summary>
    public GeneralTransformCollection()
        : this(0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GeneralTransformCollection"/> class with the requested capacity.</summary>
    /// <param name="capacity">The initial capacity.</param>
    public GeneralTransformCollection(int capacity) => _items = [with(capacity: capacity)];

    /// <summary>Initializes a new instance of the <see cref="GeneralTransformCollection"/> class from supplied values.</summary>
    /// <param name="collection">The initial values.</param>
    public GeneralTransformCollection(IEnumerable<GeneralTransform> collection)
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

    bool ICollection<GeneralTransform>.IsReadOnly
    {
        get
        {
            ReadPreamble();
            return IsFrozen;
        }
    }

    bool System.Collections.IList.IsReadOnly => ((ICollection<GeneralTransform>)this).IsReadOnly;

    bool System.Collections.IList.IsFixedSize
    {
        get
        {
            ReadPreamble();
            return IsFrozen;
        }
    }

    bool System.Collections.ICollection.IsSynchronized
    {
        get
        {
            ReadPreamble();
            return IsFrozen || Dispatcher is not null;
        }
    }

    object System.Collections.ICollection.SyncRoot
    {
        get
        {
            ReadPreamble();
            return this;
        }
    }

    /// <summary>Gets or sets the value at the supplied index.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The indexed value.</returns>
    public GeneralTransform this[int index]
    {
        get
        {
            ReadPreamble();
            return _items[index];
        }

        set
        {
            if (value is null)
            {
                throw new ArgumentException(NullValueMessage);
            }

            WritePreamble();
            var previous = _items[index];
            if (!ReferenceEquals(previous, value))
            {
                OnFreezablePropertyChanged(previous, value);
                _items[index] = value;
            }

            _version++;
            WritePostscript();
        }
    }

    object System.Collections.IList.this[int index]
    {
        get => this[index];
        set => this[index] = Cast(value);
    }

    /// <summary>Adds a value.</summary>
    /// <param name="value">The value to add.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches genuine WPF parameter names.")]
    public void Add(GeneralTransform value) => AddHelper(value);

    /// <summary>Inserts a value at the supplied index.</summary>
    /// <param name="index">The zero-based insertion index.</param>
    /// <param name="value">The value to insert.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches genuine WPF parameter names.")]
    public void Insert(int index, GeneralTransform value)
    {
        if (value is null)
        {
            throw new ArgumentException(NullValueMessage);
        }

        WritePreamble();
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, _items.Count);
        OnFreezablePropertyChanged(null, value);
        _items.Insert(index, value);
        _version++;
        WritePostscript();
    }

    /// <summary>Removes a value.</summary>
    /// <param name="value">The value to remove.</param>
    /// <returns>Whether the value was present.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches genuine WPF parameter names.")]
    public bool Remove(GeneralTransform value)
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
    /// <param name="value">The value to find.</param>
    /// <returns>Whether the value is present.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches genuine WPF parameter names.")]
    public bool Contains(GeneralTransform value)
    {
        ReadPreamble();
        return _items.Contains(value);
    }

    /// <summary>Finds the first matching value.</summary>
    /// <param name="value">The value to find.</param>
    /// <returns>The first matching index, or negative one.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches genuine WPF parameter names.")]
    public int IndexOf(GeneralTransform value)
    {
        ReadPreamble();
        return _items.IndexOf(value);
    }

    /// <summary>Copies the values into an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The starting destination index.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches genuine WPF parameter names.")]
    public void CopyTo(GeneralTransform[] array, int index)
    {
        ReadPreamble();
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, array.Length - _items.Count);
        _items.CopyTo(array, index);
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
    public new GeneralTransformCollection Clone() => (GeneralTransformCollection)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The mutable copy.</returns>
    public new GeneralTransformCollection CloneCurrentValue() => (GeneralTransformCollection)base.CloneCurrentValue();

    int System.Collections.IList.Add(object value) => AddHelper(Cast(value));

    void System.Collections.IList.Insert(int index, object value) => Insert(index, Cast(value));

    bool System.Collections.IList.Contains(object value) => Contains(value as GeneralTransform);

    int System.Collections.IList.IndexOf(object value) => IndexOf(value as GeneralTransform);

    void System.Collections.IList.Remove(object value)
    {
        _ = Remove(value as GeneralTransform);
    }

    void System.Collections.ICollection.CopyTo(Array array, int index)
    {
        ReadPreamble();
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, array.Length - _items.Count);
        if (array.Rank != 1)
        {
            throw new ArgumentException("Array must have rank one.");
        }

        try
        {
            for (var offset = 0; offset < _items.Count; offset++)
            {
                array.SetValue(_items[offset], index + offset);
            }
        }
        catch (InvalidCastException exception)
        {
            throw new ArgumentException("Invalid destination array.", exception);
        }
    }

    IEnumerator<GeneralTransform> IEnumerable<GeneralTransform>.GetEnumerator() => GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => ((IEnumerable<GeneralTransform>)this).GetEnumerator();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new GeneralTransformCollection();

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches genuine WPF parameter names.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Matches genuine WPF parameter names.")]
    protected override void CloneCore(Freezable source)
    {
        base.CloneCore(source);
        CopyItems((GeneralTransformCollection)source, BaseClone);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches genuine WPF parameter names.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Matches genuine WPF parameter names.")]
    protected override void CloneCurrentValueCore(Freezable source)
    {
        base.CloneCurrentValueCore(source);
        CopyItems((GeneralTransformCollection)source, CurrentClone);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches genuine WPF parameter names.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Matches genuine WPF parameter names.")]
    protected override void GetAsFrozenCore(Freezable source)
    {
        base.GetAsFrozenCore(source);
        CopyItems((GeneralTransformCollection)source, FrozenBaseClone);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches genuine WPF parameter names.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Matches genuine WPF parameter names.")]
    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        base.GetCurrentValueAsFrozenCore(source);
        CopyItems((GeneralTransformCollection)source, FrozenCurrentClone);
    }

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking)
    {
        var canFreeze = base.FreezeCore(isChecking);
        for (var index = 0; index < _items.Count && canFreeze; index++)
        {
            canFreeze &= Freeze(_items[index], isChecking);
        }

        return canFreeze;
    }

    /// <summary>Validates and unboxes a value from the non-generic collection interface.</summary>
    /// <param name="value">The supplied value.</param>
    /// <returns>The typed value.</returns>
    private static GeneralTransform Cast(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value is GeneralTransform item ? item : throw new ArgumentException("The collection value has the wrong type.");
    }

    /// <summary>Adds a child and preserves the insertion index during event reentry.</summary>
    /// <param name="value">The child.</param>
    /// <returns>The insertion index.</returns>
    private int AddHelper(GeneralTransform value)
    {
        if (value is null)
        {
            throw new ArgumentException(NullValueMessage);
        }

        WritePreamble();
        OnFreezablePropertyChanged(null, value);
        var index = _items.Count;
        _items.Add(value);
        _version++;
        WritePostscript();
        return index;
    }

    /// <summary>Copies owned values during a graph clone.</summary>
    /// <param name="source">The source collection.</param>
    /// <param name="mode">The graph cloning mode.</param>
    private void CopyItems(GeneralTransformCollection source, int mode)
    {
        foreach (var sourceItem in source._items)
        {
            var item = (GeneralTransform)sourceItem.CloneCollectionItem(
                useCurrentValue: mode is CurrentClone or FrozenCurrentClone,
                freeze: mode is FrozenBaseClone or FrozenCurrentClone);
            OnFreezablePropertyChanged(null, item);
            _items.Add(item);
        }
    }

    /// <summary>Enumerates values and rejects concurrent modifications.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1005",
        Justification = "The public WPF GeneralTransformCollection.Enumerator contract implements IEnumerator without equality members or IEquatable.")]
    public struct Enumerator : IEnumerator<GeneralTransform>
    {
        /// <summary>Marks enumeration as complete.</summary>
        private const int CompletedIndex = -2;

        /// <summary>Identifies the enumerated collection.</summary>
        private readonly GeneralTransformCollection _owner;

        /// <summary>Captures the collection modification version.</summary>
        private readonly int _version;

        /// <summary>Tracks the current position.</summary>
        private int _index;

        /// <summary>Caches the last yielded child.</summary>
        private GeneralTransform _current;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="owner">The collection to enumerate.</param>
        internal Enumerator(GeneralTransformCollection owner)
        {
            _owner = owner;
            _version = owner._version;
            _index = -1;
            _current = default;
        }

        /// <summary>Gets the current value.</summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "SST1460", Justification = "Matches genuine WPF non-readonly metadata.")]
        public GeneralTransform Current
        {
            get
            {
                if (_index < 0)
                {
                    throw new InvalidOperationException("The enumerator has no current value.");
                }

                return _current;
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "SST1460", Justification = "Matches genuine WPF non-readonly metadata.")]
        object System.Collections.IEnumerator.Current => Current;

        /// <summary>Moves to the next value.</summary>
        /// <returns>Whether another value is available.</returns>
        public bool MoveNext()
        {
            Check();
            if (_index > CompletedIndex && _index < _owner._items.Count - 1)
            {
                _index++;
                _current = _owner._items[_index];
                return true;
            }

            _index = CompletedIndex;
            return false;
        }

        /// <summary>Resets the enumerator before the first value.</summary>
        public void Reset()
        {
            Check();
            _index = -1;
        }

        /// <summary>Releases no resources; the enumerator only references its collection.</summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "SST1460", Justification = "Matches genuine WPF non-readonly metadata.")]
        void IDisposable.Dispose()
        {
        }

        /// <summary>Checks initialization, thread access, and the modification version.</summary>
        private readonly void Check()
        {
            _owner.ReadPreamble();
            if (_owner._version == _version)
            {
                return;
            }

            throw new InvalidOperationException("The collection changed during enumeration.");
        }
    }
}
