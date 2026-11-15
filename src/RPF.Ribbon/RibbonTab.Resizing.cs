// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonTab.cs.
using System.Collections.Specialized;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>The logic that decides which group of the tab is resized next. The rest of the tab is not ported yet.</content>
public partial class RibbonTab
{
    /// <summary>The indices of the groups that were reduced without a reduction order, in the order they were reduced.</summary>
    private readonly List<int> _automaticResizeOrder = [];

    /// <summary>Whether each group of the reduction order that was visited could be reduced.</summary>
    private readonly List<bool> _groupReductionResizeStatus = [];

    /// <summary>The position in the group size reduction order of the group that was reduced last, or -1.</summary>
    private int _groupReduceOrderLocation = -1;

    /// <summary>The index of the group that is reduced next when no reduction order is given, or null before the first reduction.</summary>
    private int? _groupAutoResizeIndex;

    /// <summary>Increases the size of the group that was reduced last.</summary>
    /// <returns>Whether a group was increased.</returns>
    internal bool IncreaseNextGroupSize() => IncreaseNextGroupSize(true, out _);

    /// <summary>Finds the group that is increased next.</summary>
    /// <returns>The group, or null when none can grow.</returns>
    internal RibbonGroup GetNextIncreaseSizeGroup()
    {
        _ = IncreaseNextGroupSize(false, out var nextGroup);
        return nextGroup;
    }

    /// <summary>
    /// Reduces the next group of the group size reduction order. When there is no order, or the groups the order names cannot be
    /// reduced any more, the groups are reduced from right to left, one step at a time and in a cycle.
    /// </summary>
    /// <returns>Whether a group was reduced.</returns>
    internal bool DecreaseNextGroupSize()
    {
        var resizeSuccessful = false;
        if (GroupSizeReductionOrder is not null)
        {
            while (_groupReduceOrderLocation < GroupSizeReductionOrder.Count - 1 && !resizeSuccessful)
            {
                _groupReduceOrderLocation++;
                var targetGroup = FindRibbonGroupWithName(GroupSizeReductionOrder[_groupReduceOrderLocation]);
                resizeSuccessful = targetGroup?.DecreaseGroupSize() == true;
                _groupReductionResizeStatus.Add(resizeSuccessful);
            }
        }

        return resizeSuccessful || DefaultCyclicalReduceGroup();
    }

    /// <summary>Keeps the resize bookkeeping consistent with the groups when they are removed or the list is reset.</summary>
    /// <param name="e">The change.</param>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            _groupAutoResizeIndex = null;
            _groupReduceOrderLocation = -1;
            _automaticResizeOrder.Clear();
            _groupReductionResizeStatus.Clear();
            return;
        }

        if (e.Action != NotifyCollectionChangedAction.Remove || GroupSizeReductionOrder is null)
        {
            return;
        }

        for (var i = 0; i < (e.OldItems?.Count ?? 0); i++)
        {
            RemoveFromResizeBookkeeping(i + e.OldStartingIndex);
        }
    }

    /// <summary>Takes a removed group out of the indices of the groups that were reduced.</summary>
    /// <param name="deletedItemIndex">The index of the removed group.</param>
    private void RemoveFromResizeBookkeeping(int deletedItemIndex)
    {
        for (var index = 0; index < _automaticResizeOrder.Count; index++)
        {
            if (deletedItemIndex == _automaticResizeOrder[index])
            {
                _automaticResizeOrder.RemoveAt(index);
                index--;
            }
            else if (deletedItemIndex < _automaticResizeOrder[index])
            {
                _automaticResizeOrder[index]--;
            }
        }

        if (_groupAutoResizeIndex is not { } autoIndex || autoIndex <= deletedItemIndex)
        {
            return;
        }

        // Falling below the first group starts again at the last one, which makes the reduction cyclical.
        _groupAutoResizeIndex = autoIndex < 1 ? Items.Count - 1 : autoIndex - 1;
    }

    /// <summary>
    /// Increases the group that was reduced last: first the groups that were reduced without an order, then those of the reduction
    /// order, in the reverse of the order they were reduced in.
    /// </summary>
    /// <param name="update">Whether the group is increased; when false the group is only looked for.</param>
    /// <param name="nextRibbonGroup">The group that is, or would be, increased.</param>
    /// <returns>Whether a group could be increased.</returns>
    private bool IncreaseNextGroupSize(bool update, out RibbonGroup nextRibbonGroup)
    {
        nextRibbonGroup = null;
        var resizeSuccessful = IncreaseAutomaticallyReducedGroup(update, ref nextRibbonGroup);
        if (!resizeSuccessful && GroupSizeReductionOrder is not null && _groupReduceOrderLocation >= 0)
        {
            resizeSuccessful = IncreaseGroupOfReductionOrder(update, ref nextRibbonGroup);
        }

        if (!resizeSuccessful)
        {
            nextRibbonGroup = null;
        }

        return resizeSuccessful;
    }

    /// <summary>Increases the group that was reduced last without a reduction order.</summary>
    /// <param name="update">Whether the group is increased.</param>
    /// <param name="nextRibbonGroup">The group that is, or would be, increased.</param>
    /// <returns>Whether a group could be increased.</returns>
    private bool IncreaseAutomaticallyReducedGroup(bool update, ref RibbonGroup nextRibbonGroup)
    {
        var resizeSuccessful = false;
        for (var automaticResizeOrderCount = _automaticResizeOrder.Count; automaticResizeOrderCount > 0 && !resizeSuccessful; automaticResizeOrderCount--)
        {
            var nextGroupIndex = _automaticResizeOrder[automaticResizeOrderCount - 1];
            nextRibbonGroup = ItemContainerGenerator.ContainerFromIndex(nextGroupIndex) as RibbonGroup;
            if (nextRibbonGroup is not null)
            {
                resizeSuccessful = nextRibbonGroup.IncreaseGroupSize(update);
            }

            if (update)
            {
                _automaticResizeOrder.RemoveAt(automaticResizeOrderCount - 1);
                _groupAutoResizeIndex = nextGroupIndex;
            }
        }

        return resizeSuccessful;
    }

    /// <summary>Increases the group of the group size reduction order that was reduced last.</summary>
    /// <param name="update">Whether the group is increased.</param>
    /// <param name="nextRibbonGroup">The group that is, or would be, increased.</param>
    /// <returns>Whether a group could be increased.</returns>
    private bool IncreaseGroupOfReductionOrder(bool update, ref RibbonGroup nextRibbonGroup)
    {
        var resizeSuccessful = false;
        var groupReduceOrderLocation = _groupReduceOrderLocation;
        var resizeStatusCount = _groupReductionResizeStatus.Count;
        while (groupReduceOrderLocation >= 0 && !resizeSuccessful)
        {
            var wasResizeSuccessful = _groupReductionResizeStatus[resizeStatusCount - 1];
            if (update)
            {
                _groupReductionResizeStatus.RemoveAt(resizeStatusCount - 1);
            }

            resizeStatusCount--;
            if (!wasResizeSuccessful)
            {
                groupReduceOrderLocation--;
                continue;
            }

            nextRibbonGroup = FindRibbonGroupWithName(GroupSizeReductionOrder[groupReduceOrderLocation]);
            groupReduceOrderLocation--;
            resizeSuccessful = nextRibbonGroup?.IncreaseGroupSize(update) == true;
        }

        if (update)
        {
            _groupReduceOrderLocation = groupReduceOrderLocation;
        }

        return resizeSuccessful;
    }

    /// <summary>Finds the next group from right to left that can be reduced, continuing at the last group after the first one.</summary>
    /// <returns>Whether a group was located and reduced.</returns>
    private bool DefaultCyclicalReduceGroup()
    {
        if (Items.IsEmpty)
        {
            // Without groups there is nothing to reduce; WPF would keep looking for one.
            return false;
        }

        _groupAutoResizeIndex ??= Items.Count - 1;
        while (true)
        {
            var numAttempts = ReduceGroupsFromIndex(out var resizeSuccessful);
            if (resizeSuccessful)
            {
                return true;
            }

            // A pass that tried every group without success means no group can be reduced any more.
            if (numAttempts == Items.Count)
            {
                return false;
            }
        }
    }

    /// <summary>Tries the groups from the current index towards the first one until one is reduced.</summary>
    /// <param name="resizeSuccessful">Whether a group was reduced.</param>
    /// <returns>The number of groups that were tried.</returns>
    private int ReduceGroupsFromIndex(out bool resizeSuccessful)
    {
        resizeSuccessful = false;
        var numAttempts = 0;
        do
        {
            numAttempts++;
            var index = _groupAutoResizeIndex ?? (Items.Count - 1);
            _groupAutoResizeIndex = index - 1;
            if (ItemContainerGenerator.ContainerFromIndex(index) is RibbonGroup group)
            {
                resizeSuccessful = group.DecreaseGroupSize();
            }

            if (resizeSuccessful)
            {
                _automaticResizeOrder.Add(index);
            }

            // Falling below the first group starts again at the last one, which makes the reduction cyclical.
            if (_groupAutoResizeIndex.Value < 0)
            {
                _groupAutoResizeIndex = Items.Count - 1;
                break;
            }
        }
        while (!resizeSuccessful);

        return numAttempts;
    }

    /// <summary>Finds the group with a name.</summary>
    /// <param name="groupName">The name; surrounding white space is ignored.</param>
    /// <returns>The group, or null when there is none.</returns>
    private RibbonGroup FindRibbonGroupWithName(string groupName)
    {
        groupName = groupName?.Trim();
        if (string.IsNullOrEmpty(groupName))
        {
            return null;
        }

        for (var i = 0; i < Items.Count; i++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(i) is RibbonGroup group && group.Name == groupName)
            {
                return group;
            }
        }

        return null;
    }
}
