// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ItemContainerGenerator.cs.
using System.Runtime.ExceptionServices;

namespace System.Windows.Controls;

/// <content>
/// Realizes containers one item at a time for a host that generates its containers itself, as a virtualizing panel does through
/// the item container generator. The realized entries stay sorted by item index, so that a generator position counts the realized
/// items before an item.
/// </content>
internal sealed partial class ItemContainerCoordinator
{
    /// <summary>The containers released for reuse by another item, in the order they were released.</summary>
    private Queue<UIElement>? _recycled;

    /// <summary>Gets a value indicating whether the host realizes the containers itself through the generator.</summary>
    internal bool GeneratesOnDemand =>
        _host is VirtualizingPanel { GeneratesContainersOnDemand: true } &&
        _host.GeneratedItemsOwner is { } owner &&
        ReferenceEquals(owner.Containers, this) &&
        (!owner.IsGrouping || (_host is VirtualizingStackPanel && VirtualizingPanel.GetIsVirtualizingWhenGrouping(owner)));

    /// <summary>Gets the measured and estimated lengths of the containers of all the items, which the panels that realize them share.</summary>
    internal ItemContainerLengths Lengths { get; } = new();

    /// <summary>Gets the number of items in the latest source snapshot.</summary>
    internal int SourceCount => _sourceItems.Length;

    /// <summary>Gets the number of realized containers.</summary>
    internal int RealizedCount => _entries.Count;

    /// <summary>Finds the coordinator that realizes containers on demand for a panel.</summary>
    /// <param name="panel">The items host.</param>
    /// <returns>The coordinator, or null when the panel's containers are realized eagerly or it hosts no items.</returns>
    internal static ItemContainerCoordinator? OnDemandFor(Panel panel)
    {
        if (panel.GeneratedItemsOwner is not { Containers: { GeneratesOnDemand: true } containers } owner)
        {
            return null;
        }

        // While grouping, the panels of the groups that hold leaf items realize them; the panel of the groups itself lays out its children.
        if (owner.IsGrouping)
        {
            return panel is VirtualizingStackPanel { IsGroupLeafHost: true } ? containers : null;
        }

        return ReferenceEquals(containers._host, panel) ? containers : null;
    }

    /// <summary>Gets the item of the latest source snapshot at an index.</summary>
    /// <param name="index">The item index.</param>
    /// <returns>The item.</returns>
    internal object? SourceItemAt(int index) => _sourceItems[index];

    /// <summary>Gets the item index of the realized container at a generator position.</summary>
    /// <param name="position">The number of realized items before it.</param>
    /// <returns>The item index.</returns>
    internal int RealizedIndexAt(int position)
    {
        EnsureOrdered();
        return _entries[position].SourceIndex;
    }

    /// <summary>Gets the realized container at a generator position.</summary>
    /// <param name="position">The number of realized items before it.</param>
    /// <returns>The container.</returns>
    internal UIElement RealizedContainerAt(int position)
    {
        EnsureOrdered();
        return _entries[position].Container;
    }

    /// <summary>Counts the realized items before an item index.</summary>
    /// <param name="index">The item index.</param>
    /// <returns>The number of realized items with a smaller index.</returns>
    internal int RealizedBefore(int index) => CountRealizedBefore(index);

    /// <summary>Finds the item index of the last realized item before an index.</summary>
    /// <param name="index">The item index.</param>
    /// <returns>The index of that item, or -1 when no item before it is realized.</returns>
    internal int LastRealizedBefore(int index)
    {
        var last = -1;
        foreach (var entry in _entries)
        {
            if (entry.SourceIndex < index && entry.SourceIndex > last)
            {
                last = entry.SourceIndex;
            }
        }

        return last;
    }

    /// <summary>Checks whether a container waits in the recycling queue.</summary>
    /// <param name="container">The container.</param>
    /// <returns>Whether it is a recycled container that represents no item.</returns>
    internal bool IsRecycled(UIElement container) => _recycled?.Contains(container) == true;

    /// <summary>Returns the container of an item, linking a new or recycled container when the item is not realized.</summary>
    /// <param name="index">The item index.</param>
    /// <param name="isNewlyRealized">Whether the container was created for this call rather than realized before or recycled.</param>
    /// <returns>The container.</returns>
    internal UIElement Realize(int index, out bool isNewlyRealized)
    {
        EnsureOrdered();
        var position = FindRealized(index);
        if (position >= 0)
        {
            isNewlyRealized = false;
            return _entries[position].Container;
        }

        var item = _sourceItems[index];
        var container = CreateOnDemandContainer(item, out isNewlyRealized);
        ValidateContainer(container, false);

        // The factory may have changed the items; the entry is inserted where its index belongs now.
        var entry = new Entry(item, container, index);
        _entries.Insert(~FindRealized(index), entry);
        _version++;
        container.SetValue(ItemContainerGenerator.ItemForItemContainerProperty, item);
        PrepareItemContext(entry);
        return container;
    }

    /// <summary>Prepares a realized container for its item, after the panel has put it into its children.</summary>
    /// <param name="container">The container.</param>
    /// <returns>Whether the container is realized here.</returns>
    internal bool PrepareRealized(DependencyObject container)
    {
        foreach (var entry in _entries)
        {
            if (ReferenceEquals(entry.Container, container))
            {
                PrepareEntry(entry, false);
                return true;
            }
        }

        return false;
    }

    /// <summary>Releases a range of realized containers, removing or recycling them.</summary>
    /// <param name="position">The generator position of the first container.</param>
    /// <param name="count">The number of containers.</param>
    /// <param name="recycle">Whether the containers are kept for reuse.</param>
    internal void ReleaseRealized(int position, int count, bool recycle)
    {
        EnsureOrdered();
        if (count <= 0)
        {
            throw new ArgumentException("Remove requires a positive count.", nameof(count));
        }

        if (position < 0 || position + count > _entries.Count)
        {
            throw new InvalidOperationException("Cannot remove unrealized items.");
        }

        ExceptionDispatchInfo? failure = null;
        for (var released = 0; released < count; released++)
        {
            var entry = _entries[position];
            _entries.RemoveAt(position);
            _version++;
            TryClearEntry(entry, ref failure);
            if (recycle && !ReferenceEquals(entry.Item, entry.Container))
            {
                (_recycled ??= new()).Enqueue(entry.Container);
            }
        }

        failure?.Throw();
    }

    /// <summary>Releases every realized container, keeping their visuals for the panel to remove.</summary>
    internal void ReleaseAllRealized()
    {
        _recycled = null;
        if (_entries.Count == 0)
        {
            return;
        }

        ReleaseRealized(0, _entries.Count, false);
    }

    /// <summary>Takes the containers that wait in the recycling queue out of a panel, keeping them for reuse.</summary>
    /// <param name="panel">The panel that holds recycled containers.</param>
    internal void DisconnectRecycled(Panel panel)
    {
        if (_recycled is null)
        {
            return;
        }

        foreach (var container in _recycled)
        {
            if (ReferenceEquals(container.ParentVisual, panel))
            {
                panel.Children.RemoveInternal(container);
            }
        }
    }

    /// <summary>Takes a new source snapshot without realizing containers, for a host that realizes them itself.</summary>
    /// <param name="items">The source snapshot.</param>
    /// <param name="refresh">Whether the realized containers are prepared again.</param>
    private void UpdateOnDemand(object?[] items, bool refresh)
    {
        _ = _host.Children;
        if (!MatchesSnapshot(items))
        {
            MatchSnapshotOccurrences(items);
            _recycled = null;
        }

        _sourceItems = items;
        _version++;
        ExceptionDispatchInfo? failure = null;
        if (SnapshotMissingEntries() is { } missing)
        {
            Action<int?>? noPublication = null;
            RetireMissingEntries(missing, null, ref noPublication, ref failure);
        }

        EnsureOrdered();
        if (refresh)
        {
            PrepareRealizedAgain(ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Checks whether a visual is the panel of a group that realizes the containers of its leaf items for this coordinator.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>Whether the visual is such a panel.</returns>
    private bool IsGroupLeafHostPanel(Visual? visual) =>
        visual is VirtualizingStackPanel { IsGroupLeafHost: true } panel && ReferenceEquals(panel.GeneratedItemsOwner?.Containers, this);

    /// <summary>Checks whether every realized entry still matches its item in a snapshot.</summary>
    /// <param name="items">The snapshot.</param>
    /// <returns>Whether no entry needs to be matched again.</returns>
    private bool MatchesSnapshot(object?[] items)
    {
        foreach (var entry in _entries)
        {
            var index = entry.SourceIndex;
            if (index < 0 || index >= items.Length || !ReferenceEquals(items[index], entry.Item))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Prepares the realized containers again, keeping the first failure.</summary>
    /// <param name="failure">The first preparation failure.</param>
    private void PrepareRealizedAgain(ref ExceptionDispatchInfo? failure)
    {
        foreach (var entry in _entries.ToArray())
        {
            try
            {
                PrepareEntry(entry, true);
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }
    }

    /// <summary>Creates the container of an item, reusing a recycled one when the item is not its own container.</summary>
    /// <param name="item">The item.</param>
    /// <param name="isNewlyRealized">Whether a new container was created.</param>
    /// <returns>The container.</returns>
    private UIElement CreateOnDemandContainer(object? item, out bool isNewlyRealized)
    {
        // The WPF hook signatures accept null items at runtime.
        var own = _isOwn(item!);
        if (!own && _recycled is { Count: > 0 } recycled)
        {
            isNewlyRealized = false;
            return recycled.Dequeue();
        }

        isNewlyRealized = true;
        return (own ? item : _create()) as UIElement ?? throw new InvalidOperationException("An item container must be a UIElement.");
    }

    /// <summary>Finds the realized entry of an item index by binary search.</summary>
    /// <param name="index">The item index.</param>
    /// <returns>The entry position, or the bitwise complement of the position where it would be inserted.</returns>
    private int FindRealized(int index)
    {
        var low = 0;
        var high = _entries.Count - 1;
        while (low <= high)
        {
            var middle = low + ((high - low) >> 1);
            var current = _entries[middle].SourceIndex;
            if (current == index)
            {
                return middle;
            }

            if (current < index)
            {
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return ~low;
    }

    /// <summary>Sorts the realized entries by item index after a move or a reset changed their order.</summary>
    private void EnsureOrdered()
    {
        for (var index = 1; index < _entries.Count; index++)
        {
            if (_entries[index - 1].SourceIndex > _entries[index].SourceIndex)
            {
                _entries.Sort(static (left, right) => left.SourceIndex.CompareTo(right.SourceIndex));
                return;
            }
        }
    }
}
