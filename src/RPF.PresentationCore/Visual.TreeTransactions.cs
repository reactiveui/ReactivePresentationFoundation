// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Commits retained ownership before framework collection notifications.</summary>
public partial class Visual
{
    /// <summary>Fences notifications when callbacks detach and reattach the same visual.</summary>
    private ulong _parentChangeVersion;

    /// <summary>Gets the actual ownership revision for captured framework routes.</summary>
    internal ulong ParentChangeVersion => _parentChangeVersion;

    /// <summary>Validates an attachment without changing either retained structure.</summary>
    /// <param name="child">The proposed child.</param>
    internal void ValidateChildAttachment(Visual child)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(child);
        child.VerifyAccess();
        if (child.VisualParent is not null)
        {
            throw new InvalidOperationException("A visual already has a parent.");
        }

        for (Visual? ancestor = this; ancestor is not null; ancestor = ancestor.VisualParent)
        {
            if (ReferenceEquals(ancestor, child))
            {
                throw new InvalidOperationException("A visual cannot contain itself.");
            }
        }

        ValidateContextAttachment(child);
    }

    /// <summary>Commits an insertion and captures its later owner-thread notification.</summary>
    /// <param name="child">The validated child.</param>
    /// <param name="index">The retained insertion position.</param>
    /// <returns>The revision-fenced notification, which must run after owner fields commit.</returns>
    internal VisualParentChange CommitChildAttachment(Visual child, int index)
    {
        ValidateChildAttachment(child);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, _children.Count);
        _children.Insert(index, child);
        child.VisualParent = this;
        child._parentChangeVersion = unchecked(child._parentChangeVersion + 1);
        return new(this, child, this, child._parentChangeVersion);
    }

    /// <summary>Commits removal and captures its later owner-thread notification.</summary>
    /// <param name="child">The current child.</param>
    /// <returns>The revision-fenced notification, or null when this owner has no such child.</returns>
    internal VisualParentChange? CommitChildDetachment(Visual child)
    {
        VerifyAccess();
        if (!_children.Remove(child))
        {
            return null;
        }

        child.VisualParent = null;
        child._parentChangeVersion = unchecked(child._parentChangeVersion + 1);
        return new(this, child, null, child._parentChangeVersion);
    }

    /// <summary>Attempts parent and layout notifications while preserving the first original failure.</summary>
    /// <param name="child">The changed child.</param>
    /// <param name="parent">The committed parent, or null after removal.</param>
    /// <param name="version">The specific committed transition.</param>
    internal void NotifyChildChange(Visual child, Visual? parent, ulong version)
    {
        VerifyAccess();
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            if (child._parentChangeVersion == version && ReferenceEquals(child.VisualParent, parent))
            {
                child.OnVisualParentChanged();
            }
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        child.NotifyTransparentContextDescendants(parent, version, ref failure);

        try
        {
            OnVisualChildrenChanged();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }
}
