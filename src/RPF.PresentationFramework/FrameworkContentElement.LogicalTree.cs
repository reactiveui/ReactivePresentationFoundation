// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows;

/// <summary>Provides logical traversal for nonvisual framework content.</summary>
public partial class FrameworkContentElement
{
    /// <summary>Gets the logical children supplied by a derived content model.</summary>
#nullable disable annotations
    protected internal virtual IEnumerator LogicalChildren => null;
#nullable restore annotations

    /// <summary>Establishes logical ownership of content retained by the derived content model.</summary>
    /// <param name="child">The logical content to attach.</param>
#nullable disable annotations
    protected internal void AddLogicalChild(object child)
#nullable restore annotations
    {
        if (child is null)
        {
            return;
        }

        VerifyAccess();
        CompleteInitialization();
        (child as DependencyObject)?.VerifyAccess();
        var previous = GetLogicalChildParent(child);
        if (ReferenceEquals(previous, this))
        {
            if (child is FrameworkContentElement content)
            {
                content.CompleteInitialization();
            }

            return;
        }

        if (previous is not null)
        {
            throw new InvalidOperationException("The logical child already has a parent.");
        }

        if (ReferenceEquals(child, this))
        {
            throw new InvalidOperationException("Element cannot be its own parent.");
        }

        Visual.ValidateParentContextAttachment(this, child);
        if (child is FrameworkElement element)
        {
            FrameworkElement.PrepareLogicalChildAttachment(this, element);
            var change = FrameworkElement.CommitPreparedLogicalChildAttachment(this, element);
            Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            FrameworkElement.PublishChildParentChanges(change, null, ref failure);
            failure?.Throw();
        }
        else if (child is FrameworkContentElement content)
        {
            content.SetParentWithoutNotification(this);
            content.PublishParentChange();
        }
    }

    /// <summary>Clears this owner's logical pointer after derived storage removes the child.</summary>
    /// <param name="child">The logical content to detach.</param>
#nullable disable annotations
    protected internal void RemoveLogicalChild(object child)
#nullable restore annotations
    {
        if (child is null)
        {
            return;
        }

        VerifyAccess();
        (child as DependencyObject)?.VerifyAccess();
        if (ReferenceEquals(GetLogicalChildParent(child), this))
        {
            if (child is FrameworkElement element)
            {
                var change = FrameworkElement.CommitLogicalChildDetachment(this, element);
                Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
                FrameworkElement.PublishChildParentChanges(change, null, ref failure);
                failure?.Throw();
            }
            else if (child is FrameworkContentElement content)
            {
                content.SetParentWithoutNotification(null);
                content.PublishParentChange();
            }
        }

        _ = LogicalChildren?.MoveNext();
    }

    /// <summary>Reads actual framework ownership independently of ordinary data content.</summary>
    /// <param name="child">The stored logical content.</param>
    /// <returns>The actual logical parent.</returns>
    private static DependencyObject? GetLogicalChildParent(object child) => child switch
    {
        FrameworkElement element => element.Parent,
        FrameworkContentElement content => content.Parent,
        _ => null,
    };
}
