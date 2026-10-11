// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.Windows.Automation.Peers;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the list view, its views and its automation peer.</summary>
public sealed class ListViewTests
{
    /// <summary>A list view selects extended by default and creates list view items.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultsToExtendedSelectionWithListViewItems()
    {
        var listView = new ListView();

        await Assert.That(listView.SelectionMode).IsEqualTo(SelectionMode.Extended);
        await Assert.That(listView.View).IsNull();
        _ = listView.Items.Add("one");
        ItemsLayout.Run(listView);
        await Assert.That(listView.ItemContainerGenerator.ContainerFromIndex(0)).IsTypeOf<ListViewItem>();
    }

    /// <summary>A view cannot be shared, and can be reused after its list view drops it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ViewCannotBeShared()
    {
        var view = new TestView();
        var first = new ListView { View = view };
        var second = new ListView();

        await Assert.That(() => second.View = view).ThrowsExactly<InvalidOperationException>();
        first.View = null;
        second.View = view;
        await Assert.That(second.View).IsSameReferenceAs(view);
    }

    /// <summary>The view prepares containers it generates.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ViewPreparesItemContainers()
    {
        var view = new TestView();
        var listView = new ListView { View = view };
        _ = listView.Items.Add("one");

        var container = (ListViewItem)listView.ItemContainerGenerator.ContainerFromIndex(0)!;

        await Assert.That(view.Prepared).IsSameReferenceAs(container);
    }

    /// <summary>The peer reports list view identity and delegates to the view peer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PeerDelegatesToViewPeer()
    {
        var listView = new ListView();
        _ = listView.Items.Add("one");
        var peer = (ListViewAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(listView)!;

        await Assert.That(peer.GetClassName()).IsEqualTo("ListView");
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.List);
        await Assert.That(peer.GetChildren().Count).IsEqualTo(1);

        var view = new TestView();
        listView.View = view;
        await Assert.That(view.ViewPeer.Created).IsEqualTo(1);
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.DataGrid);

        _ = listView.Items.Add("two");
        await Assert.That(view.ViewPeer.Changes).IsEqualTo(1);

        listView.View = null;
        await Assert.That(view.ViewPeer.Detached).IsEqualTo(1);
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.List);
    }

    /// <summary>A view that records container preparation.</summary>
    private sealed class TestView : ViewBase
    {
        /// <summary>Gets the peer the view hands out.</summary>
        public RecordingPeer ViewPeer { get; } = new();

        /// <summary>Gets the last prepared container.</summary>
        public ListViewItem? Prepared { get; private set; }

        /// <inheritdoc/>
        protected override void PrepareItem(ListViewItem item) => Prepared = item;

        /// <inheritdoc/>
        protected override IViewAutomationPeer? GetAutomationPeer(ListView parent)
        {
            ViewPeer.Created++;
            return ViewPeer;
        }
    }

    /// <summary>A view peer that records notifications.</summary>
    private sealed class RecordingPeer : IViewAutomationPeer
    {
        /// <summary>Gets or sets how often the peer was created.</summary>
        public int Created { get; set; }

        /// <summary>Gets or sets how many item changes were reported.</summary>
        public int Changes { get; set; }

        /// <summary>Gets or sets how often the view was detached.</summary>
        public int Detached { get; set; }

        /// <inheritdoc/>
        public AutomationControlType GetAutomationControlType() => AutomationControlType.DataGrid;

        /// <inheritdoc/>
        public object? GetPattern(PatternInterface patternInterface) => null;

        /// <inheritdoc/>
        public List<AutomationPeer> GetChildren(List<AutomationPeer> children) => children;

        /// <inheritdoc/>
        public ItemAutomationPeer? CreateItemAutomationPeer(object item) => null;

        /// <inheritdoc/>
        public void ItemsChanged(NotifyCollectionChangedEventArgs e) => Changes++;

        /// <inheritdoc/>
        public void ViewDetached() => Detached++;
    }
}
