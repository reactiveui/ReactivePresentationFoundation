// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="StatusBar"/> to automation clients.</summary>
public class StatusBarAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="StatusBarAutomationPeer"/> class.</summary>
    /// <param name="owner">The status bar.</param>
    public StatusBarAutomationPeer(StatusBar owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.StatusBar;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(StatusBar);

    /// <summary>Gets the peers of the status bar items: those of strings, text blocks and separators, and the peers inside the other items.</summary>
    /// <returns>The children.</returns>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var owner = (StatusBar)Owner;
        var items = owner.Items;
        List<AutomationPeer> list = [with(capacity: items.Count)];
        for (var index = 0; index < items.Count; index++)
        {
            AddItemPeers(owner, items[index], list);
        }

        return list;
    }

    /// <summary>Adds the peers that stand for one item of the status bar.</summary>
    /// <param name="owner">The status bar.</param>
    /// <param name="item">The item.</param>
    /// <param name="list">The list receiving the peers.</param>
    private static void AddItemPeers(StatusBar owner, object item, List<AutomationPeer> list)
    {
        if (item is Separator separator)
        {
            AddPeer(separator, list);
            return;
        }

        if (owner.ItemContainerGenerator.ContainerFromItem(item) is not StatusBarItem container || CreatePeerForElement(container) is not { } containerPeer)
        {
            return;
        }

        if (item is string or TextBlock or StatusBarItem { Content: string })
        {
            list.Add(containerPeer);
            return;
        }

        list.AddRange(containerPeer.GetChildren());
    }

    /// <summary>Adds the peer of an element when it has one.</summary>
    /// <param name="element">The element.</param>
    /// <param name="list">The list receiving the peer.</param>
    private static void AddPeer(UIElement element, List<AutomationPeer> list)
    {
        if (CreatePeerForElement(element) is { } peer)
        {
            list.Add(peer);
        }
    }
}
