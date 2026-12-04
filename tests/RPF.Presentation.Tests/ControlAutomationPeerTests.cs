// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the automation peers for the control types that expose a peer of their own.</summary>
public sealed class ControlAutomationPeerTests
{
    /// <summary>The horizontal offset used for transform requests.</summary>
    private const double MoveX = 10;

    /// <summary>The vertical offset used for transform requests.</summary>
    private const double MoveY = 20;

    /// <summary>The rotation angle used for transform requests.</summary>
    private const double RotationDegrees = 90;

    /// <summary>The calendar button peer reports the button identity and the type name of its owner.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task CalendarButtonPeerReportsButtonIdentity()
    {
        var peer = new CalendarButtonAutomationPeer(new Button());

        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Button);
        await Assert.That(peer.GetClassName()).IsEqualTo("Button");
        await Assert.That(peer.GetLocalizedControlType()).IsEqualTo("calendar button");
    }

    /// <summary>The expander peer reports the group identity.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ExpanderPeerReportsGroupIdentity()
    {
        var peer = new ExpanderAutomationPeer(new Expander());

        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Group);
        await Assert.That(peer.GetClassName()).IsEqualTo("Expander");
    }

    /// <summary>The expander peer reflects the owner's expanded state.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ExpanderPeerReflectsTheExpandedState()
    {
        var expander = new Expander();
        var provider = (IExpandCollapseProvider)new ExpanderAutomationPeer(expander);

        await Assert.That(provider.ExpandCollapseState).IsEqualTo(ExpandCollapseState.Collapsed);

        expander.IsExpanded = true;

        await Assert.That(provider.ExpandCollapseState).IsEqualTo(ExpandCollapseState.Expanded);
    }

    /// <summary>Expanding and collapsing through the provider changes the owner.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ExpanderPeerExpandAndCollapseChangeTheOwner()
    {
        var expander = new Expander();
        var provider = (IExpandCollapseProvider)new ExpanderAutomationPeer(expander);

        provider.Expand();

        await Assert.That(expander.IsExpanded).IsTrue();

        provider.Collapse();

        await Assert.That(expander.IsExpanded).IsFalse();
    }

    /// <summary>The expander peer exposes itself for the expand/collapse pattern.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ExpanderPeerExposesTheExpandCollapsePattern()
    {
        var peer = new ExpanderAutomationPeer(new Expander());

        await Assert.That(peer.GetPattern(PatternInterface.ExpandCollapse)).IsSameReferenceAs(peer);
    }

    /// <summary>A collapsed expander exposes the toggle button of its header and, as WPF does, a peer of its content that is offscreen.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ExpanderPeerMarksTheContentOffscreenWhenCollapsed()
    {
        var expander = Aero2ButtonThemeTests.Host(new Expander { Header = new Border(), Content = new Button() });
        var peer = new ExpanderAutomationPeer(expander);
        var offscreen = false;
        foreach (var child in peer.GetChildren())
        {
            offscreen |= child is ButtonAutomationPeer button && button.IsOffscreen();
        }

        await Assert.That(offscreen).IsTrue();
        await Assert.That(CountChildren<ToggleButtonAutomationPeer>(peer)).IsEqualTo(1);
    }

    /// <summary>An expanded expander exposes its content.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ExpanderPeerExposesTheContentWhenExpanded()
    {
        var expander = Aero2ButtonThemeTests.Host(new Expander { Header = new Border(), Content = new Button(), IsExpanded = true });
        var peer = new ExpanderAutomationPeer(expander);

        await Assert.That(CountChildren<ButtonAutomationPeer>(peer)).IsEqualTo(1);
        await Assert.That(CountChildren<ToggleButtonAutomationPeer>(peer)).IsEqualTo(1);
    }

    /// <summary>The grid splitter peer exposes itself for the transform pattern.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task GridSplitterPeerExposesTheTransformPattern()
    {
        var peer = new GridSplitterAutomationPeer(new GridSplitter());

        await Assert.That(peer.GetPattern(PatternInterface.Transform)).IsSameReferenceAs(peer);
        await Assert.That(peer.GetClassName()).IsEqualTo("GridSplitter");
    }

    /// <summary>The grid splitter peer cannot be moved, resized or rotated through automation.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task GridSplitterPeerRejectsTransformRequests()
    {
        var provider = (ITransformProvider)new GridSplitterAutomationPeer(new GridSplitter());

        await Assert.That(provider.CanMove).IsFalse();
        await Assert.That(provider.CanResize).IsFalse();
        await Assert.That(provider.CanRotate).IsFalse();
        await Assert.That(() => provider.Move(MoveX, MoveY)).Throws<InvalidOperationException>();
        await Assert.That(() => provider.Resize(MoveX, MoveY)).Throws<InvalidOperationException>();
        await Assert.That(() => provider.Rotate(RotationDegrees)).Throws<InvalidOperationException>();
    }

    /// <summary>The list box item wrapper peer reports the list item identity.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ListBoxItemWrapperPeerReportsListItemIdentity()
    {
        var peer = new ListBoxItemWrapperAutomationPeer(new ListBoxItem());

        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.ListItem);
        await Assert.That(peer.GetClassName()).IsEqualTo("ListBoxItem");
    }

    /// <summary>The media element peer reports the custom identity.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task MediaElementPeerReportsCustomIdentity()
    {
        var peer = new MediaElementAutomationPeer(new MediaElement());

        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Custom);
        await Assert.That(peer.GetClassName()).IsEqualTo("MediaElement");
    }

    /// <summary>The tab item wrapper peer uses the framework element behaviour of its owner.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TabItemWrapperPeerUsesTheOwnerState()
    {
        var peer = new TabItemWrapperAutomationPeer(new TabItem());

        await Assert.That(peer.IsEnabled()).IsTrue();
    }

    /// <summary>The user control peer reports the custom identity.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task UserControlPeerReportsCustomIdentity()
    {
        var peer = new UserControlAutomationPeer(new UserControl());

        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Custom);
        await Assert.That(peer.GetClassName()).IsEqualTo("UserControl");
    }

    /// <summary>The viewport peer reports the custom identity.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task Viewport3DPeerReportsCustomIdentity()
    {
        var peer = new Viewport3DAutomationPeer(new Viewport3D());

        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Custom);
        await Assert.That(peer.GetClassName()).IsEqualTo("Viewport3D");
    }

    /// <summary>Counts the child peers of a given type.</summary>
    /// <typeparam name="T">The peer type to count.</typeparam>
    /// <param name="peer">The parent peer.</param>
    /// <returns>The number of matching child peers.</returns>
    private static int CountChildren<T>(AutomationPeer peer)
        where T : AutomationPeer
    {
        var count = 0;
        foreach (var child in peer.GetChildren())
        {
            if (child is T)
            {
                count++;
            }
        }

        return count;
    }
}
