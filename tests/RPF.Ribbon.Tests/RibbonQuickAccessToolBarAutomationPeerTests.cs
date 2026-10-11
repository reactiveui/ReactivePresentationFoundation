// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests how the quick access toolbar is exposed to UI Automation.</summary>
public sealed class RibbonQuickAccessToolBarAutomationPeerTests
{
    /// <summary>The width of a toolbar that holds two buttons.</summary>
    private const double TwoButtons = 130;

    /// <summary>The width of a toolbar that holds all its buttons.</summary>
    private const double Wide = 400;

    /// <summary>The number of buttons of the toolbars of the tests.</summary>
    private const int Three = 3;

    /// <summary>Verifies the peer is a tool bar named after the type of the toolbar, with a peer for each item and one for the customize menu button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerIsAToolBarWithItsControlsAndTheCustomizeMenu()
    {
        var customize = new RibbonMenuButton();
        var qat = RibbonQuickAccessToolBarScene.Create(Three, Wide);
        qat.CustomizeMenuButton = customize;
        var peer = (RibbonQuickAccessToolBarAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(qat)!;

        var children = peer.GetChildren();
        var last = children![^1];

        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.ToolBar);
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonQuickAccessToolBar));
        await Assert.That(children.Count).IsEqualTo(Three + 1);
        await Assert.That(children[0]).IsTypeOf<RibbonControlDataAutomationPeer>();
        await Assert.That(last).IsTypeOf<RibbonMenuButtonAutomationPeer>();
        await Assert.That(last.GetClassName()).IsEqualTo(nameof(RibbonMenuButton));
    }

    /// <summary>Verifies a toolbar without customize menu button lists only its controls.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerWithoutCustomizeMenuListsOnlyTheControls()
    {
        var qat = RibbonQuickAccessToolBarScene.Create(Three, Wide);
        var peer = UIElementAutomationPeer.CreatePeerForElement(qat)!;

        var children = peer.GetChildren();

        await Assert.That(children!.Count).IsEqualTo(Three);
    }

    /// <summary>Verifies the toolbar can expand only while controls overflow, and expanding and collapsing open and close the popup.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ExpandAndCollapseOpenAndCloseTheOverflowPopup()
    {
        var qat = RibbonQuickAccessToolBarScene.Create(Three, Wide);
        var peer = (RibbonQuickAccessToolBarAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(qat)!;
        var roomy = peer.GetPattern(PatternInterface.ExpandCollapse);
        var roomyState = peer.ExpandCollapseState;

        RibbonQuickAccessToolBarScene.Layout(qat, TwoButtons);
        var narrow = peer.GetPattern(PatternInterface.ExpandCollapse);
        var collapsed = peer.ExpandCollapseState;
        peer.Expand();
        var expanded = (peer.ExpandCollapseState, qat.IsOverflowOpen);
        peer.Collapse();
        var collapsedAgain = (peer.ExpandCollapseState, qat.IsOverflowOpen);

        await Assert.That(roomy).IsNull();
        await Assert.That(roomyState).IsEqualTo(ExpandCollapseState.Collapsed);
        await Assert.That(narrow).IsSameReferenceAs(peer);
        await Assert.That(collapsed).IsEqualTo(ExpandCollapseState.Collapsed);
        await Assert.That(expanded).IsEqualTo((ExpandCollapseState.Expanded, true));
        await Assert.That(collapsedAgain).IsEqualTo((ExpandCollapseState.Collapsed, false));
    }

    /// <summary>Verifies expanding and collapsing a toolbar without overflow is refused.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ExpandAndCollapseAreRefusedWithoutOverflow()
    {
        var qat = RibbonQuickAccessToolBarScene.Create(1, Wide);
        var peer = (RibbonQuickAccessToolBarAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(qat)!;

        await Assert.That(peer.Expand).Throws<InvalidOperationException>();
        await Assert.That(peer.Collapse).Throws<InvalidOperationException>();
        await Assert.That(qat.IsOverflowOpen).IsFalse();
    }

    /// <summary>Verifies the toolbar creates its own peer, which is the peer of the type.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToolBarCreatesItsPeer()
    {
        var qat = new RibbonQuickAccessToolBar();

        var peer = UIElementAutomationPeer.CreatePeerForElement(qat);

        await Assert.That(peer).IsTypeOf<RibbonQuickAccessToolBarAutomationPeer>();
        await Assert.That(peer).IsAssignableTo<IExpandCollapseProvider>();
    }
}
