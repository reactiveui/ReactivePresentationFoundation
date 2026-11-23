// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace MS.Internal.Automation;

/// <summary>Gives a control the scroll pattern of the scroll viewer of its template.</summary>
internal static class ScrollPatternSource
{
    /// <summary>Gets the scroll pattern of a scroll viewer for the peer of the control that holds it.</summary>
    /// <param name="owner">The peer of the control; it becomes the source of the events of the scroll pattern.</param>
    /// <param name="viewer">The scroll viewer, or null when the control has none.</param>
    /// <returns>The scroll provider, or null when the control has no scroll viewer.</returns>
    internal static object? Get(AutomationPeer owner, ScrollViewer? viewer)
    {
        if (viewer is null || UIElementAutomationPeer.CreatePeerForElement(viewer) is not { } peer || peer is not IScrollProvider)
        {
            return null;
        }

        peer.EventsSource = owner;
        return peer;
    }
}
