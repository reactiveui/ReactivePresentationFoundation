// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility.Mirror;

namespace RPF.Platform.MacOS;

/// <summary>Gives the mirror the peer of one window as its only top-level peer, so that each Cocoa window serves the tree of its own window.</summary>
/// <param name="window">The window.</param>
internal sealed class MacWindowRootSource(Window window) : IPeerRootSource
{
    /// <inheritdoc/>
    public void CollectRoots(List<AutomationPeer> roots)
    {
        if (UIElementAutomationPeer.CreatePeerForElement(window) is { } peer)
        {
            roots.Add(peer);
        }
    }
}
