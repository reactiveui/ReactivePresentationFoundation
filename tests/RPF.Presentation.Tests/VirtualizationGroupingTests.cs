// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a virtualizing stack panel virtualizes grouped items: each group realizes only the items of its part of the viewport.</summary>
[NotInParallel]
public sealed class VirtualizationGroupingTests
{
    /// <summary>The number of groups of the large list.</summary>
    private const int Groups = 100;

    /// <summary>The number of items of each group of the large list.</summary>
    private const int PerGroup = 100;

    /// <summary>The group in the middle of the large list.</summary>
    private const int MiddleGroup = 50;

    /// <summary>The most containers realized for a viewport of ten items and a cache of one page on each side.</summary>
    private const int RealizedLimit = 60;

    /// <summary>The number of items of each subgroup of the nested list.</summary>
    private const int SubgroupSize = 10;

    /// <summary>The number of items of the small list.</summary>
    private const int SmallGroups = 4;

    /// <summary>The number of items of each group of the small list.</summary>
    private const int SmallPerGroup = 30;

    /// <summary>The item scrolled into view.</summary>
    private const int Target = 7_321;

    /// <summary>The groups the recycling list is scrolled to one after the other.</summary>
    private static readonly int[] RecyclingJumps = [10, 30, 50, 70];

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies only the viewport and its cache are realized at the top of a large grouped list, in the group that holds them.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RealizesTheViewportAndTheCacheInTheFirstGroup()
    {
        var list = new VirtualizationGroupedList(Groups, PerGroup);
        list.Layout();
        var realized = list.RealizedIndices();
        var group = list.GroupOf(0);

        await Assert.That(list.IsGrouping).IsTrue();
        await Assert.That(realized.Count).IsGreaterThan(0);
        await Assert.That(realized.Count).IsLessThan(RealizedLimit);
        await Assert.That(realized[0]).IsEqualTo(0);
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(MiddleGroup * PerGroup)).IsNull();
        await Assert.That(group).IsNotNull();
        await Assert.That(group!.Content).IsSameReferenceAs(list.View.Groups![0]);
    }

    /// <summary>Verifies the extent counts the items that are not realized, with the lengths of the realized ones.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ExtentCountsEveryGroupAndItem()
    {
        var list = new VirtualizationGroupedList(Groups, PerGroup);
        list.Layout();

        await Assert.That(list.Viewer.ExtentHeight).IsEqualTo(Groups * list.GroupLength);
        await Assert.That(list.Viewer.ViewportHeight).IsEqualTo(VirtualizationGroupedList.ViewportLength);
    }

    /// <summary>Verifies scrolling to the middle realizes the items of the group in view and removes the ones that left the cache.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ScrollingRealizesTheGroupInViewAndCleansUpTheOthers()
    {
        var list = new VirtualizationGroupedList(Groups, PerGroup);
        list.Layout();
        var first = list.ItemContainerGenerator.ContainerFromIndex(0);
        list.Viewer.ScrollToVerticalOffset((MiddleGroup * list.GroupLength) + VirtualizationGroupedList.HeaderLength);
        list.LayoutAndPump();

        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(MiddleGroup * PerGroup)).IsNotNull();
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(0)).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(first!)).IsNull();
        await Assert.That(list.CountRealized()).IsLessThan(RealizedLimit);
        await Assert.That(list.GroupOf(MiddleGroup)).IsNotNull();
    }

    /// <summary>Verifies the realized containers are hosted in the panel of their group, in the order of their items.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ContainersAreChildrenOfTheirGroup()
    {
        var list = new VirtualizationGroupedList(Groups, PerGroup);
        list.Layout();
        var children = ((Panel)VisualTreeHelper.GetParent(list.ItemContainerGenerator.ContainerFromIndex(0)!)!).Children;
        var realized = list.RealizedIndices();

        await Assert.That(children.Count).IsEqualTo(realized.Count);
        await Assert.That(children[0]).IsSameReferenceAs(list.ItemContainerGenerator.ContainerFromIndex(0));
        await Assert.That(children[children.Count - 1]).IsSameReferenceAs(list.ItemContainerGenerator.ContainerFromIndex(realized[realized.Count - 1]));
    }

    /// <summary>Verifies groups that hold subgroups realize only the items in their part of the viewport.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task NestedGroupsRealizeOnlyTheViewportAndTheCache()
    {
        var list = new VirtualizationGroupedList(Groups, PerGroup, subgroupSize: SubgroupSize);
        list.Layout();
        var atTop = list.RealizedIndices();
        list.Viewer.ScrollToVerticalOffset((MiddleGroup * list.GroupLength) + VirtualizationGroupedList.HeaderLength + VirtualizationGroupedList.HeaderLength);
        list.LayoutAndPump();

        await Assert.That(atTop.Count).IsGreaterThan(0);
        await Assert.That(atTop.Count).IsLessThan(RealizedLimit);
        await Assert.That(list.Viewer.ExtentHeight).IsEqualTo(Groups * list.GroupLength);
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(MiddleGroup * PerGroup)).IsNotNull();
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(0)).IsNull();
        await Assert.That(list.CountRealized()).IsLessThan(RealizedLimit);
    }

    /// <summary>Verifies recycling reuses the containers of the groups that left the cache for the items of the groups that entered it.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RecyclingReusesContainersAcrossGroups()
    {
        var list = new VirtualizationGroupedList(Groups, PerGroup);
        VirtualizingPanel.SetVirtualizationMode(list, VirtualizationMode.Recycling);
        list.Layout();
        foreach (var group in RecyclingJumps)
        {
            list.Viewer.ScrollToVerticalOffset((group * list.GroupLength) + VirtualizationGroupedList.HeaderLength);
            list.Layout();
        }

        var realized = list.RealizedIndices();

        await Assert.That(list.Created.Count).IsLessThan(RealizedLimit);
        await Assert.That(realized.Count).IsGreaterThan(0);
        await Assert.That(realized[0]).IsGreaterThanOrEqualTo(RecyclingJumps[RecyclingJumps.Length - 1] * PerGroup);
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(0)).IsNull();
        await Assert.That(list.GroupOf(RecyclingJumps[RecyclingJumps.Length - 1])).IsNotNull();
    }

    /// <summary>Verifies the groups pass the part of the viewport that falls on them down and report the sizes of their items.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task GroupsReceiveConstraintsAndReportItemSizes()
    {
        var list = new VirtualizationGroupedList(Groups, PerGroup);
        list.Layout();
        var group = (IHierarchicalVirtualizationAndScrollInfo)list.GroupOf(0)!;

        await Assert.That(group.Constraints.Viewport.Height).IsEqualTo(VirtualizationGroupedList.ViewportLength);
        await Assert.That(group.Constraints.CacheLengthUnit).IsEqualTo(VirtualizationCacheLengthUnit.Pixel);
        await Assert.That(group.MustDisableVirtualization).IsFalse();
        await Assert.That(group.ItemDesiredSizes.LogicalSize.Height).IsEqualTo(PerGroup);
        await Assert.That(group.ItemDesiredSizes.PixelSize.Height).IsEqualTo(PerGroup * VirtualizationGroupedList.ItemLength);
    }

    /// <summary>Verifies a list that does not virtualize while grouping realizes every item.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RealizesEveryItemWhenNotVirtualizingWhileGrouping()
    {
        var list = new VirtualizationGroupedList(SmallGroups, SmallPerGroup, false);
        list.Layout();

        await Assert.That(list.CountRealized()).IsEqualTo(SmallGroups * SmallPerGroup);
        await Assert.That(list.GroupOf(SmallGroups - 1)).IsNotNull();
    }

    /// <summary>Verifies the scroll unit is pixels while the items are grouped.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ScrollsInPixelsWhileGrouped()
    {
        var list = new VirtualizationGroupedList(Groups, PerGroup);
        list.Layout();

        await Assert.That(VirtualizingPanel.GetScrollUnit(list)).IsEqualTo(ScrollUnit.Pixel);
        list.Viewer.ScrollToVerticalOffset(MiddleGroup);
        list.Layout();
        await Assert.That(list.Viewer.VerticalOffset).IsEqualTo(MiddleGroup);
    }

    /// <summary>Verifies scrolling an unrealized item into view realizes its container.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ScrollIntoViewRealizesAnItemOfAnotherGroup()
    {
        var list = new VirtualizationGroupedList(Groups, PerGroup);
        list.Layout();
        list.ScrollIntoView(list.Rows[Target]);
        list.Layout();

        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(Target)).IsNotNull();
        await Assert.That(list.CountRealized()).IsLessThan(RealizedLimit);
    }

    /// <summary>Verifies selecting an unrealized item by index keeps the selection and shows it when the container is realized.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SelectionOfAnUnrealizedItemSurvivesScrolling()
    {
        var list = new VirtualizationGroupedList(Groups, PerGroup);
        list.Layout();
        list.SelectedIndex = Target;
        list.ScrollIntoView(list.Rows[Target]);
        list.Layout();
        var container = (ListBoxItem?)list.ItemContainerGenerator.ContainerFromIndex(Target);

        await Assert.That(list.SelectedIndex).IsEqualTo(Target);
        await Assert.That(container).IsNotNull();
        await Assert.That(container!.IsSelected).IsTrue();
    }

    /// <summary>Verifies new items change the groups without losing the realized containers.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ChangesToTheItemsKeepTheRealizedContainersConsistent()
    {
        var list = new VirtualizationGroupedList(SmallGroups, SmallPerGroup);
        list.Layout();
        var before = list.CountRealized();
        list.Rows.RemoveAt(0);
        list.View.Refresh();
        list.Layout();

        await Assert.That(before).IsGreaterThan(0);
        await Assert.That(list.CountRealized()).IsGreaterThan(0);
        await Assert.That(list.GroupOf(0)).IsNotNull();
    }
}
