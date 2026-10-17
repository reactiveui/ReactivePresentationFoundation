// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides an owned, freezable collection of int values.</summary>
[System.ComponentModel.TypeConverterAttribute(typeof(Int32CollectionConverter))]
[System.Windows.Markup.ValueSerializerAttribute(typeof(System.Windows.Media.Converters.Int32CollectionValueSerializer))]
public sealed class Int32Collection : Freezable, IList<int>, System.Collections.IList, IFormattable
{
    /// <summary>Stores the number of components in a parsed value.</summary>
    private const int ComponentCount = 1;

    /// <summary>Stores the supported invariant parsing delimiters.</summary>
    private static readonly char[] ParseSeparators = [' ', ',', '\t', '\r', '\n'];

    /// <summary>Stores the owned values.</summary>
    private readonly List<int> _items;

    /// <summary>Counts modifications for enumerator validation.</summary>
    private int _version;

    /// <summary>Initializes a new instance of the <see cref="Int32Collection"/> class.</summary>
    public Int32Collection()
        : this(0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Int32Collection"/> class with the requested capacity.</summary>
    /// <param name="capacity">The initial capacity.</param>
    public Int32Collection(int capacity) => _items = [with(capacity: capacity)];

    /// <summary>Initializes a new instance of the <see cref="Int32Collection"/> class from supplied values.</summary>
    /// <param name="collection">The initial values.</param>
    public Int32Collection(IEnumerable<int> collection)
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

    bool ICollection<int>.IsReadOnly => IsFrozen;

    bool System.Collections.IList.IsReadOnly => IsFrozen;

    bool System.Collections.IList.IsFixedSize => IsFrozen;

    bool System.Collections.ICollection.IsSynchronized => IsFrozen;

    object System.Collections.ICollection.SyncRoot => this;

    /// <summary>Gets or sets the value at the supplied index.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The indexed value.</returns>
    public int this[int index]
    {
        get
        {
            ReadPreamble();
            return _items[index];
        }

        set
        {
            WritePreamble();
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

    /// <summary>Parses invariant-culture values separated by whitespace or commas.</summary>
    /// <param name="source">The formatted values.</param>
    /// <returns>A collection containing the parsed values.</returns>
    public static Int32Collection Parse(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var tokens = source.Split(ParseSeparators, StringSplitOptions.RemoveEmptyEntries);
        var result = new Int32Collection(tokens.Length / ComponentCount);
        foreach (var token in tokens)
        {
            result.Add(int.Parse(token, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture));
        }

        return result;
    }

    /// <summary>Adds a value.</summary>
    /// <param name="value">The value to add.</param>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    public void Add(int value) => Insert(Count, value);

    /// <summary>Inserts a value at the supplied index.</summary>
    /// <param name="index">The zero-based insertion index.</param>
    /// <param name="value">The value to insert.</param>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    public void Insert(int index, int value)
    {
        WritePreamble();
        if ((uint)index > (uint)_items.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        _items.Insert(index, value);
        _version++;
        WritePostscript();
    }

    /// <summary>Removes a value.</summary>
    /// <param name="value">The value to remove.</param>
    /// <returns>Whether the value was present.</returns>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    public bool Remove(int value)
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
        _items.RemoveAt(index);
        _version++;
        WritePostscript();
    }

    /// <summary>Removes every value.</summary>
    public void Clear()
    {
        WritePreamble();
        _items.Clear();
        _version++;
        WritePostscript();
    }

    /// <summary>Determines whether the value is present.</summary>
    /// <param name="value">The value to find.</param>
    /// <returns>Whether the value is present.</returns>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    public bool Contains(int value)
    {
        ReadPreamble();
        return _items.Contains(value);
    }

    /// <summary>Finds the first matching value.</summary>
    /// <param name="value">The value to find.</param>
    /// <returns>The first matching index, or negative one.</returns>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    public int IndexOf(int value)
    {
        ReadPreamble();
        return _items.IndexOf(value);
    }

    /// <summary>Copies the values into an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The starting destination index.</param>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    public void CopyTo(int[] array, int index)
    {
        ReadPreamble();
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
    public new Int32Collection Clone() => (Int32Collection)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The mutable copy.</returns>
    public new Int32Collection CloneCurrentValue() => (Int32Collection)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override string ToString() => ToString(System.Globalization.CultureInfo.CurrentCulture);

    /// <summary>Formats the collection with the supplied culture.</summary>
    /// <param name="provider">The formatting provider.</param>
    /// <returns>The formatted values.</returns>
    public string ToString(IFormatProvider? provider) => Format(null, provider);

    string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => Format(format, formatProvider);

    int System.Collections.IList.Add(object? value)
    {
        Add(Cast(value));
        return Count - 1;
    }

    void System.Collections.IList.Insert(int index, object? value) => Insert(index, Cast(value));

    bool System.Collections.IList.Contains(object? value) => value is int item && Contains(item);

    int System.Collections.IList.IndexOf(object? value) => value is int item ? IndexOf(item) : -1;

    void System.Collections.IList.Remove(object? value)
    {
        WritePreamble();
        if (value is not int item)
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

    IEnumerator<int> IEnumerable<int>.GetEnumerator() => GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => ((IEnumerable<int>)this).GetEnumerator();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new Int32Collection();

    /// <inheritdoc/>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    protected override void CloneCore(Freezable source)
    {
        base.CloneCore(source);
        CopyItems((Int32Collection)source);
    }

    /// <inheritdoc/>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    protected override void CloneCurrentValueCore(Freezable source)
    {
        base.CloneCurrentValueCore(source);
        CopyItems((Int32Collection)source);
    }

    /// <inheritdoc/>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    protected override void GetAsFrozenCore(Freezable source)
    {
        base.GetAsFrozenCore(source);
        CopyItems((Int32Collection)source);
    }

    /// <inheritdoc/>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical WPF Int32Collection parameter name.")]
    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        base.GetCurrentValueAsFrozenCore(source);
        CopyItems((Int32Collection)source);
    }

    /// <summary>Validates and unboxes a value from the non-generic collection interface.</summary>
    /// <param name="value">The supplied value.</param>
    /// <returns>The typed value.</returns>
    private static int Cast(object? value) => value is int item ? item : throw new ArgumentException("The collection value has the wrong type.", nameof(value));

    /// <summary>Copies owned values during a graph clone.</summary>
    /// <param name="source">The source collection.</param>
    private void CopyItems(Int32Collection source)
    {
        _items.AddRange(source._items);
    }

    /// <summary>Formats values without an intermediate projected array.</summary>
    /// <param name="format">The numeric format.</param>
    /// <param name="provider">The formatting provider.</param>
    /// <returns>The formatted values.</returns>
    private string Format(string? format, IFormatProvider? provider)
    {
        ReadPreamble();
        var result = new System.Text.StringBuilder();
        var first = true;
        foreach (var value in _items)
        {
            if (!first)
            {
                _ = result.Append(' ');
            }

            first = false;
            _ = result.Append(value.ToString(format, provider));
        }

        return result.ToString();
    }

    /// <summary>Enumerates values and rejects concurrent modifications.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1005",
        Justification = "The public WPF Int32Collection.Enumerator contract implements IEnumerator without equality members or IEquatable.")]
    public struct Enumerator : IEnumerator<int>
    {
        /// <summary>Identifies the enumerated collection.</summary>
        private readonly Int32Collection _owner;

        /// <summary>Captures the collection modification version.</summary>
        private readonly int _version;

        /// <summary>Tracks the current position.</summary>
        private int _index;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="owner">The collection to enumerate.</param>
        internal Enumerator(Int32Collection owner)
        {
            _owner = owner;
            _version = owner._version;
            _index = -1;
        }

        /// <summary>Gets the current value.</summary>
        public readonly int Current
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
