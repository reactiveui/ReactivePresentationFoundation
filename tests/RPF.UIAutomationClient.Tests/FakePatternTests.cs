// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Verifies every member of the pattern classes over a provider that supports all of them and records what it is asked.</summary>
public sealed class FakePatternTests
{
    /// <summary>A scroll percentage that is neither in the range nor NoScroll.</summary>
    private const double BadPercent = 101;

    /// <summary>A scroll percentage inside the range.</summary>
    private const double GoodPercent = 30;

    /// <summary>A coordinate.</summary>
    private const double Coordinate = 15;

    /// <summary>A length.</summary>
    private const double Length = 80;

    /// <summary>An angle.</summary>
    private const double Angle = 45;

    /// <summary>A percentage that is below the range.</summary>
    private const double NegativePercent = -2;

    /// <summary>The time to wait for the window.</summary>
    private const int WaitTime = 10;

    /// <summary>Verifies the dock pattern.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DocksAnElement()
    {
        var fake = new FakePatternElement();
        var (live, cached) = Elements(fake, DockPattern.Pattern);
        var pattern = (DockPattern)live.GetCurrentPattern(DockPattern.Pattern);
        pattern.SetDockPosition(DockPosition.Top);
        var snapshot = (DockPattern)cached.GetCachedPattern(DockPattern.Pattern);
        var result = UiaFind.Join(fake.Calls, pattern.Current.DockPosition, snapshot.Cached.DockPosition, DockPattern.DockPositionProperty.Id == DockPatternIdentifiers.DockPositionProperty.Id);

        await Assert.That(result).IsEqualTo("dock:Top|Left|Left|True");
    }

    /// <summary>Verifies the expand collapse pattern.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ExpandsAndCollapsesAnElement()
    {
        var fake = new FakePatternElement();
        var (live, cached) = Elements(fake, ExpandCollapsePattern.Pattern);
        var pattern = (ExpandCollapsePattern)live.GetCurrentPattern(ExpandCollapsePattern.Pattern);
        pattern.Expand();
        pattern.Collapse();
        var snapshot = (ExpandCollapsePattern)cached.GetCachedPattern(ExpandCollapsePattern.Pattern);
        var result = UiaFind.Join(fake.Calls, pattern.Current.ExpandCollapseState, snapshot.Cached.ExpandCollapseState);

        await Assert.That(result).IsEqualTo("expand,collapse|Collapsed|Collapsed");
    }

    /// <summary>Verifies the grid and grid item patterns.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReadsAGridAndItsItems()
    {
        var fake = new FakePatternElement();
        var (live, cached) = Elements(fake, GridPattern.Pattern, GridItemPattern.Pattern);
        var grid = (GridPattern)live.GetCurrentPattern(GridPattern.Pattern);
        var item = (GridItemPattern)live.GetCurrentPattern(GridItemPattern.Pattern);
        var cell = grid.GetItem(1, 1);
        var gridCache = ((GridPattern)cached.GetCachedPattern(GridPattern.Pattern)).Cached;
        var itemCache = ((GridItemPattern)cached.GetCachedPattern(GridItemPattern.Pattern)).Cached;
        var result = UiaFind.Join(
            cell == live,
            fake.Calls,
            grid.Current.RowCount,
            grid.Current.ColumnCount,
            gridCache.RowCount,
            gridCache.ColumnCount,
            item.Current.Row,
            item.Current.Column,
            item.Current.RowSpan,
            item.Current.ColumnSpan,
            item.Current.ContainingGrid == live,
            itemCache.Row,
            itemCache.Column,
            itemCache.RowSpan,
            itemCache.ColumnSpan,
            itemCache.ContainingGrid == live,
            UiaFind.Throws<ArgumentOutOfRangeException, GridPattern>(static g => g.GetItem(-1, 0), grid));

        await Assert.That(result).IsEqualTo("True|item:1,1|3|4|3|4|1|2|2|3|True|1|2|2|3|True|True");
    }

    /// <summary>Verifies the table and table item patterns, which extend the grid patterns.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReadsATableAndItsItems()
    {
        var fake = new FakePatternElement();
        var (live, cached) = Elements(fake, TablePattern.Pattern, TableItemPattern.Pattern);
        var table = (TablePattern)live.GetCurrentPattern(TablePattern.Pattern);
        var item = (TableItemPattern)live.GetCurrentPattern(TableItemPattern.Pattern);
        var tableCache = ((TablePattern)cached.GetCachedPattern(TablePattern.Pattern)).Cached;
        var itemCache = ((TableItemPattern)cached.GetCachedPattern(TableItemPattern.Pattern)).Cached;
        var result = UiaFind.Join(
            table.Current.RowCount,
            table.Current.ColumnCount,
            table.Current.RowOrColumnMajor,
            table.Current.GetRowHeaders().Length,
            table.Current.GetColumnHeaders().Length,
            tableCache.RowOrColumnMajor,
            tableCache.GetColumnHeaders().Length,
            tableCache.GetRowHeaders().Length,
            tableCache.RowCount,
            tableCache.ColumnCount,
            table.GetItem(0, 0) == live,
            item.Current.Row,
            item.Current.Column,
            item.Current.RowSpan,
            item.Current.ColumnSpan,
            item.Current.ContainingGrid == live,
            item.Current.GetRowHeaderItems().Length,
            item.Current.GetColumnHeaderItems().Length,
            itemCache.GetRowHeaderItems().Length,
            itemCache.GetColumnHeaderItems().Length,
            itemCache.Row + itemCache.Column + itemCache.RowSpan + itemCache.ColumnSpan,
            itemCache.ContainingGrid == live);

        await Assert.That(result).IsEqualTo("3|4|ColumnMajor|3|2|ColumnMajor|2|3|3|4|True|1|2|2|3|True|1|0|1|0|8|True");
    }

    /// <summary>Verifies the multiple view pattern.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SwitchesViews()
    {
        var fake = new FakePatternElement();
        var (live, cached) = Elements(fake, MultipleViewPattern.Pattern);
        var pattern = (MultipleViewPattern)live.GetCurrentPattern(MultipleViewPattern.Pattern);
        pattern.SetCurrentView(FakePatternElement.ViewOther);
        var snapshot = ((MultipleViewPattern)cached.GetCachedPattern(MultipleViewPattern.Pattern)).Cached;
        var result = UiaFind.Join(
            fake.Calls,
            pattern.GetViewName(FakePatternElement.ViewCurrent),
            pattern.Current.CurrentView,
            string.Join('+', pattern.Current.GetSupportedViews()),
            snapshot.CurrentView,
            string.Join('+', snapshot.GetSupportedViews()));

        await Assert.That(result).IsEqualTo("view:9|view7|7|7+9|7|7+9");
    }

    /// <summary>Verifies the scroll pattern and the scroll item pattern.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task Scrolls()
    {
        var fake = new FakePatternElement();
        var (live, cached) = Elements(fake, ScrollPattern.Pattern, ScrollItemPattern.Pattern);
        var scroll = (ScrollPattern)live.GetCurrentPattern(ScrollPattern.Pattern);
        scroll.Scroll(ScrollAmount.LargeIncrement, ScrollAmount.SmallDecrement);
        scroll.ScrollHorizontal(ScrollAmount.SmallIncrement);
        scroll.ScrollVertical(ScrollAmount.LargeDecrement);
        scroll.SetScrollPercent(GoodPercent, ScrollPattern.NoScroll);
        ((ScrollItemPattern)live.GetCurrentPattern(ScrollItemPattern.Pattern)).ScrollIntoView();
        var snapshot = ((ScrollPattern)cached.GetCachedPattern(ScrollPattern.Pattern)).Cached;
        var result = UiaFind.Join(
            fake.Calls,
            scroll.Current.HorizontalScrollPercent,
            scroll.Current.VerticalScrollPercent,
            scroll.Current.HorizontalViewSize,
            scroll.Current.VerticalViewSize,
            scroll.Current.HorizontallyScrollable,
            scroll.Current.VerticallyScrollable,
            snapshot.HorizontalScrollPercent + snapshot.VerticalScrollPercent,
            snapshot.HorizontalViewSize + snapshot.VerticalViewSize,
            snapshot.HorizontallyScrollable,
            snapshot.VerticallyScrollable,
            UiaFind.Throws<ArgumentOutOfRangeException, ScrollPattern>(static s => s.SetScrollPercent(BadPercent, 0), scroll),
            UiaFind.Throws<ArgumentOutOfRangeException, ScrollPattern>(static s => s.SetScrollPercent(0, NegativePercent), scroll));

        await Assert.That(result).IsEqualTo(
            "scroll:LargeIncrement,SmallDecrement,scroll:SmallIncrement,NoAmount,scroll:NoAmount,LargeDecrement,percent:30,-1,into-view|25|50|40|60|True|False|75|100|True|False|True|True");
    }

    /// <summary>Verifies the selection item pattern.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectsItems()
    {
        var fake = new FakePatternElement();
        var (live, cached) = Elements(fake, SelectionItemPattern.Pattern);
        var pattern = (SelectionItemPattern)live.GetCurrentPattern(SelectionItemPattern.Pattern);
        pattern.Select();
        pattern.AddToSelection();
        pattern.RemoveFromSelection();
        var snapshot = ((SelectionItemPattern)cached.GetCachedPattern(SelectionItemPattern.Pattern)).Cached;
        var result = UiaFind.Join(fake.Calls, pattern.Current.IsSelected, pattern.Current.SelectionContainer == live, snapshot.IsSelected, snapshot.SelectionContainer == live);

        await Assert.That(result).IsEqualTo("select,add,remove|True|True|True|True");
    }

    /// <summary>Verifies the synchronized input, virtualized item and item container patterns.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CallsTheOperationOnlyPatterns()
    {
        var fake = new FakePatternElement();
        var (live, _) = Elements(fake, SynchronizedInputPattern.Pattern);
        ((SynchronizedInputPattern)live.GetCurrentPattern(SynchronizedInputPattern.Pattern)).StartListening(SynchronizedInputType.KeyDown);
        ((SynchronizedInputPattern)live.GetCurrentPattern(SynchronizedInputPattern.Pattern)).Cancel();
        ((VirtualizedItemPattern)live.GetCurrentPattern(VirtualizedItemPattern.Pattern)).Realize();
        var container = (ItemContainerPattern)live.GetCurrentPattern(ItemContainerPattern.Pattern);
        var found = container.FindItemByProperty(null, AutomationElement.NameProperty, "x");
        var again = container.FindItemByProperty(live, AutomationElement.NameProperty, "y");
        var nullRefused = UiaFind.Throws<ArgumentNullException, ItemContainerPattern>(static c => c.FindItemByProperty(null, null!, "x"), container);
        var result = UiaFind.Join(fake.Calls, found == live, again == live, nullRefused);

        var nameId = AutomationElementIdentifiers.NameProperty.Id;

        await Assert.That(result).IsEqualTo($"listen:KeyDown,cancel,realize,find:True,{nameId},x,find:False,{nameId},y|True|True|True");
    }

    /// <summary>Verifies the transform pattern.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TransformsAnElement()
    {
        var fake = new FakePatternElement();
        var (live, cached) = Elements(fake, TransformPattern.Pattern);
        var pattern = (TransformPattern)live.GetCurrentPattern(TransformPattern.Pattern);
        pattern.Move(Coordinate, Coordinate);
        pattern.Resize(Length, Length);
        pattern.Rotate(Angle);
        var snapshot = ((TransformPattern)cached.GetCachedPattern(TransformPattern.Pattern)).Cached;
        var result = UiaFind.Join(fake.Calls, pattern.Current.CanMove, pattern.Current.CanResize, pattern.Current.CanRotate, snapshot.CanMove, snapshot.CanResize, snapshot.CanRotate);

        await Assert.That(result).IsEqualTo("move:15,15,resize:80,80,rotate:45|True|False|True|True|False|True");
    }

    /// <summary>Verifies the window pattern.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ControlsAWindow()
    {
        var fake = new FakePatternElement();
        var (live, cached) = Elements(fake, WindowPattern.Pattern);
        var pattern = (WindowPattern)live.GetCurrentPattern(WindowPattern.Pattern);
        pattern.SetWindowVisualState(WindowVisualState.Minimized);
        var idle = pattern.WaitForInputIdle(WaitTime);
        pattern.Close();
        var snapshot = ((WindowPattern)cached.GetCachedPattern(WindowPattern.Pattern)).Cached;
        var result = UiaFind.Join(
            fake.Calls,
            idle,
            pattern.Current.CanMaximize,
            pattern.Current.CanMinimize,
            pattern.Current.IsModal,
            pattern.Current.IsTopmost,
            pattern.Current.WindowVisualState,
            pattern.Current.WindowInteractionState,
            snapshot.CanMaximize,
            snapshot.CanMinimize,
            snapshot.IsModal,
            snapshot.IsTopmost,
            snapshot.WindowVisualState,
            snapshot.WindowInteractionState,
            UiaFind.Throws<ArgumentOutOfRangeException, WindowPattern>(static w => w.WaitForInputIdle(-1), pattern));

        await Assert.That(result).IsEqualTo("state:Minimized,idle:10,close|True|True|False|True|True|Maximized|BlockedByModalWindow|True|False|True|True|Maximized|BlockedByModalWindow|True");
    }

    /// <summary>Creates the live element of a provider and a copy that cached patterns.</summary>
    /// <param name="fake">The provider.</param>
    /// <param name="patterns">The patterns to cache.</param>
    /// <returns>The live element and the cached element.</returns>
    private static (AutomationElement Live, AutomationElement Cached) Elements(FakePatternElement fake, params AutomationPattern[] patterns)
    {
        var live = AutomationElement.FromLocalProvider(fake);
        var request = new CacheRequest();
        foreach (var pattern in patterns)
        {
            request.Add(pattern);
        }

        return (live, live.GetUpdatedCache(request));
    }
}
