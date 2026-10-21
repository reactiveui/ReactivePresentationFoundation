// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Media.Animation;

namespace System.Windows.Media;

/// <summary>Provides an observable, freezable collection of dependency objects.</summary>
public sealed class PathSegmentCollection : Animatable, IList, IList<PathSegment>, INotifyCollectionChanged, INotifyPropertyChanged
{
    /// <summary>Stores the collection entries, including duplicate references.</summary>
    private List<PathSegment> _items = [];

    /// <summary>Tracks structural changes for enumeration.</summary>
    private uint _version;

    /// <summary>Tracks active collection and property notifications.</summary>
    private int _notificationDepth;

    /// <summary>Initializes a new instance of the <see cref="PathSegmentCollection"/> class.</summary>
    public PathSegmentCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PathSegmentCollection"/> class with an initial capacity.</summary>
    /// <param name="capacity">The initial capacity.</param>
    public PathSegmentCollection(int capacity) => _items = [with(capacity: capacity)];

    /// <summary>Initializes a new instance of the <see cref="PathSegmentCollection"/> class from existing objects.</summary>
    /// <param name="collection">The objects to retain.</param>
    public PathSegmentCollection(IEnumerable<PathSegment> collection)
    {
        WritePreamble();
        ArgumentNullException.ThrowIfNull(collection);
        var count = collection switch
        {
            ICollection untyped => untyped.Count,
            ICollection<PathSegment> typed => typed.Count,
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

    /// <summary>Occurs when membership changes.</summary>
    [SuppressMessage("Roslynator", "RCS1159", Justification = "The notification interface requires its canonical delegate type.")]
    [SuppressMessage("Style", "SST2304", Justification = "The notification interface requires its canonical delegate type.")]
    private event NotifyCollectionChangedEventHandler CollectionChanged;

    /// <summary>Occurs when the count or indexer changes.</summary>
    [SuppressMessage("Roslynator", "RCS1159", Justification = "The notification interface requires its canonical delegate type.")]
    [SuppressMessage("Style", "SST2304", Justification = "The notification interface requires its canonical delegate type.")]
    private event PropertyChangedEventHandler PrivatePropertyChanged;

    event NotifyCollectionChangedEventHandler INotifyCollectionChanged.CollectionChanged
    {
        add => CollectionChanged += value;
        remove => CollectionChanged -= value;
    }

    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => PrivatePropertyChanged += value;
        remove => PrivatePropertyChanged -= value;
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

    bool ICollection<PathSegment>.IsReadOnly
    {
        get
        {
            ReadPreamble();
            return IsFrozen;
        }
    }

    bool IList.IsReadOnly => ((ICollection<PathSegment>)this).IsReadOnly;

    bool IList.IsFixedSize => ((ICollection<PathSegment>)this).IsReadOnly;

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
    public PathSegment this[int index]
    {
        get
        {
            ReadPreamble();
            return _items[index];
        }

        set
        {
            ValidateItem(value);
            CheckReentrancy();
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
            if (!changing)
            {
                return;
            }

            Notify(new(NotifyCollectionChangedAction.Replace, value, oldValue, index));
        }
    }

    object IList.this[int index]
    {
        get => this[index];
        set => this[index] = Cast(value);
    }

    /// <summary>Creates a mutable copy of base values.</summary>
    /// <returns>The copied collection.</returns>
    public new PathSegmentCollection Clone() => (PathSegmentCollection)base.Clone();

    /// <summary>Creates a mutable copy of current values.</summary>
    /// <returns>The copied collection.</returns>
    public new PathSegmentCollection CloneCurrentValue() => (PathSegmentCollection)base.CloneCurrentValue();

    /// <summary>Adds an entry.</summary>
    /// <param name="value">The object to retain.</param>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public parameter as value.")]
    public void Add(PathSegment value) => AddHelper(value);

    /// <summary>Removes every entry.</summary>
    public void Clear()
    {
        CheckReentrancy();
        WritePreamble();
        for (var i = _items.Count - 1; i >= 0; i--)
        {
            OnFreezablePropertyChanged(_items[i], null);
        }

        _items.Clear();
        _version++;
        WritePostscript();
        Notify(new(NotifyCollectionChangedAction.Reset));
    }

    /// <summary>Determines whether an object occurs in the collection.</summary>
    /// <param name="value">The object to find.</param>
    /// <returns>Whether the object occurs.</returns>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public parameter as value.")]
    public bool Contains(PathSegment value)
    {
        ReadPreamble();
        return _items.Contains(value);
    }

    /// <summary>Finds the first matching entry.</summary>
    /// <param name="value">The object to find.</param>
    /// <returns>The matching index, or negative one.</returns>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public parameter as value.")]
    public int IndexOf(PathSegment value)
    {
        ReadPreamble();
        return _items.IndexOf(value);
    }

    /// <summary>Inserts an entry.</summary>
    /// <param name="index">The insertion position.</param>
    /// <param name="value">The object to retain.</param>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public parameter as value.")]
    public void Insert(int index, PathSegment value)
    {
        ValidateItem(value);
        CheckReentrancy();
        WritePreamble();
        OnFreezablePropertyChanged(null, value);
        _items.Insert(index, value);
        _version++;
        WritePostscript();
        Notify(new(NotifyCollectionChangedAction.Add, value, index));
    }

    /// <summary>Removes the first matching entry.</summary>
    /// <param name="value">The object to remove.</param>
    /// <returns>Whether an entry was removed.</returns>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public parameter as value.")]
    public bool Remove(PathSegment value)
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
        var oldValue = _items[index];
        CheckReentrancy();
        WritePreamble();
        OnFreezablePropertyChanged(oldValue, null);
        _items.RemoveAt(index);
        _version++;
        WritePostscript();
        Notify(new(NotifyCollectionChangedAction.Remove, oldValue, index));
    }

    /// <summary>Copies entries to a typed array.</summary>
    /// <param name="array">The destination.</param>
    /// <param name="index">The destination offset.</param>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public destination offset as index.")]
    public void CopyTo(PathSegment[] array, int index)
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

    bool IList.Contains(object value) => Contains((value as PathSegment)!);

    int IList.IndexOf(object value) => IndexOf((value as PathSegment)!);

    void IList.Insert(int index, object value) => Insert(index, Cast(value));

    void IList.Remove(object value) => Remove((value as PathSegment)!);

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

    IEnumerator<PathSegment> IEnumerable<PathSegment>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<PathSegment>)this).GetEnumerator();

    /// <inheritdoc/>
    internal override void OnInheritanceContextChangedCore(EventArgs args)
    {
        base.OnInheritanceContextChangedCore(args);
        for (var i = 0; i < Count; i++)
        {
            var child = _items[i];
            if (ReferenceEquals(child.InheritanceContext, this))
            {
                child.OnInheritanceContextChanged(args);
            }
        }
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new PathSegmentCollection();

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void CloneCore(Freezable source)
    {
        base.CloneCore(source);
        CopyItems((PathSegmentCollection)source, false, false);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void CloneCurrentValueCore(Freezable source)
    {
        base.CloneCurrentValueCore(source);
        CopyItems((PathSegmentCollection)source, true, false);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void GetAsFrozenCore(Freezable source)
    {
        base.GetAsFrozenCore(source);
        CopyItems((PathSegmentCollection)source, false, true);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        base.GetCurrentValueAsFrozenCore(source);
        CopyItems((PathSegmentCollection)source, true, true);
    }

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking)
    {
        var canFreeze = base.FreezeCore(isChecking);
        for (var i = 0; i < _items.Count && canFreeze; i++)
        {
            var item = _items[i];
            canFreeze = item is Freezable child ? Freeze(child, isChecking) : item.Dispatcher is null;
        }

        return canFreeze;
    }

    /// <summary>Rejects null entries using the collection's historical exception contract.</summary>
    /// <param name="value">The entry to validate.</param>
    private static void ValidateItem(PathSegment value)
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
    private static PathSegment Cast(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value as PathSegment ?? throw new ArgumentException("The collection entry has an incompatible type.");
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

    /// <summary>Adds an entry and returns the historical one-based IList result.</summary>
    /// <param name="value">The object to retain.</param>
    /// <returns>The number of entries after insertion.</returns>
    private int AddHelper(PathSegment value)
    {
        CheckReentrancy();
        ValidateItem(value);
        WritePreamble();
        OnFreezablePropertyChanged(null, value);
        _items.Add(value);
        _version++;
        var count = _items.Count;
        WritePostscript();
        Notify(new(NotifyCollectionChangedAction.Add, value, count - 1));
        return count;
    }

    /// <summary>Copies entries independently while retaining ordinary dependency object identities.</summary>
    /// <param name="source">The source collection.</param>
    /// <param name="current">Whether to copy current values.</param>
    /// <param name="frozen">Whether to reuse frozen entries.</param>
    private void CopyItems(PathSegmentCollection source, bool current, bool frozen)
    {
        var count = source._items.Count;
        _items = [with(capacity: count)];
        for (var i = 0; i < count; i++)
        {
            var sourceItem = source._items[i];
            var item = sourceItem;
            if (sourceItem is Freezable child)
            {
                item = child.CloneCollectionItem(current, frozen) as PathSegment
                    ?? throw new InvalidOperationException("The cloned entry has an incompatible type.");
            }

            OnFreezablePropertyChanged(null, item);
            _items.Add(item);
        }
    }

    /// <summary>Rejects mutations throughout property and collection notifications.</summary>
    private void CheckReentrancy()
    {
        if (_notificationDepth == 0)
        {
            return;
        }

        throw new InvalidOperationException("The collection cannot change during a collection notification.");
    }

    /// <summary>Raises property notifications before the collection notification.</summary>
    /// <param name="args">The membership change.</param>
    private void Notify(NotifyCollectionChangedEventArgs args)
    {
        _notificationDepth++;
        try
        {
            if (args.Action != NotifyCollectionChangedAction.Replace)
            {
                PrivatePropertyChanged?.Invoke(this, new(nameof(Count)));
            }

            PrivatePropertyChanged?.Invoke(this, new("Item[]"));
            CollectionChanged?.Invoke(this, args);
        }
        finally
        {
            _notificationDepth--;
        }
    }

    /// <summary>Enumerates entries while detecting structural modifications.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "The WPF enumerator contract does not declare equality members.")]
    [SuppressMessage("Style", "SST1490", Justification = "Preserve the WPF enumerator's declared interface list.")]
    public struct Enumerator : IEnumerator, IEnumerator<PathSegment>
    {
        /// <summary>Marks an enumerator that has passed its final entry.</summary>
        private const int AfterLast = -2;

        /// <summary>Identifies the collection being enumerated.</summary>
        private readonly PathSegmentCollection _list;

        /// <summary>Captures its structural version.</summary>
        private readonly uint _version;

        /// <summary>Tracks the position, with negative one before and negative two after enumeration.</summary>
        private int _index;

        /// <summary>Retains the current entry across collection mutations.</summary>
        private PathSegment _current;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="list">The collection to enumerate.</param>
        internal Enumerator(PathSegmentCollection list)
        {
            _list = list;
            _version = list._version;
            _index = -1;
            _current = default;
        }

        /// <summary>Gets the current entry.</summary>
        [SuppressMessage("Style", "SST1460", Justification = "Readonly modifiers add metadata absent from the WPF enumerator contract.")]
        public PathSegment Current => _index > -1 ? _current! : throw new InvalidOperationException("The enumerator has no current entry.");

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
