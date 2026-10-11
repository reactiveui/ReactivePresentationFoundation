// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;

namespace System.Windows;

/// <summary>Caches the automation peer of a content element.</summary>
public partial class ContentElement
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

    /// <summary>Creates the automation peer for this element.</summary>
    /// <returns>The peer, or null when the element has none.</returns>
    protected virtual AutomationPeer? OnCreateAutomationPeer() => null;
}
