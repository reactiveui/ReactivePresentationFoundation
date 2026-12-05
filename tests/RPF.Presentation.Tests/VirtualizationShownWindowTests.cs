// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the list controls with their theme templates realize only the containers of the viewport and the cache for 100,000 items in a shown window, while scrolling.</summary>
[NotInParallel]
public sealed class VirtualizationShownWindowTests
{
    /// <summary>The number of items of the lists.</summary>
    private const int ItemCount = 100_000;

    /// <summary>The width of the window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 300;

    /// <summary>The most containers a list may hold while it is laid out or after its clean-up ran: the viewport and its cache.</summary>
    private const int RealizedLimit = 100;

    /// <summary>The height of the combo box, which leaves the screen of the test host room for its drop-down.</summary>
    private const double ComboHeight = 20;

    /// <summary>The width of the combo box, which is narrower than the screen of the test host.</summary>
    private const double ComboWidth = 150;

    /// <summary>The largest height of the drop-down, which fits below the combo box on the screen of the test host, so the popup does not restrict it.</summary>
    private const double DropDownHeight = 100;

    /// <summary>The divisor that gives the middle of an extent.</summary>
    private const double Halves = 2;

    /// <summary>The tolerance for scroll offsets.</summary>
    private const double OffsetTolerance = 1;

    /// <summary>The cache before and after the viewport, counted in items, of the cache scenarios.</summary>
    private const int CacheItems = 5;

    /// <summary>The cache before and after the viewport, counted in pixels, of the cache scenarios.</summary>
    private const double CachePixels = 100;

    /// <summary>The most containers a list may hold with a cache of a page before and a page after the viewport, which is the default of a tree view, and containers waiting for clean-up.</summary>
    private const int PageCacheLimit = 200;

    /// <summary>The items of the lists.</summary>
    private static readonly List<int> Items = CreateItems();

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies deterministic text dimensions.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies a list box holds a bounded number of containers at the first layout and while it scrolls by a page, to the middle and to the end.</summary>
    /// <param name="mode">The virtualization mode.</param>
    /// <param name="unit">The scroll unit.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(VirtualizationMode.Standard, ScrollUnit.Item)]
    [Arguments(VirtualizationMode.Recycling, ScrollUnit.Item)]
    [Arguments(VirtualizationMode.Standard, ScrollUnit.Pixel)]
    [Arguments(VirtualizationMode.Recycling, ScrollUnit.Pixel)]
    public async Task ListBoxRealizesOnlyTheContainersInView(VirtualizationMode mode, ScrollUnit unit)
    {
        var counts = await PopupTests.OnUiThread(_ =>
        {
            var list = new ListBox { ItemsSource = Items };
            VirtualizingPanel.SetVirtualizationMode(list, mode);
            VirtualizingPanel.SetScrollUnit(list, unit);
            return Scroll(list, list, typeof(ListBoxItem));
        });

        await AssertBounded(counts, RealizedLimit);
    }

    /// <summary>Verifies the cache before and after the viewport bounds the containers for each cache unit.</summary>
    /// <param name="unit">The cache unit.</param>
    /// <param name="cache">The cache before and after the viewport.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(VirtualizationCacheLengthUnit.Item, CacheItems)]
    [Arguments(VirtualizationCacheLengthUnit.Pixel, CachePixels)]
    [Arguments(VirtualizationCacheLengthUnit.Page, 1)]
    public async Task ListBoxCacheLengthBoundsTheContainers(VirtualizationCacheLengthUnit unit, double cache)
    {
        var counts = await PopupTests.OnUiThread(_ =>
        {
            var list = new ListBox { ItemsSource = Items };
            VirtualizingPanel.SetCacheLengthUnit(list, unit);
            VirtualizingPanel.SetCacheLength(list, new(cache, cache));
            return Scroll(list, list, typeof(ListBoxItem));
        });

        await AssertBounded(counts, unit == VirtualizationCacheLengthUnit.Page ? PageCacheLimit : RealizedLimit);
    }

    /// <summary>Verifies a list view holds a bounded number of containers while it scrolls.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListViewRealizesOnlyTheContainersInView()
    {
        var counts = await PopupTests.OnUiThread(static _ =>
        {
            var list = new ListView { ItemsSource = Items };
            return Scroll(list, list, typeof(ListViewItem));
        });

        await AssertBounded(counts, RealizedLimit);
    }

    /// <summary>Verifies a virtualizing tree view holds a bounded number of containers while it scrolls.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TreeViewRealizesOnlyTheContainersInView()
    {
        var counts = await PopupTests.OnUiThread(static _ =>
        {
            var tree = new TreeView { ItemsSource = Items };
            VirtualizingPanel.SetIsVirtualizing(tree, true);
            return Scroll(tree, tree, typeof(TreeViewItem));
        });

        await AssertBounded(counts, PageCacheLimit);
    }

    /// <summary>Verifies the drop-down of a combo box with a virtualizing stack panel holds a bounded number of containers while it scrolls.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComboBoxDropDownRealizesOnlyTheContainersInView()
    {
        var counts = await PopupTests.OnUiThread(static _ =>
        {
            var combo = CreateVirtualizingCombo();
            var window = new Window { Content = combo, Width = WindowWidth, Height = WindowHeight };
            window.Show();
            combo.IsDropDownOpen = true;
            window.UpdateLayout();
            var result = Scroll(combo, FindDropDownRoot(combo), typeof(ComboBoxItem), window);
            combo.IsDropDownOpen = false;
            window.Close();
            return result;
        });

        await AssertBounded(counts, RealizedLimit);
    }

    /// <summary>Verifies scrolling a virtualizing list to its end through the scroll viewer reaches the last item.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScrollToEndReachesTheLastItem()
    {
        var counts = await PopupTests.OnUiThread(static _ =>
        {
            var list = new ListBox { ItemsSource = Items };
            return Scroll(list, list, typeof(ListBoxItem), settleSteps: false);
        });

        await Assert.That(counts.EndFailure).IsEqualTo(string.Empty);
        await Assert.That(counts.LastRealized).IsTrue();
        await Assert.That(counts.EndOffset).IsGreaterThan(counts.Extent / Halves);
    }

    /// <summary>Verifies an infinite offset set on a virtualizing stack panel scrolls to the end and publishes a finite offset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnInfiniteOffsetScrollsToTheEnd()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var list = new ListBox { ItemsSource = Items };
            var window = new Window { Content = list, Width = WindowWidth, Height = WindowHeight };
            window.Show();
            window.UpdateLayout();
            var viewer = FindScrollViewer(list)!;
            var panel = (VirtualizingStackPanel)FindItemsHost(list)!;
            panel.SetVerticalOffset(double.PositiveInfinity);
            var immediate = panel.VerticalOffset;
            window.UpdateLayout();
            var state = (Immediate: immediate, Offset: panel.VerticalOffset, Extent: panel.ExtentHeight, Viewport: panel.ViewportHeight, Viewer: viewer.VerticalOffset);
            window.Close();
            return state;
        });

        await Assert.That(double.IsFinite(result.Immediate)).IsTrue();
        await Assert.That(result.Offset).IsEqualTo(result.Extent - result.Viewport).Within(OffsetTolerance);
        await Assert.That(result.Viewer).IsEqualTo(result.Offset).Within(OffsetTolerance);
    }

    /// <summary>Checks the counts a scenario recorded.</summary>
    /// <param name="counts">The counts.</param>
    /// <param name="limit">The most containers allowed at any step.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertBounded(ScrollCounts counts, int limit)
    {
        await Assert.That(counts.First).IsGreaterThan(0);
        await Assert.That(counts.First).IsLessThan(limit);
        await Assert.That(counts.Page).IsLessThan(limit);
        await Assert.That(counts.Middle).IsLessThan(limit);
        await Assert.That(counts.End).IsLessThan(limit);
        await Assert.That(counts.EndFailure).IsEqualTo(string.Empty);
        await Assert.That(counts.LastRealized).IsTrue();
        await Assert.That(Math.Abs(counts.EndOffset - (counts.Extent - counts.Viewport))).IsLessThan(OffsetTolerance)
            .Because($"the end offset {counts.EndOffset} is the extent {counts.Extent} less the viewport {counts.Viewport}");
    }

    /// <summary>Creates a combo box whose drop-down hosts the items in a virtualizing stack panel, which a combo box does not have by default, as WPF.</summary>
    /// <returns>The combo box.</returns>
    private static ComboBox CreateVirtualizingCombo()
    {
        FrameworkElementFactoryTypeRegistry.Register(typeof(VirtualizingStackPanel));
        return new()
        {
            ItemsSource = Items,
            ItemsPanel = new(new(typeof(VirtualizingStackPanel))),
            Height = ComboHeight,
            Width = ComboWidth,
            MaxDropDownHeight = DropDownHeight,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
    }

    /// <summary>Creates the items of the lists.</summary>
    /// <returns>The items.</returns>
    private static List<int> CreateItems()
    {
        var items = new List<int>(ItemCount);
        for (var index = 0; index < ItemCount; index++)
        {
            items.Add(index);
        }

        return items;
    }

    /// <summary>Shows a control in a window, then scrolls it by a page, to the middle and to the end, counting its containers after each step and its clean-up.</summary>
    /// <param name="control">The items control.</param>
    /// <param name="root">The element whose visual tree holds the scroll viewer and the containers.</param>
    /// <param name="container">The type of the containers.</param>
    /// <param name="shown">The window that shows the control, or null to show it in a new window.</param>
    /// <param name="settleSteps">Whether the clean-up of the virtualized containers runs after each scroll step; false scrolls on while it is pending.</param>
    /// <returns>The counts.</returns>
    private static ScrollCounts Scroll(ItemsControl control, DependencyObject root, Type container, Window? shown = null, bool settleSteps = true)
    {
        var window = shown ?? new Window { Content = control, Width = WindowWidth, Height = WindowHeight };
        if (shown is null)
        {
            window.Show();
        }

        window.UpdateLayout();
        var viewer = FindScrollViewer(root) ?? throw new InvalidOperationException("The list has no scroll viewer.");
        var first = CountContainers(root, container);
        var page = Step(window, viewer, root, container, settleSteps, static viewer => viewer.PageDown());
        var middle = Step(window, viewer, root, container, settleSteps, static viewer => viewer.ScrollToVerticalOffset(viewer.ExtentHeight / Halves));
        var failure = string.Empty;
        try
        {
            viewer.ScrollToEnd();
            window.UpdateLayout();
        }
        catch (ArgumentException exception)
        {
            failure = exception.ToString();
        }

        Settle(window);
        var end = CountContainers(root, container);
        var last = control.ItemContainerGenerator.ContainerFromIndex(control.Items.Count - 1) is not null;
        if (shown is null)
        {
            window.Close();
        }

        return new(first, page, middle, end, last, viewer.VerticalOffset, viewer.ExtentHeight, viewer.ViewportHeight, failure);
    }

    /// <summary>Runs a scroll command, lays the window out and lets the clean-up run.</summary>
    /// <param name="window">The window.</param>
    /// <param name="viewer">The scroll viewer.</param>
    /// <param name="root">The root of the containers.</param>
    /// <param name="container">The type of the containers.</param>
    /// <param name="settle">Whether the clean-up runs after the command.</param>
    /// <param name="command">The command.</param>
    /// <returns>The number of containers after the step and its clean-up.</returns>
    private static int Step(Window window, ScrollViewer viewer, DependencyObject root, Type container, bool settle, Action<ScrollViewer> command)
    {
        command(viewer);
        window.UpdateLayout();
        if (settle)
        {
            Settle(window);
        }

        return CountContainers(root, container);
    }

    /// <summary>Lets the background clean-up of the virtualized containers run, and lays the window out again.</summary>
    /// <param name="window">The window.</param>
    private static void Settle(Window window)
    {
        window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
        window.UpdateLayout();
    }

    /// <summary>Counts the containers of a type in a visual tree.</summary>
    /// <param name="root">The root.</param>
    /// <param name="container">The type of the containers.</param>
    /// <returns>The number of containers.</returns>
    private static int CountContainers(DependencyObject root, Type container)
    {
        var count = container.IsInstanceOfType(root) ? 1 : 0;
        var children = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < children; index++)
        {
            count += CountContainers(VisualTreeHelper.GetChild(root, index), container);
        }

        return count;
    }

    /// <summary>Finds the first scroll viewer in a visual tree.</summary>
    /// <param name="root">The root.</param>
    /// <returns>The scroll viewer, or null.</returns>
    private static ScrollViewer? FindScrollViewer(DependencyObject root)
    {
        if (root is ScrollViewer viewer)
        {
            return viewer;
        }

        var children = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < children; index++)
        {
            if (FindScrollViewer(VisualTreeHelper.GetChild(root, index)) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Finds the panel that hosts the containers of a list.</summary>
    /// <param name="root">The root.</param>
    /// <returns>The panel, or null.</returns>
    private static Panel? FindItemsHost(DependencyObject root)
    {
        if (root is Panel { IsItemsHost: true } panel)
        {
            return panel;
        }

        var children = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < children; index++)
        {
            if (FindItemsHost(VisualTreeHelper.GetChild(root, index)) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Finds the top of the visual tree of the drop-down of an open combo box from its first container.</summary>
    /// <param name="combo">The combo box.</param>
    /// <returns>The root of the drop-down.</returns>
    private static DependencyObject FindDropDownRoot(ComboBox combo)
    {
        DependencyObject? current = combo.ItemContainerGenerator.ContainerFromIndex(0);
        var top = current ?? combo;
        while (current is Visual)
        {
            top = current;
            current = VisualTreeHelper.GetParent(current);
        }

        return top;
    }

    /// <summary>The numbers of containers of a scrolling scenario and the state at its end.</summary>
    /// <param name="First">The containers after the first layout.</param>
    /// <param name="Page">The containers after scrolling by a page.</param>
    /// <param name="Middle">The containers after scrolling to the middle.</param>
    /// <param name="End">The containers after scrolling to the end.</param>
    /// <param name="LastRealized">Whether the last item has a container at the end.</param>
    /// <param name="EndOffset">The vertical offset at the end.</param>
    /// <param name="Extent">The extent at the end.</param>
    /// <param name="Viewport">The viewport at the end.</param>
    /// <param name="EndFailure">The message of the exception that scrolling to the end threw, or an empty string.</param>
    private readonly record struct ScrollCounts(
        int First,
        int Page,
        int Middle,
        int End,
        bool LastRealized,
        double EndOffset,
        double Extent,
        double Viewport,
        string EndFailure);
}
