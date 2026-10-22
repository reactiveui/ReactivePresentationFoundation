// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
using System.Collections;

namespace System.Windows.Media.Animation;

/// <summary>Provides a freezable collection of three-dimensional rotation key frames.</summary>
public class Rotation3DKeyFrameCollection : Freezable, IList
{
    /// <summary>Retains the key frames in animation order.</summary>
    private readonly List<Rotation3DKeyFrame> _items = [];

    /// <summary>Gets the shared frozen empty collection.</summary>
    public static Rotation3DKeyFrameCollection Empty { get; } = CreateEmpty();

    /// <summary>Gets the number of key frames.</summary>
    public int Count
    {
        get
        {
            ReadPreamble();
            return _items.Count;
        }
    }

    /// <summary>Gets whether the collection has a fixed size.</summary>
    public bool IsFixedSize => IsFrozen;

    /// <summary>Gets whether the collection is read only.</summary>
    public bool IsReadOnly => IsFrozen;

    /// <summary>Gets whether access is synchronized.</summary>
    public bool IsSynchronized => IsFrozen || Dispatcher is not null;

    /// <summary>Gets the synchronization object.</summary>
    public object SyncRoot => this;

    /// <summary>Gets or replaces a key frame.</summary>
    /// <param name="index">The key frame position.</param>
    /// <returns>The key frame at the position.</returns>
    public Rotation3DKeyFrame this[int index]
    {
        get
        {
            ReadPreamble();
            return _items[index];
        }

        set
        {
            WritePreamble();
            ArgumentNullException.ThrowIfNull(value);
            var previous = _items[index];
            OnFreezablePropertyChanged(previous, value);
            _items[index] = value;
            WritePostscript();
        }
    }

    object IList.this[int index]
    {
        get => this[index];
        set => this[index] = Cast(value);
    }

    /// <summary>Creates an independent mutable copy.</summary>
    /// <returns>The cloned collection.</returns>
    public new Rotation3DKeyFrameCollection Clone() => (Rotation3DKeyFrameCollection)base.Clone();

    /// <summary>Adds a key frame.</summary>
    /// <param name="keyFrame">The key frame to add.</param>
    /// <returns>The new key frame's index.</returns>
    public int Add(Rotation3DKeyFrame keyFrame)
    {
        WritePreamble();
        ArgumentNullException.ThrowIfNull(keyFrame);
        OnFreezablePropertyChanged(null, keyFrame);
        _items.Add(keyFrame);
        WritePostscript();
        return _items.Count - 1;
    }

    /// <summary>Removes every key frame.</summary>
    public void Clear()
    {
        WritePreamble();
        foreach (var item in _items)
        {
            OnFreezablePropertyChanged(item, null);
        }

        _items.Clear();
        WritePostscript();
    }

    /// <summary>Determines whether a key frame is present.</summary>
    /// <param name="keyFrame">The key frame to find.</param>
    /// <returns>Whether the key frame is present.</returns>
    public bool Contains(Rotation3DKeyFrame keyFrame)
    {
        ReadPreamble();
        return _items.Contains(keyFrame);
    }

    /// <summary>Copies key frames to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The destination offset.</param>
    public void CopyTo(Rotation3DKeyFrame[] array, int index)
    {
        ReadPreamble();
        _items.CopyTo(array, index);
    }

    /// <summary>Finds the first occurrence of a key frame.</summary>
    /// <param name="keyFrame">The key frame to find.</param>
    /// <returns>The matching index or negative one.</returns>
    public int IndexOf(Rotation3DKeyFrame keyFrame)
    {
        ReadPreamble();
        return _items.IndexOf(keyFrame);
    }

    /// <summary>Inserts a key frame at a position.</summary>
    /// <param name="index">The insertion position.</param>
    /// <param name="keyFrame">The key frame to insert.</param>
    public void Insert(int index, Rotation3DKeyFrame keyFrame)
    {
        WritePreamble();
        ArgumentNullException.ThrowIfNull(keyFrame);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, _items.Count);
        OnFreezablePropertyChanged(null, keyFrame);
        _items.Insert(index, keyFrame);
        WritePostscript();
    }

    /// <summary>Removes the first occurrence of a key frame.</summary>
    /// <param name="keyFrame">The key frame to remove.</param>
    public void Remove(Rotation3DKeyFrame keyFrame)
    {
        WritePreamble();
        var index = _items.IndexOf(keyFrame);
        if (index < 0)
        {
            return;
        }

        RemoveAt(index);
    }

    /// <summary>Removes a key frame at a position.</summary>
    /// <param name="index">The position to remove.</param>
    public void RemoveAt(int index)
    {
        WritePreamble();
        var previous = _items[index];
        OnFreezablePropertyChanged(previous, null);
        _items.RemoveAt(index);
        WritePostscript();
    }

    /// <summary>Returns an enumerator over the retained key frames.</summary>
    /// <returns>The collection enumerator.</returns>
    public IEnumerator GetEnumerator()
    {
        ReadPreamble();
        return _items.GetEnumerator();
    }

    int IList.Add(object value) => Add(Cast(value));

    bool IList.Contains(object value) => value is Rotation3DKeyFrame frame && Contains(frame);

    int IList.IndexOf(object value) => value is Rotation3DKeyFrame frame ? IndexOf(frame) : -1;

    void IList.Insert(int index, object value) => Insert(index, Cast(value));

    void IList.Remove(object value)
    {
        if (value is not Rotation3DKeyFrame frame)
        {
            return;
        }

        Remove(frame);
    }

    void ICollection.CopyTo(Array array, int index)
    {
        ReadPreamble();
        ((ICollection)_items).CopyTo(array, index);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new Rotation3DKeyFrameCollection();

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyItems((Rotation3DKeyFrameCollection)sourceFreezable, currentValue: false, freeze: false);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyItems((Rotation3DKeyFrameCollection)sourceFreezable, currentValue: true, freeze: false);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyItems((Rotation3DKeyFrameCollection)sourceFreezable, currentValue: false, freeze: true);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyItems((Rotation3DKeyFrameCollection)sourceFreezable, currentValue: true, freeze: true);
    }

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking)
    {
        if (!base.FreezeCore(isChecking))
        {
            return false;
        }

        foreach (var item in _items)
        {
            if (!Freeze(item, isChecking))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Creates the shared frozen empty collection.</summary>
    /// <returns>The empty collection.</returns>
    private static Rotation3DKeyFrameCollection CreateEmpty()
    {
        var collection = new Rotation3DKeyFrameCollection();
        collection.Freeze();
        return collection;
    }

    /// <summary>Validates an untyped key frame.</summary>
    /// <param name="keyFrame">The supplied key frame.</param>
    /// <returns>The typed key frame.</returns>
    private static Rotation3DKeyFrame Cast(object keyFrame)
    {
        ArgumentNullException.ThrowIfNull(keyFrame);
        return keyFrame as Rotation3DKeyFrame ?? throw new ArgumentException("The value must be a three-dimensional rotation key frame.", nameof(keyFrame));
    }

    /// <summary>Copies children with the requested Freezable copy semantics.</summary>
    /// <param name="source">The source collection.</param>
    /// <param name="currentValue">Whether to retain current values.</param>
    /// <param name="freeze">Whether to obtain frozen children.</param>
    private void CopyItems(Rotation3DKeyFrameCollection source, bool currentValue, bool freeze)
    {
        foreach (var item in _items)
        {
            OnFreezablePropertyChanged(item, null);
        }

        _items.Clear();
        foreach (var item in source._items)
        {
            var copy = (Rotation3DKeyFrame)item.CloneCollectionItem(currentValue, freeze);
            OnFreezablePropertyChanged(null, copy);
            _items.Add(copy);
        }
    }
}
