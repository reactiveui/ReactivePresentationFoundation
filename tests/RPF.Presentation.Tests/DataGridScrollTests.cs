// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the horizontal scrolling of a data grid, its frozen columns and the column virtualization.</summary>
[NotInParallel]
public sealed class DataGridScrollTests
{
    /// <summary>The width of a column.</summary>
    private const double ColumnWidth = 100;

    /// <summary>The width of a grid.</summary>
    private const double GridWidth = 300;

    /// <summary>The height of a grid.</summary>
    private const double GridHeight = 150;

    /// <summary>The number of columns of a wide grid.</summary>
    private const int WideColumnCount = 40;

    /// <summary>A horizontal offset that is not a multiple of a column width.</summary>
    private const double PartialOffset = 150;

    /// <summary>The number of rows of a test grid.</summary>
    private const int RowCount = 3;

    /// <summary>The divisor that halves a size or a count.</summary>
    private const int Half = 2;

    /// <summary>The fewest cells a viewport of three columns realizes.</summary>
    private const int Three = 3;

    /// <summary>The distance below which two positions are the same.</summary>
    private const double Tolerance = 0.01;

    /// <summary>The left margin a test gives its group containers.</summary>
    private const double GroupIndent = 20;

    /// <summary>The text measurer restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs a deterministic text measurer.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the preceding text measurer.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A grid that is wider than its viewport can scroll horizontally.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GridWiderThanItsViewportScrollsHorizontally()
    {
        var grid = CreateGrid(WideColumnCount, false);
        var viewer = Find<ScrollViewer>(grid)!;

        await Assert.That(viewer.ScrollableWidth).IsGreaterThan(0);
        await Assert.That(viewer.ViewportWidth).IsLessThanOrEqualTo(GridWidth);
    }

    /// <summary>The headers and the cells move together when the grid scrolls.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeadersAndCellsShareTheHorizontalOffset()
    {
        var grid = CreateGrid(WideColumnCount, false);
        var before = HeaderLeft(grid, 0) - CellLeft(grid, 0, 0);

        Scroll(grid, PartialOffset);

        await Assert.That(HeaderLeft(grid, 0)).IsEqualTo(CellLeft(grid, 0, 0)).Within(Tolerance);
        await Assert.That(before).IsEqualTo(0).Within(Tolerance);
        await Assert.That(HeaderLeft(grid, Three) - HeaderLeft(grid, Half)).IsEqualTo(ColumnWidth).Within(Tolerance);
    }

    /// <summary>The frozen column stays where it is and the next column is clipped behind it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FrozenColumnStaysInPlace()
    {
        var grid = CreateGrid(WideColumnCount, false);
        grid.FrozenColumnCount = 1;
        Layout(grid);
        var frozenBefore = CellLeft(grid, 0, 0);

        Scroll(grid, ColumnWidth / Half);

        await Assert.That(CellLeft(grid, 0, 0)).IsEqualTo(frozenBefore).Within(Tolerance);
        await Assert.That(HeaderLeft(grid, 0)).IsEqualTo(frozenBefore).Within(Tolerance);
        var scrolled = RealizedCells(grid, 0);
        await Assert.That(scrolled.Exists(static cell => cell.Clip is not null)).IsTrue();
    }

    /// <summary>With column virtualization only the cells of the columns in view are realized.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ColumnVirtualizationRealizesTheColumnsInView()
    {
        var grid = CreateGrid(WideColumnCount, true);
        var cells = RealizedCells(grid, 0);

        await Assert.That(cells.Count).IsLessThan(WideColumnCount);
        await Assert.That(cells.Count).IsGreaterThanOrEqualTo(Three);
        await Assert.That(cells.Exists(cell => ReferenceEquals(cell.Column, grid.Columns[0]))).IsTrue();
        await Assert.That(cells.Exists(cell => ReferenceEquals(cell.Column, grid.Columns[WideColumnCount - 1]))).IsFalse();
        await Assert.That(RealizedHeaders(grid).Count).IsLessThan(WideColumnCount);
    }

    /// <summary>Scrolling to the end realizes the last columns and releases the first.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScrollingRealizesTheCellsThatComeIntoView()
    {
        var grid = CreateGrid(WideColumnCount, true);
        var viewer = Find<ScrollViewer>(grid)!;

        Scroll(grid, viewer.ScrollableWidth);
        var cells = RealizedCells(grid, 0);

        await Assert.That(cells.Exists(cell => ReferenceEquals(cell.Column, grid.Columns[WideColumnCount - 1]))).IsTrue();
        await Assert.That(cells.Exists(cell => ReferenceEquals(cell.Column, grid.Columns[0]))).IsFalse();
        await Assert.That(CellLeft(grid, 0, WideColumnCount - 1)).IsLessThan(GridWidth);
    }

    /// <summary>Frozen columns stay realized while the grid scrolls.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FrozenCellsStayRealizedWhenVirtualizing()
    {
        var grid = CreateGrid(WideColumnCount, true);
        grid.FrozenColumnCount = 1;
        Layout(grid);
        var viewer = Find<ScrollViewer>(grid)!;

        Scroll(grid, viewer.ScrollableWidth);
        var cells = RealizedCells(grid, 0);

        await Assert.That(cells.Exists(cell => ReferenceEquals(cell.Column, grid.Columns[0]))).IsTrue();
        await Assert.That(cells.Exists(cell => ReferenceEquals(cell.Column, grid.Columns[WideColumnCount - 1]))).IsTrue();
    }

    /// <summary>ScrollIntoView with an item and a column scrolls to and realizes the cell.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScrollIntoViewRealizesTheCell()
    {
        var grid = CreateGrid(WideColumnCount, true);
        var item = ((Person[])grid.ItemsSource!)[1];
        var column = grid.Columns[WideColumnCount / Half];

        grid.ScrollIntoView(item, column);
        var cells = RealizedCells(grid, 1);
        var cell = cells.Find(candidate => ReferenceEquals(candidate.Column, column));

        await Assert.That(cell).IsNotNull();
        await Assert.That(Find<ScrollViewer>(grid)!.HorizontalOffset).IsGreaterThan(0);
        await Assert.That(CellLeft(grid, 1, WideColumnCount / Half)).IsGreaterThanOrEqualTo(0);
        await Assert.That(CellLeft(grid, 1, WideColumnCount / Half) + ColumnWidth).IsLessThanOrEqualTo(GridWidth + Tolerance);
    }

    /// <summary>ScrollIntoView without an item scrolls horizontally, and without a column it only scrolls vertically.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScrollIntoViewAcceptsNullArguments()
    {
        var grid = CreateGrid(WideColumnCount, false);
        var viewer = Find<ScrollViewer>(grid)!;

        grid.ScrollIntoView(null!, grid.Columns[WideColumnCount - 1]);
        var horizontal = viewer.HorizontalOffset;
        grid.ScrollIntoView(((Person[])grid.ItemsSource!)[0], null!);

        await Assert.That(horizontal).IsGreaterThan(0);
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(horizontal);
        await Assert.That(() => grid.ScrollIntoView(null!, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>The cell that is edited stays realized when it scrolls out of view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EditedCellStaysRealized()
    {
        var grid = CreateGrid(WideColumnCount, true);
        var item = ((Person[])grid.ItemsSource!)[0];
        grid.CurrentCell = new(item, grid.Columns[0]);

        var began = grid.BeginEdit();
        Scroll(grid, Find<ScrollViewer>(grid)!.ScrollableWidth);
        var cell = RealizedCells(grid, 0).Find(candidate => ReferenceEquals(candidate.Column, grid.Columns[0]));

        await Assert.That(began).IsTrue();
        await Assert.That(cell).IsNotNull();
        await Assert.That(cell!.IsEditing).IsTrue();
    }

    /// <summary>The selection of a cell survives the release and the realization of the cell.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectionSurvivesRealization()
    {
        var grid = CreateGrid(WideColumnCount, true);
        grid.SelectionUnit = DataGridSelectionUnit.Cell;
        grid.SelectionMode = DataGridSelectionMode.Extended;
        grid.SelectAllCells();
        var viewer = Find<ScrollViewer>(grid)!;

        Scroll(grid, viewer.ScrollableWidth);
        var released = RealizedCells(grid, 0).Exists(cell => ReferenceEquals(cell.Column, grid.Columns[0]));
        Scroll(grid, 0);
        var cell = RealizedCells(grid, 0).Find(candidate => ReferenceEquals(candidate.Column, grid.Columns[0]));

        await Assert.That(released).IsFalse();
        await Assert.That(cell).IsNotNull();
        await Assert.That(cell!.IsSelected).IsTrue();
    }

    /// <summary>Switching column virtualization on and off changes how many cells are realized.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VirtualizationCanBeSwitchedAtRuntime()
    {
        var grid = CreateGrid(WideColumnCount, false);
        var all = RealizedCells(grid, 0).Count;

        grid.EnableColumnVirtualization = true;
        Layout(grid);
        var some = RealizedCells(grid, 0).Count;
        grid.EnableColumnVirtualization = false;
        Layout(grid);
        var again = RealizedCells(grid, 0).Count;

        await Assert.That(all).IsEqualTo(WideColumnCount);
        await Assert.That(some).IsLessThan(WideColumnCount);
        await Assert.That(again).IsEqualTo(WideColumnCount);
    }

    /// <summary>The standard virtualization mode removes the cells that leave the view, and recycling reuses them.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VirtualizationModesRealizeTheSameColumns()
    {
        var recycling = CreateGrid(WideColumnCount, true);
        var standard = CreateGrid(WideColumnCount, true, VirtualizationMode.Standard);

        Scroll(recycling, PartialOffset);
        Scroll(standard, PartialOffset);

        await Assert.That(RealizedCells(standard, 0).Count).IsEqualTo(RealizedCells(recycling, 0).Count);
        await Assert.That(RealizedCells(standard, 0).Exists(cell => ReferenceEquals(cell.Column, standard.Columns[0]))).IsFalse();
    }

    /// <summary>Only rows owned by the requested root expose providers, including virtualized columns.</summary>
    /// <param name="mode">The container virtualization mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(VirtualizationMode.Standard)]
    [Arguments(VirtualizationMode.Recycling)]
    public async Task VirtualizedCellPeerRealizesItsCell(VirtualizationMode mode)
    {
        var host = new WindowInteropHandleTests.Win32Host { Handle = new(WideColumnCount) };
        var result = await WindowInteropHandleTests.RunWithHost(host, (window, _) =>
        {
            var grid = CreateGrid(WideColumnCount, true, mode);
            window.Content = VisualTreeHelper.GetParent(grid);
            window.Show();
            window.UpdateLayout();
            var peer = (DataGridAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(grid)!;
            var row = (IItemContainerProvider)peer.GetChildren().Find(static child => child is DataGridItemAutomationPeer)!;
            var manual = (IItemContainerProvider)new DataGridItemAutomationPeer(grid.Items[0]!, peer);
            var disconnected = row.FindItemByProperty(null, 0, null);
            var gridProvider = (IGridProvider)peer;
            var beforeRequest = gridProvider.GetItem(0, WideColumnCount - 1);
            var root = AutomationInteropProvider.HostProviderFromHandle(host.Handle);
            var first = row.FindItemByProperty(null, 0, null);
            var foreign = row.FindItemByProperty(root, 0, null);
            var unowned = manual.FindItemByProperty(null, 0, null);
            var last = first;
            var count = 0;
            while (last is not null)
            {
                count++;
                if (count == WideColumnCount)
                {
                    break;
                }

                last = row.FindItemByProperty(last, 0, null);
            }

            var end = row.FindItemByProperty(last, 0, null);
            var cell = gridProvider.GetItem(0, WideColumnCount - 1)!;
            var before = RealizedCells(grid, 0).Exists(c => ReferenceEquals(c.Column, grid.Columns[WideColumnCount - 1]));
            ((IVirtualizedItemProvider)cell.GetPatternProvider(VirtualizedItemPatternIdentifiers.Pattern.Id)!).Realize();
            var after = RealizedCells(grid, 0).Exists(c => ReferenceEquals(c.Column, grid.Columns[WideColumnCount - 1]));
            return (disconnected, beforeRequest, root, first, foreign, unowned, count, last, cell, end, before, after);
        });

        await Assert.That(result.disconnected).IsNull();
        await Assert.That(result.beforeRequest).IsNull();
        await Assert.That(result.root).IsNotNull();
        await Assert.That(result.first).IsNotNull();
        await Assert.That(result.foreign).IsSameReferenceAs(result.first);
        await Assert.That(result.unowned).IsNull();
        await Assert.That(result.count).IsEqualTo(WideColumnCount);
        await Assert.That(result.last).IsSameReferenceAs(result.cell);
        await Assert.That(result.end).IsNull();
        await Assert.That(result.before).IsFalse();
        await Assert.That(result.after).IsTrue();
    }

    /// <summary>Row searches accept the WPF property identifiers independently of provider connectivity.</summary>
    /// <param name="propertyId">The supported UI Automation property identifier.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(30_003)]
    [Arguments(30_005)]
    [Arguments(30_011)]
    [Arguments(30_079)]
    public async Task RowItemSearchAcceptsSupportedProperties(int propertyId)
    {
        var grid = CreateGrid(WideColumnCount, true);
        var gridPeer = (DataGridAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(grid)!;
        var item = ((Person[])grid.ItemsSource!)[0];
        var search = (IItemContainerProvider)new DataGridItemAutomationPeer(item, gridPeer);

        // An unmatched value verifies property acceptance without requiring a connected provider.
        await Assert.That(search.FindItemByProperty(null, propertyId, new())).IsNull();
        _ = search.FindItemByProperty(null, propertyId, null);
    }

    /// <summary>Unsupported properties retain the WPF exception contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RowItemSearchRejectsUnsupportedProperty()
    {
        var grid = CreateGrid(WideColumnCount, true);
        var gridPeer = (DataGridAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(grid)!;
        var item = ((Person[])grid.ItemsSource!)[0];
        var search = (IItemContainerProvider)new DataGridItemAutomationPeer(item, gridPeer);

        await Assert.That(() => search.FindItemByProperty(null, System.Windows.Automation.AutomationElementIdentifiers.RuntimeIdProperty.Id, null)).Throws<ArgumentException>();
    }

    /// <summary>Searching the last row exposes its cells without scrolling it into view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OffscreenRowSearchReturnsCell()
    {
        const int TallRowCount = 100;
        var host = new WindowInteropHandleTests.Win32Host { Handle = new(TallRowCount) };
        var result = await WindowInteropHandleTests.RunWithHost(host, (window, _) =>
        {
            var grid = CreateGrid(WideColumnCount, true, rowCount: TallRowCount);
            window.Content = VisualTreeHelper.GetParent(grid);
            window.Show();
            window.UpdateLayout();
            var peer = (DataGridAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(grid)!;
            var root = AutomationInteropProvider.HostProviderFromHandle(host.Handle);
            var rows = (IItemContainerProvider)peer;
            IRawElementProviderSimple? row = null;
            for (var index = 0; index < TallRowCount; index++)
            {
                row = rows.FindItemByProperty(row, 0, null);
            }

            var search = (IItemContainerProvider)row!.GetPatternProvider(ItemContainerPatternIdentifiers.Pattern.Id)!;
            var first = search.FindItemByProperty(null, 0, null);
            var property = AutomationElementIdentifiers.ControlTypeProperty.Id;
            var matching = search.FindItemByProperty(null, property, first!.GetPropertyValue(property));
            var unmatched = search.FindItemByProperty(null, property, string.Empty);
            var end = rows.FindItemByProperty(row, 0, null);
            var cell = ((IGridProvider)peer).GetItem(TallRowCount - 1, 0);
            var container = grid.ItemContainerGenerator.ContainerFromIndex(TallRowCount - 1);
            return (root, first, matching, unmatched, end, cell, container);
        });

        await Assert.That(result.root).IsNotNull();
        await Assert.That(result.first).IsNotNull();
        await Assert.That(result.first).IsSameReferenceAs(result.cell);
        await Assert.That(result.matching).IsSameReferenceAs(result.first);
        await Assert.That(result.unmatched).IsNull();
        await Assert.That(result.end).IsNull();
        await Assert.That(result.container).IsNull();
    }

    /// <summary>Star columns share the viewport and leave nothing to scroll.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StarColumnsShareTheViewport()
    {
        var grid = CreateGrid(Three, true);
        foreach (var column in grid.Columns)
        {
            column.Width = new(1, DataGridLengthUnitType.Star);
        }

        Layout(grid);
        var viewer = Find<ScrollViewer>(grid)!;
        var total = 0.0;
        foreach (var column in grid.Columns)
        {
            total += column.ActualWidth;
        }

        await Assert.That(RealizedCells(grid, 0).Count).IsEqualTo(Three);
        await Assert.That(total).IsEqualTo(viewer.ViewportWidth - grid.CellsPanelHorizontalOffset).Within(Tolerance + 1);
        await Assert.That(viewer.ScrollableWidth).IsLessThanOrEqualTo(1);
    }

    /// <summary>A grouped grid computes the margin of the new item row, and an ungrouped grid leaves it zero.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NewItemMarginIsComputedForGroupedGrids()
    {
        var grid = CreateGrid(Three, false);
        var plain = grid.NewItemMargin;
        var view = new ListCollectionView(new List<Person> { new("A"), new("B") });
        view.GroupDescriptions.Add(new PropertyGroupDescription("Name"));
        grid.ItemsSource = view;
        Layout(grid);
        await grid.Dispatcher.InvokeAsync(static () => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
        Layout(grid);

        await Assert.That(plain).IsEqualTo(default(Thickness));
        await Assert.That(grid.IsGrouping).IsTrue();
        await Assert.That(grid.NewItemMargin.Top).IsEqualTo(0);
        await Assert.That(grid.NewItemMargin.Left).IsGreaterThanOrEqualTo(0);
    }

    /// <summary>The margin of the new item row grows by the indent that the group containers give their rows.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NewItemMarginFollowsTheIndentOfTheGroups()
    {
        var plain = await GroupedMarginAsync(0);
        var indented = await GroupedMarginAsync(GroupIndent);

        await Assert.That(indented - plain).IsEqualTo(GroupIndent).Within(Tolerance);
    }

    /// <summary>The margin of the new item row is the offset of the left edge of the first row from the scroll viewer in pixels, as WPF computes it, and has no other side.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NewItemMarginIsThePixelOffsetOfTheFirstRowInTheScrollViewer()
    {
        var grid = await GroupedGridAsync(GroupIndent);
        var viewer = Find<ScrollViewer>(grid)!;
        var row = (DataGridRow)grid.ItemContainerGenerator.ContainerFromIndex(0)!;
        var offset = row.TranslatePoint(default, viewer).X;

        await Assert.That(grid.NewItemMargin.Left).IsEqualTo(offset).Within(Tolerance);
        await Assert.That(grid.NewItemMargin.Left).IsGreaterThanOrEqualTo(GroupIndent - Tolerance);
        await Assert.That(grid.NewItemMargin.Top).IsEqualTo(0);
        await Assert.That(grid.NewItemMargin.Right).IsEqualTo(0);
        await Assert.That(grid.NewItemMargin.Bottom).IsEqualTo(0);
    }

    /// <summary>The headers and the cells still line up when the grid is scrolled in a right-to-left flow.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeadersAndCellsLineUpRightToLeft()
    {
        var grid = CreateGrid(WideColumnCount, true);
        grid.FlowDirection = FlowDirection.RightToLeft;
        Layout(grid);
        Scroll(grid, PartialOffset);
        var cell = RealizedCells(grid, 0)[0];
        var header = RealizedHeaders(grid).Find(candidate => ReferenceEquals(candidate.Column, cell.Column))!;

        await Assert.That(header.TranslatePoint(default, grid).X).IsEqualTo(cell.TranslatePoint(default, grid).X).Within(Tolerance);
        await Assert.That(cell.TranslatePoint(default, grid).X).IsLessThanOrEqualTo(GridWidth + ColumnWidth);
    }

    /// <summary>The resize grips of the headers are where the headers are when the grid is scrolled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResizeGripsFollowTheHeaders()
    {
        var grid = CreateGrid(WideColumnCount, false);
        Scroll(grid, PartialOffset);
        var header = RealizedHeaders(grid).Find(candidate => ReferenceEquals(candidate.Column, grid.Columns[Three]))!;
        var gripper = (Thumb)header.Template!.FindName("PART_RightHeaderGripper", header)!;
        var left = header.TranslatePoint(default, grid).X;
        var grip = gripper.TranslatePoint(new(gripper.ActualWidth / Half, 0), grid).X;

        await Assert.That(grip).IsGreaterThan(left);
        await Assert.That(grip).IsLessThanOrEqualTo(left + header.ActualWidth + Tolerance);
        await Assert.That(left).IsEqualTo(HeaderLeft(grid, Half) + ColumnWidth).Within(Tolerance);
    }

    /// <summary>The horizontal scroll bar visibility of the grid reaches the scroll viewer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HorizontalScrollBarVisibilityHidesTheBar()
    {
        var grid = CreateGrid(WideColumnCount, false);
        grid.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        Layout(grid);
        var viewer = Find<ScrollViewer>(grid)!;

        await Assert.That(viewer.HorizontalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Disabled);
        await Assert.That(viewer.ScrollableWidth).IsEqualTo(0);
    }

    /// <summary>Creates a laid out grid with columns of a fixed width.</summary>
    /// <param name="columns">The number of columns.</param>
    /// <param name="virtualize">Whether the columns are virtualized.</param>
    /// <param name="mode">The virtualization mode.</param>
    /// <param name="rowCount">The number of rows.</param>
    /// <returns>The grid.</returns>
    private static DataGrid CreateGrid(int columns, bool virtualize, VirtualizationMode mode = VirtualizationMode.Recycling, int rowCount = RowCount)
    {
        var grid = new DataGrid
        {
            AutoGenerateColumns = false,
            CanUserAddRows = false,
            Width = GridWidth,
            Height = GridHeight,
            EnableColumnVirtualization = virtualize,
        };
        VirtualizingPanel.SetVirtualizationMode(grid, mode);
        for (var index = 0; index < columns; index++)
        {
            grid.Columns.Add(new DataGridTextColumn { Header = $"C{index}", Binding = new Binding("Name"), Width = new(ColumnWidth) });
        }

        var items = new Person[rowCount];
        for (var index = 0; index < items.Length; index++)
        {
            items[index] = new($"Row{index}");
        }

        grid.ItemsSource = items;
        var host = new StackPanel();
        _ = host.Children.Add(grid);
        ItemsLayout.Run(host);
        ItemsLayout.Run(host);
        grid.UpdateLayout();
        ItemsLayout.Run(host);
        grid.UpdateLayout();
        return grid;
    }

    /// <summary>Groups a grid by name with group containers of a left margin and reads the left margin of the new item row.</summary>
    /// <param name="indent">The left margin of every group container.</param>
    /// <returns>The left of <see cref="DataGrid.NewItemMargin"/>.</returns>
    private static async Task<double> GroupedMarginAsync(double indent) => (await GroupedGridAsync(indent)).NewItemMargin.Left;

    /// <summary>Groups a grid by name with group containers of a left margin and waits until the margin of the new item row is computed.</summary>
    /// <param name="indent">The left margin of every group container.</param>
    /// <returns>The grid.</returns>
    private static async Task<DataGrid> GroupedGridAsync(double indent)
    {
        var grid = CreateGrid(Three, false);
        var style = new Style(typeof(GroupItem));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(indent, 0, 0, 0)));
        grid.GroupStyle.Add(new() { ContainerStyle = style });
        var view = new ListCollectionView(new List<Person> { new("A"), new("B") });
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Person.Name)));
        grid.ItemsSource = view;
        Layout(grid);
        await grid.Dispatcher.InvokeAsync(static () => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
        Layout(grid);
        await grid.Dispatcher.InvokeAsync(static () => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
        return grid;
    }

    /// <summary>Lays a grid out again.</summary>
    /// <param name="grid">The grid.</param>
    private static void Layout(DataGrid grid)
    {
        grid.InvalidateMeasure();
        ItemsLayout.Run((UIElement)VisualTreeHelper.GetParent(grid)!);
        ItemsLayout.Run((UIElement)VisualTreeHelper.GetParent(grid)!);
        grid.UpdateLayout();
        ItemsLayout.Run((UIElement)VisualTreeHelper.GetParent(grid)!);
        grid.UpdateLayout();
    }

    /// <summary>Scrolls the grid horizontally and lays it out.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="offset">The new horizontal offset.</param>
    private static void Scroll(DataGrid grid, double offset)
    {
        Find<ScrollViewer>(grid)!.ScrollToHorizontalOffset(offset);
        Layout(grid);
    }

    /// <summary>Gets the left edge of a header in the coordinates of the grid.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="column">The index of the column.</param>
    /// <returns>The position.</returns>
    private static double HeaderLeft(DataGrid grid, int column)
    {
        var header = RealizedHeaders(grid).Find(candidate => ReferenceEquals(candidate.Column, grid.Columns[column]))!;
        return header.TranslatePoint(default, grid).X;
    }

    /// <summary>Gets the left edge of a cell in the coordinates of the grid.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="row">The index of the row.</param>
    /// <param name="column">The index of the column.</param>
    /// <returns>The position.</returns>
    private static double CellLeft(DataGrid grid, int row, int column)
    {
        var cell = RealizedCells(grid, row).Find(candidate => ReferenceEquals(candidate.Column, grid.Columns[column]))!;
        return cell.TranslatePoint(default, grid).X;
    }

    /// <summary>Gets the realized cells of a row.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="row">The index of the row.</param>
    /// <returns>The cells.</returns>
    private static List<DataGridCell> RealizedCells(DataGrid grid, int row)
    {
        var cells = new List<DataGridCell>();
        var panel = Find<DataGridCellsPanel>((DataGridRow)grid.ItemContainerGenerator.ContainerFromIndex(row)!)!;
        for (var index = 0; index < panel.Children.Count; index++)
        {
            if (panel.Children[index] is DataGridCell cell)
            {
                cells.Add(cell);
            }
        }

        return cells;
    }

    /// <summary>Gets the realized headers.</summary>
    /// <param name="grid">The grid.</param>
    /// <returns>The headers.</returns>
    private static List<DataGridColumnHeader> RealizedHeaders(DataGrid grid)
    {
        var headers = new List<DataGridColumnHeader>();
        var panel = Find<DataGridCellsPanel>(Find<DataGridColumnHeadersPresenter>(grid)!)!;
        for (var index = 0; index < panel.Children.Count; index++)
        {
            if (panel.Children[index] is DataGridColumnHeader header)
            {
                headers.Add(header);
            }
        }

        return headers;
    }

    /// <summary>Finds the first descendant of a type.</summary>
    /// <typeparam name="T">The type.</typeparam>
    /// <param name="root">The root.</param>
    /// <returns>The descendant, or null.</returns>
    private static T? Find<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            var found = child as T ?? Find<T>(child);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>An item of the test grids.</summary>
    /// <param name="Name">The name.</param>
    private sealed record Person(string Name);
}
