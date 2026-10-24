// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using MS.Internal.Documents;

namespace System.Windows.Controls;

/// <summary>Retains embedded inline visuals through their document layout islands.</summary>
public partial class TextBlock
{
    /// <summary>Prevents recursive reconciliations while physical parent callbacks mutate inline content.</summary>
    private bool _synchronizingInlineVisuals;

    /// <summary>Requests a fresh ownership snapshot after a callback changes inline content.</summary>
    private bool _inlineVisualSynchronizationPending;

    /// <summary>Preserves a layout request that arrives during a physical parent callback.</summary>
    private bool _inlineVisualMaterializationPending;

    /// <summary>Gets the currently hosted visual wrapper for a logically owned inline.</summary>
    /// <param name="container">The embedded inline element.</param>
    /// <returns>The physical wrapper whose offset positions the embedded element.</returns>
    internal ContainerVisual? GetInlineUIContainerVisual(InlineUIContainer container)
    {
        if (!ReferenceEquals(container.TextBlockOwner, this))
        {
            return null;
        }

        var island = container.ExistingVisualIsland;
        return island is not null && ReferenceEquals(island.VisualParent, this) ? island : null;
    }

    /// <summary>Reconciles the actual visual tree against a fresh snapshot of the current inline graph.</summary>
    /// <param name="materialize">Whether text layout is requesting visual islands for new embedded elements.</param>
    internal void SynchronizeInlineVisuals(bool materialize = false)
    {
        VerifyAccess();
        _inlineVisualSynchronizationPending = true;
        _inlineVisualMaterializationPending |= materialize;
        if (_synchronizingInlineVisuals)
        {
            return;
        }

        _synchronizingInlineVisuals = true;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            SynchronizeInlineVisualPasses(ref materialize, ref failure);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            _synchronizingInlineVisuals = false;
        }

        failure?.Throw();
    }

    /// <summary>Repeats reconciliation until callback-driven ownership changes settle.</summary>
    /// <param name="materialize">Whether layout requested new visual islands.</param>
    /// <param name="failure">The first callback failure.</param>
    private void SynchronizeInlineVisualPasses(ref bool materialize, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        var passes = 0;
        while (_inlineVisualSynchronizationPending)
        {
            passes++;
            if (passes > InlineProjectionPassLimit)
            {
                throw new InvalidOperationException("Inline visual ownership did not stabilize.");
            }

            _inlineVisualSynchronizationPending = false;
            materialize |= _inlineVisualMaterializationPending;
            _inlineVisualMaterializationPending = false;
            SynchronizeInlineVisualPass(materialize, ref failure);
        }
    }

    /// <summary>Reconciles one complete ownership snapshot against physical visual membership.</summary>
    /// <param name="materialize">Whether layout requested new visual islands.</param>
    /// <param name="failure">The first callback failure.</param>
    private void SynchronizeInlineVisualPass(bool materialize, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        List<UIElementIsland> desired = [];
        if (_inlines is not null)
        {
            CaptureInlineVisuals(_inlines, this, materialize, desired, ref failure);
        }

        var retained = new Visual[VisualChildren.Count];
        for (var index = 0; index < retained.Length; index++)
        {
            retained[index] = VisualChildren[index];
        }

        ReleaseObsoleteInlineVisualIslands(retained, desired, ref failure);
        AttachCurrentInlineVisualIslands(desired, ref failure);
    }

    /// <summary>Releases wrappers that no longer belong to the captured inline graph.</summary>
    /// <param name="retained">The physical children captured before callbacks.</param>
    /// <param name="desired">The current logical wrappers.</param>
    /// <param name="failure">The first callback failure.</param>
    private void ReleaseObsoleteInlineVisualIslands(Visual[] retained, List<UIElementIsland> desired, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        foreach (var visual in retained)
        {
            if (visual is UIElementIsland island && (!desired.Contains(island) || !IsCurrentInlineIsland(island)))
            {
                ReleaseInlineVisualIsland(island, ref failure);
            }
        }
    }

    /// <summary>Moves current wrappers into this text block after callback-driven prior ownership is released.</summary>
    /// <param name="desired">The current logical wrappers.</param>
    /// <param name="failure">The first callback failure.</param>
    private void AttachCurrentInlineVisualIslands(List<UIElementIsland> desired, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        foreach (var island in desired)
        {
            if (!IsCurrentInlineIsland(island))
            {
                _inlineVisualSynchronizationPending = true;
                continue;
            }

            if (island.VisualParent is TextBlock previous && !ReferenceEquals(previous, this))
            {
                previous.ReleaseInlineVisualIsland(island, ref failure);
            }

            AttachUnparentedInlineVisualIsland(island, ref failure);
        }
    }

    /// <summary>Attaches an island only after verifying its logical owner again.</summary>
    /// <param name="island">The current wrapper.</param>
    /// <param name="failure">The first callback failure.</param>
    private void AttachUnparentedInlineVisualIsland(UIElementIsland island, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (!IsCurrentInlineIsland(island) || island.VisualParent is not null)
        {
            return;
        }

        try
        {
            PrepareChildAttachment(island);
            var notification = CommitPreparedChildAttachment(island, VisualChildren.Count);
            notification.Invoke();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Collects actual current nested ownership while allowing island callbacks to mutate the graph.</summary>
    /// <param name="inlines">The current collection.</param>
    /// <param name="owner">The actual logical collection owner.</param>
    /// <param name="materialize">Whether text layout requested new visual islands.</param>
    /// <param name="islands">The desired physical wrappers.</param>
    /// <param name="failure">The first callback failure.</param>
    private void CaptureInlineVisuals(InlineCollection inlines, DependencyObject owner, bool materialize, List<UIElementIsland> islands, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        var children = new Inline[inlines.Count];
        inlines.CopyTo(children, 0);
        foreach (var inline in children)
        {
            if (!ReferenceEquals(inline.Parent, owner))
            {
                continue;
            }

            if (inline is Span span)
            {
                CaptureInlineVisuals(span.Inlines, span, materialize, islands, ref failure);
            }
            else if (inline is InlineUIContainer container)
            {
                CaptureInlineVisual(container, materialize, islands, ref failure);
            }
        }
    }

    /// <summary>Captures one owned inline visual while preserving callback failures for the whole pass.</summary>
    /// <param name="container">The embedded inline.</param>
    /// <param name="materialize">Whether layout requested a new wrapper.</param>
    /// <param name="islands">The current wrappers.</param>
    /// <param name="failure">The first callback failure.</param>
    private void CaptureInlineVisual(InlineUIContainer container, bool materialize, List<UIElementIsland> islands, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (!ReferenceEquals(container.TextBlockOwner, this))
        {
            return;
        }

        try
        {
            var island = materialize ? container.GetVisualIsland() : container.ExistingVisualIsland;
            if (island is not null && IsCurrentInlineIsland(island))
            {
                islands.Add(island);
            }
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            _inlineVisualSynchronizationPending = true;
        }
    }

    /// <summary>Checks the logical graph and embedded root again after application callbacks.</summary>
    /// <param name="island">The captured wrapper.</param>
    /// <returns>Whether this text block still owns its embedded content.</returns>
    private bool IsCurrentInlineIsland(UIElementIsland island) => island.Root is { } child &&
        ReferenceEquals(island.Owner.Child, child) && ReferenceEquals(island.Owner.TextBlockOwner, this);

    /// <summary>Commits removal before physical callbacks can move the inline to another text block.</summary>
    /// <param name="island">The old physical wrapper.</param>
    /// <param name="failure">The first callback failure.</param>
    private void ReleaseInlineVisualIsland(UIElementIsland island, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (!ReferenceEquals(island.VisualParent, this))
        {
            return;
        }

        var notification = CommitChildDetachment(island);
        try
        {
            notification?.Invoke();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }
}
