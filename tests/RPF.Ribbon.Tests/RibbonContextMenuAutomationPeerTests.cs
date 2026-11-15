// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Controls.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests how the context menu of the ribbon is exposed to UI Automation.</summary>
public sealed class RibbonContextMenuAutomationPeerTests
{
    /// <summary>Verifies the context menu creates its peer, which is a menu that is no content element and is named after the type of the menu.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerIsAMenuThatIsNoContent()
    {
        var menu = new RibbonContextMenu();

        var peer = UIElementAutomationPeer.CreatePeerForElement(menu);

        await Assert.That(peer).IsTypeOf<RibbonContextMenuAutomationPeer>();
        await Assert.That(peer!.GetAutomationControlType()).IsEqualTo(AutomationControlType.Menu);
        await Assert.That(peer.IsContentElement()).IsFalse();
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonContextMenu));
    }

    /// <summary>Verifies the peer creates a menu item data peer for an item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemsGetMenuItemDataPeers()
    {
        var peer = new ItemPeerProbe(new());

        var itemPeer = peer.CreateItemPeer(new RibbonMenuItem());

        await Assert.That(itemPeer).IsTypeOf<RibbonMenuItemDataAutomationPeer>();
    }

    /// <summary>Makes the protected creation of the peers of items callable.</summary>
    /// <param name="owner">The context menu.</param>
    private sealed class ItemPeerProbe(RibbonContextMenu owner) : RibbonContextMenuAutomationPeer(owner)
    {
        /// <summary>Creates the peer of an item.</summary>
        /// <param name="item">The item.</param>
        /// <returns>The peer.</returns>
        internal ItemAutomationPeer CreateItemPeer(object item) => CreateItemAutomationPeer(item);
    }
}
