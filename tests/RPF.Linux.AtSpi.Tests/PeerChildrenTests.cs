// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Presentation.Automation;

namespace RPF.Linux.AtSpi.Tests;

/// <summary>Checks that the allocation-free child read agrees with <c>GetChildren</c> and never shares a list with callers.</summary>
public sealed class PeerChildrenTests
{
    /// <summary>A peer with no children reads as empty, and each call to <c>GetChildren</c> returns a list the caller can change.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LeafPeersReadEmptyAndNeverShareAList()
    {
        using var ui = await UiThread.StartAsync();
        var facts = await ui.InvokeAsync(static () =>
        {
            var peer = UIElementAutomationPeer.CreatePeerForElement(new Button())!;
            var first = peer.GetChildren();
            first.Add(peer);
            var second = peer.GetChildren();
            return (Read: AutomationPeerTree.GetChildren(peer).Length, Second: second.Count, Same: ReferenceEquals(first, second));
        });
        await Assert.That(facts.Read).IsEqualTo(0);
        await Assert.That(facts.Second).IsEqualTo(0);
        await Assert.That(facts.Same).IsFalse();
    }

    /// <summary>A peer with children reads the same peers as <c>GetChildren</c>.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParentPeersReadTheirChildren()
    {
        using var ui = await UiThread.StartAsync();
        var facts = await ui.InvokeAsync(static () =>
        {
            var panel = new StackPanel();
            _ = panel.Children.Add(new Button());
            _ = panel.Children.Add(new TextBox());
            var peer = UIElementAutomationPeer.CreatePeerForElement(new Window { Content = panel })!;
            var listed = peer.GetChildren();
            var read = AutomationPeerTree.GetChildren(peer);
            return (ReadCount: read.Length, ListedCount: listed.Count, SameFirst: ReferenceEquals(read[0], listed[0]));
        });
        await Assert.That(facts.ReadCount).IsEqualTo(facts.ListedCount);
        await Assert.That(facts.SameFirst).IsTrue();
    }

    /// <summary>A peer that overrides <c>GetChildrenCore</c> keeps its own children.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OverriddenChildrenAreStillUsed()
    {
        using var ui = await UiThread.StartAsync();
        var count = await ui.InvokeAsync(static () =>
        {
            var owner = new Button();
            var extra = UIElementAutomationPeer.CreatePeerForElement(new TextBox())!;
            var peer = new FixedChildrenPeer(owner, extra);
            return AutomationPeerTree.GetChildren(peer).Length;
        });
        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>A peer whose children are supplied by the test, not found from the visual tree.</summary>
    private sealed class FixedChildrenPeer : UIElementAutomationPeer
    {
        /// <summary>The child the peer reports.</summary>
        private readonly AutomationPeer _child;

        /// <summary>Initializes a new instance of the <see cref="FixedChildrenPeer"/> class.</summary>
        /// <param name="owner">The element.</param>
        /// <param name="child">The child to report.</param>
        internal FixedChildrenPeer(UIElement owner, AutomationPeer child)
            : base(owner) => _child = child;

        /// <inheritdoc/>
        protected override List<AutomationPeer> GetChildrenCore() => [_child];
    }
}
