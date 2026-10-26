// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using LogicalChildChange = (System.Windows.FrameworkElement Element, System.Windows.DependencyObject? Parent, ulong OwnershipVersion, ulong ContextVersion, ulong VisualVersion);

namespace System.Windows.Controls;

/// <summary>Provides dispatcher-owned panel children with coherent collection, visual and logical membership.</summary>
public class UIElementCollection : Collection<UIElement>, IList
{
    /// <summary>The native visual slot allocation ratio.</summary>
    private const float GrowthFactor = 1.5F;

    /// <summary>Stores the actual panel owning collection membership and both parent routes.</summary>
    private readonly Panel _owner;

    /// <summary>Initializes a new instance of the <see cref="UIElementCollection"/> class.</summary>
    /// <param name="owner">The retained panel owner.</param>
    internal UIElementCollection(Panel owner) => _owner = owner;

    /// <summary>Gets or sets the allocated number of child slots.</summary>
    public virtual int Capacity
    {
        get
        {
            _owner.VerifyAccess();
            return ((List<UIElement>)Items).Capacity;
        }

        set
        {
            _owner.VerifyAccess();
            ((List<UIElement>)Items).Capacity = value;
        }
    }

    /// <summary>Adds an element through the retained owner transaction.</summary>
    /// <param name="element">The unparented child to insert.</param>
    /// <returns>The insertion index captured before child notifications can change the collection.</returns>
    public new virtual int Add(UIElement element)
    {
        _owner.VerifyAccess();
        var index = Count;
        InsertItem(index, element);
        return index;
    }

    /// <summary>Removes up to the requested number of children from the specified position.</summary>
    /// <param name="index">The first child position.</param>
    /// <param name="count">The maximum number of children to remove.</param>
    public virtual void RemoveRange(int index, int count)
    {
        _owner.VerifyAccess();
        if (count <= 0 || index >= Count)
        {
            return;
        }

        ArgumentOutOfRangeException.ThrowIfNegative(index);
        count = Math.Min(count, Count - index);
        var removed = new UIElement[count];
        for (var offset = 0; offset < count; offset++)
        {
            var child = Items[index + offset];
            removed[offset] = child;
            Items[index + offset] = null!;
            if (child is not null)
            {
                _owner.CommitChildDetachment(child)?.Invoke();
            }
        }

        ((List<UIElement>)Items).RemoveRange(index, count);
        foreach (var child in removed)
        {
            Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            FrameworkElement.PublishChildParentChanges(_owner.CommitLogicalChildDetachment(child), null, ref failure);
            failure?.Throw();
        }
    }

    /// <summary>Routes an untyped insertion through the same integer-returning transaction.</summary>
    /// <param name="value">The child to insert.</param>
    /// <returns>The committed insertion index before child notifications.</returns>
    int IList.Add(object? value)
    {
        _owner.VerifyAccess();
        if (value is not null and not UIElement)
        {
            throw new ArgumentException("The value must be a UIElement.", nameof(value));
        }

        return Add((UIElement)value!);
    }

    /// <summary>Gets a typed enumerator for allocation-free layout traversal.</summary>
    /// <returns>The list enumerator used by this collection.</returns>
    internal List<UIElement>.Enumerator GetLayoutEnumerator() => ((List<UIElement>)Items).GetEnumerator();

    /// <summary>Commits both memberships before notifying an inserted child.</summary>
    /// <param name="index">The insertion position.</param>
    /// <param name="item">The unparented child.</param>
    protected override void InsertItem(int index, UIElement item)
    {
        _owner.VerifyAccess();
        ArgumentNullException.ThrowIfNull(item);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Count);
        _owner.PrepareChildAttachment(item);
        _owner.PrepareLogicalChildAttachment(item);
        EnsureChildCapacity();
        var visualIndex = GetRetainedVisualIndex(index);
        base.InsertItem(index, item);
        var visual = _owner.CommitPreparedChildAttachment(item, visualIndex);
        var logical = _owner.CommitPreparedLogicalChildAttachment(item);
        NotifyCommitted(null, null, logical, visual, item);
    }

    /// <summary>Removes both memberships before detached-child callbacks.</summary>
    /// <param name="index">The removal position.</param>
    protected override void RemoveItem(int index)
    {
        _owner.VerifyAccess();
        var previous = this[index];
        base.RemoveItem(index);
        var visual = _owner.CommitChildDetachment(previous);
        var logical = _owner.CommitLogicalChildDetachment(previous);
        NotifyCommitted(logical, visual, null, null, null);
    }

    /// <summary>Publishes replacement ownership before either changed child's callbacks.</summary>
    /// <param name="index">The replacement position.</param>
    /// <param name="item">The unparented replacement.</param>
    protected override void SetItem(int index, UIElement item)
    {
        _owner.VerifyAccess();
        ArgumentNullException.ThrowIfNull(item);
        var previous = this[index];
        if (ReferenceEquals(previous, item))
        {
            return;
        }

        _owner.PrepareChildAttachment(item);
        _owner.PrepareLogicalChildAttachment(item);
        base.SetItem(index, item);
        var oldVisual = _owner.CommitChildDetachment(previous);
        var oldLogical = _owner.CommitLogicalChildDetachment(previous);
        var newVisual = _owner.CommitPreparedChildAttachment(item, index);
        var newLogical = _owner.CommitPreparedLogicalChildAttachment(item);
        NotifyCommitted(oldLogical, oldVisual, newLogical, newVisual, item);
    }

    /// <summary>Clears every retained membership before any notification can reenter.</summary>
    protected override void ClearItems()
    {
        _owner.VerifyAccess();
        var snapshot = new UIElement[Count];
        CopyTo(snapshot, 0);
        var notifications = new (LogicalChildChange? Logical, VisualParentChange? Visual)[snapshot.Length];
        base.ClearItems();
        for (var index = 0; index < snapshot.Length; index++)
        {
            var child = snapshot[index];
            var visual = _owner.CommitChildDetachment(child);
            notifications[index] = (_owner.CommitLogicalChildDetachment(child), visual);
        }

        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        foreach (var notification in notifications)
        {
            FrameworkElement.PublishChildParentChanges(notification.Logical, notification.Visual, ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Publishes independent committed phases and preserves their first exact failure.</summary>
    /// <param name="oldLogical">The removed logical transition.</param>
    /// <param name="oldVisual">The removed visual transition.</param>
    /// <param name="newLogical">The attached logical transition.</param>
    /// <param name="newVisual">The attached visual transition.</param>
    /// <param name="inserted">The originally inserted child.</param>
    private void NotifyCommitted(LogicalChildChange? oldLogical, VisualParentChange? oldVisual, LogicalChildChange? newLogical, VisualParentChange? newVisual, UIElement? inserted)
    {
        var logicalVersion = (inserted as FrameworkElement)?.LogicalOwnershipVersion ?? 0;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        FrameworkElement.PublishChildParentChanges(oldLogical, oldVisual, ref failure);
        FrameworkElement.PublishChildParentChanges(newLogical, newVisual, ref failure);
        if (newLogical.HasValue || inserted is null || newVisual is not { IsCurrent: true } ||
            !IsLogicalOwnershipCurrent(inserted, logicalVersion))
        {
            failure?.Throw();
            return;
        }

        FrameworkElement.InitializeSubtreePreservingFailure(inserted, ref failure);
        failure?.Throw();
    }

    /// <summary>Checks that callback publication retained the inserted child's logical ownership.</summary>
    /// <param name="child">The inserted child.</param>
    /// <param name="version">The ownership version before publication.</param>
    /// <returns>Whether the original logical ownership remains current.</returns>
    private bool IsLogicalOwnershipCurrent(UIElement child, ulong version) =>
        child is not FrameworkElement element ||
        (element.LogicalOwnershipVersion == version && ReferenceEquals(element.Parent, _owner));

    /// <summary>Uses the native visual slot growth ratio rather than List's larger default allocation.</summary>
    private void EnsureChildCapacity()
    {
        var items = (List<UIElement>)Items;
        if (items.Count < items.Capacity)
        {
            return;
        }

        items.Capacity = Math.Max(checked(items.Count + 1), (int)(items.Capacity * GrowthFactor));
    }

    /// <summary>Maps slots left empty by a native range callback failure to retained visual positions.</summary>
    /// <param name="index">The collection slot position.</param>
    /// <returns>The corresponding retained visual insertion position.</returns>
    private int GetRetainedVisualIndex(int index)
    {
        if (Count == _owner.VisualChildren.Count)
        {
            return index;
        }

        var retained = 0;
        for (var offset = 0; offset < index; offset++)
        {
            if (Items[offset] is not null)
            {
                retained++;
            }
        }

        return retained;
    }
}
