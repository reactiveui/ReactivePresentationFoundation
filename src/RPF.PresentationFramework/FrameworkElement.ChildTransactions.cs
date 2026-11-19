// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using LogicalChildChange = (
    System.Windows.FrameworkElement Element,
    System.Windows.DependencyObject? Parent,
    System.Windows.DependencyObject? OldParent,
    ulong OwnershipVersion,
    ulong ContextVersion,
    ulong VisualVersion);

namespace System.Windows;

/// <summary>Commits derived membership and both parent pointers before publishing joint ownership callbacks.</summary>
public partial class FrameworkElement
{
    /// <summary>Publishes context and names, then physical callbacks, then current logical initialization while preserving the first exact exception.</summary>
    /// <param name="logical">The committed logical transition.</param>
    /// <param name="visual">The committed physical transition.</param>
    /// <param name="failure">The first original failure.</param>
    internal static void PublishChildParentChanges(LogicalChildChange? logical, VisualParentChange? visual, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? logicalFailure = null;
        if (logical is { } change)
        {
            change.Element.PublishJointEnabledParentChange(change, ref failure);

            change.Element.PublishJointLogicalParentChange(change, ref logicalFailure);
            failure ??= logicalFailure;
        }

        if (visual is { } notification)
        {
            try
            {
                if (logical.HasValue)
                {
                    notification.InvokeJoint();
                }
                else
                {
                    notification.Invoke();
                }
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        if ((logicalFailure is not null && visual is null) || logical is not { } initialization || !initialization.Element.IsJointOwnershipCurrent(initialization))
        {
            return;
        }

        InitializeSubtreePreservingFailure(initialization.Element, ref failure);
    }

    /// <summary>Prepares a visual child's logical ownership for a framework content owner.</summary>
    /// <param name="owner">The actual framework or content owner.</param>
    /// <param name="child">The proposed child.</param>
    internal static void PrepareLogicalChildAttachment(DependencyObject owner, UIElement child)
    {
        owner.VerifyAccess();
        child.VerifyAccess();
        if (child is not FrameworkElement element)
        {
            return;
        }

        if (element._logicalOwnership?.Parent is { } parent && !ReferenceEquals(parent, owner))
        {
            throw new InvalidOperationException("The logical child already has a parent.");
        }

        Visual.ValidateParentContextAttachment(owner, child);
        element._logicalOwnership ??= new();
    }

    /// <summary>Commits a prepared content owner's logical pointer without application callbacks.</summary>
    /// <param name="owner">The actual framework or content owner.</param>
    /// <param name="child">The prepared child.</param>
    /// <returns>The deferred logical notification.</returns>
    internal static LogicalChildChange? CommitPreparedLogicalChildAttachment(DependencyObject owner, UIElement child)
    {
        if (child is not FrameworkElement element)
        {
            return null;
        }

        var state = element._logicalOwnership!;
        if (ReferenceEquals(state.Parent, owner))
        {
            return null;
        }

        var oldParent = state.Parent;
        state.Parent = owner;
        state.Version = unchecked(state.Version + 1);
        state.OwnershipVersion = unchecked(state.OwnershipVersion + 1);
        return (element, owner, oldParent, state.OwnershipVersion, state.Version, element.ParentChangeVersion);
    }

    /// <summary>Removes only the content owner's authoritative logical pointer without callbacks.</summary>
    /// <param name="owner">The actual framework or content owner.</param>
    /// <param name="child">The removed child.</param>
    /// <returns>The deferred logical notification.</returns>
    internal static LogicalChildChange? CommitLogicalChildDetachment(DependencyObject owner, UIElement child)
    {
        if (child is not FrameworkElement { _logicalOwnership: { } state } element || !ReferenceEquals(state.Parent, owner))
        {
            return null;
        }

        state.Parent = null;
        state.Version = unchecked(state.Version + 1);
        state.OwnershipVersion = unchecked(state.OwnershipVersion + 1);
        return (element, null, owner, state.OwnershipVersion, state.Version, element.ParentChangeVersion);
    }

    /// <summary>Validates logical ownership and reserves lazy state before any retained pointer changes.</summary>
    /// <param name="child">The proposed single visual child.</param>
    internal void PrepareLogicalChildAttachment(UIElement child)
        => PrepareLogicalChildAttachment(this, child);

    /// <summary>Commits an already validated logical attachment without callbacks or allocation.</summary>
    /// <param name="child">The child whose visual pointer is already committed.</param>
    /// <returns>The raw and context authority of the committed transition, or null for nonframework visuals.</returns>
    internal LogicalChildChange? CommitPreparedLogicalChildAttachment(UIElement child)
        => CommitPreparedLogicalChildAttachment(this, child);

    /// <summary>Removes only this owner's actual logical pointer without invoking application code.</summary>
    /// <param name="child">The child whose visual removal is already committed.</param>
    /// <returns>The committed transition, or null when another logical owner is authoritative.</returns>
    internal LogicalChildChange? CommitLogicalChildDetachment(UIElement child)
        => CommitLogicalChildDetachment(this, child);

    /// <summary>Refreshes the enabled constraint only while the committed joint ownership remains current.</summary>
    /// <param name="change">The committed logical transition.</param>
    /// <param name="failure">The first original failure.</param>
    private void PublishJointEnabledParentChange(LogicalChildChange change, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (!IsJointOwnershipCurrent(change))
        {
            return;
        }

        try
        {
            RefreshEnabledLogicalParent(change.Parent, change.OldParent, change.OwnershipVersion, change.VisualVersion);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Checks raw logical identity and physical revision without treating context-only refreshes as reparenting.</summary>
    /// <param name="change">The original committed transition.</param>
    /// <returns>Whether this exact transition still owns its child.</returns>
    private bool IsJointOwnershipCurrent(LogicalChildChange change) => _logicalOwnership is { } state &&
        state.OwnershipVersion == change.OwnershipVersion && ReferenceEquals(state.Parent, change.Parent) && ParentChangeVersion == change.VisualVersion;

    /// <summary>Publishes current logical context and names before the separate physical and initialization phases.</summary>
    /// <param name="change">The original committed transition.</param>
    /// <param name="failure">The first original failure.</param>
    private void PublishJointLogicalParentChange(LogicalChildChange change, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (!IsJointOwnershipCurrent(change))
        {
            return;
        }

        if (_logicalOwnership!.Version == change.ContextVersion)
        {
            try
            {
                if (change.Parent is not null)
                {
                    ClearVisualInheritanceContext();
                }

                MaterializeFlowDirectionBindingForTreeChange(change.Parent ?? change.OldParent);
                RefreshContextInheritance();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        if (IsJointOwnershipCurrent(change) && _logicalOwnership!.Version == change.ContextVersion)
        {
            try
            {
                NameScopeParentChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }
    }

    /// <summary>Preserves lower UI and physical lifetime work without repeating the separately published logical context.</summary>
    [SuppressMessage("Style", "SST1100", Justification = "The base call deliberately invokes UIElement's lower phases; an unqualified call would reenter FrameworkElement's joint dispatcher.")]
    private void PublishJointVisualParentChange()
    {
        var version = ParentChangeVersion;
        var parent = ParentVisual;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            base.OnVisualParentChanged();
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (ParentChangeVersion == version && ReferenceEquals(ParentVisual, parent))
        {
            try
            {
                RefreshLoadedState();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }
}
