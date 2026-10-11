// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Peers;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the group item, ink presenter and tree view data item automation peers.</summary>
public sealed class GroupItemAndInkPresenterPeerTests
{
    /// <summary>Verifies the group item peer is created by the control and describes a group.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task GroupItemPeerDescribesAGroup()
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(new GroupItem());

        await Assert.That(peer).IsTypeOf<GroupItemAutomationPeer>();
        await Assert.That(peer!.GetAutomationControlType()).IsEqualTo(AutomationControlType.Group);
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(GroupItem));
        await Assert.That(peer.GetPattern(PatternInterface.ExpandCollapse)).IsNull();
    }

    /// <summary>Verifies the ink presenter peer is created by the control and describes a custom element.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task InkPresenterPeerDescribesACustomElement()
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(new InkPresenter());

        await Assert.That(peer).IsTypeOf<InkPresenterAutomationPeer>();
        await Assert.That(peer!.GetAutomationControlType()).IsEqualTo(AutomationControlType.Custom);
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(InkPresenter));
    }

    /// <summary>Verifies the tree view data item peer metadata and patterns.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TreeViewDataItemPeerDescribesATreeItem()
    {
        var tree = new TreeView();
        var treePeer = new TreeViewAutomationPeer(tree);
        var peer = new TreeViewDataItemAutomationPeer("item", treePeer, null);

        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.TreeItem);
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(TreeViewItem));
        await Assert.That(peer.ParentDataItemAutomationPeer).IsNull();
        await Assert.That(ReferenceEquals(peer.GetPattern(PatternInterface.ExpandCollapse), peer)).IsTrue();
        await Assert.That(ReferenceEquals(peer.GetPattern(PatternInterface.SelectionItem), peer)).IsTrue();
        await Assert.That(ReferenceEquals(peer.GetPattern(PatternInterface.ScrollItem), peer)).IsTrue();
    }
}
