// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using MS.Internal.Automation;

namespace System.Windows.Automation.Peers;

/// <summary>
/// Exposes an <see cref="ItemsControl"/> to automation clients. The children of the peer are
/// <see cref="ItemAutomationPeer"/> instances, one per item, which are cached per item and found again through
/// <see cref="FindOrCreateItemAutomationPeer"/>.
/// </summary>
/// <remarks>
/// Unlike WPF a peer may return null from <see cref="CreateItemAutomationPeer"/>: controls without a dedicated item peer
/// (such as <see cref="Menu"/> and <see cref="TreeView"/>) then expose the peers of their item containers instead. RPF does
/// not virtualize items, so <see cref="IsVirtualized"/> is false and no scroll pattern is offered.
/// </remarks>
public abstract class ItemsControlAutomationPeer : FrameworkElementAutomationPeer, IItemContainerProvider
{
    /// <summary>The control type property identifier.</summary>
    private const int ControlTypePropertyId = 30_003;

    /// <summary>The name property identifier.</summary>
    private const int NamePropertyId = 30_005;

    /// <summary>The automation identifier property identifier.</summary>
    private const int AutomationIdPropertyId = 30_011;

    /// <summary>The selection item selected property identifier.</summary>
    private const int IsSelectedPropertyId = 30_079;

    /// <summary>The UI Automation base for control type identifiers.</summary>
    private const int ControlTypeBase = 50_000;

    /// <summary>Initializes a new instance of the <see cref="ItemsControlAutomationPeer"/> class.</summary>
    /// <param name="owner">The items control.</param>
    protected ItemsControlAutomationPeer(ItemsControl owner)
        : base(owner)
    {
    }

    /// <summary>Gets the peers created for each item of the control.</summary>
    internal Dictionary<object, ItemAutomationPeer> ItemPeers { get; private set; } = [];

    /// <summary>Gets a value that indicates whether the control virtualizes its items. RPF generates every container, so this is false.</summary>
    protected virtual bool IsVirtualized => false;

    /// <summary>Gets the owning control.</summary>
    private ItemsControl ItemsOwner => (ItemsControl)Owner;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface switch
    {
        PatternInterface.ItemContainer => this,
        PatternInterface.Scroll => ScrollPatternSource.Get(this, FindScrollHost((ItemsControl)Owner)),
        _ => base.GetPattern(patternInterface),
    };

    /// <inheritdoc/>
    IRawElementProviderSimple IItemContainerProvider.FindItemByProperty(IRawElementProviderSimple startAfter, int propertyId, object value)
    {
        var children = GetChildren();
        var index = startAfter is null || PeerFromProvider(startAfter) is not { } start ? 0 : children.IndexOf(start) + 1;
        for (; index < children.Count; index++)
        {
            if (children[index] is ItemAutomationPeer peer && (propertyId == 0 || Equals(ReadProperty(peer, propertyId), value)))
            {
                return ProviderFromPeer(peer)!;
            }
        }

        return null!;
    }

    /// <summary>Gets the cached peer for an item, creating it when none exists.</summary>
    /// <param name="item">The data item.</param>
    /// <returns>The item peer, or null when the control creates no item peers.</returns>
    protected internal virtual ItemAutomationPeer? FindOrCreateItemAutomationPeer(object item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!ItemPeers.TryGetValue(item, out var peer))
        {
            peer = CreateItemAutomationPeer(item);
            if (peer is not null)
            {
                ItemPeers[item] = peer;
            }
        }

        if (peer?.GetWrapperPeer() is { } wrapperPeer)
        {
            wrapperPeer.EventsSource = peer;
        }

        return peer;
    }

    /// <summary>Creates the peer for an item.</summary>
    /// <param name="item">The data item.</param>
    /// <returns>The item peer, or null to expose the peer of the item's container instead.</returns>
    protected abstract ItemAutomationPeer? CreateItemAutomationPeer(object item);

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var items = ItemsOwner.Items;
        var children = new List<AutomationPeer>(items.Count);
        var current = new HashSet<object>();
        for (var index = 0; index < items.Count; index++)
        {
            if (items[index] is { } item && FindItemOrContainerPeer(item) is { } peer)
            {
                _ = current.Add(item);
                children.Add(peer);
            }
        }

        Prune(current);
        return children;
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ItemsControl);

    /// <summary>Finds the scroll viewer that scrolls the items of a control: the nearest one above the panel that holds the items and below the control, as WPF searches.</summary>
    /// <param name="owner">The items control.</param>
    /// <returns>The scroll viewer, or null when the items are not in one.</returns>
    private static ScrollViewer? FindScrollHost(ItemsControl owner)
    {
        for (var visual = owner.ItemsHostPanel as Visual; visual is not null && !ReferenceEquals(visual, owner); visual = visual.ParentVisual)
        {
            if (visual is ScrollViewer viewer)
            {
                return viewer;
            }
        }

        return null;
    }

    /// <summary>Reads the value of a property the item container search can match.</summary>
    /// <param name="peer">The item peer.</param>
    /// <param name="propertyId">The property identifier.</param>
    /// <returns>The value, or null for an unsupported property.</returns>
    private static object? ReadProperty(ItemAutomationPeer peer, int propertyId) => propertyId switch
    {
        NamePropertyId => peer.GetName(),
        AutomationIdPropertyId => peer.GetAutomationId(),
        ControlTypePropertyId => ControlTypeBase + (int)peer.GetAutomationControlType(),
        IsSelectedPropertyId => peer is ISelectionItemProvider selection ? selection.IsSelected : null,
        _ => null,
    };

    /// <summary>Gets the peer of an item, falling back to the peer of the item's container.</summary>
    /// <param name="item">The data item.</param>
    /// <returns>The peer, or null when the item has neither.</returns>
    private AutomationPeer? FindItemOrContainerPeer(object item)
    {
        if (FindOrCreateItemAutomationPeer(item) is { } peer)
        {
            return peer;
        }

        var container = ItemsOwner.ItemContainerGenerator.ContainerFromItem(item) as UIElement ?? item as UIElement;
        return container is null ? null : UIElementAutomationPeer.CreatePeerForElement(container);
    }

    /// <summary>Drops the cached peers of items that left the control.</summary>
    /// <param name="current">The items that are still present.</param>
    private void Prune(HashSet<object> current)
    {
        var fresh = new Dictionary<object, ItemAutomationPeer>(ItemPeers.Count);
        foreach (var entry in ItemPeers)
        {
            if (current.Contains(entry.Key))
            {
                fresh[entry.Key] = entry.Value;
            }
        }

        ItemPeers = fresh;
    }
}
