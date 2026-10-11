// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/RibbonGroupsPanel.cs.
using MS.Internal;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <content>Shares the space that is left over among the star sized columns of the groups.</content>
public partial class RibbonGroupsPanel
{
    /// <summary>The divisor that finds the middle between two indices.</summary>
    private const int Halving = 2;

    /// <summary>Equalizes the width per unit of the share of the star sized columns, bounded by their limits and the space left over.</summary>
    /// <param name="starInfoList">The columns, ordered by the width they have per unit of their share.</param>
    /// <param name="remainingSpace">The space that is left over, less what the columns took.</param>
    /// <param name="rightMostEqualizerIndex">The index of the last column that was equalized, or -1.</param>
    private static void EqualizeStarValues(List<StarLayoutInfo> starInfoList, ref double remainingSpace, out int rightMostEqualizerIndex)
    {
        rightMostEqualizerIndex = -1;
        var elementCount = starInfoList.Count;
        if (elementCount == 0)
        {
            return;
        }

        if (DoubleUtil.LessThanOrClose(EqualizeLeftOf(starInfoList, elementCount - 1, true), remainingSpace))
        {
            remainingSpace -= EqualizeLeftOf(starInfoList, elementCount - 1, false);
            rightMostEqualizerIndex = elementCount - 1;
            return;
        }

        var startIndex = 0;
        var endIndex = elementCount - 1;
        while (true)
        {
            var currentIndex = (startIndex + endIndex) / Halving;
            if (currentIndex == rightMostEqualizerIndex)
            {
                break;
            }

            if (DoubleUtil.LessThanOrClose(EqualizeLeftOf(starInfoList, currentIndex, true), remainingSpace))
            {
                rightMostEqualizerIndex = currentIndex;
                startIndex = currentIndex;
            }
            else
            {
                endIndex = currentIndex;
            }
        }

        remainingSpace -= EqualizeLeftOf(starInfoList, rightMostEqualizerIndex, false);
    }

    /// <summary>Raises the columns left of an index to the width per unit of the share of the column at the index.</summary>
    /// <param name="starInfoList">The columns.</param>
    /// <param name="index">The index of the column that sets the width per unit.</param>
    /// <param name="isChecking">Whether only the space needed is computed, leaving the columns as they are.</param>
    /// <returns>The space the columns need.</returns>
    private static double EqualizeLeftOf(List<StarLayoutInfo> starInfoList, int index, bool isChecking)
    {
        var spaceNeeded = 0.0;
        var baseStarInfo = starInfoList[index];
        var basePerStar = baseStarInfo.AllocatedStarWidth / baseStarInfo.RequestedStarWeight;
        for (var i = 0; i < index; i++)
        {
            var starInfo = starInfoList[i];
            var targetValue = Math.Min(basePerStar * starInfo.RequestedStarWeight, starInfo.RequestedStarMaxWidth);
            spaceNeeded += targetValue - starInfo.AllocatedStarWidth;
            if (!isChecking)
            {
                starInfo.AllocatedStarWidth = targetValue;
            }
        }

        return spaceNeeded;
    }

    /// <summary>Shares the space left over equally among the columns that were equalized, within their limits.</summary>
    /// <param name="starInfoList">The columns, the ones to share among first.</param>
    /// <param name="distributionCount">The number of columns to share among.</param>
    /// <param name="remainingSpace">The space that is left over, less what the columns took.</param>
    private static void DistributeRemainingSpace(List<StarLayoutInfo> starInfoList, int distributionCount, ref double remainingSpace)
    {
        var remainingStarWeight = 0.0;
        for (var i = 0; i < distributionCount; i++)
        {
            remainingStarWeight += starInfoList[i].RequestedStarWeight;
        }

        var impactPerStar = 0.0;
        for (var i = 0; i < distributionCount; i++)
        {
            var starInfo = starInfoList[i];
            if (DoubleUtil.GreaterThan(remainingSpace, 0.0))
            {
                var currentContribution = starInfo.RequestedStarMaxWidth - starInfo.AllocatedStarWidth;
                currentContribution -= impactPerStar * starInfo.RequestedStarWeight;
                currentContribution /= starInfo.RequestedStarWeight;
                if (DoubleUtil.GreaterThan(currentContribution * remainingStarWeight, remainingSpace))
                {
                    currentContribution = remainingSpace / remainingStarWeight;
                }

                impactPerStar += currentContribution;
                remainingSpace -= currentContribution * remainingStarWeight;
            }

            starInfo.AllocatedStarWidth += impactPerStar * starInfo.RequestedStarWeight;
            remainingStarWeight -= starInfo.RequestedStarWeight;
        }
    }

    /// <summary>Resets the allocated width of the columns of a provider to their least width, and collects those that take part.</summary>
    /// <param name="starLayoutInfoProvider">The provider.</param>
    /// <param name="ribbonGroup">The group that grows next, or null.</param>
    /// <param name="starInfoList">The list the columns that take part are added to.</param>
    /// <returns>Whether a column of the provider takes part.</returns>
    private static bool CollectStarLayoutInfos(IProvideStarLayoutInfo starLayoutInfoProvider, RibbonGroup ribbonGroup, List<StarLayoutInfo> starInfoList)
    {
        var considerForAllocation = (ribbonGroup is null && starLayoutInfoProvider.TargetElement is RibbonGroup) || ReferenceEquals(ribbonGroup, starLayoutInfoProvider.TargetElement);
        var added = false;
        var starLayoutCombinations = starLayoutInfoProvider.StarLayoutCombinations;
        if (starLayoutCombinations is null)
        {
            return false;
        }

        foreach (var starLayoutInfo in starLayoutCombinations)
        {
            if (starLayoutInfo is null || !DoubleUtil.GreaterThan(starLayoutInfo.RequestedStarWeight, 0.0))
            {
                continue;
            }

            starLayoutInfo.AllocatedStarWidth = starLayoutInfo.RequestedStarMinWidth;
            if (considerForAllocation)
            {
                added = true;
                starInfoList.Add(starLayoutInfo);
            }
        }

        return added;
    }

    /// <summary>Resets the width of the star sized columns of the candidates and shares the space left over among them.</summary>
    /// <param name="ribbonGroup">The group that grows next; the star sized columns of this group take part, or of every group when it is null.</param>
    /// <param name="remainingSpace">The space that is left over.</param>
    /// <returns>The space that is left over after the columns took their share.</returns>
    private double AllocateStarValues(RibbonGroup ribbonGroup, double remainingSpace)
    {
        List<StarLayoutInfo> starInfoList = [];
        List<IProvideStarLayoutInfo> starLayoutInfoProviders = [];
        foreach (var starLayoutInfoProvider in _registeredStarLayoutProviders)
        {
            if (CollectStarLayoutInfos(starLayoutInfoProvider, ribbonGroup, starInfoList))
            {
                starLayoutInfoProviders.Add(starLayoutInfoProvider);
            }
        }

        if (DoubleUtil.GreaterThan(remainingSpace, 0.0))
        {
            // Step 1 equalizes the width per unit of the share; step 2 shares what is left among the columns that were equalized.
            starInfoList.Sort(StarLayoutInfo.PerStarValueComparer);
            EqualizeStarValues(starInfoList, ref remainingSpace, out var rightMostEqualizerIndex);
            if (rightMostEqualizerIndex >= 0 && DoubleUtil.GreaterThan(remainingSpace, 0.0))
            {
                starInfoList.Sort(0, rightMostEqualizerIndex + 1, StarLayoutInfo.PotentialPerStarValueComparer);
                DistributeRemainingSpace(starInfoList, rightMostEqualizerIndex + 1, ref remainingSpace);
            }
        }

        foreach (var starLayoutInfoProvider in starLayoutInfoProviders)
        {
            starLayoutInfoProvider.OnStarSizeAllocationCompleted();
        }

        return remainingSpace;
    }
}
