// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows.Automation.Provider;
using System.Windows.Data;

namespace System.Windows.Automation.Peers;

/// <summary>
/// Exposes a data item of an <see cref="ItemsControl"/> to automation clients. The peer is created per item and forwards its
/// properties to the peer of the item's container (the wrapper peer) found through
/// <see cref="ItemsControl.ItemContainerGenerator"/>. Because RPF does not virtualize items, every item has a container, so the
/// peer is only unavailable once the item has left the collection.
/// </summary>
public abstract class ItemAutomationPeer : AutomationPeer, IVirtualizedItemProvider
{
    /// <summary>The item, held weakly when it is a reference type so the peer does not keep it alive.</summary>
    private object? _item;

    /// <summary>Initializes a new instance of the <see cref="ItemAutomationPeer"/> class.</summary>
    /// <param name="item">The data item.</param>
    /// <param name="itemsControlAutomationPeer">The peer of the control that owns the item.</param>
    protected ItemAutomationPeer(object item, ItemsControlAutomationPeer itemsControlAutomationPeer)
    {
        ArgumentNullException.ThrowIfNull(item);
        ItemsControlAutomationPeer = itemsControlAutomationPeer ?? throw new ArgumentNullException(nameof(itemsControlAutomationPeer));
        Store(item);
    }

    /// <summary>Gets the data item this peer represents, or null if it was garbage collected.</summary>
    public object? Item => _item is WeakReference<object> weak ? GetTarget(weak) : _item;

    /// <summary>Gets the peer of the items control that owns the item.</summary>
    public ItemsControlAutomationPeer ItemsControlAutomationPeer { get; internal set; }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.VirtualizedItem)
        {
            return GetWrapperPeer() is null ? this : null;
        }

        return patternInterface == PatternInterface.SynchronizedInput && GetWrapperPeer() is UIElementAutomationPeer peer ? peer.GetPattern(patternInterface) : null;
    }

    /// <inheritdoc/>
    void IVirtualizedItemProvider.Realize() => RealizeCore();

    /// <summary>Gets the one-based position of an item within its group, or in the whole collection when it is not grouped.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="item">The item.</param>
    /// <returns>The position, or zero when the item is not in the collection.</returns>
    internal static int GetPositionInSetFromItemsControl(ItemsControl itemsControl, object item)
    {
        var items = itemsControl.Items;
        var position = items.IndexOf(item);
        if (position < 0)
        {
            return 0;
        }

        if (itemsControl.IsGrouping && items.Groups is { } groups)
        {
            position = FindPositionInGroup(groups, position, out _);
        }

        return position + 1;
    }

    /// <summary>Gets the size of the group that contains an item, or of the whole collection when it is not grouped.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="item">The item.</param>
    /// <returns>The size, or zero when the item is not in the collection.</returns>
    internal static int GetSizeOfSetFromItemsControl(ItemsControl itemsControl, object item)
    {
        var items = itemsControl.Items;
        if (!itemsControl.IsGrouping || items.Groups is not { } groups)
        {
            return items.Count;
        }

        var position = items.IndexOf(item);
        var size = 0;
        if (position >= 0)
        {
            _ = FindPositionInGroup(groups, position, out size);
        }

        return size;
    }

    /// <inheritdoc/>
    internal override AutomationPeer? ResolveParent() => ItemsControlAutomationPeer;

    /// <summary>Gets the container of the item.</summary>
    /// <returns>The container, or null when the item is not (or no longer) in the items control.</returns>
    internal UIElement? GetWrapper()
    {
        if (Item is not { } item || ItemsControlAutomationPeer.Owner is not ItemsControl owner)
        {
            return null;
        }

        return owner.ItemContainerGenerator.ContainerFromItem(item) as UIElement ?? (item is UIElement own && owner.Items.Contains(own) ? own : null);
    }

    /// <summary>Gets the peer of the container of the item.</summary>
    /// <returns>The container peer, or null when the item has no container.</returns>
    internal virtual AutomationPeer? GetWrapperPeer()
    {
        var wrapper = GetWrapper();
        if (wrapper is null)
        {
            return null;
        }

        return UIElementAutomationPeer.CreatePeerForElement(wrapper) ?? (wrapper is FrameworkElement element ? new FrameworkElementAutomationPeer(element) : null);
    }

    /// <summary>Gets a value that indicates whether the item is still in the items control.</summary>
    /// <returns>True when the owner still lists the item.</returns>
    internal virtual bool IsItemInAutomationTree() => Item is { } item && ItemsControlAutomationPeer.Owner is ItemsControl owner && owner.Items.Contains(item);

    /// <summary>Throws <see cref="ElementNotAvailableException"/> unless the item is still in the items control.</summary>
    internal void ThrowElementNotAvailableException()
    {
        if (IsItemInAutomationTree())
        {
            return;
        }

        throw new ElementNotAvailableException();
    }

    /// <summary>Points the peer at another item, reusing it after the item collection changed.</summary>
    /// <param name="item">The new item.</param>
    internal void ReuseForItem(object item) => Store(item);

    /// <summary>Realizes the item. Without virtualization this only brings the container into view.</summary>
    internal virtual void RealizeCore() => (GetWrapper() as FrameworkElement)?.BringIntoView();

    /// <inheritdoc/>
    protected override string GetItemTypeCore() => Read(static peer => peer.GetItemType(), string.Empty);

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore() => GetWrapperPeer() is { } peer ? [.. peer.GetChildren()] : [];

    /// <inheritdoc/>
    protected override Rect GetBoundingRectangleCore() => Read(static peer => peer.GetBoundingRectangle(), Rect.Empty);

    /// <inheritdoc/>
    protected override bool IsOffscreenCore() => Read(static peer => peer.IsOffscreen(), true);

    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore() => Read(static peer => peer.GetOrientation(), AutomationOrientation.None);

    /// <inheritdoc/>
    protected override AutomationHeadingLevel GetHeadingLevelCore() => Read(static peer => peer.GetHeadingLevel(), AutomationHeadingLevel.None);

    /// <inheritdoc/>
    protected override int GetPositionInSetCore() => Item is { } item && ItemsControlAutomationPeer.Owner is ItemsControl owner ? GetPositionInSetFromItemsControl(owner, item) : 0;

    /// <inheritdoc/>
    protected override int GetSizeOfSetCore() => Item is { } item && ItemsControlAutomationPeer.Owner is ItemsControl owner ? GetSizeOfSetFromItemsControl(owner, item) : 0;

    /// <inheritdoc/>
    protected override string GetItemStatusCore() => Read(static peer => peer.GetItemStatus(), string.Empty);

    /// <inheritdoc/>
    protected override bool IsRequiredForFormCore() => Read(static peer => peer.IsRequiredForForm(), false);

    /// <inheritdoc/>
    protected override bool IsKeyboardFocusableCore() => Read(static peer => peer.IsKeyboardFocusable(), false);

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => Read(static peer => peer.HasKeyboardFocus(), false);

    /// <inheritdoc/>
    protected override bool IsEnabledCore() => Read(static peer => peer.IsEnabled(), false);

    /// <inheritdoc/>
    protected override bool IsDialogCore() => Read(static peer => peer.IsDialog(), false);

    /// <inheritdoc/>
    protected override bool IsPasswordCore() => Read(static peer => peer.IsPassword(), false);

    /// <inheritdoc/>
    protected override string GetAutomationIdCore() => Read(static peer => peer.GetAutomationId(), string.Empty);

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        var name = Read(static peer => peer.GetName(), string.Empty);
        return name.Length > 0 ? name : AutomationText.FromContent(Item);
    }

    /// <inheritdoc/>
    protected override bool IsContentElementCore() => Read(static peer => peer.IsContentElement(), true);

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => Read(static peer => peer.IsControlElement(), true);

    /// <inheritdoc/>
    protected override AutomationPeer? GetLabeledByCore() => Read(static peer => peer.GetLabeledBy(), null);

    /// <inheritdoc/>
    protected override AutomationLiveSetting GetLiveSettingCore() => Read(static peer => peer.GetLiveSetting(), AutomationLiveSetting.Off);

    /// <inheritdoc/>
    protected override string GetHelpTextCore() => Read(static peer => peer.GetHelpText(), string.Empty);

    /// <inheritdoc/>
    protected override string GetAcceleratorKeyCore() => Read(static peer => peer.GetAcceleratorKey(), string.Empty);

    /// <inheritdoc/>
    protected override string GetAccessKeyCore() => Read(static peer => peer.GetAccessKey(), string.Empty);

    /// <inheritdoc/>
    protected override Point GetClickablePointCore() => Read(static peer => peer.GetClickablePoint(), default);

    /// <inheritdoc/>
    protected override void SetFocusCore()
    {
        if (GetWrapperPeer() is { } peer)
        {
            peer.SetFocus();
            return;
        }

        ThrowElementNotAvailableException();
    }

    /// <summary>Finds the position of an item inside the group that contains it.</summary>
    /// <param name="groups">The groups at the current level.</param>
    /// <param name="position">The zero-based position within the flattened items.</param>
    /// <param name="sizeOfGroup">The number of items in the bottom-level group that holds the item.</param>
    /// <returns>The zero-based position within that group.</returns>
    private static int FindPositionInGroup(ReadOnlyObservableCollection<object> groups, int position, out int sizeOfGroup)
    {
        sizeOfGroup = 0;
        ReadOnlyObservableCollection<object>? level = groups;
        while (level is not null)
        {
            var next = default(ReadOnlyObservableCollection<object>);
            foreach (var entry in level)
            {
                if (entry is not CollectionViewGroup group)
                {
                    continue;
                }

                if (position >= group.ItemCount)
                {
                    position -= group.ItemCount;
                    continue;
                }

                sizeOfGroup = group.IsBottomLevel ? group.ItemCount : sizeOfGroup;
                next = group.IsBottomLevel ? null : group.Items;
                break;
            }

            level = next;
        }

        return position;
    }

    /// <summary>Reads the target of a weak reference.</summary>
    /// <param name="weak">The reference.</param>
    /// <returns>The target, or null when it was collected.</returns>
    private static object? GetTarget(WeakReference<object> weak) => weak.TryGetTarget(out var target) ? target : null;

    /// <summary>Stores the item, weakly when it is a reference type.</summary>
    /// <param name="item">The item.</param>
    private void Store(object item) => _item = item.GetType().IsValueType ? item : new WeakReference<object>(item);

    /// <summary>Reads a value from the container peer, or throws when the item is no longer available.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="read">The read operation.</param>
    /// <param name="fallback">The value returned when the item is still in the tree but has no container peer.</param>
    /// <returns>The value.</returns>
    private T Read<T>(Func<AutomationPeer, T> read, T fallback)
    {
        if (GetWrapperPeer() is { } peer)
        {
            return read(peer);
        }

        ThrowElementNotAvailableException();
        return fallback;
    }
}
