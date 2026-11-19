// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Presentation.Automation;

namespace System.Windows;

/// <summary>Caches the automation peer and reports element changes to automation observers.</summary>
public partial class UIElement
{
    /// <summary>Stores the automation peer created for this element.</summary>
    private AutomationPeer? _automationPeer;

    /// <summary>Records whether the automation peer has been requested, so a null peer is not requested again.</summary>
    private bool _automationPeerCreated;

    /// <summary>Gets the cached automation peer, creating it on first use.</summary>
    /// <returns>The peer, or null when the element has none.</returns>
    internal AutomationPeer? GetAutomationPeer()
    {
        if (_automationPeerCreated)
        {
            return _automationPeer;
        }

        _automationPeer = OnCreateAutomationPeer();
        _automationPeerCreated = true;
        return _automationPeer;
    }

    /// <summary>Gets the automation peer only when it was already created.</summary>
    /// <returns>The cached peer, or null.</returns>
    internal AutomationPeer? PeekAutomationPeer() => _automationPeer;

    /// <summary>Tells automation observers that this element, or the tree around it, may have changed.</summary>
    /// <param name="invalidation">How much of the tree may have changed.</param>
    internal void NotifyAutomationChanged(AutomationPeerInvalidation invalidation)
    {
        if (!AutomationPeerObservers.HasObservers)
        {
            return;
        }

        if (_automationPeer is { } peer)
        {
            peer.NotifyInvalidated(invalidation);
            return;
        }

        // An element without a peer is invisible to clients, so what changed shows up as a change of the nearest ancestor that has one.
        var effective = invalidation == AutomationPeerInvalidation.Data ? AutomationPeerInvalidation.Children : invalidation;
        for (var visual = ParentVisual; visual is not null; visual = visual.ParentVisual)
        {
            if (visual is UIElement { _automationPeer: { } ancestorPeer })
            {
                ancestorPeer.NotifyInvalidated(effective);
                return;
            }
        }
    }

    /// <summary>Reports that arrangement changed this element's position or size.</summary>
    internal void NotifyAutomationBoundsChanged() => NotifyAutomationChanged(AutomationPeerInvalidation.Data);

    /// <summary>Reports an effective property change to automation observers.</summary>
    /// <param name="e">The change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!AutomationPeerObservers.HasObservers)
        {
            return;
        }

        if (ReferenceEquals(e.Property, VisibilityProperty))
        {
            NotifyAutomationChanged(AutomationPeerInvalidation.Subtree);
        }
        else if (_automationPeer is not null)
        {
            NotifyAutomationChanged(AutomationPeerInvalidation.Data);
        }
    }
}
