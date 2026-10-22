// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

/// <summary>Provides an ordered, freezable collection of text effects.</summary>
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public sealed class TextEffectCollection : Animatable, IList, IList<TextEffect>
{
    /// <summary>Stores the immutable prototype for dependency-property defaults.</summary>
    internal static readonly TextEffectCollection Empty = CreateEmpty();

    /// <summary>Stores the collection entries, including duplicate references.</summary>
    private List<TextEffect> _items = [];

    /// <summary>Tracks structural changes for enumeration.</summary>
    private uint _version;

    /// <summary>Initializes a new instance of the <see cref="TextEffectCollection"/> class.</summary>
    public TextEffectCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextEffectCollection"/> class with an initial capacity.</summary>
    /// <param name="capacity">The initial capacity.</param>
    public TextEffectCollection(int capacity) => _items = [with(capacity: capacity)];

    /// <summary>Initializes a new instance of the <see cref="TextEffectCollection"/> class from existing objects.</summary>
    /// <param name="collection">The objects to retain.</param>
    public TextEffectCollection(IEnumerable<TextEffect> collection)
    {
        WritePreamble();
        ArgumentNullException.ThrowIfNull(collection);
        var count = collection switch
        {
            ICollection untyped => untyped.Count,
            ICollection<TextEffect> typed => typed.Count,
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

    bool ICollection<TextEffect>.IsReadOnly
    {
        get
        {
            ReadPreamble();
            return IsFrozen;
        }
    }

    bool IList.IsReadOnly => ((ICollection<TextEffect>)this).IsReadOnly;

    bool IList.IsFixedSize => ((ICollection<TextEffect>)this).IsReadOnly;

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
    public TextEffect this[int index]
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
    public new TextEffectCollection Clone() => (TextEffectCollection)base.Clone();

    /// <summary>Creates a mutable copy of current values.</summary>
    /// <returns>The copied collection.</returns>
    public new TextEffectCollection CloneCurrentValue() => (TextEffectCollection)base.CloneCurrentValue();

    /// <summary>Adds an entry.</summary>
    /// <param name="value">The object to retain.</param>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public parameter as value.")]
    public void Add(TextEffect value) => AddHelper(value);

    /// <summary>Removes every entry.</summary>
    public void Clear()
    {
        WritePreamble();
        var oldItems = _items;
        _items = [with(capacity: oldItems.Capacity)];
        for (var i = oldItems.Count - 1; i >= 0; i--)
        {
            OnFreezablePropertyChanged(oldItems[i], null);
        }

        _version++;
        WritePostscript();
    }

    /// <summary>Determines whether an object occurs in the collection.</summary>
    /// <param name="value">The object to find.</param>
    /// <returns>Whether the object occurs.</returns>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public parameter as value.")]
    public bool Contains(TextEffect value)
    {
        ReadPreamble();
        return _items.Contains(value);
    }

    /// <summary>Finds the first matching entry.</summary>
    /// <param name="value">The object to find.</param>
    /// <returns>The matching index, or negative one.</returns>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public parameter as value.")]
    public int IndexOf(TextEffect value)
    {
        ReadPreamble();
        return _items.IndexOf(value);
    }

    /// <summary>Inserts an entry.</summary>
    /// <param name="index">The insertion position.</param>
    /// <param name="value">The object to retain.</param>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public parameter as value.")]
    public void Insert(int index, TextEffect value)
    {
        ValidateItem(value);
        WritePreamble();
        OnFreezablePropertyChanged(null, value);
        _items.Insert(index, value);
        _version++;
        WritePostscript();
    }

    /// <summary>Removes the first matching entry.</summary>
    /// <param name="value">The object to remove.</param>
    /// <returns>Whether an entry was removed.</returns>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the public parameter as value.")]
    public bool Remove(TextEffect value)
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
    public void CopyTo(TextEffect[] array, int index)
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

    bool IList.Contains(object value) => Contains((value as TextEffect)!);

    int IList.IndexOf(object value) => IndexOf((value as TextEffect)!);

    void IList.Insert(int index, object value) => Insert(index, Cast(value));

    void IList.Remove(object value) => Remove((value as TextEffect)!);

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

    IEnumerator<TextEffect> IEnumerable<TextEffect>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<TextEffect>)this).GetEnumerator();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new TextEffectCollection();

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void CloneCore(Freezable source)
    {
        base.CloneCore(source);
        CopyItems((TextEffectCollection)source, false, false);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void CloneCurrentValueCore(Freezable source)
    {
        base.CloneCurrentValueCore(source);
        CopyItems((TextEffectCollection)source, true, false);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void GetAsFrozenCore(Freezable source)
    {
        base.GetAsFrozenCore(source);
        CopyItems((TextEffectCollection)source, false, true);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF declares the protected override parameter as source.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the protected override parameter as source.")]
    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        base.GetCurrentValueAsFrozenCore(source);
        CopyItems((TextEffectCollection)source, true, true);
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

    /// <summary>Creates the frozen shared metadata prototype.</summary>
    /// <returns>The immutable empty collection.</returns>
    private static TextEffectCollection CreateEmpty()
    {
        var collection = new TextEffectCollection();
        collection.Freeze();
        return collection;
    }

    /// <summary>Rejects null entries using the collection's historical exception contract.</summary>
    /// <param name="value">The entry to validate.</param>
    private static void ValidateItem(TextEffect value)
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
    private static TextEffect Cast(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value as TextEffect ?? throw new ArgumentException("The collection entry has an incompatible type.");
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
    private int AddHelper(TextEffect value)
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

    /// <summary>Copies text effect graphs using the active Freezable copy operation.</summary>
    /// <param name="source">The source collection.</param>
    /// <param name="current">Whether to copy current values.</param>
    /// <param name="frozen">Whether to reuse frozen entries.</param>
    private void CopyItems(TextEffectCollection source, bool current, bool frozen)
    {
        var count = source._items.Count;
        _items = [with(capacity: count)];
        for (var i = 0; i < count; i++)
        {
            var sourceItem = source._items[i];
            var item = (TextEffect)sourceItem.CloneCollectionItem(current, frozen);

            OnFreezablePropertyChanged(null, item);
            _items.Add(item);
        }
    }

    /// <summary>Enumerates entries while detecting structural modifications.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "The WPF enumerator contract does not declare equality members.")]
    [SuppressMessage("Style", "SST1490", Justification = "Preserve the WPF enumerator's declared interface list.")]
    public struct Enumerator : IEnumerator, IEnumerator<TextEffect>
    {
        /// <summary>Marks an enumerator before its first entry.</summary>
        private const int BeforeFirst = -1;

        /// <summary>Marks an enumerator that has passed its final entry.</summary>
        private const int AfterLast = -2;

        /// <summary>Identifies the collection being enumerated.</summary>
        private readonly TextEffectCollection _list;

        /// <summary>Captures its structural version.</summary>
        private readonly uint _version;

        /// <summary>Tracks the position, with negative one before and negative two after enumeration.</summary>
        private int _index;

        /// <summary>Retains the current entry across collection mutations.</summary>
        private TextEffect _current;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="list">The collection to enumerate.</param>
        internal Enumerator(TextEffectCollection list)
        {
            _list = list;
            _version = list._version;
            _index = BeforeFirst;
            _current = default;
        }

        /// <summary>Gets the current entry.</summary>
        [SuppressMessage("Style", "SST1460", Justification = "Readonly modifiers add metadata absent from the WPF enumerator contract.")]
        public TextEffect Current => _index > BeforeFirst ? _current! : throw new InvalidOperationException("The enumerator has no current entry.");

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
            _index = BeforeFirst;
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
