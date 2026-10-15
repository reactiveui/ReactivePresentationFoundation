// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides dispatcher-owned children with coherent retained visual membership.</summary>
public class UIElementCollection : Collection<UIElement>, IList
{
    /// <summary>Stores the actual panel owning both retained structures.</summary>
    private readonly Panel _owner;

    /// <summary>Initializes a new instance of the <see cref="UIElementCollection"/> class.</summary>
    /// <param name="owner">The retained panel owner.</param>
    internal UIElementCollection(Panel owner) => _owner = owner;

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
        _owner.ValidateChildAttachment(item);
        base.InsertItem(index, item);
        VisualParentChange notification;
        try
        {
            notification = _owner.CommitChildAttachment(item, index);
        }
        catch
        {
            base.RemoveItem(index);
            throw;
        }

        NotifyCommitted(notification, null, item);
    }

    /// <summary>Removes both memberships before detached-child callbacks.</summary>
    /// <param name="index">The removal position.</param>
    protected override void RemoveItem(int index)
    {
        _owner.VerifyAccess();
        var previous = this[index];
        base.RemoveItem(index);
        var notification = _owner.CommitChildDetachment(previous);
        if (notification is null)
        {
            return;
        }

        NotifyCommitted(notification, null, null);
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

        _owner.ValidateChildAttachment(item);
        base.SetItem(index, item);
        var detached = _owner.CommitChildDetachment(previous);
        var attached = _owner.CommitChildAttachment(item, index);
        NotifyCommitted(detached, attached, item);
    }

    /// <summary>Clears every retained membership before any notification can reenter.</summary>
    protected override void ClearItems()
    {
        _owner.VerifyAccess();
        var snapshot = new UIElement[Count];
        CopyTo(snapshot, 0);
        base.ClearItems();
        var notifications = new VisualParentChange[snapshot.Length];
        var notificationCount = 0;
        foreach (var child in snapshot)
        {
            var notification = _owner.CommitChildDetachment(child);
            if (notification.HasValue)
            {
                notifications[notificationCount] = notification.Value;
                notificationCount++;
            }
        }

        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        for (var index = 0; index < notificationCount; index++)
        {
            FrameworkElement.CaptureInitializationFailure(notifications[index], ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Completes independent notification phases without losing the first original failure.</summary>
    /// <param name="first">The first already committed transition.</param>
    /// <param name="second">The optional second committed transition.</param>
    /// <param name="inserted">The actual inserted child, if this transaction has one.</param>
    private void NotifyCommitted(VisualParentChange? first, VisualParentChange? second, UIElement? inserted)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        if (first.HasValue)
        {
            FrameworkElement.CaptureInitializationFailure(first.Value, ref failure);
        }

        if (second.HasValue)
        {
            FrameworkElement.CaptureInitializationFailure(second.Value, ref failure);
        }

        if (inserted is not null && ReferenceEquals(inserted.VisualParent, _owner))
        {
            FrameworkElement.InitializeSubtreePreservingFailure(inserted, ref failure);
        }

        failure?.Throw();
    }
}
