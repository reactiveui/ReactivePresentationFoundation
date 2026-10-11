// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Text;
using System.Windows.Media.Animation;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Provides an owned, freezable collection of gradient stops.</summary>
public sealed class GradientStopCollection : Animatable, IList<GradientStop>, IList, IFormattable
{
    /// <summary>Selects cloning of base values.</summary>
    private const int BaseClone = 0;

    /// <summary>Selects cloning of current values.</summary>
    private const int CurrentClone = 1;

    /// <summary>Selects freezing of base values.</summary>
    private const int FrozenBaseClone = 2;

    /// <summary>Selects freezing of current values.</summary>
    private const int FrozenCurrentClone = 3;

    /// <summary>The number of tokens in one parsed color/offset pair.</summary>
    private const int TokensPerStop = 2;

    /// <summary>Explains that collection values must be non-null.</summary>
    private const string NullValueMessage = "The collection cannot contain null.";

    /// <summary>Stores the owned stops.</summary>
    private readonly List<GradientStop> _items;

    /// <summary>Counts modifications for enumerator validation.</summary>
    private int _version;

    /// <summary>Initializes a new instance of the <see cref="GradientStopCollection"/> class.</summary>
    public GradientStopCollection()
        : this(0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GradientStopCollection"/> class with the requested capacity.</summary>
    /// <param name="capacity">The initial capacity.</param>
    public GradientStopCollection(int capacity) => _items = [with(capacity: capacity)];

    /// <summary>Initializes a new instance of the <see cref="GradientStopCollection"/> class from supplied stops.</summary>
    /// <param name="collection">The initial stops.</param>
    public GradientStopCollection(IEnumerable<GradientStop> collection)
        : this()
    {
        ArgumentNullException.ThrowIfNull(collection);
        foreach (var value in collection)
        {
            Add(value);
        }
    }

    /// <summary>Gets the number of stops.</summary>
    public int Count
    {
        get
        {
            ReadPreamble();
            return _items.Count;
        }
    }

    bool ICollection<GradientStop>.IsReadOnly
    {
        get
        {
            ReadPreamble();
            return IsFrozen;
        }
    }

    bool IList.IsReadOnly => ((ICollection<GradientStop>)this).IsReadOnly;

    bool IList.IsFixedSize
    {
        get
        {
            ReadPreamble();
            return IsFrozen;
        }
    }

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

    /// <summary>Gets or sets the stop at an index.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The indexed stop.</returns>
    public GradientStop this[int index]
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

    object IList.this[int index]
    {
        get => this[index];
        set => this[index] = Cast(value);
    }

    /// <summary>Parses invariant color/offset pairs separated by whitespace.</summary>
    /// <param name="source">The formatted stop sequence.</param>
    /// <returns>The parsed collection.</returns>
    public static GradientStopCollection Parse(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var tokens = source.Split([',', ' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        if ((tokens.Length & 1) != 0)
        {
            throw new FormatException("Gradient stop text must contain color and offset pairs.");
        }

        var result = new GradientStopCollection(tokens.Length / TokensPerStop);
        for (var index = 0; index < tokens.Length; index += TokensPerStop)
        {
            result.Add(new(
                Color.Parse(tokens[index]),
                double.Parse(tokens[index + 1], Globalization.CultureInfo.InvariantCulture)));
        }

        return result;
    }

    /// <summary>Adds a stop.</summary>
    /// <param name="value">The stop to add.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches genuine WPF parameter names.")]
    public void Add(GradientStop value) => AddHelper(value);

    /// <summary>Inserts a stop at an index.</summary>
    /// <param name="index">The zero-based insertion index.</param>
    /// <param name="value">The stop to insert.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches genuine WPF parameter names.")]
    public void Insert(int index, GradientStop value)
    {
        Validate(value);
        WritePreamble();
        OnFreezablePropertyChanged(null, value);
        _items.Insert(index, value);
        _version++;
        WritePostscript();
    }

    /// <summary>Removes the first matching stop.</summary>
    /// <param name="value">The stop to remove.</param>
    /// <returns>Whether the stop was present.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches genuine WPF parameter names.")]
    public bool Remove(GradientStop value)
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

    /// <summary>Removes the stop at an index.</summary>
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

    /// <summary>Removes all stops.</summary>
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

    /// <summary>Determines whether a stop is present.</summary>
    /// <param name="value">The stop to find.</param>
    /// <returns>Whether the stop is present.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches genuine WPF parameter names.")]
    public bool Contains(GradientStop value)
    {
        ReadPreamble();
        return _items.Contains(value);
    }

    /// <summary>Finds the first matching stop.</summary>
    /// <param name="value">The stop to find.</param>
    /// <returns>The first matching index, or negative one.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches genuine WPF parameter names.")]
    public int IndexOf(GradientStop value)
    {
        ReadPreamble();
        return _items.IndexOf(value);
    }

    /// <summary>Copies stops into an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The starting destination index.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches genuine WPF parameter names.")]
    public void CopyTo(GradientStop[] array, int index)
    {
        ReadPreamble();
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, array.Length - _items.Count);
        _items.CopyTo(array, index);
    }

    /// <summary>Returns an enumerator that detects collection edits.</summary>
    /// <returns>The collection enumerator.</returns>
    public Enumerator GetEnumerator()
    {
        ReadPreamble();
        return new(this);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new GradientStopCollection Clone() => (GradientStopCollection)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new GradientStopCollection CloneCurrentValue() => (GradientStopCollection)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override string ToString() => ToString(Globalization.CultureInfo.CurrentCulture);

    /// <summary>Formats all stops using the supplied culture.</summary>
    /// <param name="provider">The formatting culture.</param>
    /// <returns>The formatted collection.</returns>
    public string ToString(IFormatProvider provider) => ConvertToString(null, provider);

    int IList.Add(object value) => AddHelper(Cast(value));

    void IList.Insert(int index, object value) => Insert(index, Cast(value));

    bool IList.Contains(object value) => Contains(value as GradientStop);

    int IList.IndexOf(object value) => IndexOf(value as GradientStop);

    void IList.Remove(object value) => _ = Remove(value as GradientStop);

    void ICollection.CopyTo(Array array, int index)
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

    IEnumerator<GradientStop> IEnumerable<GradientStop>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<GradientStop>)this).GetEnumerator();

    string IFormattable.ToString(string format, IFormatProvider formatProvider) => ConvertToString(format, formatProvider);

    /// <inheritdoc/>
    internal override void OnInheritanceContextChangedCore(EventArgs args)
    {
        base.OnInheritanceContextChangedCore(args);
        for (var index = 0; index < _items.Count; index++)
        {
            var child = _items[index];
            if (ReferenceEquals(child.InheritanceContext, this))
            {
                child.OnInheritanceContextChanged(args);
            }
        }
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new GradientStopCollection();

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyItems((GradientStopCollection)sourceFreezable, BaseClone);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyItems((GradientStopCollection)sourceFreezable, CurrentClone);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyItems((GradientStopCollection)sourceFreezable, FrozenBaseClone);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyItems((GradientStopCollection)sourceFreezable, FrozenCurrentClone);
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

    /// <summary>Validates and unboxes a non-generic collection value.</summary>
    /// <param name="value">The supplied value.</param>
    /// <returns>The typed stop.</returns>
    private static GradientStop Cast(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value is GradientStop stop ? stop : throw new ArgumentException("The collection value has the wrong type.");
    }

    /// <summary>Rejects null collection entries.</summary>
    /// <param name="value">The supplied stop.</param>
    private static void Validate(GradientStop value)
    {
        if (value is not null)
        {
            return;
        }

        throw new ArgumentException(NullValueMessage);
    }

    /// <summary>Adds a stop and returns its insertion index.</summary>
    /// <param name="value">The stop to add.</param>
    /// <returns>The insertion index.</returns>
    private int AddHelper(GradientStop value)
    {
        Validate(value);
        WritePreamble();
        OnFreezablePropertyChanged(null, value);
        var index = _items.Count;
        _items.Add(value);
        _version++;
        WritePostscript();
        return index;
    }

    /// <summary>Copies owned stops during a graph clone.</summary>
    /// <param name="source">The source collection.</param>
    /// <param name="mode">The graph cloning mode.</param>
    private void CopyItems(GradientStopCollection source, int mode)
    {
        foreach (var sourceItem in source._items)
        {
            var item = (GradientStop)sourceItem.CloneCollectionItem(
                useCurrentValue: mode is CurrentClone or FrozenCurrentClone,
                freeze: mode is FrozenBaseClone or FrozenCurrentClone);
            OnFreezablePropertyChanged(null, item);
            _items.Add(item);
        }
    }

    /// <summary>Formats all stops separated by spaces.</summary>
    /// <param name="format">The optional numeric format.</param>
    /// <param name="provider">The formatting culture.</param>
    /// <returns>The formatted collection.</returns>
    private string ConvertToString(string format, IFormatProvider provider)
    {
        ReadPreamble();
        var builder = new StringBuilder();
        for (var index = 0; index < _items.Count; index++)
        {
            if (index > 0)
            {
                _ = builder.Append(' ');
            }

            _ = builder.Append(((IFormattable)_items[index]).ToString(format, provider));
        }

        return builder.ToString();
    }

    /// <summary>Enumerates stops and rejects concurrent edits.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1005",
        Justification = "The public WPF GradientStopCollection.Enumerator contract implements IEnumerator without equality members or IEquatable.")]
    public struct Enumerator : IEnumerator<GradientStop>
    {
        /// <summary>Marks enumeration as complete.</summary>
        private const int CompletedIndex = -2;

        /// <summary>The enumerated collection.</summary>
        private readonly GradientStopCollection _owner;

        /// <summary>The captured modification version.</summary>
        private readonly int _version;

        /// <summary>The current position.</summary>
        private int _index;

        /// <summary>The last yielded stop.</summary>
        private GradientStop _current;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="owner">The collection to enumerate.</param>
        internal Enumerator(GradientStopCollection owner)
        {
            _owner = owner;
            _version = owner._version;
            _index = -1;
            _current = default;
        }

        /// <summary>Gets the current stop.</summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "SST1460", Justification = "Matches genuine WPF non-readonly metadata.")]
        public GradientStop Current => _index >= 0 ? _current : throw new InvalidOperationException("The enumerator has no current value.");

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "SST1460", Justification = "Matches genuine WPF non-readonly metadata.")]
        object IEnumerator.Current => Current;

        /// <summary>Advances to the next stop.</summary>
        /// <returns>Whether another stop is available.</returns>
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

        /// <summary>Resets before the first stop.</summary>
        public void Reset()
        {
            Check();
            _index = -1;
        }

        /// <summary>Releases no resources.</summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "SST1460", Justification = "Matches genuine WPF non-readonly metadata.")]
        void IDisposable.Dispose()
        {
        }

        /// <summary>Checks access and the captured version.</summary>
        private readonly void Check()
        {
            _owner.ReadPreamble();
            if (_version == _owner._version)
            {
                return;
            }

            throw new InvalidOperationException("The collection changed during enumeration.");
        }
    }
}
