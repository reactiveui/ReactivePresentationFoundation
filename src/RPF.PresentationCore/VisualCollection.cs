// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Media;

/// <summary>Maintains an ordered, dispatcher-affine collection of visual children and empty slots.</summary>
public sealed partial class VisualCollection : ICollection
{
    /// <summary>The growth ratio used by the pinned WPF collection.</summary>
    private const float GrowthFactor = 1.5F;

    /// <summary>The physical parent of nonempty entries.</summary>
    private readonly Visual _owner;

    /// <summary>The collection slots, including the empty slots allowed by WPF.</summary>
    private readonly List<Visual?> _items = [];

    /// <summary>The collection revision used by the WPF enumerator contract.</summary>
    private uint _version;

    /// <summary>Initializes a new instance of the <see cref="VisualCollection"/> class.</summary>
    /// <param name="parent">The visual that owns the children.</param>
    public VisualCollection(Visual parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        _owner = parent;
    }

    /// <summary>Gets the number of slots, including empty slots.</summary>
    public int Count
    {
        get
        {
            _owner.VerifyAccess();
            return _items.Count;
        }
    }

    /// <summary>Gets whether this collection is read-only.</summary>
    public bool IsReadOnly
    {
        get
        {
            _owner.VerifyAccess();
            return false;
        }
    }

    /// <summary>Gets whether collection access is synchronized.</summary>
    public bool IsSynchronized
    {
        get
        {
            _owner.VerifyAccess();
            return false;
        }
    }

    /// <summary>Gets the collection's synchronization identity.</summary>
    public object SyncRoot
    {
        get
        {
            _owner.VerifyAccess();
            return this;
        }
    }

    /// <summary>Gets or sets the allocated number of slots.</summary>
    public int Capacity
    {
        get
        {
            _owner.VerifyAccess();
            return _items.Capacity;
        }

        set
        {
            _owner.VerifyAccess();
            _items.Capacity = value;
        }
    }

    /// <summary>Gets a slot, clears it, or fills an empty slot.</summary>
    /// <param name="index">The zero-based slot index.</param>
    /// <returns>The visual at that index, or null for an empty slot.</returns>
#nullable disable annotations
    public Visual this[int index]
#nullable restore annotations
    {
        get => _items[index]!;
        set
        {
            VerifyAccess(value);
            ValidateIndex(index);
            if (value is not null)
            {
                FillSlot(index, value);
                return;
            }

            if (_items[index] is not { } child)
            {
                return;
            }

            _items[index] = null;
            IncrementVersion();
            _owner.CommitChildDetachment(child)?.Invoke();
        }
    }

    /// <summary>Appends a visual or an empty slot.</summary>
    /// <param name="visual">The unparented visual, or null.</param>
    /// <returns>The index of the appended slot.</returns>
#nullable disable annotations
    public int Add(Visual visual)
#nullable restore annotations
    {
        var index = Count;
        PrepareChildAttachment(visual, index);
        var change = CommitPreparedChildAttachment(visual, index);
        IncrementVersion();
        change?.Invoke();
        return index;
    }

    /// <summary>Inserts a visual or an empty slot at an index.</summary>
    /// <param name="index">The insertion index, from zero through Count.</param>
    /// <param name="visual">The unparented visual, or null.</param>
#nullable disable annotations
    public void Insert(int index, Visual visual)
#nullable restore annotations
    {
        PrepareChildAttachment(visual, index);
        CommitPreparedChildAttachment(visual, index)?.Invoke();
    }

    /// <summary>Finds the first matching visual identity or empty slot.</summary>
    /// <param name="visual">The visual identity, or null for an empty slot.</param>
    /// <returns>The first matching index, or minus one.</returns>
#nullable disable annotations
    public int IndexOf(Visual visual)
#nullable restore annotations
    {
        _owner.VerifyAccess();
        for (var index = 0; index < _items.Count; index++)
        {
            if (ReferenceEquals(_items[index], visual))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Determines whether an identity or empty slot occurs in the collection.</summary>
    /// <param name="visual">The visual identity, or null for an empty slot.</param>
    /// <returns>Whether the collection contains the requested entry.</returns>
#nullable disable annotations
    public bool Contains(Visual visual)
#nullable restore annotations
    {
        VerifyAccess(visual);
        return IndexOf(visual) >= 0;
    }

    /// <summary>Removes the first matching visual identity or empty slot.</summary>
    /// <param name="visual">The visual identity, or null for an empty slot.</param>
#nullable disable annotations
    public void Remove(Visual visual)
#nullable restore annotations
    {
        VerifyAccess(visual);
        var index = IndexOf(visual);
        if (index < 0)
        {
            return;
        }

        RemoveAt(index);
    }

    /// <summary>Removes the slot at the specified index.</summary>
    /// <param name="index">The zero-based slot index.</param>
    public void RemoveAt(int index)
    {
        _owner.VerifyAccess();
        ValidateIndex(index);
        var child = _items[index];
        child?.VerifyAccess();
        if (child is null)
        {
            // WPF RemoveAt delegates to Remove(value), so an empty selected slot removes the first empty entry.
            index = IndexOf(null!);
        }

        _items.RemoveAt(index);
        if (child is null)
        {
            return;
        }

        IncrementVersion();
        _owner.CommitChildDetachment(child)?.Invoke();
    }

    /// <summary>Removes all slots while retaining allocated capacity.</summary>
    public void Clear()
    {
        _owner.VerifyAccess();
        var changes = CommitRangeDetachment(0, _items.Count);
        IncrementVersion();
        NotifyChanges(changes);
    }

    /// <summary>Removes a contiguous range of slots.</summary>
    /// <param name="index">The zero-based range start.</param>
    /// <param name="count">The number of slots to remove.</param>
    public void RemoveRange(int index, int count)
    {
        _owner.VerifyAccess();
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, _items.Count - index);
        if (count == 0)
        {
            return;
        }

        var changes = CommitRangeDetachment(index, count);
        IncrementVersion();
        NotifyChanges(changes);
    }

    /// <summary>Copies the slots to a one-dimensional array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The starting destination index.</param>
    public void CopyTo(Array array, int index)
    {
        _owner.VerifyAccess();
        ArgumentNullException.ThrowIfNull(array);
        if (array.Rank != 1)
        {
            throw new ArgumentException("The destination array must have one dimension.", nameof(array));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, array.Length - _items.Count);
        for (var offset = 0; offset < _items.Count; offset++)
        {
            array.SetValue(_items[offset], index + offset);
        }
    }

    /// <summary>Copies the slots to a visual array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The starting destination index.</param>
    public void CopyTo(Visual[] array, int index)
    {
        _owner.VerifyAccess();
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, array.Length - _items.Count);
        for (var offset = 0; offset < _items.Count; offset++)
        {
            array[index + offset] = _items[offset]!;
        }
    }

    /// <summary>Creates an enumerator over the collection's slots.</summary>
    /// <returns>The versioned enumerator.</returns>
    public Enumerator GetEnumerator()
    {
        _owner.VerifyAccess();
        return new(this);
    }

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Validates and reserves both structures before a joint owner transaction.</summary>
    /// <param name="child">The optional child.</param>
    /// <param name="index">The collection insertion index.</param>
    internal void PrepareChildAttachment(Visual? child, int index)
    {
        VerifyAccess(child);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, _items.Count);
        if (child is not null)
        {
            PrepareVisual(child);
        }

        if (_items.Count < _items.Capacity)
        {
            return;
        }

        _items.Capacity = Math.Max(checked(_items.Count + 1), (int)(_items.Capacity * GrowthFactor));
    }

    /// <summary>Commits reserved slot and physical ownership without callbacks or allocation.</summary>
    /// <param name="child">The previously prepared optional child.</param>
    /// <param name="index">The reserved insertion position.</param>
    /// <returns>The deferred physical parent notification.</returns>
    internal VisualParentChange? CommitPreparedChildAttachment(Visual? child, int index)
    {
        var retainedIndex = RetainedIndex(index);
        _items.Insert(index, child);
        if (child is null)
        {
            return null;
        }

        IncrementVersion();
        return _owner.CommitPreparedChildAttachment(child, retainedIndex);
    }

    /// <summary>Commits removal of a child and its slot without invoking owner callbacks.</summary>
    /// <param name="child">The child identity to remove.</param>
    /// <returns>The deferred physical parent notification, or null if absent.</returns>
    internal VisualParentChange? CommitChildDetachment(Visual child)
    {
        var index = IndexOf(child);
        if (index < 0)
        {
            return null;
        }

        child.VerifyAccess();
        _items.RemoveAt(index);
        IncrementVersion();
        return _owner.CommitChildDetachment(child);
    }

    /// <summary>Delivers all committed changes while preserving the first original exception.</summary>
    /// <param name="changes">The committed notifications.</param>
    private static void NotifyChanges(List<VisualParentChange> changes)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        foreach (var change in changes)
        {
            try
            {
                change.Invoke();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Fills a previously empty slot before notifying the visual parent hook.</summary>
    /// <param name="index">The existing slot to fill.</param>
    /// <param name="child">The proposed unparented visual.</param>
    private void FillSlot(int index, Visual child)
    {
        if (_items[index] is not null)
        {
            throw new ArgumentException("The visual collection entry is already occupied.");
        }

        PrepareVisual(child);
        var retainedIndex = RetainedIndex(index);
        _items[index] = child;
        IncrementVersion();
        _owner.CommitPreparedChildAttachment(child, retainedIndex).Invoke();
    }

    /// <summary>Checks the owner and optional argument's dispatcher.</summary>
    /// <param name="child">The optional visual argument.</param>
    private void VerifyAccess(Visual? child)
    {
        _owner.VerifyAccess();
        child?.VerifyAccess();
    }

    /// <summary>Checks a slot index without changing the collection.</summary>
    /// <param name="index">The requested slot.</param>
    private void ValidateIndex(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _items.Count);
    }

    /// <summary>Validates ownership and reserves physical storage.</summary>
    /// <param name="child">The proposed unparented child.</param>
    private void PrepareVisual(Visual child)
    {
        if (child.VisualParent is not null)
        {
            throw new ArgumentException("The visual already has a parent.");
        }

        _owner.PrepareChildAttachment(child);
    }

    /// <summary>Maps a slot position to the retained nonempty child position.</summary>
    /// <param name="index">The slot position.</param>
    /// <returns>The corresponding physical child index.</returns>
    private int RetainedIndex(int index)
    {
        var retainedIndex = 0;
        for (var slot = 0; slot < index; slot++)
        {
            if (_items[slot] is not null)
            {
                retainedIndex++;
            }
        }

        return retainedIndex;
    }

    /// <summary>Removes every selected slot and child before any callback can reenter.</summary>
    /// <param name="index">The first selected slot.</param>
    /// <param name="count">The selected slot count.</param>
    /// <returns>The notifications in original collection order.</returns>
    private List<VisualParentChange> CommitRangeDetachment(int index, int count)
    {
        var changes = new List<VisualParentChange>(count);
        for (var slot = index; slot < index + count; slot++)
        {
            _items[slot]?.VerifyAccess();
        }

        for (var slot = index; slot < index + count; slot++)
        {
            if (_items[slot] is { } child)
            {
                var change = _owner.CommitChildDetachment(child);
                if (change is { } notification)
                {
                    changes.Add(notification);
                }

                IncrementVersion();
            }
        }

        _items.RemoveRange(index, count);
        return changes;
    }

    /// <summary>Advances the wrapping revision.</summary>
    private void IncrementVersion() => _version = unchecked(_version + 1);
}
