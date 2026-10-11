// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Provides an owned, freezable collection of double values.</summary>
[System.ComponentModel.TypeConverter(typeof(DoubleCollectionConverter))]
[System.Windows.Markup.ValueSerializer(typeof(Converters.DoubleCollectionValueSerializer))]
public sealed class DoubleCollection : Freezable, IList<double>, System.Collections.IList, IFormattable
{
    /// <summary>Describes a missing value between numeric separators.</summary>
    private const string EmptyTokenMessage = "Empty token.";

    /// <summary>Stores the owned values.</summary>
    private readonly List<double> _items;

    /// <summary>Counts modifications for enumerator validation.</summary>
    private int _version;

    /// <summary>Initializes a new instance of the <see cref="DoubleCollection"/> class.</summary>
    public DoubleCollection()
        : this(0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DoubleCollection"/> class with the requested capacity.</summary>
    /// <param name="capacity">The initial capacity.</param>
    public DoubleCollection(int capacity) => _items = [with(capacity: Math.Max(0, capacity))];

    /// <summary>Initializes a new instance of the <see cref="DoubleCollection"/> class from supplied values.</summary>
    /// <param name="collection">The initial values.</param>
    public DoubleCollection(IEnumerable<double> collection)
        : this()
    {
        ArgumentNullException.ThrowIfNull(collection);
        _items.AddRange(collection);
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

    bool ICollection<double>.IsReadOnly
    {
        get
        {
            ReadPreamble();
            return IsFrozen;
        }
    }

    bool System.Collections.IList.IsReadOnly => ((ICollection<double>)this).IsReadOnly;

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
    public double this[int index]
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

    object System.Collections.IList.this[int index]
    {
        get => this[index];
        set => this[index] = Cast(value);
    }

    /// <summary>Parses invariant-culture values separated by whitespace or commas.</summary>
    /// <param name="source">The formatted values.</param>
    /// <returns>A collection containing the parsed values.</returns>
    public static DoubleCollection Parse(string source)
    {
        var result = new DoubleCollection();
        var index = 0;
        source ??= string.Empty;
        while (index < source.Length && char.IsWhiteSpace(source[index]))
        {
            index++;
        }

        while (index < source.Length)
        {
            var start = index;
            while (index < source.Length && !char.IsWhiteSpace(source[index]) && source[index] != ',')
            {
                index++;
            }

            var token = source.Substring(start, index - start);
            ScanSeparators(source, ref index);
            if (token.Length == 0)
            {
                throw new InvalidOperationException(EmptyTokenMessage);
            }

            result.Add(Convert.ToDouble(token, System.Globalization.CultureInfo.InvariantCulture));
        }

        return result;
    }

    /// <summary>Adds a value.</summary>
    /// <param name="value">The value to add.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches the genuine WPF public parameter names.")]
    public void Add(double value) => AddHelper(value);

    /// <summary>Inserts a value at the supplied index.</summary>
    /// <param name="index">The zero-based insertion index.</param>
    /// <param name="value">The value to insert.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches the genuine WPF public parameter names.")]
    public void Insert(int index, double value)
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
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches the genuine WPF public parameter names.")]
    public bool Remove(double value)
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
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches the genuine WPF public parameter names.")]
    public bool Contains(double value)
    {
        ReadPreamble();
        return _items.Contains(value);
    }

    /// <summary>Finds the first matching value.</summary>
    /// <param name="value">The value to find.</param>
    /// <returns>The first matching index, or negative one.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches the genuine WPF public parameter names.")]
    public int IndexOf(double value)
    {
        ReadPreamble();
        return _items.IndexOf(value);
    }

    /// <summary>Copies the values into an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The starting destination index.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches the genuine WPF public parameter names.")]
    public void CopyTo(double[] array, int index)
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
    public new DoubleCollection Clone() => (DoubleCollection)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The mutable copy.</returns>
    public new DoubleCollection CloneCurrentValue() => (DoubleCollection)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override string ToString() => ToString(System.Globalization.CultureInfo.CurrentCulture);

    /// <summary>Formats the collection with the supplied culture.</summary>
    /// <param name="provider">The formatting provider.</param>
    /// <returns>The formatted values.</returns>
    public string ToString(IFormatProvider provider)
    {
        ReadPreamble();
        return ConvertToString(null, provider);
    }

    string IFormattable.ToString(string format, IFormatProvider formatProvider)
    {
        ReadPreamble();
        return ConvertToString(format, formatProvider);
    }

    int System.Collections.IList.Add(object value) => AddHelper(Cast(value));

    void System.Collections.IList.Insert(int index, object value) => Insert(index, Cast(value));

    bool System.Collections.IList.Contains(object value) => value is double item && Contains(item);

    int System.Collections.IList.IndexOf(object value) => value is double item ? IndexOf(item) : -1;

    void System.Collections.IList.Remove(object value)
    {
        if (value is not double item)
        {
            return;
        }

        _ = Remove(item);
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
            for (var value = 0; value < _items.Count; value++)
            {
                array.SetValue(_items[value], index + value);
            }
        }
        catch (InvalidCastException exception)
        {
            throw new ArgumentException("Invalid destination array.", exception);
        }
    }

    IEnumerator<double> IEnumerable<double>.GetEnumerator() => GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => ((IEnumerable<double>)this).GetEnumerator();

    /// <summary>Formats values without an intermediate projected array.</summary>
    /// <param name="format">The numeric format.</param>
    /// <param name="provider">The formatting provider.</param>
    /// <returns>The formatted values.</returns>
    internal string ConvertToString(string format, IFormatProvider provider)
    {
        var result = new System.Text.StringBuilder();
        var first = true;
        foreach (var value in _items)
        {
            if (!first)
            {
                _ = result.Append(' ');
            }

            first = false;
            _ = result.AppendFormat(provider, $"{{0:{format}}}", value);
        }

        return result.ToString();
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DoubleCollection();

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches the genuine WPF protected parameter names.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Matches the genuine WPF protected parameter names.")]
    protected override void CloneCore(Freezable source)
    {
        base.CloneCore(source);
        CopyItems((DoubleCollection)source);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches the genuine WPF protected parameter names.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Matches the genuine WPF protected parameter names.")]
    protected override void CloneCurrentValueCore(Freezable source)
    {
        base.CloneCurrentValueCore(source);
        CopyItems((DoubleCollection)source);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches the genuine WPF protected parameter names.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Matches the genuine WPF protected parameter names.")]
    protected override void GetAsFrozenCore(Freezable source)
    {
        base.GetAsFrozenCore(source);
        CopyItems((DoubleCollection)source);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches the genuine WPF protected parameter names.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Matches the genuine WPF protected parameter names.")]
    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        base.GetCurrentValueAsFrozenCore(source);
        CopyItems((DoubleCollection)source);
    }

    /// <summary>Skips whitespace and at most one comma between numeric tokens.</summary>
    /// <param name="source">The input text.</param>
    /// <param name="index">The current input position.</param>
    private static void ScanSeparators(string source, ref int index)
    {
        var separators = 0;
        while (index < source.Length && (char.IsWhiteSpace(source[index]) || source[index] == ','))
        {
            if (source[index] == ',')
            {
                separators++;
                if (separators > 1)
                {
                    throw new InvalidOperationException(EmptyTokenMessage);
                }
            }

            index++;
        }

        if (separators == 0 || index != source.Length)
        {
            return;
        }

        throw new InvalidOperationException(EmptyTokenMessage);
    }

    /// <summary>Validates and unboxes a value from the non-generic collection interface.</summary>
    /// <param name="value">The supplied value.</param>
    /// <returns>The typed value.</returns>
    private static double Cast(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value is double item ? item : throw new ArgumentException("The collection value has the wrong type.");
    }

    /// <summary>Adds an item and returns its original index, including during change event reentry.</summary>
    /// <param name="value">The value to add.</param>
    /// <returns>The insertion index.</returns>
    private int AddHelper(double value)
    {
        WritePreamble();
        var index = _items.Count;
        _items.Add(value);
        _version++;
        WritePostscript();
        return index;
    }

    /// <summary>Copies owned values during a graph clone.</summary>
    /// <param name="source">The source collection.</param>
    private void CopyItems(DoubleCollection source)
    {
        _items.AddRange(source._items);
    }

    /// <summary>Enumerates values and rejects concurrent modifications.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1005",
        Justification = "The public WPF DoubleCollection.Enumerator contract implements IEnumerator without equality members or IEquatable.")]
    public struct Enumerator : IEnumerator<double>
    {
        /// <summary>Marks enumeration that has passed the final element.</summary>
        private const int FinishedIndex = -2;

        /// <summary>Identifies the enumerated collection.</summary>
        private readonly DoubleCollection _owner;

        /// <summary>Captures the collection modification version.</summary>
        private readonly int _version;

        /// <summary>Tracks the current position.</summary>
        private int _index;

        /// <summary>Stores the current value independently of later mutations.</summary>
        private double _current;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="owner">The collection to enumerate.</param>
        internal Enumerator(DoubleCollection owner)
        {
            _owner = owner;
            _version = owner._version;
            _index = -1;
            _current = default;
        }

        /// <summary>Gets the current value.</summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Performance",
            "SST1460",
            Justification = "The genuine WPF Enumerator.Current getter is non-readonly, as confirmed by the retained official v10 source.")]
        public double Current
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

        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Performance",
            "SST1460",
            Justification = "The genuine WPF non-generic Enumerator.Current getter is non-readonly, as confirmed by the retained official v10 source.")]
        object System.Collections.IEnumerator.Current => Current;

        /// <summary>Moves to the next value.</summary>
        /// <returns>Whether another value is available.</returns>
        public bool MoveNext()
        {
            Check();
            if (_index > FinishedIndex && _index < _owner._items.Count - 1)
            {
                _index++;
                _current = _owner._items[_index];
                return true;
            }

            _index = FinishedIndex;
            return false;
        }

        /// <summary>Resets the enumerator before the first value.</summary>
        public void Reset()
        {
            Check();
            _index = -1;
        }

        /// <summary>Releases no resources; the enumerator only references its collection.</summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Performance",
            "SST1460",
            Justification = "The genuine WPF Enumerator.Dispose implementation is non-readonly, as confirmed by the retained official v10 source.")]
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
