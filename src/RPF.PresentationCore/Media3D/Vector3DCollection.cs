// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Provides an owned, freezable collection of Vector3D values.</summary>
[System.ComponentModel.TypeConverter(typeof(Vector3DCollectionConverter))]
public sealed class Vector3DCollection : Freezable, IList<Vector3D>, System.Collections.IList, IFormattable
{
    /// <summary>Stores the number of components in a parsed value.</summary>
    private const int ComponentCount = 3;

    /// <summary>Identifies the final component of a three-dimensional value.</summary>
    private const int ZComponentIndex = ComponentCount - 1;

    /// <summary>Stores the supported invariant parsing delimiters.</summary>
    private static readonly char[] ParseSeparators = [' ', ',', '\t', '\r', '\n'];

    /// <summary>Stores the owned values.</summary>
    private readonly List<Vector3D> _items;

    /// <summary>Counts modifications for enumerator validation.</summary>
    private int _version;

    /// <summary>Initializes a new instance of the <see cref="Vector3DCollection"/> class.</summary>
    public Vector3DCollection()
        : this(0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Vector3DCollection"/> class with the requested capacity.</summary>
    /// <param name="capacity">The initial capacity.</param>
    public Vector3DCollection(int capacity) => _items = [with(capacity: capacity)];

    /// <summary>Initializes a new instance of the <see cref="Vector3DCollection"/> class from supplied values.</summary>
    /// <param name="collection">The initial values.</param>
    public Vector3DCollection(IEnumerable<Vector3D> collection)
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

    bool ICollection<Vector3D>.IsReadOnly => IsFrozen;

    bool System.Collections.IList.IsReadOnly => IsFrozen;

    bool System.Collections.IList.IsFixedSize => IsFrozen;

    bool System.Collections.ICollection.IsSynchronized => IsFrozen;

    object System.Collections.ICollection.SyncRoot => this;

    /// <summary>Gets or sets the value at the supplied index.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The indexed value.</returns>
    public Vector3D this[int index]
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
    public static Vector3DCollection Parse(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var tokens = source.Split(ParseSeparators, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length % ComponentCount != 0)
        {
            throw new FormatException("The collection contains an incomplete value.");
        }

        var result = new Vector3DCollection(tokens.Length / ComponentCount);
        for (var index = 0; index < tokens.Length; index += ComponentCount)
        {
            result.Add(new(
                double.Parse(tokens[index], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(tokens[index + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(tokens[index + ZComponentIndex], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture)));
        }

        return result;
    }

    /// <summary>Adds a value.</summary>
    /// <param name="item">The value to add.</param>
    public void Add(Vector3D item) => Insert(Count, item);

    /// <summary>Inserts a value at the supplied index.</summary>
    /// <param name="index">The zero-based insertion index.</param>
    /// <param name="item">The value to insert.</param>
    public void Insert(int index, Vector3D item)
    {
        WritePreamble();
        if ((uint)index > (uint)_items.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        _items.Insert(index, item);
        _version++;
        WritePostscript();
    }

    /// <summary>Removes a value.</summary>
    /// <param name="item">The value to remove.</param>
    /// <returns>Whether the value was present.</returns>
    public bool Remove(Vector3D item)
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
    /// <param name="item">The value to find.</param>
    /// <returns>Whether the value is present.</returns>
    public bool Contains(Vector3D item)
    {
        ReadPreamble();
        return _items.Contains(item);
    }

    /// <summary>Finds the first matching value.</summary>
    /// <param name="item">The value to find.</param>
    /// <returns>The first matching index, or negative one.</returns>
    public int IndexOf(Vector3D item)
    {
        ReadPreamble();
        return _items.IndexOf(item);
    }

    /// <summary>Copies the values into an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The starting destination index.</param>
    public void CopyTo(Vector3D[] array, int arrayIndex)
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
    public new Vector3DCollection Clone() => (Vector3DCollection)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The mutable copy.</returns>
    public new Vector3DCollection CloneCurrentValue() => (Vector3DCollection)base.CloneCurrentValue();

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

    bool System.Collections.IList.Contains(object? value) => value is Vector3D item && Contains(item);

    int System.Collections.IList.IndexOf(object? value) => value is Vector3D item ? IndexOf(item) : -1;

    void System.Collections.IList.Remove(object? value)
    {
        WritePreamble();
        if (value is not Vector3D item)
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

    IEnumerator<Vector3D> IEnumerable<Vector3D>.GetEnumerator() => GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => ((IEnumerable<Vector3D>)this).GetEnumerator();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new Vector3DCollection();

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyItems((Vector3DCollection)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyItems((Vector3DCollection)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyItems((Vector3DCollection)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyItems((Vector3DCollection)sourceFreezable);
    }

    /// <summary>Validates and unboxes a value from the non-generic collection interface.</summary>
    /// <param name="value">The supplied value.</param>
    /// <returns>The typed value.</returns>
    private static Vector3D Cast(object? value) => value is Vector3D item ? item : throw new ArgumentException("The collection value has the wrong type.", nameof(value));

    /// <summary>Copies owned values during a graph clone.</summary>
    /// <param name="source">The source collection.</param>
    private void CopyItems(Vector3DCollection source)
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
        var separator = System.Globalization.NumberFormatInfo.GetInstance(provider).NumberDecimalSeparator == "," ? ';' : ',';
        var first = true;
        foreach (var value in _items)
        {
            if (!first)
            {
                _ = result.Append(' ');
            }

            first = false;
            _ = result.Append(value.X.ToString(format, provider)).Append(separator).Append(value.Y.ToString(format, provider)).Append(separator).Append(value.Z.ToString(format, provider));
        }

        return result.ToString();
    }

    /// <summary>Enumerates values and rejects concurrent modifications.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1005",
        Justification = "The public WPF Vector3DCollection.Enumerator contract implements IEnumerator without equality members or IEquatable.")]
    public struct Enumerator : IEnumerator<Vector3D>
    {
        /// <summary>Identifies the enumerated collection.</summary>
        private readonly Vector3DCollection _owner;

        /// <summary>Captures the collection modification version.</summary>
        private readonly int _version;

        /// <summary>Tracks the current position.</summary>
        private int _index;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="owner">The collection to enumerate.</param>
        internal Enumerator(Vector3DCollection owner)
        {
            _owner = owner;
            _version = owner._version;
            _index = -1;
        }

        /// <summary>Gets the current value.</summary>
        public readonly Vector3D Current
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
