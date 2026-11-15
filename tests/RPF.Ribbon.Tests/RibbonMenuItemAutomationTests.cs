// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the automation peers of the menu item of the ribbon.</summary>
[NotInParallel]
public sealed class RibbonMenuItemAutomationTests
{
    /// <summary>A header.</summary>
    private const string Header = "Paste";

    /// <summary>A key tip.</summary>
    private const string KeyTip = "V";

    /// <summary>The description of a tooltip.</summary>
    private const string Description = "Paste the contents of the clipboard.";

    /// <summary>The side of the area the menu is laid out in.</summary>
    private const double Area = 400;

    /// <summary>The width and height that resizes a menu.</summary>
    private const double NewSize = 200;

    /// <summary>Verifies the peer of the item reports the class, the control type, the key tip as access key and the description of the tooltip as help.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerDescribesTheItem()
    {
        var item = new RibbonMenuItem { Header = Header, KeyTip = KeyTip, ToolTip = new RibbonToolTip { Description = Description } };
        var plain = new RibbonMenuItem { Header = Header };
        var peer = new RibbonMenuItemAutomationPeer(item);
        var plainPeer = new RibbonMenuItemAutomationPeer(plain);

        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonMenuItem));
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.MenuItem);
        await Assert.That(peer.GetAccessKey()).IsEqualTo(KeyTip);
        await Assert.That(peer.GetHelpText()).IsEqualTo(Description);
        await Assert.That(plainPeer.GetAccessKey()).IsEqualTo(string.Empty);
        await Assert.That(plainPeer.GetHelpText()).IsEqualTo(string.Empty);
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(item)).IsTypeOf<RibbonMenuItemAutomationPeer>();
    }

    /// <summary>Verifies the peer of an item creates the peers of its data items.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerCreatesDataPeersForItsItems()
    {
        var item = Prepare(new RibbonMenuItem { Header = Header });
        _ = item.Items.Add(Header);
        item.Measure(new(Area, Area));
        var peer = (RibbonMenuItemAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(item)!;

        var children = peer.GetChildren();

        await Assert.That(children.Exists(static child => child is RibbonMenuItemDataAutomationPeer)).IsTrue();
    }

    /// <summary>Verifies the data peer exposes the patterns that fit the role of the item: a leaf can be invoked, a header expands, a checkable item toggles.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DataPeerExposesThePatternsOfTheRole()
    {
        var (window, parent, leaf, header, checkable) = CreateMenu();
        var leafPeer = CreateDataPeer(parent, leaf);
        var headerPeer = CreateDataPeer(parent, header);
        var checkablePeer = CreateDataPeer(parent, checkable);

        await Assert.That(leafPeer.GetPattern(PatternInterface.Invoke)).IsSameReferenceAs(leafPeer);
        await Assert.That(leafPeer.GetPattern(PatternInterface.ExpandCollapse)).IsNull();
        await Assert.That(headerPeer.GetPattern(PatternInterface.ExpandCollapse)).IsSameReferenceAs(headerPeer);
        await Assert.That(headerPeer.GetPattern(PatternInterface.Invoke)).IsNull();
        await Assert.That(checkablePeer.GetPattern(PatternInterface.Toggle)).IsSameReferenceAs(checkablePeer);
        await Assert.That(leafPeer.GetPattern(PatternInterface.Toggle)).IsNull();
        await Assert.That(leafPeer.GetPattern(PatternInterface.Transform)).IsNull();
        await Assert.That(leafPeer.GetClassName()).IsEqualTo(nameof(RibbonMenuItem));
        await Assert.That(leafPeer.GetAutomationControlType()).IsEqualTo(AutomationControlType.MenuItem);
    }

    /// <summary>Verifies invoking, toggling, expanding and collapsing through the data peer act on the item, and the state is reported.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DataPeerActsOnTheItem()
    {
        var (window, parent, leaf, header, checkable) = CreateMenu();
        var clicks = 0;
        leaf.Click += (_, _) => clicks++;
        var leafPeer = CreateDataPeer(parent, leaf);
        var headerPeer = CreateDataPeer(parent, header);
        var checkablePeer = CreateDataPeer(parent, checkable);

        ((IInvokeProvider)leafPeer).Invoke();
        RibbonMenuScene.Pump();

        // The click of an item reaches the menu button through the popup and closes the drop down, so it is opened again.
        var dismissed = !parent.IsDropDownOpen;
        parent.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var collapsed = ((IExpandCollapseProvider)headerPeer).ExpandCollapseState;
        ((IExpandCollapseProvider)headerPeer).Expand();
        var expanded = (((IExpandCollapseProvider)headerPeer).ExpandCollapseState, header.IsSubmenuOpen);
        ((IExpandCollapseProvider)headerPeer).Collapse();
        var closed = header.IsSubmenuOpen;
        var toggleBefore = ((IToggleProvider)checkablePeer).ToggleState;
        ((IToggleProvider)checkablePeer).Toggle();
        var toggleAfter = (((IToggleProvider)checkablePeer).ToggleState, checkable.IsChecked);
        var leafState = ((IExpandCollapseProvider)leafPeer).ExpandCollapseState;
        window.Close();

        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(dismissed).IsTrue();
        await Assert.That(collapsed).IsEqualTo(ExpandCollapseState.Collapsed);
        await Assert.That(expanded).IsEqualTo((ExpandCollapseState.Expanded, true));
        await Assert.That(closed).IsFalse();
        await Assert.That(toggleBefore).IsEqualTo(ToggleState.Off);
        await Assert.That(toggleAfter).IsEqualTo((ToggleState.On, true));
        await Assert.That(leafState).IsEqualTo(ExpandCollapseState.LeafNode);
    }

    /// <summary>Verifies the data peer refuses what the item cannot do, and a disabled item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DataPeerRefusesWhatTheItemCannotDo()
    {
        var (window, parent, leaf, header, _) = CreateMenu();
        var leafPeer = CreateDataPeer(parent, leaf);
        var headerPeer = CreateDataPeer(parent, header);
        var transform = (ITransformProvider)leafPeer;

        var expandLeaf = Assert.Throws<InvalidOperationException>(((IExpandCollapseProvider)leafPeer).Expand);
        var toggleLeaf = Assert.Throws<InvalidOperationException>(((IToggleProvider)leafPeer).Toggle);
        var move = Assert.Throws<InvalidOperationException>(() => transform.Move(1, 1));
        var rotate = Assert.Throws<InvalidOperationException>(() => transform.Rotate(1));
        var resize = Assert.Throws<InvalidOperationException>(() => transform.Resize(NewSize, NewSize));
        header.IsEnabled = false;
        var disabled = Assert.Throws<ElementNotEnabledException>(((IExpandCollapseProvider)headerPeer).Expand);
        window.Close();

        await Assert.That(expandLeaf).IsNotNull();
        await Assert.That(toggleLeaf).IsNotNull();
        await Assert.That(move).IsNotNull();
        await Assert.That(rotate).IsNotNull();
        await Assert.That(resize).IsNotNull();
        await Assert.That(disabled).IsNotNull();
        await Assert.That(transform.CanMove).IsFalse();
        await Assert.That(transform.CanRotate).IsFalse();
        await Assert.That(transform.CanResize).IsFalse();
    }

    /// <summary>Verifies the data peer offers resizing while the submenu with a resizable gallery is open.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DataPeerOffersResizingOfAnOpenResizableSubmenu()
    {
        var (window, parent, _, header, _) = CreateMenu();
        _ = header.Items.Add(new RibbonGallery());
        header.CanUserResizeVertically = true;
        var peer = CreateDataPeer(parent, header);
        var closedPattern = peer.GetPattern(PatternInterface.Transform);

        header.IsSubmenuOpen = true;
        var openPattern = peer.GetPattern(PatternInterface.Transform);
        var canResize = ((ITransformProvider)peer).CanResize;
        window.Close();

        await Assert.That(closedPattern).IsNull();
        await Assert.That(openPattern).IsSameReferenceAs(peer);
        await Assert.That(canResize).IsTrue();
    }

    /// <summary>Shows a menu button with a leaf, a header with an item and a checkable item in a window.</summary>
    /// <returns>The window, the button and the three items.</returns>
    private static (Window Window, RibbonMenuButton Parent, RibbonMenuItem Leaf, RibbonMenuItem Header, RibbonMenuItem Checkable) CreateMenu()
    {
        var parent = new RibbonMenuButton();
        var leaf = new RibbonMenuItem { Header = Header };
        var header = new RibbonMenuItem { Header = Header };
        _ = header.Items.Add(new RibbonMenuItem());
        var checkable = new RibbonMenuItem { Header = Header, IsCheckable = true };
        _ = parent.Items.Add(leaf);
        _ = parent.Items.Add(header);
        _ = parent.Items.Add(checkable);
        var window = new Window { Content = parent, Width = Area, Height = Area };
        window.Show();
        RibbonMenuScene.Pump();
        parent.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        return (window, parent, leaf, header, checkable);
    }

    /// <summary>Creates the peer of the data item that is held by a menu item.</summary>
    /// <param name="parent">The menu button.</param>
    /// <param name="item">The menu item, which is the item and its own container.</param>
    /// <returns>The peer.</returns>
    private static RibbonMenuItemDataAutomationPeer CreateDataPeer(RibbonMenuButton parent, RibbonMenuItem item) =>
        new(item, (ItemsControlAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(parent)!);

    /// <summary>Gives a menu item or button its default style and builds the visual tree of its template.</summary>
    /// <typeparam name="T">The type of the menu item or menu button.</typeparam>
    /// <param name="control">The menu item or menu button.</param>
    /// <returns>The same control, with its template applied.</returns>
    private static T Prepare<T>(T control)
        where T : Control
    {
        control.UpdateDefaultStyle();
        _ = control.ApplyTemplate();
        return control;
    }
}
