// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a virtualizing stack panel realizes only the containers of its viewport and cache, and scrolls over the others.</summary>
[NotInParallel]
public sealed class VirtualizationLayoutTests
{
    /// <summary>The number of items of the large lists.</summary>
    private const int LargeCount = 10_000;

    /// <summary>The number of items of the lists that realize every item.</summary>
    private const int SmallCount = 300;

    /// <summary>The number of items of the performance guard.</summary>
    private const int HugeCount = 100_000;

    /// <summary>The upper bound of realized containers in the performance guard.</summary>
    private const int RealizedLimit = 100;

    /// <summary>The item in the middle of the large lists.</summary>
    private const int Middle = 5_000;

    /// <summary>The containers realized at the top with the default cache: the viewport and one item after it.</summary>
    private const int TopRealized = VirtualizationTestList.ViewportItems + 1;

    /// <summary>The containers realized in the middle with the default cache: one item before, the viewport and one item after.</summary>
    private const int MiddleRealized = VirtualizationTestList.ViewportItems + 2;

    /// <summary>The distance from the middle item inside which realized containers are counted.</summary>
    private const int Window = 100;

    /// <summary>The farthest item offset of the large lists.</summary>
    private const double LastOffset = LargeCount - VirtualizationTestList.ViewportItems;

    /// <summary>An offset far beyond the end.</summary>
    private const double Beyond = 1e9;

    /// <summary>The item kept realized in the clean-up scenarios.</summary>
    private const int Kept = 3;

    /// <summary>A pixel offset that is ten pixels into the middle item.</summary>
    private const double MiddlePixelOffset = (Middle * VirtualizationTestList.ItemLength) + PixelInset;

    /// <summary>The pixel inset into the middle item.</summary>
    private const double PixelInset = 10;

    /// <summary>The length of the short items of the variable-length scenario.</summary>
    private const double ShortLength = 20;

    /// <summary>The length of the long items of the variable-length scenario.</summary>
    private const double LongLength = 45;

    /// <summary>The number of line steps scrolled up in the variable-length scenario.</summary>
    private const int LineSteps = 6;

    /// <summary>The distance of a line step.</summary>
    private const double LineDelta = 16;

    /// <summary>The tolerance for positions.</summary>
    private const double Tolerance = 0.01;

    /// <summary>Every how many items a long item comes in the variable-length scenario.</summary>
    private const int LongPeriod = 3;

    /// <summary>The item in the middle of the huge list.</summary>
    private const int HugeMiddle = HugeCount / 2;

    /// <summary>The item inserted or replaced by the change scenario.</summary>
    private const int Marker = -1;

    /// <summary>An item before the viewport that is still realized in the change scenario.</summary>
    private const int Before = 1;

    /// <summary>An item inside the viewport of the change scenario.</summary>
    private const int Inside = Middle + 2;

    /// <summary>An item after the realized range of the change scenario.</summary>
    private const int After = Middle + Window;

    /// <summary>The cache before the viewport in the cache unit scenarios.</summary>
    private const int CacheBeforeItems = 2;

    /// <summary>The cache after the viewport in the cache unit scenarios.</summary>
    private const int CacheAfterItems = 3;

    /// <summary>The offsets visited by the standard clean-up scenario.</summary>
    private static readonly double[] Jumps = [2_000, 4_000, 6_000, 8_000];

    /// <summary>Verifies only the viewport and the default one-item cache after it are realized at the top of a large list.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RealizesTheViewportAndTheDefaultCache()
    {
        var list = new VirtualizationTestList(LargeCount);
        list.Layout();

        await Assert.That(VirtualizingPanel.GetCacheLength(list)).IsEqualTo(new(1));
        await Assert.That(list.CountRealized()).IsEqualTo(TopRealized);
        await Assert.That(list.Created.Count).IsEqualTo(TopRealized);
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(Middle)).IsNull();
        await Assert.That(list.RealizedContainersAreConsistent()).IsTrue();
    }

    /// <summary>Verifies the number of realized containers equals the viewport plus the cache for each cache unit.</summary>
    /// <param name="unit">The cache unit.</param>
    /// <param name="before">The cache before the viewport.</param>
    /// <param name="after">The cache after the viewport.</param>
    /// <param name="expected">The expected number of realized containers around the middle.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(VirtualizationCacheLengthUnit.Item, CacheBeforeItems, CacheAfterItems, VirtualizationTestList.ViewportItems + CacheBeforeItems + CacheAfterItems)]
    [Arguments(
        VirtualizationCacheLengthUnit.Pixel,
        CacheBeforeItems * VirtualizationTestList.ItemLength,
        CacheAfterItems * VirtualizationTestList.ItemLength,
        VirtualizationTestList.ViewportItems + CacheBeforeItems + CacheAfterItems)]
    [Arguments(VirtualizationCacheLengthUnit.Page, 1, 1, VirtualizationTestList.ViewportItems * 3)]
    public async Task RealizesTheViewportAndTheCacheOfEachUnit(VirtualizationCacheLengthUnit unit, double before, double after, int expected)
    {
        var list = new VirtualizationTestList(LargeCount);
        VirtualizingPanel.SetCacheLength(list, new(before, after));
        VirtualizingPanel.SetCacheLengthUnit(list, unit);
        list.Layout();
        list.Viewer!.ScrollToVerticalOffset(Middle);
        list.Layout();

        await Assert.That(CountAround(list, Middle)).IsEqualTo(expected);
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(Middle)).IsNotNull();
    }

    /// <summary>Verifies item scrolling reports the item count as the extent and the whole items in view as the viewport.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ItemScrollingCountsItems()
    {
        var list = new VirtualizationTestList(LargeCount);
        list.Layout();
        var extent = list.Viewer!.ExtentHeight;
        var viewport = list.Viewer.ViewportHeight;
        list.Viewer.ScrollToVerticalOffset(Middle);
        list.Layout();
        var middleOffset = list.Viewer.VerticalOffset;
        var middleTop = list.ItemContainerGenerator.ContainerFromIndex(Middle) is UIElement middle ? middle.Bounds.Y : double.NaN;
        list.Viewer.ScrollToVerticalOffset(Beyond);
        list.Layout();

        await Assert.That(extent).IsEqualTo(LargeCount);
        await Assert.That(viewport).IsEqualTo(VirtualizationTestList.ViewportItems);
        await Assert.That(middleOffset).IsEqualTo(Middle);
        await Assert.That(middleTop).IsEqualTo(0);
        await Assert.That(list.Viewer.VerticalOffset).IsEqualTo(LastOffset);
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(LargeCount - 1)).IsNotNull();
    }

    /// <summary>Verifies pixel scrolling reports the length of the stack as the extent and starts the first item at the offset.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PixelScrollingCountsLengths()
    {
        var list = new VirtualizationTestList(LargeCount);
        VirtualizingPanel.SetScrollUnit(list, ScrollUnit.Pixel);
        list.Layout();
        list.Viewer!.ScrollToVerticalOffset(MiddlePixelOffset);
        list.Layout();
        var middle = list.ItemContainerGenerator.ContainerFromIndex(Middle) as UIElement;

        await Assert.That(list.Viewer.ExtentHeight).IsEqualTo(LargeCount * VirtualizationTestList.ItemLength);
        await Assert.That(list.Viewer.ViewportHeight).IsEqualTo(VirtualizationTestList.ViewportLength);
        await Assert.That(list.Viewer.VerticalOffset).IsEqualTo(MiddlePixelOffset);
        await Assert.That(middle).IsNotNull();
        await Assert.That(middle!.Bounds.Y).IsEqualTo(-PixelInset);
    }

    /// <summary>Verifies standard virtualization removes the containers that left the cache in a background clean-up, with new containers for new items.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task StandardModeRemovesContainersInTheBackground()
    {
        var list = new VirtualizationTestList(LargeCount);
        list.Layout();
        var first = list.ItemContainerGenerator.ContainerFromIndex(0);
        foreach (var offset in Jumps)
        {
            list.Viewer!.ScrollToVerticalOffset(offset);
            list.Layout();
        }

        var beforeCleanup = list.CountRealized();
        list.LayoutAndPump();
        var created = TopRealized + (Jumps.Length * MiddleRealized);

        await Assert.That(beforeCleanup).IsEqualTo(created);
        await Assert.That(list.CountRealized()).IsEqualTo(MiddleRealized);
        await Assert.That(list.Created.Count).IsEqualTo(created);
        await Assert.That(list.Cleared.Count).IsEqualTo(created - MiddleRealized);
        await Assert.That(list.Cleared).Contains(0);
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(0)).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(first!)).IsNull();
        await Assert.That(list.RealizedContainersAreConsistent()).IsTrue();
    }

    /// <summary>Verifies recycling virtualization reuses the containers that left the cache for the new items and prepares them again.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RecyclingModeReusesContainers()
    {
        var list = new VirtualizationTestList(LargeCount);
        VirtualizingPanel.SetVirtualizationMode(list, VirtualizationMode.Recycling);
        list.Layout();
        var initial = new HashSet<ListBoxItem>(list.Created);
        list.Viewer!.ScrollToVerticalOffset(Middle);
        list.Layout();
        var middle = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(Middle)!;

        await Assert.That(list.CountRealized()).IsEqualTo(MiddleRealized);
        await Assert.That(list.Created.Count).IsEqualTo(MiddleRealized);
        await Assert.That(list.Cleared.Count).IsEqualTo(TopRealized);
        await Assert.That(initial.Contains(middle)).IsTrue();
        await Assert.That(list.Prepared).Contains(Middle);
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(0)).IsNull();
        await Assert.That(list.RealizedContainersAreConsistent()).IsTrue();
    }

    /// <summary>Verifies items of different lengths do not jump while scrolling up by pixels from the middle of the list.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task VariableLengthsDoNotJumpWhenScrollingUp()
    {
        var list = new VirtualizationTestList(LargeCount) { LengthOf = static index => index % LongPeriod == 0 ? LongLength : ShortLength };
        VirtualizingPanel.SetScrollUnit(list, ScrollUnit.Pixel);
        list.Layout();
        list.Viewer!.ScrollToVerticalOffset(MiddlePixelOffset);
        list.Layout();
        list.Layout();
        var moves = new List<double>();
        var synchronized = new List<bool>();
        for (var step = 0; step < LineSteps; step++)
        {
            var (container, top) = FirstVisible(list);
            list.Viewer.LineUp();
            list.Layout();
            moves.Add(container.Bounds.Y - top);
            synchronized.Add(Math.Abs(list.Viewer.VerticalOffset - list.Panel!.VerticalOffset) < Tolerance);
        }

        await Assert.That(synchronized).DoesNotContain(false);
        foreach (var move in moves)
        {
            await Assert.That(Math.Abs(move - LineDelta)).IsLessThan(Tolerance);
        }
    }

    /// <summary>Verifies a horizontal stack virtualizes and scrolls along its width.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task HorizontalStackVirtualizes()
    {
        var list = new VirtualizationTestList(LargeCount, Orientation.Horizontal);
        list.Layout();
        var realized = list.CountRealized();
        list.Viewer!.ScrollToHorizontalOffset(Middle);
        list.Layout();
        var middle = list.ItemContainerGenerator.ContainerFromIndex(Middle) as UIElement;

        await Assert.That(realized).IsEqualTo(TopRealized);
        await Assert.That(list.Viewer.ExtentWidth).IsEqualTo(LargeCount);
        await Assert.That(middle).IsNotNull();
        await Assert.That(middle!.Bounds.X).IsEqualTo(0);
    }

    /// <summary>Verifies every item is realized when virtualization is off.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task IsVirtualizingFalseRealizesEveryItem()
    {
        var list = new VirtualizationTestList(SmallCount);
        VirtualizingPanel.SetIsVirtualizing(list, false);
        list.Layout();

        await Assert.That(list.CountRealized()).IsEqualTo(SmallCount);
        await Assert.That(list.RealizedContainersAreConsistent()).IsTrue();
    }

    /// <summary>Verifies every item is realized when the panel is not in a scroll viewer and gets an unlimited length.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PanelWithoutScrollViewerRealizesEveryItem()
    {
        var list = new VirtualizationTestList(SmallCount, scroll: false);
        list.Layout();

        await Assert.That(list.CountRealized()).IsEqualTo(SmallCount);
    }

    /// <summary>Verifies a list of a hundred thousand items realizes fewer than a hundred containers, at the top, in the middle and at the end.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task HugeListRealizesFewContainers()
    {
        var list = new VirtualizationTestList(HugeCount);
        list.Layout();
        var top = list.Created.Count;
        list.Viewer!.ScrollToVerticalOffset(HugeMiddle);
        list.LayoutAndPump();
        list.Viewer.ScrollToEnd();
        list.LayoutAndPump();

        await Assert.That(top).IsLessThan(RealizedLimit);
        await Assert.That(list.Created.Count).IsLessThan(RealizedLimit);
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(HugeCount - 1)).IsNotNull();
    }

    /// <summary>Verifies canceling the clean-up event keeps the container realized.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task CanceledCleanUpKeepsTheContainer()
    {
        var list = new VirtualizationTestList(LargeCount);
        VirtualizingStackPanel.AddCleanUpVirtualizedItemHandler(list, static (_, e) => e.Cancel = e.Value is Kept);
        list.Layout();
        var kept = list.ItemContainerGenerator.ContainerFromIndex(Kept);
        JumpAndClean(list);

        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(Kept)).IsSameReferenceAs(kept);
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(Kept + 1)).IsNull();
        await Assert.That(list.RealizedContainersAreConsistent()).IsTrue();
    }

    /// <summary>Verifies a container that is not virtualizable stays realized.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ContainerThatIsNotVirtualizableStays()
    {
        var list = new VirtualizationTestList(LargeCount);
        list.Layout();
        var kept = list.ItemContainerGenerator.ContainerFromIndex(Kept)!;
        VirtualizingPanel.SetIsContainerVirtualizable(kept, false);
        JumpAndClean(list);

        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(Kept)).IsSameReferenceAs(kept);
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(Kept + 1)).IsNull();
    }

    /// <summary>Verifies the focused container survives scrolling away and back.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task FocusedContainerSurvivesScrolling()
    {
        var list = new VirtualizationTestList(LargeCount);
        list.Layout();
        var focused = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(Kept)!;
        bool hadFocus;
        DependencyObject? whileAway;
        DependencyObject? afterReturn;
        try
        {
            _ = focused.Focus();
            hadFocus = focused.IsKeyboardFocusWithin;
            JumpAndClean(list);
            whileAway = list.ItemContainerGenerator.ContainerFromIndex(Kept);
            list.Viewer!.ScrollToVerticalOffset(0);
            list.LayoutAndPump();
            afterReturn = list.ItemContainerGenerator.ContainerFromIndex(Kept);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(hadFocus).IsTrue();
        await Assert.That(whileAway).IsSameReferenceAs(focused);
        await Assert.That(afterReturn).IsSameReferenceAs(focused);
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(Kept + 1)).IsNotNull();
    }

    /// <summary>Verifies items added, removed, replaced, moved and reset before, inside and after the realized range keep the realized containers consistent.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ItemChangesKeepTheRealizedContainersConsistent()
    {
        var list = new VirtualizationTestList(LargeCount);
        list.Layout();
        list.Viewer!.ScrollToVerticalOffset(Middle);
        list.Layout();
        var results = new List<bool>();
        var changes = new Action<ObservableCollection<int>>[]
        {
            static items => items.Insert(0, Marker),
            static items => items.Insert(Inside, Marker),
            static items => items.Insert(After, Marker),
            static items => items.RemoveAt(Before),
            static items => items.RemoveAt(Inside),
            static items => items.RemoveAt(After),
            static items => items[Inside] = Marker,
            static items => items[Before] = Marker,
            static items => items.Move(Inside, Kept),
            static items => items.Move(Kept, Inside),
        };
        foreach (var change in changes)
        {
            change(list.Source);
            list.Layout();
            results.Add(list.RealizedContainersAreConsistent());
        }

        var offset = list.Viewer.VerticalOffset;
        var middle = list.ItemContainerGenerator.ContainerFromIndex(Middle);
        var panel = list.Panel!;
        list.Source.Clear();
        list.Layout();

        await Assert.That(results).DoesNotContain(false);
        await Assert.That(offset).IsEqualTo(Middle);
        await Assert.That(middle).IsNotNull();
        await Assert.That(list.CountRealized()).IsEqualTo(0);
        await Assert.That(VisualTreeHelper.GetChildrenCount(panel)).IsEqualTo(0);
    }

    /// <summary>Counts the realized containers around an item.</summary>
    /// <param name="list">The list.</param>
    /// <param name="center">The item index.</param>
    /// <returns>The number of realized items within the window around the item.</returns>
    private static int CountAround(VirtualizationTestList list, int center)
    {
        var count = 0;
        for (var index = center - Window; index < center + Window; index++)
        {
            count += list.ItemContainerGenerator.ContainerFromIndex(index) is null ? 0 : 1;
        }

        return count;
    }

    /// <summary>Scrolls a list far away a few times and runs the background clean-up.</summary>
    /// <param name="list">The list.</param>
    private static void JumpAndClean(VirtualizationTestList list)
    {
        foreach (var offset in Jumps)
        {
            list.Viewer!.ScrollToVerticalOffset(offset);
            list.Layout();
        }

        list.LayoutAndPump();
    }

    /// <summary>Finds the realized container at the top of the viewport.</summary>
    /// <param name="list">The list.</param>
    /// <returns>The container and where it starts.</returns>
    private static (UIElement Container, double Top) FirstVisible(VirtualizationTestList list)
    {
        foreach (var index in list.RealizedIndices())
        {
            var container = (UIElement)list.ItemContainerGenerator.ContainerFromIndex(index)!;
            var top = container.Bounds.Y;
            if (top <= 0 && top + container.RenderSize.Height > 0)
            {
                return (container, top);
            }
        }

        throw new InvalidOperationException("No container is at the top of the viewport.");
    }
}
