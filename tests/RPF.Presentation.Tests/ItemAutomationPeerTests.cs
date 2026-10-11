// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the item automation peers that represent the data items of selectors.</summary>
public sealed class ItemAutomationPeerTests
{
    /// <summary>The number of items created by the helper.</summary>
    private const int ItemCount = 2;

    /// <summary>A list box peer exposes one list box item peer per data item and keeps them between reads.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ListBoxPeerExposesCachedItemPeers()
    {
        var listBox = CreateListBox("one", "two");
        var peer = (ListBoxAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(listBox)!;

        var children = peer.GetChildren();
        peer.ResetChildrenCache();
        var again = peer.GetChildren();

        await Assert.That(children.Count).IsEqualTo(ItemCount);
        await Assert.That(children[0]).IsTypeOf<ListBoxItemAutomationPeer>();
        await Assert.That(((ItemAutomationPeer)children[1]).Item).IsEqualTo("two");
        await Assert.That(again[0]).IsSameReferenceAs(children[0]);
        await Assert.That(((ItemAutomationPeer)children[0]).ItemsControlAutomationPeer).IsSameReferenceAs(peer);
        await Assert.That(children[0].GetParent()).IsSameReferenceAs(peer);
    }

    /// <summary>An item peer reports identity, name and set position from the item.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ListBoxItemPeerReportsItemIdentity()
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(CreateListBox("one", "two"))!;
        var second = peer.GetChildren()[1];

        await Assert.That(second.GetAutomationControlType()).IsEqualTo(AutomationControlType.ListItem);
        await Assert.That(second.GetClassName()).IsEqualTo("ListBoxItem");
        await Assert.That(second.GetName()).IsEqualTo("two");
        await Assert.That(second.GetPositionInSet()).IsEqualTo(ItemCount);
        await Assert.That(second.GetSizeOfSet()).IsEqualTo(ItemCount);
        await Assert.That(second.GetPattern(PatternInterface.ScrollItem)).IsNotNull();
    }

    /// <summary>The selection item pattern of an item peer selects the data item.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ItemPeerSelectsTheDataItem()
    {
        var listBox = CreateListBox("one", "two");
        var peer = (SelectorAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(listBox)!;
        var item = (ISelectionItemProvider)peer.GetChildren()[1].GetPattern(PatternInterface.SelectionItem)!;

        item.Select();

        await Assert.That(listBox.SelectedItem).IsEqualTo("two");
        await Assert.That(item.IsSelected).IsTrue();
        await Assert.That(peer.GetSelection().Length).IsEqualTo(1);
    }

    /// <summary>An item peer whose item left the collection is no longer available.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ItemPeerOfARemovedItemIsNotAvailable()
    {
        var listBox = CreateListBox("one", "two");
        var item = UIElementAutomationPeer.CreatePeerForElement(listBox)!.GetChildren()[0];

        listBox.Items.RemoveAt(0);

        await Assert.That(() => item.IsEnabled()).Throws<ElementNotAvailableException>();
        await Assert.That(item.GetPattern(PatternInterface.VirtualizedItem)).IsNotNull();
    }

    /// <summary>A tab control peer exposes tab item peers whose names omit the access key marker.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TabControlPeerExposesTabItemPeers()
    {
        var tabs = new TabControl();
        _ = tabs.Items.Add(new TabItem { Header = "_First" });
        _ = tabs.Items.Add(new TabItem { Header = "Second" });
        var peer = UIElementAutomationPeer.CreatePeerForElement(tabs)!;

        var first = peer.GetChildren()[0];

        await Assert.That(first).IsTypeOf<TabItemAutomationPeer>();
        await Assert.That(first.GetAutomationControlType()).IsEqualTo(AutomationControlType.TabItem);
        await Assert.That(first.GetName()).IsEqualTo("First");
        await Assert.That(() => ((ISelectionItemProvider)first).RemoveFromSelection()).Throws<InvalidOperationException>();
    }

    /// <summary>A combo box peer exposes list box item peers.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ComboBoxPeerExposesListBoxItemPeers()
    {
        var combo = new ComboBox();
        _ = combo.Items.Add("a");
        var peer = UIElementAutomationPeer.CreatePeerForElement(combo)!;

        await Assert.That(peer.GetChildren()[0]).IsTypeOf<ListBoxItemAutomationPeer>();
    }

    /// <summary>Creates a list box with string items.</summary>
    /// <param name="items">The items.</param>
    /// <returns>The list box.</returns>
    private static ListBox CreateListBox(params string[] items)
    {
        var listBox = new ListBox();
        for (var index = 0; index < items.Length; index++)
        {
            _ = listBox.Items.Add(items[index]);
        }

        ItemsLayout.Run(listBox);
        return listBox;
    }
}
