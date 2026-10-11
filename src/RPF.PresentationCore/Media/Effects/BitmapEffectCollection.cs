// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Generic;
using System.Windows.Media.Animation;

namespace System.Windows.Media.Effects;

#nullable disable annotations

/// <summary>Holds a list of bitmap effects.</summary>
public sealed class BitmapEffectCollection : Animatable, IList<BitmapEffect>, IList
{
    /// <summary>Stores the effects of the collection.</summary>
    private readonly List<BitmapEffect> _items;

    /// <summary>Initializes a new instance of the <see cref="BitmapEffectCollection"/> class with no effects.</summary>
    public BitmapEffectCollection()
        : this(0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BitmapEffectCollection"/> class that holds the effects provided.</summary>
    /// <param name="effects">The effects to hold.</param>
    public BitmapEffectCollection(IEnumerable<BitmapEffect> effects)
    {
        ArgumentNullException.ThrowIfNull(effects);
        _items = new(effects);
    }

    /// <summary>Initializes a new instance of the <see cref="BitmapEffectCollection"/> class with room for a number of effects.</summary>
    /// <param name="capacity">The number of effects the collection can hold before it grows.</param>
    public BitmapEffectCollection(int capacity)
    {
        _items = [with(capacity)];
    }

    /// <summary>Gets the number of effects in the collection.</summary>
    public int Count => _items.Count;

    /// <summary>Gets or sets the effect at an index.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The effect at the index.</returns>
    public BitmapEffect this[int index]
    {
        get => _items[index];
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _items[index] = value;
        }
    }

    /// <summary>Adds an effect to the end of the collection.</summary>
    /// <param name="item">The effect to add.</param>
    public void Add(BitmapEffect item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Add(item);
    }

    /// <summary>Removes every effect from the collection.</summary>
    public void Clear() => _items.Clear();

    /// <summary>Creates a copy of this collection that shares no mutable state with it.</summary>
    /// <returns>The copy.</returns>
    public new BitmapEffectCollection Clone() => (BitmapEffectCollection)base.Clone();

    /// <summary>Creates a copy of this collection that carries the current values of its effects.</summary>
    /// <returns>The copy.</returns>
    public new BitmapEffectCollection CloneCurrentValue() => (BitmapEffectCollection)base.CloneCurrentValue();

    /// <summary>Reports whether the collection holds an effect.</summary>
    /// <param name="item">The effect to find.</param>
    /// <returns>Whether the effect is in the collection.</returns>
    public bool Contains(BitmapEffect item) => _items.Contains(item);

    /// <summary>Copies the effects to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The index in the array to start at.</param>
    public void CopyTo(BitmapEffect[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    /// <summary>Returns an enumerator over the effects.</summary>
    /// <returns>The enumerator.</returns>
    public Enumerator GetEnumerator() => new(_items);

    /// <summary>Finds the index of an effect.</summary>
    /// <param name="item">The effect to find.</param>
    /// <returns>The zero-based index, or -1 when the effect is not in the collection.</returns>
    public int IndexOf(BitmapEffect item) => _items.IndexOf(item);

    /// <summary>Inserts an effect at an index.</summary>
    /// <param name="index">The zero-based index to insert at.</param>
    /// <param name="item">The effect to insert.</param>
    public void Insert(int index, BitmapEffect item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Insert(index, item);
    }

    /// <summary>Removes the first occurrence of an effect.</summary>
    /// <param name="item">The effect to remove.</param>
    /// <returns>Whether the effect was removed.</returns>
    public bool Remove(BitmapEffect item) => _items.Remove(item);

    /// <summary>Removes the effect at an index.</summary>
    /// <param name="index">The zero-based index of the effect to remove.</param>
    public void RemoveAt(int index) => _items.RemoveAt(index);

    /// <summary>Creates a new collection for the freezable infrastructure.</summary>
    /// <returns>A new, empty collection.</returns>
    protected override Freezable CreateInstanceCore() => new BitmapEffectCollection();

    /// <summary>Copies the effects from another collection.</summary>
    /// <param name="sourceFreezable">The collection to copy from.</param>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        var source = (BitmapEffectCollection)sourceFreezable;
        _items.Clear();
        _items.AddRange(source._items);
    }

    /// <summary>Copies the current effects from another collection.</summary>
    /// <param name="sourceFreezable">The collection to copy from.</param>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable) => CloneCore(sourceFreezable);

    /// <summary>Reports whether the collection can be frozen, which it can when every effect can be frozen.</summary>
    /// <param name="isChecking">Whether the call only checks, without freezing.</param>
    /// <returns>Whether the collection can be frozen.</returns>
    protected override bool FreezeCore(bool isChecking)
    {
        _ = isChecking;
        return _items.TrueForAll(static effect => effect.IsFrozen || effect.CanFreeze);
    }

    /// <summary>Copies the frozen effects from another collection.</summary>
    /// <param name="sourceFreezable">The collection to copy from.</param>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CloneCore(sourceFreezable);
    }

    /// <summary>Copies the current frozen effects from another collection.</summary>
    /// <param name="sourceFreezable">The collection to copy from.</param>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CloneCore(sourceFreezable);
    }

    /// <summary>Gets the object that synchronizes access to the collection.</summary>
    object ICollection.SyncRoot => ((ICollection)_items).SyncRoot;

    /// <summary>Copies the effects to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The index in the array to start at.</param>
    void ICollection.CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);

    /// <summary>Gets whether the collection is synchronized, which it is not.</summary>
    bool ICollection.IsSynchronized => false;

    /// <summary>Gets whether the collection is read-only, which it is not.</summary>
    bool ICollection<BitmapEffect>.IsReadOnly => false;

    /// <summary>Gets whether the collection has a fixed size, which it does not.</summary>
    bool IList.IsFixedSize => false;

    /// <summary>Gets whether the collection is read-only, which it is not.</summary>
    bool IList.IsReadOnly => false;

    /// <summary>Gets or sets the effect at an index.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The effect at the index.</returns>
    object IList.this[int index]
    {
        get => _items[index];
        set => this[index] = (BitmapEffect)value;
    }

    /// <summary>Adds an effect to the end of the collection.</summary>
    /// <param name="value">The effect to add.</param>
    /// <returns>The index of the added effect.</returns>
    int IList.Add(object value)
    {
        Add((BitmapEffect)value);
        return Count - 1;
    }

    /// <summary>Reports whether the collection holds an effect.</summary>
    /// <param name="value">The effect to find.</param>
    /// <returns>Whether the effect is in the collection.</returns>
    bool IList.Contains(object value) => value is BitmapEffect effect && Contains(effect);

    /// <summary>Finds the index of an effect.</summary>
    /// <param name="value">The effect to find.</param>
    /// <returns>The zero-based index, or -1 when the effect is not in the collection.</returns>
    int IList.IndexOf(object value) => value is BitmapEffect effect ? IndexOf(effect) : -1;

    /// <summary>Inserts an effect at an index.</summary>
    /// <param name="index">The zero-based index to insert at.</param>
    /// <param name="value">The effect to insert.</param>
    void IList.Insert(int index, object value) => Insert(index, (BitmapEffect)value);

    /// <summary>Removes the first occurrence of an effect.</summary>
    /// <param name="value">The effect to remove.</param>
    void IList.Remove(object value) => _ = value is BitmapEffect effect && Remove(effect);

    /// <summary>Removes the effect at an index.</summary>
    /// <param name="index">The zero-based index of the effect to remove.</param>
    void IList.RemoveAt(int index) => RemoveAt(index);

    /// <summary>Returns an enumerator over the effects.</summary>
    /// <returns>The enumerator.</returns>
    IEnumerator<BitmapEffect> IEnumerable<BitmapEffect>.GetEnumerator() => GetEnumerator();

    /// <summary>Returns an enumerator over the effects.</summary>
    /// <returns>The enumerator.</returns>
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<BitmapEffect>)this).GetEnumerator();

    /// <summary>Enumerates the effects of a bitmap effect collection.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "The enumerator mirrors WPF's struct, whose equality is never compared.")]
    public struct Enumerator : IEnumerator<BitmapEffect>
    {
        /// <summary>The collection being enumerated.</summary>
        private readonly IList<BitmapEffect> _items;

        /// <summary>The index of the current effect, which starts before the first.</summary>
        private int _index;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="items">The effects to enumerate.</param>
        internal Enumerator(IList<BitmapEffect> items)
        {
            _items = items;
            _index = -1;
        }

        /// <summary>Gets the effect at the current position.</summary>
        public readonly BitmapEffect Current
        {
            get
            {
                if (_index < 0 || _index >= _items.Count)
                {
                    throw new InvalidOperationException("The enumerator is not positioned on an effect.");
                }

                return _items[_index];
            }
        }

        /// <summary>Gets the effect at the current position.</summary>
        readonly object IEnumerator.Current => Current;

        /// <summary>Advances to the next effect.</summary>
        /// <returns>Whether the enumerator moved to an effect.</returns>
        public bool MoveNext()
        {
            _index++;
            return _index < _items.Count;
        }

        /// <summary>Moves the enumerator back to before the first effect.</summary>
        public void Reset() => _index = -1;

        /// <summary>Releases the enumerator, which holds no resources.</summary>
        public readonly void Dispose()
        {
        }
    }
}

#nullable restore annotations
