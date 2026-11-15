// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the automation peer of the menu button of the ribbon.</summary>
[NotInParallel]
public sealed class RibbonMenuButtonAutomationTests
{
    /// <summary>A label.</summary>
    private const string Label = "Paste";

    /// <summary>A key tip.</summary>
    private const string KeyTip = "V";

    /// <summary>The description of a tooltip.</summary>
    private const string Description = "Paste the contents of the clipboard.";

    /// <summary>The side of the window.</summary>
    private const double Area = 400;

    /// <summary>The width and height a drop down is resized to.</summary>
    private const double NewSize = 50;

    /// <summary>Verifies the peer reports the class, the control type, the key tip as access key, the label as name and the description of the tooltip as help.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerDescribesTheButton()
    {
        var button = new RibbonMenuButton { Label = Label, KeyTip = KeyTip, ToolTip = new RibbonToolTip { Description = Description } };
        var plain = new RibbonMenuButton();
        var peer = new RibbonMenuButtonAutomationPeer(button);
        var plainPeer = new RibbonMenuButtonAutomationPeer(plain);

        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonMenuButton));
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.MenuBar);
        await Assert.That(peer.GetAccessKey()).IsEqualTo(KeyTip);
        await Assert.That(peer.GetName()).IsEqualTo(Label);
        await Assert.That(peer.GetHelpText()).IsEqualTo(Description);
        await Assert.That(plainPeer.GetAccessKey()).IsEqualTo(string.Empty);
        await Assert.That(plainPeer.GetHelpText()).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies the peer lists the peer of the toggle button first among its children, and creates the peers of the data items of the button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerHasTheToggleButtonAsFirstChild()
    {
        var button = new RibbonMenuButton { Label = Label };
        button.UpdateDefaultStyle();
        _ = button.ApplyTemplate();
        _ = button.Items.Add(Label);
        var peer = new RibbonMenuButtonAutomationPeer(button);

        var children = peer.GetChildren();

        await Assert.That(children[0]).IsTypeOf<RibbonToggleButtonAutomationPeer>();
    }

    /// <summary>Verifies the peer offers expanding for a button with items, and resizing while the resizable drop down is open, and expands and collapses it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerExpandsAndCollapsesTheDropDown()
    {
        var button = new RibbonMenuButton { Label = Label, CanUserResizeVertically = true };
        var window = new Window { Content = button, Width = Area, Height = Area };
        window.Show();
        RibbonMenuScene.Pump();
        var peer = new RibbonMenuButtonAutomationPeer(button);
        var withoutItems = (Pattern: peer.GetPattern(PatternInterface.ExpandCollapse), State: ((IExpandCollapseProvider)peer).ExpandCollapseState);
        var expandWithout = Assert.Throws<InvalidOperationException>(((IExpandCollapseProvider)peer).Expand);
        _ = button.Items.Add(new RibbonGallery());
        _ = button.ItemContainerGenerator.ContainerFromIndex(0);

        var pattern = peer.GetPattern(PatternInterface.ExpandCollapse);
        var closed = ((IExpandCollapseProvider)peer).ExpandCollapseState;
        var closedTransform = peer.GetPattern(PatternInterface.Transform);
        ((IExpandCollapseProvider)peer).Expand();
        var opened = (((IExpandCollapseProvider)peer).ExpandCollapseState, button.IsDropDownOpen);
        var openTransform = peer.GetPattern(PatternInterface.Transform);
        var transform = (ITransformProvider)peer;
        var capabilities = (transform.CanMove, transform.CanResize, transform.CanRotate);
        var move = Assert.Throws<InvalidOperationException>(() => transform.Move(1, 1));
        var rotate = Assert.Throws<InvalidOperationException>(() => transform.Rotate(1));
        var tooSmall = Assert.Throws<InvalidOperationException>(() => transform.Resize(0, NewSize));
        ((IExpandCollapseProvider)peer).Collapse();
        var collapsed = button.IsDropDownOpen;
        button.IsEnabled = false;
        var disabled = Assert.Throws<ElementNotEnabledException>(((IExpandCollapseProvider)peer).Expand);
        window.Close();

        await Assert.That(withoutItems.Pattern).IsNull();
        await Assert.That(withoutItems.State).IsEqualTo(ExpandCollapseState.LeafNode);
        await Assert.That(expandWithout).IsNotNull();
        await Assert.That(pattern).IsSameReferenceAs(peer);
        await Assert.That(closed).IsEqualTo(ExpandCollapseState.Collapsed);
        await Assert.That(closedTransform).IsNull();
        await Assert.That(opened).IsEqualTo((ExpandCollapseState.Expanded, true));
        await Assert.That(openTransform).IsSameReferenceAs(peer);
        await Assert.That(capabilities).IsEqualTo((false, true, false));
        await Assert.That(move).IsNotNull();
        await Assert.That(rotate).IsNotNull();
        await Assert.That(tooSmall).IsNotNull();
        await Assert.That(collapsed).IsFalse();
        await Assert.That(disabled).IsNotNull();
    }
}
