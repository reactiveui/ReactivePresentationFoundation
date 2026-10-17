// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from dotnet/wpf v10.0.0, copyright (c) .NET Foundation and Contributors.
// The .NET Foundation licenses those portions under the MIT license.
// See validation/VectorCollectionParityV779/Guidance/LICENSE.TXT.
namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Provides an owned, freezable collection of Vector values.</summary>
[System.ComponentModel.TypeConverter(typeof(VectorCollectionConverter))]
[System.Windows.Markup.ValueSerializer(typeof(Converters.VectorCollectionValueSerializer))]
public sealed class VectorCollection : Freezable, IList<Vector>, System.Collections.IList, IFormattable
{
    /// <summary>Stores the owned values.</summary>
    private readonly List<Vector> _items;

    /// <summary>Counts modifications for enumerator validation.</summary>
    private int _version;

    /// <summary>Initializes a new instance of the <see cref="VectorCollection"/> class.</summary>
    public VectorCollection()
        : this(0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="VectorCollection"/> class with the requested capacity.</summary>
    /// <param name="capacity">The initial capacity.</param>
    public VectorCollection(int capacity) => _items = [with(capacity: Math.Max(0, capacity))];

    /// <summary>Initializes a new instance of the <see cref="VectorCollection"/> class from supplied values.</summary>
    /// <param name="collection">The initial values.</param>
    public VectorCollection(IEnumerable<Vector> collection)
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

    bool ICollection<Vector>.IsReadOnly
    {
        get
        {
            ReadPreamble();
            return IsFrozen;
        }
    }

    bool System.Collections.IList.IsReadOnly => ((ICollection<Vector>)this).IsReadOnly;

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
    public Vector this[int index]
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
    public static VectorCollection Parse(string source)
    {
        var result = new VectorCollection();
        var index = 0;
        var text = source ?? string.Empty;
        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            index++;
        }
        while (index < text.Length)
        {
            var x = ReadToken(text, ref index);
            var y = ReadToken(text, ref index);
            result.Add(new(Convert.ToDouble(x, System.Globalization.CultureInfo.InvariantCulture), Convert.ToDouble(y, System.Globalization.CultureInfo.InvariantCulture)));
        }

        return result;
    }

    /// <summary>Adds a value.</summary>
    /// <param name="value">The value to add.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    public void Add(Vector value) => Insert(Count, value);

    /// <summary>Inserts a value at the supplied index.</summary>
    /// <param name="index">The zero-based insertion index.</param>
    /// <param name="value">The value to insert.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    public void Insert(int index, Vector value)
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
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    public bool Remove(Vector value)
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
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    public bool Contains(Vector value)
    {
        ReadPreamble();
        return _items.Contains(value);
    }

    /// <summary>Finds the first matching value.</summary>
    /// <param name="value">The value to find.</param>
    /// <returns>The first matching index, or negative one.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    public int IndexOf(Vector value)
    {
        ReadPreamble();
        return _items.IndexOf(value);
    }

    /// <summary>Copies the values into an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The starting destination index.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    public void CopyTo(Vector[] array, int index)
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
    public new VectorCollection Clone() => (VectorCollection)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The mutable copy.</returns>
    public new VectorCollection CloneCurrentValue() => (VectorCollection)base.CloneCurrentValue();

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

    int System.Collections.IList.Add(object value)
    {
        Add(Cast(value));
        return Count - 1;
    }

    void System.Collections.IList.Insert(int index, object value) => Insert(index, Cast(value));

    bool System.Collections.IList.Contains(object value) => value is Vector item && Contains(item);

    int System.Collections.IList.IndexOf(object value) => value is Vector item ? IndexOf(item) : -1;

    void System.Collections.IList.Remove(object value)
    {
        if (value is not Vector item)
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
            throw new ArgumentException("The destination must have one dimension.");
        }

        try
        {
            for (var i = 0; i < _items.Count; i++)
            {
                array.SetValue(_items[i], index + i);
            }
        }
        catch (InvalidCastException error)
        {
            throw new ArgumentException("The destination element type is incompatible.", error);
        }
    }

    IEnumerator<Vector> IEnumerable<Vector>.GetEnumerator() => GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => ((IEnumerable<Vector>)this).GetEnumerator();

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
    protected override Freezable CreateInstanceCore() => new VectorCollection();

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    protected override void CloneCore(Freezable source)
    {
        base.CloneCore(source);
        CopyItems((VectorCollection)source);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    protected override void CloneCurrentValueCore(Freezable source)
    {
        base.CloneCurrentValueCore(source);
        CopyItems((VectorCollection)source);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    protected override void GetAsFrozenCore(Freezable source)
    {
        base.GetAsFrozenCore(source);
        CopyItems((VectorCollection)source);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the genuine WPF public parameter names for metadata compatibility.")]
    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        base.GetCurrentValueAsFrozenCore(source);
        CopyItems((VectorCollection)source);
    }

    /// <summary>Reads one invariant numeric token using WPF separator rules.</summary>
    /// <param name="text">The input.</param>
    /// <param name="index">The next character position.</param>
    /// <returns>The numeric token.</returns>
    private static string ReadToken(string text, ref int index)
    {
        var start = index;
        while (index < text.Length && !char.IsWhiteSpace(text[index]) && text[index] != ',')
        {
            index++;
        }

        var token = text[start..index];
        SkipSeparators(text, ref index);
        if (token.Length == 0)
        {
            throw new InvalidOperationException("A required token is missing.");
        }

        return token;
    }

    /// <summary>Skips whitespace and at most one delimiter following a numeric token.</summary>
    /// <param name="text">The input.</param>
    /// <param name="index">The next character position.</param>
    private static void SkipSeparators(string text, ref int index)
    {
        var separators = 0;
        while (index < text.Length)
        {
            if (text[index] == ',')
            {
                separators++;
                index++;
                if (separators > 1)
                {
                    throw new InvalidOperationException("An empty token was encountered.");
                }
            }
            else if (char.IsWhiteSpace(text[index]))
            {
                index++;
            }
            else
            {
                break;
            }
        }

        if (separators == 0 || index < text.Length)
        {
            return;
        }

        throw new InvalidOperationException("A required token is missing.");
    }

    /// <summary>Validates and unboxes a value from the non-generic collection interface.</summary>
    /// <param name="value">The supplied value.</param>
    /// <returns>The typed value.</returns>
    private static Vector Cast(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value is Vector item ? item : throw new ArgumentException("The collection value has the wrong type.");
    }

    /// <summary>Copies owned values during a graph clone.</summary>
    /// <param name="source">The source collection.</param>
    private void CopyItems(VectorCollection source)
    {
        _items.AddRange(source._items);
    }

    /// <summary>Enumerates values and rejects concurrent modifications.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1005",
        Justification = "The public WPF VectorCollection.Enumerator contract implements IEnumerator without equality members or IEquatable.")]
    public struct Enumerator : IEnumerator<Vector>
    {
        /// <summary>Identifies an enumerator past the final element.</summary>
        private const int EndIndex = -2;

        /// <summary>Identifies the enumerated collection.</summary>
        private readonly VectorCollection _owner;

        /// <summary>Captures the collection modification version.</summary>
        private readonly int _version;

        /// <summary>Tracks the current position.</summary>
        private int _index;

        /// <summary>Stores the value captured by MoveNext.</summary>
        private Vector _current;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="owner">The collection to enumerate.</param>
        internal Enumerator(VectorCollection owner)
        {
            _owner = owner;
            _version = owner._version;
            _index = -1;
            _current = default;
        }

        /// <summary>Gets the current value.</summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "The genuine WPF public enumerator Current getter is not readonly in metadata.")]
        public Vector Current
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

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "The genuine WPF explicit enumerator Current getter is not readonly in metadata.")]
        object System.Collections.IEnumerator.Current => Current;

        /// <summary>Moves to the next value.</summary>
        /// <returns>Whether another value is available.</returns>
        public bool MoveNext()
        {
            Check();
            if (_index > EndIndex && _index < _owner._items.Count - 1)
            {
                _index++;
                _current = _owner._items[_index];
                return true;
            }

            _index = EndIndex;
            return false;
        }

        /// <summary>Resets the enumerator before the first value.</summary>
        public void Reset()
        {
            Check();
            _index = -1;
        }

        /// <summary>Releases no resources; the enumerator only references its collection.</summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "The genuine WPF enumerator Dispose implementation is not readonly in metadata.")]
        void IDisposable.Dispose()
        {
        }

        /// <summary>Checks initialization, thread access, and the modification version.</summary>
        private void Check()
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
