// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ItemContainerGenerator.cs.
using System.Collections.Specialized;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <content>
/// Implements the generator contract for a panel that realizes its containers itself, such as a virtualizing stack panel: positions
/// count the realized items as in WPF, generation realizes items on demand, and removal or recycling releases them.
/// </content>
public sealed partial class ItemContainerGenerator
{
    /// <summary>Whether the active on-demand pass ended at a realized item.</summary>
    private bool _stoppedAtRealized;

    /// <summary>Gets the coordinator that realizes containers on demand for the owner's host, or null on the eager path.</summary>
    private ItemContainerCoordinator? OnDemandContainers => _owner.Containers is { GeneratesOnDemand: true } containers ? containers : null;

    /// <summary>Records a source collection change, with generator positions over the realized items when the host realizes them itself.</summary>
    /// <param name="change">The change, already applied to the realized entries.</param>
    internal void NotifyItemsChanged(NotifyCollectionChangedEventArgs change)
    {
        if (NotifyItemsChangedOnDemand(change))
        {
            return;
        }

        NotifyItemsChangedEagerly(change);
    }

    /// <summary>Maps an item index to a generator position over the realized items.</summary>
    /// <param name="containers">The on-demand coordinator.</param>
    /// <param name="itemIndex">The item index.</param>
    /// <returns>The position.</returns>
    private static GeneratorPosition PositionFromIndex(ItemContainerCoordinator containers, int itemIndex)
    {
        if (itemIndex < 0)
        {
            return new(-1, 0);
        }

        if (itemIndex >= containers.SourceCount)
        {
            return new(-1, 1);
        }

        var before = containers.RealizedBefore(itemIndex);
        return before < containers.RealizedCount && containers.RealizedIndexAt(before) == itemIndex
            ? new(before, 0)
            : new(before - 1, itemIndex - containers.LastRealizedBefore(itemIndex));
    }

    /// <summary>Maps a generator position over the realized items to an item index.</summary>
    /// <param name="containers">The on-demand coordinator.</param>
    /// <param name="position">The position.</param>
    /// <returns>The item index, or -1 when the position names no realized item.</returns>
    private static int IndexFromPosition(ItemContainerCoordinator containers, GeneratorPosition position)
    {
        if (position.Index == -1)
        {
            return position.Offset >= 0 ? position.Offset - 1 : containers.SourceCount + position.Offset;
        }

        return position.Index >= 0 && position.Index < containers.RealizedCount ? containers.RealizedIndexAt(position.Index) + position.Offset : -1;
    }

    /// <summary>Computes the first item index of a generation pass, as the WPF generator moves to its start position.</summary>
    /// <param name="containers">The on-demand coordinator.</param>
    /// <param name="position">The start position.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="allowStartAtRealizedItem">Whether a realized item at the position is generated first.</param>
    /// <returns>The first item index.</returns>
    private static int StartIndex(ItemContainerCoordinator containers, GeneratorPosition position, GeneratorDirection direction, bool allowStartAtRealizedItem)
    {
        var offset = position.Offset;
        if (offset == 0 && (!allowStartAtRealizedItem || position.Index == -1))
        {
            offset = direction == GeneratorDirection.Forward ? 1 : -1;
        }

        if (position.Index == -1)
        {
            return offset >= 0 ? offset - 1 : containers.SourceCount + offset;
        }

        return position.Index < containers.RealizedCount ? containers.RealizedIndexAt(position.Index) + offset : containers.SourceCount;
    }

    /// <summary>Maps the index of an item other than the moved one from after a move to before it.</summary>
    /// <param name="index">The index after the move.</param>
    /// <param name="oldIndex">The index the moved item had.</param>
    /// <param name="newIndex">The index the moved item has.</param>
    /// <returns>The index before the move.</returns>
    private static int IndexBeforeMove(int index, int oldIndex, int newIndex)
    {
        var withoutMoved = index > newIndex ? index - 1 : index;
        return withoutMoved >= oldIndex ? withoutMoved + 1 : withoutMoved;
    }

    /// <summary>Computes the position a moved item had, from the realized items after the move.</summary>
    /// <param name="containers">The on-demand coordinator.</param>
    /// <param name="oldIndex">The index the moved item had.</param>
    /// <param name="newIndex">The index the moved item has.</param>
    /// <returns>The position before the move.</returns>
    private static GeneratorPosition PositionBeforeMove(ItemContainerCoordinator containers, int oldIndex, int newIndex)
    {
        var before = 0;
        var last = -1;
        var movedIsRealized = false;
        for (var position = 0; position < containers.RealizedCount; position++)
        {
            var index = containers.RealizedIndexAt(position);
            if (index == newIndex)
            {
                movedIsRealized = true;
                continue;
            }

            var previous = IndexBeforeMove(index, oldIndex, newIndex);
            if (previous < oldIndex)
            {
                before++;
                last = Math.Max(last, previous);
            }
        }

        return movedIsRealized ? new(before, 0) : new(before - 1, oldIndex - last);
    }

    /// <summary>Describes a collection change with positions over the realized items.</summary>
    /// <param name="containers">The on-demand coordinator.</param>
    /// <param name="change">The collection change, already applied to the realized entries.</param>
    /// <returns>The generator change.</returns>
    private static ItemsChangedEventArgs CreateOnDemandChange(ItemContainerCoordinator containers, NotifyCollectionChangedEventArgs change) => change.Action switch
    {
        NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Replace =>
            new(change.Action, PositionFromIndex(containers, change.NewStartingIndex), change.NewItems?.Count ?? 0, 0),
        NotifyCollectionChangedAction.Remove => new(change.Action, PositionFromIndex(containers, change.OldStartingIndex), change.OldItems?.Count ?? 0, 0),
        NotifyCollectionChangedAction.Move => CreateOnDemandMove(containers, change),
        _ => new(NotifyCollectionChangedAction.Reset, new(0, 0), 0, 0),
    };

    /// <summary>Describes a move with the positions the item has and had over the realized items.</summary>
    /// <param name="containers">The on-demand coordinator.</param>
    /// <param name="change">The move, already applied to the realized entries.</param>
    /// <returns>The generator change.</returns>
    private static ItemsChangedEventArgs CreateOnDemandMove(ItemContainerCoordinator containers, NotifyCollectionChangedEventArgs change)
    {
        var position = PositionFromIndex(containers, change.NewStartingIndex);
        var oldPosition = PositionBeforeMove(containers, change.OldStartingIndex, change.NewStartingIndex);
        return new(change.Action, position, oldPosition, change.OldItems?.Count ?? 0, position.Offset == 0 ? 1 : 0);
    }

    /// <summary>Starts an on-demand generation pass when the owner's host realizes its containers itself.</summary>
    /// <param name="position">The start position.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="allowStartAtRealizedItem">Whether a realized item at the position is generated first.</param>
    /// <returns>The first item index, or null on the eager path.</returns>
    private int? StartOnDemand(GeneratorPosition position, GeneratorDirection direction, bool allowStartAtRealizedItem)
    {
        _stoppedAtRealized = false;
        return OnDemandContainers is { } containers ? StartIndex(containers, position, direction, allowStartAtRealizedItem) : null;
    }

    /// <summary>Generates the container of an item on the on-demand path.</summary>
    /// <param name="index">The item index.</param>
    /// <param name="stopAtRealized">Whether the pass ends at the first realized item.</param>
    /// <param name="container">The container, or null when the pass ends.</param>
    /// <param name="isNewlyRealized">Whether a new container was created.</param>
    /// <returns>Whether the generator realizes containers on demand.</returns>
    private bool TryGenerateOnDemand(int index, bool stopAtRealized, out UIElement? container, out bool isNewlyRealized)
    {
        container = null;
        isNewlyRealized = false;
        if (OnDemandContainers is not { } containers)
        {
            return false;
        }

        if (_stoppedAtRealized || index < 0 || index >= containers.SourceCount)
        {
            return true;
        }

        if (stopAtRealized && PositionFromIndex(containers, index).Offset == 0)
        {
            _stoppedAtRealized = true;
            return true;
        }

        container = containers.Realize(index, out isNewlyRealized);
        return true;
    }

    /// <summary>Prepares a container realized on demand.</summary>
    /// <param name="container">The container.</param>
    /// <returns>Whether the container was prepared on the on-demand path.</returns>
    private bool PrepareOnDemand(DependencyObject container) => OnDemandContainers is { } containers && containers.PrepareRealized(container);

    /// <summary>Releases realized containers on the on-demand path.</summary>
    /// <param name="position">The position of the first container.</param>
    /// <param name="count">The number of containers.</param>
    /// <param name="recycle">Whether the containers are recycled.</param>
    /// <returns>Whether the generator realizes containers on demand.</returns>
    private bool ReleaseOnDemand(GeneratorPosition position, int count, bool recycle)
    {
        if (OnDemandContainers is not { } containers)
        {
            return false;
        }

        if (position.Offset != 0)
        {
            throw new ArgumentException("Remove requires the offset of the position to be zero.", nameof(position));
        }

        containers.ReleaseRealized(position.Index, count, recycle);
        return true;
    }

    /// <summary>Releases every realized container on the on-demand path.</summary>
    /// <returns>Whether the generator realizes containers on demand.</returns>
    private bool ReleaseAllOnDemand()
    {
        if (OnDemandContainers is not { } containers)
        {
            return false;
        }

        containers.ReleaseAllRealized();
        return true;
    }

    /// <summary>Reports a collection change with WPF generator positions when the host realizes its containers itself.</summary>
    /// <param name="change">The collection change, already applied to the realized entries.</param>
    /// <returns>Whether the change was reported here.</returns>
    private bool NotifyItemsChangedOnDemand(NotifyCollectionChangedEventArgs change)
    {
        if (OnDemandContainers is not { } containers)
        {
            return false;
        }

        if (IsSingleReplacement(change))
        {
            return true;
        }

        ItemsChanged?.Invoke(this, CreateOnDemandChange(containers, change));
        return true;
    }
}
