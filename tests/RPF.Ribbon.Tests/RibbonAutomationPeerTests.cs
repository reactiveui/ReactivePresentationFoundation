// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;
using static RPF.Ribbon.Tests.RibbonTabScene;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests how the ribbon is exposed to UI Automation: a tab control with tabs as items, which can be expanded and collapsed.</summary>
[NotInParallel]
public sealed class RibbonAutomationPeerTests
{
    /// <summary>A header of a tab.</summary>
    private const string Home = "Home";

    /// <summary>A header of a second tab.</summary>
    private const string Insert = "Insert";

    /// <summary>A title.</summary>
    private const string Title = "Document";

    /// <summary>The width of a window that is too small for the ribbon.</summary>
    private const double SmallWidth = 250;

    /// <summary>Verifies the peer is a tab named after the type of the ribbon, which requires a selection and cannot select more than one tab.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task PeerIsATabThatRequiresASelection() => OnFreshThread(static async () =>
    {
        var ribbon = new WpfRibbon();
        var peer = (RibbonAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(ribbon)!;
        var selection = (ISelectionProvider)peer;
        var facts = (peer.GetAutomationControlType(), peer.GetClassName(), selection.IsSelectionRequired, selection.CanSelectMultiple);

        await Assert.That(facts).IsEqualTo((AutomationControlType.Tab, nameof(System.Windows.Controls.Ribbon.Ribbon), true, false));
    });

    /// <summary>Verifies the peer expands and collapses the ribbon: the ribbon is collapsed while it is minimized.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ExpandAndCollapseMinimizeAndRestoreTheRibbon() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = Home });
        var peer = (RibbonAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(scene.Ribbon)!;
        var pattern = peer.GetPattern(PatternInterface.ExpandCollapse);
        var expanded = peer.ExpandCollapseState;
        peer.Collapse();
        var collapsed = (peer.ExpandCollapseState, scene.Ribbon.IsMinimized);
        peer.Expand();
        var restored = (peer.ExpandCollapseState, scene.Ribbon.IsMinimized);
        scene.Ribbon.IsMinimized = true;
        var followed = peer.ExpandCollapseState;

        await Assert.That(pattern).IsSameReferenceAs(peer);
        await Assert.That(expanded).IsEqualTo(ExpandCollapseState.Expanded);
        await Assert.That(collapsed).IsEqualTo((ExpandCollapseState.Collapsed, true));
        await Assert.That(restored).IsEqualTo((ExpandCollapseState.Expanded, false));
        await Assert.That(followed).IsEqualTo(ExpandCollapseState.Collapsed);
    });

    /// <summary>Verifies the children are the toolbar, the title, the headers of the groups, the application menu, the tabs and the help pane, in this order.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ChildrenAreThePartsOfTheRibbon() => OnFreshThread(static async () =>
    {
        var ribbon = new WpfRibbon { Title = Title, HelpPaneContent = Insert };
        _ = ribbon.Items.Add(new RibbonTab { Header = Home });
        _ = ribbon.Items.Add(new RibbonTab { Header = Insert });
        using var scene = RibbonScene.Show(ribbon);
        var peer = UIElementAutomationPeer.CreatePeerForElement(ribbon)!;
        var children = peer.GetChildren()!;
        List<string> types = [];
        foreach (var child in children)
        {
            types.Add(child.GetType().Name);
        }

        await Assert.That(types).IsEquivalentTo(
        [
            nameof(RibbonQuickAccessToolBarAutomationPeer),
            nameof(RibbonTitleAutomationPeer),
            nameof(RibbonContextualTabGroupItemsControlAutomationPeer),
            nameof(RibbonApplicationMenuAutomationPeer),
            nameof(RibbonTabDataAutomationPeer),
            nameof(RibbonTabDataAutomationPeer),
            nameof(FrameworkElementAutomationPeer),
        ]);
    });

    /// <summary>Verifies a collapsed ribbon is off screen, has no children and no patterns, and does nothing when the peer tries to focus it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ACollapsedRibbonIsHidden() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = Home });
        var peer = (RibbonAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(scene.Ribbon)!;
        var before = (peer.IsOffscreen(), peer.GetChildren()!.Count > 0, peer.GetPattern(PatternInterface.ExpandCollapse) is not null);
        scene.Window.Width = SmallWidth;
        scene.Layout();
        var fresh = new RibbonAutomationPeer(scene.Ribbon);
        var collapsed = (scene.Ribbon.IsCollapsed, peer.IsOffscreen(), fresh.GetChildren().Count, peer.GetPattern(PatternInterface.ExpandCollapse) is null);
        peer.SetFocus();

        await Assert.That(before).IsEqualTo((false, true, true));
        await Assert.That(collapsed).IsEqualTo((true, true, 0, true));
    });

    /// <summary>Verifies the scroll pattern is the one of the tab headers.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ScrollingIsTheScrollingOfTheHeaders() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = Home });
        var headers = GetInternal<UIElement>(scene.Ribbon, nameof(RibbonTabHeaderItemsControl));
        var peer = UIElementAutomationPeer.CreatePeerForElement(scene.Ribbon)!;
        var headersPeer = UIElementAutomationPeer.CreatePeerForElement(headers)!;

        await Assert.That(peer.GetPattern(PatternInterface.Scroll)).IsSameReferenceAs(headersPeer.GetPattern(PatternInterface.Scroll));
    });
}
