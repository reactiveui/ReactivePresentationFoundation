// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;

namespace RPF.Presentation.Tests;

/// <summary>Tests the shape WPF gives the peer of an items control: an abstract class whose derived peers create the item peers.</summary>
public sealed class ItemsControlAutomationPeerContractTests
{
    /// <summary>Verifies the class is abstract, its constructor is protected and derived peers must create the item peers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PeerIsAbstractAndDerivedPeersCreateItemPeers()
    {
        var type = typeof(ItemsControlAutomationPeer);
        var constructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, [typeof(ItemsControl)]);
        var create = type.GetMethod("CreateItemAutomationPeer", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(object)]);

        await Assert.That(type.IsAbstract).IsTrue();
        await Assert.That(constructor?.IsFamily).IsTrue();
        await Assert.That(create?.IsAbstract).IsTrue();
        await Assert.That(create?.IsFamily).IsTrue();
    }

    /// <summary>Verifies a derived peer supplies the item peers, and a peer that supplies none exposes the peers of the item containers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedPeerSuppliesItemPeersOrFallsBackToContainers()
    {
        var items = new ItemsControl();
        var first = new Button();
        _ = items.Items.Add(first);
        var supplying = new ProbePeer(items, true);
        var plain = new ProbePeer(items, false);

        await Assert.That(supplying.GetChildren()[0]).IsTypeOf<ProbeItemPeer>();
        await Assert.That(plain.GetChildren()[0]).IsTypeOf<ButtonAutomationPeer>();
    }

    /// <summary>A peer that creates item peers on request.</summary>
    /// <param name="owner">The items control.</param>
    /// <param name="createsItemPeers">Whether the peer creates item peers.</param>
    private sealed class ProbePeer(ItemsControl owner, bool createsItemPeers) : ItemsControlAutomationPeer(owner)
    {
        /// <inheritdoc/>
        protected override ItemAutomationPeer? CreateItemAutomationPeer(object item) => createsItemPeers ? new ProbeItemPeer(item, this) : null;
    }

    /// <summary>An item peer of the probe.</summary>
    /// <param name="item">The item.</param>
    /// <param name="owner">The peer of the items control.</param>
    private sealed class ProbeItemPeer(object item, ItemsControlAutomationPeer owner) : ItemAutomationPeer(item, owner)
    {
        /// <inheritdoc/>
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

        /// <inheritdoc/>
        protected override string GetClassNameCore() => nameof(ProbeItemPeer);
    }
}
