// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ColumnDefinition.cs (ColumnDefinitionCollection).
using System.Collections;

#nullable disable annotations
namespace System.Windows.Controls;

/// <summary>Stores the definitions of one axis of a grid with WPF's validation, parenting and versioning.</summary>
/// <typeparam name="T">The definition type.</typeparam>
/// <remarks>Used by <see cref="ColumnDefinitionCollection"/> and <see cref="RowDefinitionCollection"/>.</remarks>
internal sealed class GridDefinitionStore<T>
    where T : DefinitionBase
{
    /// <summary>The WPF diagnostic used as the invalid index parameter name.</summary>
    internal const string InvalidIndex = "Index is out of collection's boundary.";

    /// <summary>The capacity of the first storage array.</summary>
    private const int DefaultCapacity = 4;

    /// <summary>The factor by which the storage grows when it is full.</summary>
    private const int GrowthFactor = 2;

    /// <summary>Whether the store holds columns rather than rows.</summary>
    private readonly bool _columns;

    /// <summary>The public collection name used in diagnostics.</summary>
    private readonly string _collectionName;

    /// <summary>The definition type name used in diagnostics.</summary>
    private readonly string _definitionName;

    /// <summary>The owning grid, or null while the collection belongs to no grid.</summary>
    private Grid _owner;

    /// <summary>The storage, of which the first <see cref="_size"/> entries are in use.</summary>
    private T[] _items = [];

    /// <summary>The number of definitions.</summary>
    private int _size;

    /// <summary>The number of structural changes, which the enumerators check.</summary>
    private int _version;

    /// <summary>Initializes a new instance of the <see cref="GridDefinitionStore{T}"/> class.</summary>
    /// <param name="owner">The owning grid, or null.</param>
    /// <param name="columns">Whether the store holds columns.</param>
    /// <param name="collectionName">The public collection name.</param>
    /// <param name="definitionName">The definition type name.</param>
    internal GridDefinitionStore(Grid owner, bool columns, string collectionName, string definitionName)
    {
        _owner = owner;
        _columns = columns;
        _collectionName = collectionName;
        _definitionName = definitionName;
    }

    /// <summary>Gets the number of definitions.</summary>
    internal int Count => _size;

    /// <summary>Gets whether the owning grid is measuring or arranging, during which writes are rejected.</summary>
    internal bool IsReadOnly => _owner is not null && _owner.DefinitionCollectionsReadOnly;

    /// <summary>Gets the number of structural changes, which enumerators check.</summary>
    internal int Version => _version;

    /// <summary>Gets or sets the owning grid. Setting a grid adopts an unowned collection; setting null detaches the collection from its grid.</summary>
    /// <exception cref="ArgumentException">The collection already belongs to another grid.</exception>
    internal Grid Owner
    {
        get => _owner;
        set
        {
            if (ReferenceEquals(_owner, value))
            {
                return;
            }

            if (_owner is null)
            {
                Adopt(value);
                return;
            }

            if (value is not null)
            {
                throw new ArgumentException($"'{_collectionName}' already belongs to another 'Grid'.");
            }

            Detach();
        }
    }

    /// <summary>Gets the storage array, of which the first <see cref="Count"/> entries are in use.</summary>
    internal T[] Items => _items;

    /// <summary>Gets the definition at an index.</summary>
    /// <param name="index">The index.</param>
    /// <returns>The definition.</returns>
    internal T Get(int index)
    {
        ValidateExistingIndex(index);
        return _items[index];
    }

    /// <summary>Replaces the definition at an index, validating the value before the index as WPF does.</summary>
    /// <param name="index">The index.</param>
    /// <param name="value">The new definition.</param>
    internal void Set(int index, object value)
    {
        VerifyWriteAccess();
        var item = ValidateForAddition(value);
        ValidateExistingIndex(index);
        Disconnect(_items[index]);
        Connect(index, item);

        // WPF does not mark the collection changed here, which leaves its grid laid out with the old track; RPF lays the grid out again.
        MarkOwnerDirty();
    }

    /// <summary>Adds a definition at the end.</summary>
    /// <param name="value">The definition.</param>
    internal void Add(object value)
    {
        VerifyWriteAccess();
        InsertCore(_size, ValidateForAddition(value));
    }

    /// <summary>Inserts a definition, validating the index before the value as WPF does.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="value">The definition.</param>
    internal void Insert(int index, object value)
    {
        VerifyWriteAccess();
        if ((uint)index > (uint)_size)
        {
            throw new ArgumentOutOfRangeException(InvalidIndex);
        }

        InsertCore(index, ValidateForAddition(value));
    }

    /// <summary>Removes every definition.</summary>
    internal void Clear()
    {
        VerifyWriteAccess();
        OnModified();
        var items = _items;
        for (var index = 0; index < _size; index++)
        {
            Disconnect(items[index]);
        }

        _size = 0;
    }

    /// <summary>Gets whether a definition belongs to this collection.</summary>
    /// <param name="value">The candidate, which may be of any type.</param>
    /// <returns>Whether the definition is in this collection.</returns>
    internal bool Contains(object value) => value is T item && ReferenceEquals(item.Parent, _owner);

    /// <summary>Gets the index of a definition.</summary>
    /// <param name="value">The candidate, which may be of any type.</param>
    /// <returns>The index, or -1 when the definition is not in this collection.</returns>
    internal int IndexOf(object value) => value is T item && ReferenceEquals(item.Parent, _owner) ? item.Index : -1;

    /// <summary>Removes a definition when it is in this collection.</summary>
    /// <param name="value">The candidate.</param>
    /// <returns>Whether the definition was removed.</returns>
    internal bool Remove(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value is not T item)
        {
            throw new ArgumentException(TypeMessage());
        }

        if (!ReferenceEquals(item.Parent, _owner))
        {
            return false;
        }

        RemoveCore(item);
        return true;
    }

    /// <summary>Removes a definition through <see cref="IList.Remove(object)"/>, which rejects writes during layout first.</summary>
    /// <param name="value">The candidate.</param>
    internal void RemoveGuarded(object value)
    {
        VerifyWriteAccess();
        _ = Remove(value);
    }

    /// <summary>Removes the definition at an index.</summary>
    /// <param name="index">The index.</param>
    internal void RemoveAt(int index)
    {
        VerifyWriteAccess();
        ValidateExistingIndex(index);
        RemoveCore(_items[index]);
    }

    /// <summary>Removes a range of definitions.</summary>
    /// <param name="index">The first index.</param>
    /// <param name="count">The number of definitions.</param>
    internal void RemoveRange(int index, int count)
    {
        VerifyWriteAccess();
        ValidateExistingIndex(index);
        if (count < 0)
        {
            throw new ArgumentOutOfRangeException("Count must be zero or positive.");
        }

        if (_size - index < count)
        {
            throw new ArgumentException("Requested range is out of collection's boundary.");
        }

        OnModified();
        if (count == 0)
        {
            return;
        }

        var items = _items;
        for (var current = index + count - 1; current >= index; current--)
        {
            Disconnect(items[current]);
        }

        _size -= count;
        for (var current = index; current < _size; current++)
        {
            var moved = items[current + count];
            items[current] = moved;
            moved.Index = current;
            items[current + count] = null;
        }
    }

    /// <summary>Copies the definitions to an array of any element type.</summary>
    /// <param name="array">The destination.</param>
    /// <param name="index">The first destination index.</param>
    internal void CopyTo(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        if (array.Rank != 1)
        {
            // WPF passes the unformatted resource text.
            throw new ArgumentException("'{0}' destination is multidimensional. Expected array of rank 1.");
        }

        ValidateCopyTarget(array.Length, index);
        if (_size > 0)
        {
            Array.Copy(_items, 0, array, index, _size);
        }
    }

    /// <summary>Copies the definitions to a typed array.</summary>
    /// <param name="array">The destination.</param>
    /// <param name="index">The first destination index.</param>
    internal void CopyTo(T[] array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        ValidateCopyTarget(array.Length, index);
        _items.AsSpan(0, _size).CopyTo(array.AsSpan(index));
    }

    /// <summary>Creates an enumerator that fails once the collection changes.</summary>
    /// <returns>The enumerator.</returns>
    internal Enumerator GetEnumerator() => new(this);

    /// <summary>Checks the destination of a copy.</summary>
    /// <param name="length">The destination length.</param>
    /// <param name="index">The first destination index.</param>
    private void ValidateCopyTarget(int length, int index)
    {
        if (index < 0)
        {
            throw new ArgumentOutOfRangeException("'index' is less than the array's lower bound.");
        }

        if (length - index < _size)
        {
            throw new ArgumentException("'array' destination not long enough.");
        }
    }

    /// <summary>Checks a value proposed for addition: not null, of the definition type and not in a collection.</summary>
    /// <param name="value">The proposed value.</param>
    /// <returns>The definition.</returns>
    private T ValidateForAddition(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value is not T item)
        {
            throw new ArgumentException(TypeMessage());
        }

        if (item.Parent is not null)
        {
            throw new ArgumentException($"'value' already belongs to another '{_collectionName}'.");
        }

        return item;
    }

    /// <summary>Formats the wrong-type diagnostic.</summary>
    /// <returns>The message.</returns>
    private string TypeMessage() => $"'{_collectionName}' must be type '{_definitionName}'.";

    /// <summary>Checks an index that must identify an existing definition.</summary>
    /// <param name="index">The index.</param>
    private void ValidateExistingIndex(int index)
    {
        if ((uint)index < (uint)_size)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(InvalidIndex);
    }

    /// <summary>Rejects writes during the owning grid's layout callbacks.</summary>
    private void VerifyWriteAccess()
    {
        if (!IsReadOnly)
        {
            return;
        }

        throw new InvalidOperationException($"Cannot modify '{_collectionName}' in read-only state.");
    }

    /// <summary>Opens a slot at an index and attaches the definition there.</summary>
    /// <param name="index">The index.</param>
    /// <param name="value">The definition.</param>
    private void InsertCore(int index, T value)
    {
        OnModified();
        if (_size == _items.Length)
        {
            var grown = new T[Math.Max(_items.Length * GrowthFactor, DefaultCapacity)];
            _items.AsSpan(0, _size).CopyTo(grown);
            _items = grown;
        }

        // A bulk copy avoids a write barrier per element; the loop then only renumbers.
        var items = _items;
        items.AsSpan(index, _size - index).CopyTo(items.AsSpan(index + 1));
        for (var current = _size; current > index; current--)
        {
            items[current].Index = current;
        }

        items[index] = null;
        _size++;
        Connect(index, value);
    }

    /// <summary>Detaches a definition and closes its slot.</summary>
    /// <param name="value">The definition, which is in this collection.</param>
    private void RemoveCore(T value)
    {
        OnModified();
        var index = value.Index;
        Disconnect(value);
        _size--;
        var items = _items;
        items.AsSpan(index + 1, _size - index).CopyTo(items.AsSpan(index));
        for (var current = index; current < _size; current++)
        {
            items[current].Index = current;
        }

        items[_size] = null;
    }

    /// <summary>Places a definition in a slot and makes the grid its parent.</summary>
    /// <param name="index">The slot.</param>
    /// <param name="value">The definition.</param>
    private void Connect(int index, T value)
    {
        _items[index] = value;
        value.Index = index;
        value.Attach(_owner);
    }

    /// <summary>Clears the slot of a definition and its parent.</summary>
    /// <param name="value">The definition.</param>
    private void Disconnect(T value)
    {
        _items[value.Index] = null;
        value.Index = -1;
        value.Attach(null);
    }

    /// <summary>Makes a grid the owner of this unowned collection and the parent of its definitions.</summary>
    /// <param name="owner">The new owner.</param>
    /// <remarks>WPF first checks that the grid has no definitions of this axis; the grid setter clears its collection before it adopts one, so the check cannot fail there and is omitted.</remarks>
    private void Adopt(Grid owner)
    {
        _owner = owner;
        OnModified();
        var items = _items;
        for (var index = 0; index < _size; index++)
        {
            items[index].Attach(owner);
        }
    }

    /// <summary>Detaches this collection from its grid and clears the parent of its definitions, which it keeps.</summary>
    private void Detach()
    {
        OnModified();
        var items = _items;
        for (var index = 0; index < _size; index++)
        {
            items[index].Attach(null);
        }

        _owner = null;
    }

    /// <summary>Counts a structural change and has the grid rebuild its tracks.</summary>
    private void OnModified()
    {
        _version++;
        MarkOwnerDirty();
    }

    /// <summary>Marks the tracks of the axis as changed and has the grid measure again.</summary>
    private void MarkOwnerDirty()
    {
        if (_owner is null)
        {
            return;
        }

        if (_columns)
        {
            _owner.ColumnDefinitionCollectionDirty = true;
        }
        else
        {
            _owner.RowDefinitionCollectionDirty = true;
        }

        _owner.Invalidate();
    }

    /// <summary>Enumerates the definitions and fails, as WPF does, once the collection changes or after disposal.</summary>
    internal sealed class Enumerator : IEnumerator<T>
    {
        /// <summary>The index that marks a disposed enumerator, which keeps the enumerator as small as a boxed list enumerator.</summary>
        private const int DisposedIndex = int.MinValue;

        /// <summary>The enumerated store.</summary>
        private readonly GridDefinitionStore<T> _store;

        /// <summary>The version of the store when the enumerator was created.</summary>
        private readonly int _version;

        /// <summary>The current index: -1 before the start, the count past the end and <see cref="DisposedIndex"/> after disposal.</summary>
        private int _index;

        /// <summary>The current definition, or null before the start and past the end.</summary>
        private T _current;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> class.</summary>
        /// <param name="store">The store.</param>
        internal Enumerator(GridDefinitionStore<T> store)
        {
            _store = store;
            _version = store._version;
            _index = -1;
        }

        /// <inheritdoc/>
        public T Current
        {
            get
            {
                // WPF returns null after disposal.
                if (_current is not null || _index == DisposedIndex)
                {
                    return _current;
                }

                throw new InvalidOperationException(_index == -1 ? "Enumeration has not started. Call MoveNext." : "Enumeration already finished.");
            }
        }

        /// <inheritdoc/>
        object IEnumerator.Current => Current;

        /// <inheritdoc/>
        public bool MoveNext()
        {
            // One check covers the common step; disposal, modification and the end take the slow path.
            GridDefinitionStore<T> store = _store;
            int next = _index + 1;
            if (_version == store._version && (uint)next < (uint)store._size)
            {
                _current = store._items[next];
                _index = next;
                return true;
            }

            return MoveNextRare();
        }

        /// <inheritdoc/>
        public void Reset()
        {
            Validate();
            _current = null;
            _index = -1;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _index = DisposedIndex;
            _current = null;
        }

        /// <summary>Validates the enumerator and moves it past the end.</summary>
        /// <returns>Always false.</returns>
        private bool MoveNextRare()
        {
            Validate();
            _current = null;
            _index = _store._size;
            return false;
        }

        /// <summary>Rejects use after disposal or after the store changed.</summary>
        private void Validate()
        {
            if (_index == DisposedIndex)
            {
                throw new InvalidOperationException("Collection was disposed, enumerator operations are not valid.");
            }

            if (_version != _store._version)
            {
                throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
            }
        }
    }
}
#nullable restore annotations
