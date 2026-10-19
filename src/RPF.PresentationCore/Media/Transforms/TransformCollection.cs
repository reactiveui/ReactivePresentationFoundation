// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

/// <summary>Holds an ordered list of transformations.</summary>
public sealed class TransformCollection : Animatable, IList<Transform>, IList
{
    /// <summary>Stores the transformations in order.</summary>
    private readonly List<Transform> _items;

    /// <summary>Initializes a new instance of the <see cref="TransformCollection"/> class.</summary>
    public TransformCollection() => _items = [];

    /// <summary>Initializes a new instance of the <see cref="TransformCollection"/> class with a capacity.</summary>
    /// <param name="capacity">The initial capacity.</param>
    [SuppressMessage("Performance", "SST2106", Justification = "Retains the explicit capacity constructor.")]
    public TransformCollection(int capacity) => _items = new(capacity);

    /// <summary>Initializes a new instance of the <see cref="TransformCollection"/> class from existing transformations.</summary>
    /// <param name="collection">The transformations to copy.</param>
    public TransformCollection(IEnumerable<Transform> collection) => _items = [.. collection];

    /// <summary>Gets the number of transformations in the collection.</summary>
    public int Count => _items.Count;

    /// <summary>Gets or sets the transformation at an index.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The transformation at the index.</returns>
    public Transform this[int index]
    {
        get => _items[index];
        set => _items[index] = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Adds a transformation to the end of the collection.</summary>
    /// <param name="item">The transformation.</param>
    public void Add(Transform item) => _items.Add(item ?? throw new ArgumentNullException(nameof(item)));

    /// <summary>Removes every transformation from the collection.</summary>
    public void Clear() => _items.Clear();

    /// <summary>Determines whether the collection contains a transformation.</summary>
    /// <param name="item">The transformation.</param>
    /// <returns>True when the transformation is present.</returns>
    public bool Contains(Transform item) => _items.Contains(item);

    /// <summary>Copies the transformations to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The index at which copying begins.</param>
    public void CopyTo(Transform[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    /// <summary>Returns an enumerator over the transformations.</summary>
    /// <returns>The enumerator.</returns>
    public Enumerator GetEnumerator() => new(((IEnumerable<Transform>)_items).GetEnumerator());

    /// <summary>Gets the index of a transformation.</summary>
    /// <param name="item">The transformation.</param>
    /// <returns>The index, or -1 when absent.</returns>
    public int IndexOf(Transform item) => _items.IndexOf(item);

    /// <summary>Inserts a transformation at an index.</summary>
    /// <param name="index">The index.</param>
    /// <param name="item">The transformation.</param>
    public void Insert(int index, Transform item) => _items.Insert(index, item ?? throw new ArgumentNullException(nameof(item)));

    /// <summary>Removes the first occurrence of a transformation.</summary>
    /// <param name="item">The transformation.</param>
    /// <returns>True when the transformation was removed.</returns>
    public bool Remove(Transform item) => _items.Remove(item);

    /// <summary>Removes the transformation at an index.</summary>
    /// <param name="index">The index.</param>
    public void RemoveAt(int index) => _items.RemoveAt(index);

    /// <summary>Creates a mutable deep copy of this collection with base values.</summary>
    /// <returns>The independent copy.</returns>
    public new TransformCollection Clone() => (TransformCollection)base.Clone();

    /// <summary>Creates a mutable deep copy of this collection with current values.</summary>
    /// <returns>The independent copy.</returns>
    public new TransformCollection CloneCurrentValue() => (TransformCollection)base.CloneCurrentValue();

    /// <summary>Creates a new empty instance of this collection.</summary>
    /// <returns>The new instance.</returns>
    protected override Freezable CreateInstanceCore() => new TransformCollection();

    /// <summary>Copies the transformations of the source collection into this collection.</summary>
    /// <param name="sourceFreezable">The source collection.</param>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyFrom(sourceFreezable);
    }

    /// <summary>Copies the current transformations of the source collection into this collection.</summary>
    /// <param name="sourceFreezable">The source collection.</param>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyFrom(sourceFreezable);
    }

    /// <summary>Copies the transformations of the source collection for a frozen copy.</summary>
    /// <param name="sourceFreezable">The source collection.</param>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyFrom(sourceFreezable);
    }

    /// <summary>Copies the current transformations of the source collection for a frozen copy.</summary>
    /// <param name="sourceFreezable">The source collection.</param>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyFrom(sourceFreezable);
    }

    /// <summary>Freezes the collection when its transformations can be frozen.</summary>
    /// <param name="isChecking">Whether the call only checks freezability.</param>
    /// <returns>True when the collection is frozen.</returns>
    [SuppressMessage("Style", "SST1181", Justification = "Retains the pinned WPF TransformCollection protected override surface.")]
    protected override bool FreezeCore(bool isChecking) => base.FreezeCore(isChecking);

    /// <summary>Gets a value that indicates whether the collection is read-only.</summary>
    bool ICollection<Transform>.IsReadOnly => false;

    /// <summary>Returns an enumerator over the transformations.</summary>
    /// <returns>The enumerator.</returns>
    IEnumerator<Transform> IEnumerable<Transform>.GetEnumerator() => GetEnumerator();

    /// <summary>Returns an enumerator over the transformations.</summary>
    /// <returns>The enumerator.</returns>
    [SuppressMessage("Performance", "SST2318", Justification = "Retains the non-generic enumerator contract.")]
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Gets a value that indicates whether the collection has a fixed size.</summary>
    bool IList.IsFixedSize => false;

    /// <summary>Gets a value that indicates whether the collection is read-only.</summary>
    bool IList.IsReadOnly => false;

    /// <summary>Gets a value that indicates whether access is synchronized.</summary>
    bool ICollection.IsSynchronized => false;

    /// <summary>Gets the object used to synchronize access.</summary>
    object ICollection.SyncRoot => this;

    /// <summary>Gets or sets the transformation at an index.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The transformation at the index.</returns>
    object? IList.this[int index]
    {
        get => _items[index];
        set => this[index] = (Transform)value!;
    }

    /// <summary>Adds a transformation to the collection.</summary>
    /// <param name="value">The transformation.</param>
    /// <returns>The index of the added transformation.</returns>
    int IList.Add(object? value)
    {
        Add((Transform)value!);
        return _items.Count - 1;
    }

    /// <summary>Determines whether the collection contains a transformation.</summary>
    /// <param name="value">The transformation.</param>
    /// <returns>True when the transformation is present.</returns>
    bool IList.Contains(object? value) => value is Transform transform && Contains(transform);

    /// <summary>Gets the index of a transformation.</summary>
    /// <param name="value">The transformation.</param>
    /// <returns>The index, or -1 when absent.</returns>
    int IList.IndexOf(object? value) => value is Transform transform ? IndexOf(transform) : -1;

    /// <summary>Inserts a transformation at an index.</summary>
    /// <param name="index">The index.</param>
    /// <param name="value">The transformation.</param>
    void IList.Insert(int index, object? value) => Insert(index, (Transform)value!);

    /// <summary>Removes the first occurrence of a transformation.</summary>
    /// <param name="value">The transformation.</param>
    void IList.Remove(object? value)
    {
        if (value is not Transform transform)
        {
            return;
        }

        _ = Remove(transform);
    }

    /// <summary>Removes the transformation at an index.</summary>
    /// <param name="index">The index.</param>
    void IList.RemoveAt(int index) => RemoveAt(index);

    /// <summary>Copies the transformations to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The index at which copying begins.</param>
    void ICollection.CopyTo(Array array, int index) => _items.CopyTo((Transform[])array, index);

    /// <summary>Replaces the transformations with those of a source collection.</summary>
    /// <param name="sourceFreezable">The source collection.</param>
    private void CopyFrom(Freezable sourceFreezable)
    {
        if (sourceFreezable is not TransformCollection other)
        {
            return;
        }

        _items.Clear();
        _items.AddRange(other._items);
    }

    /// <summary>Enumerates the transformations of a collection.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "Retains the pinned WPF TransformCollection enumerator value semantics.")]
    public readonly struct Enumerator : IEnumerator<Transform>
    {
        /// <summary>The underlying enumerator.</summary>
        private readonly IEnumerator<Transform> _enumerator;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="enumerator">The underlying enumerator.</param>
        internal Enumerator(IEnumerator<Transform> enumerator) => _enumerator = enumerator;

        /// <summary>Gets the current transformation.</summary>
        public Transform Current => _enumerator.Current;

        /// <summary>Gets the current transformation as an object.</summary>
        object IEnumerator.Current => Current;

        /// <summary>Advances to the next transformation.</summary>
        /// <returns>True when another transformation exists.</returns>
        public bool MoveNext() => _enumerator.MoveNext();

        /// <summary>Resets the enumerator to before the first transformation.</summary>
        public void Reset() => _enumerator.Reset();

        /// <summary>Releases the underlying enumerator.</summary>
        public void Dispose() => _enumerator.Dispose();
    }
}
