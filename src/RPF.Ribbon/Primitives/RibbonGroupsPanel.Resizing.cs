// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/RibbonGroupsPanel.cs.
using MS.Internal;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <content>Resizes the groups: it grows them while space is left over and shrinks them while the space is not enough.</content>
public partial class RibbonGroupsPanel
{
    /// <summary>Grows the groups while there is space left over, then shrinks them while the space is not enough.</summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <param name="desiredSize">The size the groups need.</param>
    /// <param name="ribbonTab">The tab that decides which group is resized.</param>
    /// <param name="remainingSpace">The space that is left over, updated.</param>
    /// <returns>The size the groups need after resizing.</returns>
    private Size ResizeGroups(Size availableSize, Size desiredSize, RibbonTab ribbonTab, ref double remainingSpace)
    {
        double? lastPreIncreaseRemainingSpace = null;
        desiredSize = IncreaseGroups(availableSize, desiredSize, ribbonTab, ref remainingSpace, ref lastPreIncreaseRemainingSpace);
        var preDecreaseGroupRemainingSpace = remainingSpace;
        return DecreaseGroups(availableSize, desiredSize, ribbonTab, ref remainingSpace, lastPreIncreaseRemainingSpace, preDecreaseGroupRemainingSpace);
    }

    /// <summary>Gives the space that is left over to the stars that qualify, and increases the next group while there is more.</summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <param name="desiredSize">The size the groups need.</param>
    /// <param name="ribbonTab">The tab that decides which group is resized.</param>
    /// <param name="remainingSpace">The space that is left over, updated.</param>
    /// <param name="lastPreIncreaseRemainingSpace">The space that was left over before the last increase.</param>
    /// <returns>The size the groups need after the groups grew.</returns>
    private Size IncreaseGroups(Size availableSize, Size desiredSize, RibbonTab ribbonTab, ref double remainingSpace, ref double? lastPreIncreaseRemainingSpace)
    {
        while (DoubleUtil.GreaterThan(remainingSpace, 0.0))
        {
            desiredSize = StarMeasure(availableSize, desiredSize, ribbonTab, ref remainingSpace);
            if (!DoubleUtil.GreaterThan(remainingSpace, 0.0))
            {
                continue;
            }

            // The next group is only tried when what is left over could be enough for it.
            if (!double.IsNaN(_nextGroupIncreaseWidth) && !DoubleUtil.GreaterThanOrClose(remainingSpace, _nextGroupIncreaseWidth))
            {
                break;
            }

            if (!ribbonTab.IncreaseNextGroupSize())
            {
                break;
            }

            ResetNextIncreaseGroupCache();
            lastPreIncreaseRemainingSpace = remainingSpace;
            desiredSize = BasicMeasure(availableSize, out remainingSpace);
        }

        return desiredSize;
    }

    /// <summary>Decreases the next group while the groups need more space than there is.</summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <param name="desiredSize">The size the groups need.</param>
    /// <param name="ribbonTab">The tab that decides which group is resized.</param>
    /// <param name="remainingSpace">The space that is left over, updated.</param>
    /// <param name="lastPreIncreaseRemainingSpace">The space that was left over before the last increase, or null.</param>
    /// <param name="preDecreaseGroupRemainingSpace">The space that was left over before the first decrease.</param>
    /// <returns>The size the groups need after the groups shrank.</returns>
    private Size DecreaseGroups(
        Size availableSize,
        Size desiredSize,
        RibbonTab ribbonTab,
        ref double remainingSpace,
        double? lastPreIncreaseRemainingSpace,
        double preDecreaseGroupRemainingSpace)
    {
        while (DoubleUtil.LessThan(remainingSpace, 0.0))
        {
            if (!ribbonTab.DecreaseNextGroupSize())
            {
                break;
            }

            desiredSize = BasicMeasure(availableSize, out remainingSpace);
            if (lastPreIncreaseRemainingSpace is { } preIncrease)
            {
                // A decrease that undoes an unnecessary increase uses the space measured before that increase: the desired size of the
                // subtree may be stale when bindings resolve later, which would loop forever. The space the increase needed is cached.
                remainingSpace = preIncrease;
                _nextGroupIncreaseWidth = preIncrease - preDecreaseGroupRemainingSpace;
                lastPreIncreaseRemainingSpace = null;
            }
            else
            {
                ResetNextIncreaseGroupCache();
            }

            if (DoubleUtil.GreaterThan(remainingSpace, 0.0))
            {
                desiredSize = StarMeasure(availableSize, desiredSize, ribbonTab, ref remainingSpace);
            }
        }

        return desiredSize;
    }
}
