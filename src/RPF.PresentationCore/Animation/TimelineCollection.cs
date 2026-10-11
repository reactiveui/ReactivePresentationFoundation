// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.Animation;

/// <summary>Provides an ordered, freezable collection of timelines.</summary>
public sealed class TimelineCollection : Animatable, IList, IList<Timeline>
{
    /// <summary>Stores the collection entries, including duplicate references.</summary>
    private List<Timeline> _items = [];

    /// <summary>Tracks structural changes for enumeration.</summary>
    private uint _version;

    /// <summary>Initializes a new instance of the <see cref="TimelineCollection"/> class.</summary>
    public TimelineCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TimelineCollection"/> class with an initial capacity.</summary>
    /// <param name="capacity">The initial capacity.</param>
    public TimelineCollection(int capacity) => _items = [with(capacity: capacity)];

    /// <summary>Initializes a new instance of the <see cref="TimelineCollection"/> class from existing objects.</summary>
    /// <param name="collection">The objects to retain.</param>
    public TimelineCollection(IEnumerable<Timeline> collection)
    {
        WritePreamble();
        ArgumentNullException.ThrowIfNull(collection);
        var count = collection switch
        {
            ICollection untyped => untyped.Count,
            ICollection<Timeline> typed => typed.Count,
            _ => 0,
        };
        _items = [with(capacity: Math.Max(0, count))];
        foreach (var item in collection)
        {
            ValidateItem(item);
            OnFreezablePropertyChanged(null, item);
            _items.Add(item);
        }

        WritePostscript();
    }

    /// <summary>Gets the number of entries.</summary>
    public int Count
    {
        get
        {
            ReadPreamble();
            return _items.Count;
        }
    }

    bool ICollection<Timeline>.IsReadOnly
    {
        get
        {
            ReadPreamble();
            return IsFrozen;
        }
    }

    bool IList.IsReadOnly => ((ICollection<Timeline>)this).IsReadOnly;

    bool IList.IsFixedSize => ((ICollection<Timeline>)this).IsReadOnly;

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

    /// <summary>Gets or sets an entry.</summary>
    /// <param name="index">The entry index.</param>
    /// <returns>The entry.</returns>
    public Timeline this[int index]
    {
        get
        {
            ReadPreamble();
            return _items[index];
        }

        set
        {
            ValidateItem(value);
            WritePreamble();
            var oldValue = _items[index];
            var changing = !ReferenceEquals(oldValue, value);
            if (changing)
            {
                OnFreezablePropertyChanged(oldValue, value);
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

    /// <summary>Creates a mutable copy of base values.</summary>
    /// <returns>The copied collection.</returns>
    public new TimelineCollection Clone() => (TimelineCollection)base.Clone();

    /// <summary>Creates a mutable copy of current values.</summary>
    /// <returns>The copied collection.</returns>
    public new TimelineCollection CloneCurrentValue() => (TimelineCollection)base.CloneCurrentValue();

    /// <summary>Adds an entry.</summary>
    /// <param name="value">The object to retain.</param>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public parameter as value.")]
    public void Add(Timeline value) => AddHelper(value);

    /// <summary>Removes every entry.</summary>
    public void Clear()
    {
        WritePreamble();
        for (var i = _items.Count - 1; i >= 0; i--)
        {
            OnFreezablePropertyChanged(_items[i], null);
        }

        _items.Clear();
        _version++;
        WritePostscript();
    }

    /// <summary>Determines whether an object occurs in the collection.</summary>
    /// <param name="value">The object to find.</param>
    /// <returns>Whether the object occurs.</returns>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public parameter as value.")]
    public bool Contains(Timeline value)
    {
        ReadPreamble();
        return _items.Contains(value);
    }

    /// <summary>Finds the first matching entry.</summary>
    /// <param name="value">The object to find.</param>
    /// <returns>The matching index, or negative one.</returns>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public parameter as value.")]
    public int IndexOf(Timeline value)
    {
        ReadPreamble();
        return _items.IndexOf(value);
    }

    /// <summary>Inserts an entry.</summary>
    /// <param name="index">The insertion position.</param>
    /// <param name="value">The object to retain.</param>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public parameter as value.")]
    public void Insert(int index, Timeline value)
    {
        ValidateItem(value);
        WritePreamble();
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, _items.Count);
        OnFreezablePropertyChanged(null, value);
        _items.Insert(index, value);
        _version++;
        WritePostscript();
    }

    /// <summary>Removes the first matching entry.</summary>
    /// <param name="value">The object to remove.</param>
    /// <returns>Whether an entry was removed.</returns>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public parameter as value.")]
    public bool Remove(Timeline value)
    {
        WritePreamble();
        var index = IndexOf(value);
        if (index < 0)
        {
            return false;
        }

        RemoveAt(index);
        return true;
    }

    /// <summary>Removes an entry at an index.</summary>
    /// <param name="index">The index to remove.</param>
    public void RemoveAt(int index)
    {
        WritePreamble();
        var oldValue = _items[index];
        OnFreezablePropertyChanged(oldValue, null);
        _items.RemoveAt(index);
        _version++;
        WritePostscript();
    }

    /// <summary>Copies entries to a typed array.</summary>
    /// <param name="array">The destination.</param>
    /// <param name="index">The destination offset.</param>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public destination offset as index.")]
    public void CopyTo(Timeline[] array, int index)
    {
        ReadPreamble();
        ValidateArray(array, index);
        _items.CopyTo(array, index);
    }

    /// <summary>Returns an enumerator that detects structural changes.</summary>
    /// <returns>The enumerator.</returns>
    public Enumerator GetEnumerator()
    {
        ReadPreamble();
        return new(this);
    }

    int IList.Add(object value) => AddHelper(Cast(value));

    bool IList.Contains(object value) => Contains((value as Timeline)!);

    int IList.IndexOf(object value) => IndexOf((value as Timeline)!);

    void IList.Insert(int index, object value) => Insert(index, Cast(value));

    void IList.Remove(object value) => Remove((value as Timeline)!);

    void ICollection.CopyTo(Array array, int index)
    {
        ReadPreamble();
        ValidateArray(array, index);
        if (array.Rank != 1)
        {
            throw new ArgumentException("The destination array must have one dimension.");
        }

        try
        {
            for (var i = 0; i < _items.Count; i++)
            {
                array.SetValue(_items[i], index + i);
            }
        }
        catch (InvalidCastException exception)
        {
            throw new ArgumentException("The destination array has an incompatible element type.", exception);
        }
    }

    IEnumerator<Timeline> IEnumerable<Timeline>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<Timeline>)this).GetEnumerator();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new TimelineCollection();

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void CloneCore(Freezable source)
    {
        base.CloneCore(source);
        CopyItems((TimelineCollection)source, false, false);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void CloneCurrentValueCore(Freezable source)
    {
        base.CloneCurrentValueCore(source);
        CopyItems((TimelineCollection)source, true, false);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void GetAsFrozenCore(Freezable source)
    {
        base.GetAsFrozenCore(source);
        CopyItems((TimelineCollection)source, false, true);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        base.GetCurrentValueAsFrozenCore(source);
        CopyItems((TimelineCollection)source, true, true);
    }

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking)
    {
        var canFreeze = base.FreezeCore(isChecking);
        for (var i = 0; i < _items.Count && canFreeze; i++)
        {
            var item = _items[i];
            canFreeze = Freeze(item, isChecking);
        }

        return canFreeze;
    }

    /// <summary>Rejects null entries using the collection's historical exception contract.</summary>
    /// <param name="value">The entry to validate.</param>
    private static void ValidateItem(Timeline value)
    {
        if (value is not null)
        {
            return;
        }

        throw new ArgumentException("The collection cannot contain null entries.");
    }

    /// <summary>Validates an untyped entry.</summary>
    /// <param name="value">The entry to convert.</param>
    /// <returns>The typed entry.</returns>
    private static Timeline Cast(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value as Timeline ?? throw new ArgumentException("The collection entry has an incompatible type.");
    }

    /// <summary>Checks destination bounds in the canonical order.</summary>
    /// <param name="array">The destination.</param>
    /// <param name="index">The destination offset.</param>
    private void ValidateArray(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, array.Length - _items.Count);
    }

    /// <summary>Adds an entry and returns its zero-based index.</summary>
    /// <param name="value">The object to retain.</param>
    /// <returns>The number of entries after insertion.</returns>
    private int AddHelper(Timeline value)
    {
        ValidateItem(value);
        WritePreamble();
        OnFreezablePropertyChanged(null, value);
        _items.Add(value);
        _version++;
        var count = _items.Count;
        WritePostscript();
        return count - 1;
    }

    /// <summary>Copies timeline graphs using the active Freezable copy operation.</summary>
    /// <param name="source">The source collection.</param>
    /// <param name="current">Whether to copy current values.</param>
    /// <param name="frozen">Whether to reuse frozen entries.</param>
    private void CopyItems(TimelineCollection source, bool current, bool frozen)
    {
        var count = source._items.Count;
        _items = [with(capacity: count)];
        for (var i = 0; i < count; i++)
        {
            var sourceItem = source._items[i];
            var item = (Timeline)sourceItem.CloneCollectionItem(current, frozen);

            OnFreezablePropertyChanged(null, item);
            _items.Add(item);
        }
    }

    /// <summary>Enumerates entries while detecting structural modifications.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "The WPF enumerator contract does not declare equality members.")]
    [SuppressMessage("Style", "SST1490", Justification = "Preserve the WPF enumerator's declared interface list.")]
    public struct Enumerator : IEnumerator, IEnumerator<Timeline>
    {
        /// <summary>Marks an enumerator that has passed its final entry.</summary>
        private const int AfterLast = -2;

        /// <summary>Identifies the collection being enumerated.</summary>
        private readonly TimelineCollection _list;

        /// <summary>Captures its structural version.</summary>
        private readonly uint _version;

        /// <summary>Tracks the position, with negative one before and negative two after enumeration.</summary>
        private int _index;

        /// <summary>Retains the current entry across collection mutations.</summary>
        private Timeline _current;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="list">The collection to enumerate.</param>
        internal Enumerator(TimelineCollection list)
        {
            _list = list;
            _version = list._version;
            _index = -1;
            _current = default;
        }

        /// <summary>Gets the current entry.</summary>
        [SuppressMessage("Style", "SST1460", Justification = "Readonly modifiers add metadata absent from the WPF enumerator contract.")]
        public Timeline Current => _index > -1 ? _current! : throw new InvalidOperationException("The enumerator has no current entry.");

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
