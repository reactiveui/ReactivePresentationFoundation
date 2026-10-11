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
        if (child.ParentVisual is not null)
        {
            throw new InvalidOperationException("A visual already has a parent.");
        }

        for (Visual? ancestor = this; ancestor is not null; ancestor = ancestor.ParentVisual)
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
        PrepareChildAttachment(child);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, _children.Count);
        return CommitPreparedChildAttachment(child, index);
    }

    /// <summary>Validates ownership and reserves retained storage before a joint transaction changes pointers.</summary>
    /// <param name="child">The proposed child.</param>
    internal void PrepareChildAttachment(Visual child)
    {
        System.Windows.Diagnostics.VisualDiagnostics.VerifyVisualTreeChange();
        ValidateChildAttachment(child);
        _ = _children.EnsureCapacity(_children.Count + 1);
    }

    /// <summary>Commits prepared attachment and resumes native dirty layout before application callbacks.</summary>
    /// <param name="child">The prepared child.</param>
    /// <param name="index">The retained position reserved by the owner.</param>
    /// <returns>The deferred physical notification.</returns>
    internal VisualParentChange CommitPreparedChildAttachment(Visual child, int index)
    {
        _children.Insert(index, child);
        child.ParentVisual = this;
        child.IsEmptyPrecomputeDirty = true;
        child.IsPointPrecomputeDirty = true;
        InvalidateEmptyPrecompute();
        UIElement.ResumeLayout(this, child);
        child._parentChangeVersion = unchecked(child._parentChangeVersion + 1);
        return new(this, child, this, child._parentChangeVersion);
    }

    /// <summary>Commits removal and captures its later owner-thread notification.</summary>
    /// <param name="child">The current child.</param>
    /// <returns>The revision-fenced notification, or null when this owner has no such child.</returns>
    internal VisualParentChange? CommitChildDetachment(Visual child)
    {
        VerifyAccess();
        System.Windows.Diagnostics.VisualDiagnostics.VerifyVisualTreeChange();
        var index = IndexOfChildIdentity(child);
        if (index < 0)
        {
            return null;
        }

        _children.RemoveAt(index);
        child.ParentVisual = null;
        InvalidateEmptyPrecompute();
        UIElement.SuspendLayout(child);
        child._parentChangeVersion = unchecked(child._parentChangeVersion + 1);
        return new(this, child, null, child._parentChangeVersion);
    }

    /// <summary>Moves a child without altering its visual ownership.</summary>
    /// <param name="child">The attached child.</param>
    /// <param name="index">The child's final retained visual position.</param>
    internal void MoveRetainedChild(Visual child, int index)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(child);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _children.Count);
        child.VerifyAccess();
        var previousIndex = IndexOfChildIdentity(child);
        if (!ReferenceEquals(child.ParentVisual, this) || previousIndex < 0)
        {
            throw new InvalidOperationException("The visual is not a child of this parent.");
        }

        if (previousIndex == index)
        {
            return;
        }

        _children.RemoveAt(previousIndex);
        _children.Insert(index, child);
        InvalidateEmptyPrecompute();
        OnVisualChildrenChanged();
    }

    /// <summary>Attempts parent and layout notifications while preserving the first original failure.</summary>
    /// <param name="child">The changed child.</param>
    /// <param name="parent">The committed parent, or null after removal.</param>
    /// <param name="version">The specific committed transition.</param>
    /// <param name="joint">Whether logical context has a separate committed publisher.</param>
    internal void NotifyChildChange(Visual child, Visual? parent, ulong version, bool joint = false)
    {
        VerifyAccess();
        System.Windows.Diagnostics.VisualDiagnostics.OnVisualChildChanged(this, child, parent is not null);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            child.RefreshEnabledVisualParent(parent, this, version);
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            if (child._parentChangeVersion == version && ReferenceEquals(child.ParentVisual, parent))
            {
                child.DispatchParentNotification(parent, parent is null ? this : null, version, joint);
            }

            child.NotifySourceChanged(parent, this, version);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        child.NotifyTransparentContextDescendants(parent, version, ref failure);

        // A raw visual can contain UIElements even though it does not publish
        // a UIElement parent notification of its own. Refresh those descendants
        // only for the still-current transition; callbacks above may have moved it.
        NotifyTransparentVisibility(child, parent, version, ref failure);

        NotifyHitTestVisibility(child, parent, version, ref failure);

        try
        {
            OnVisualChildrenChanged();
            OnVisualChildrenChanged(parent is null ? null : child, parent is null ? child : null);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Updates effective visibility for a still-current transparent subtree.</summary>
    /// <param name="child">The changed visual.</param>
    /// <param name="parent">The committed parent.</param>
    /// <param name="version">The ownership revision.</param>
    /// <param name="failure">The first notification failure.</param>
    private static void NotifyTransparentVisibility(Visual child, Visual? parent, ulong version, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            if (child is not UIElement && child._parentChangeVersion == version && ReferenceEquals(child.ParentVisual, parent))
            {
                UIElement.UpdateIsVisibleSubtree(child);
            }
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Synchronizes hit-test visibility after a constrained raw-visual parent transition.</summary>
    /// <param name="child">The changed visual.</param>
    /// <param name="parent">The committed parent.</param>
    /// <param name="version">The ownership revision.</param>
    /// <param name="failure">The first notification failure.</param>
    private void NotifyHitTestVisibility(Visual child, Visual? parent, ulong version, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            if (child is not UIElement && child._parentChangeVersion == version && ReferenceEquals(child.ParentVisual, parent) && UIElement.IsHitTestVisibleParentConstrained(this))
            {
                UIElement.UpdateHitTestVisibilitySubtree(child);
            }
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Finds retained membership without calling application equality overrides.</summary>
    /// <param name="child">The child identity.</param>
    /// <returns>The retained index, or minus one.</returns>
    private int IndexOfChildIdentity(Visual child)
    {
        for (var index = 0; index < _children.Count; index++)
        {
            if (ReferenceEquals(_children[index], child))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Tells the presentation source machinery that the child moved to another parent, while that transition is still current.</summary>
    /// <param name="parent">The committed parent, or null after removal.</param>
    /// <param name="owner">The visual that holds the child: the new parent, or the old parent after a removal.</param>
    /// <param name="version">The specific committed transition.</param>
    private void NotifySourceChanged(Visual? parent, Visual owner, ulong version)
    {
        if (_parentChangeVersion != version || !ReferenceEquals(ParentVisual, parent))
        {
            return;
        }

        PresentationSource.NotifyParentChanged(this, parent, owner);
    }
}
