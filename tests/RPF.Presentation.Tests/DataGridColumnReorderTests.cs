// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the display indices of the columns of a data grid, the frozen columns and the drag of the column headers that reorders the columns.</summary>
[NotInParallel]
public sealed class DataGridColumnReorderTests
{
    /// <summary>A display index that is less than zero and not the default.</summary>
    private const int InvalidIndex = -2;

    /// <summary>The number of columns of the test grids.</summary>
    private const int ColumnCount = 3;

    /// <summary>The number of columns whose display index changes when a column moves next to another.</summary>
    private const int Two = 2;

    /// <summary>The number of columns of width that the grid has more than it needs.</summary>
    private const int ExtraColumns = 2;

    /// <summary>The width of a column.</summary>
    private const double ColumnWidth = 60;

    /// <summary>A distance that is more than the threshold of a drag.</summary>
    private const double Threshold = 8;

    /// <summary>The middle of a length.</summary>
    private const double Half = 0.5;

    /// <summary>The opacity that the style of the drag indicator sets.</summary>
    private const double DragOpacity = 0.25;

    /// <summary>The text measurer restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs a deterministic text measurer.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the preceding text measurer and the mouse.</summary>
    [After(Test)]
    public void AfterTest()
    {
        TextServices.Measurer = _previousMeasurer;
        _ = Mouse.Capture(null);
    }

    /// <summary>Giving a column another display index moves the columns between the old and the new place, and raises an event for each.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisplayIndexMovesTheOtherColumns()
    {
        var (grid, _) = CreateGrid();
        var changed = new List<object?>();
        grid.ColumnDisplayIndexChanged += (_, e) => changed.Add(e.Column.Header);

        grid.Columns[ColumnCount - 1].DisplayIndex = 0;

        await Assert.That(grid.Columns[0].DisplayIndex).IsEqualTo(1);
        await Assert.That(grid.Columns[1].DisplayIndex).IsEqualTo(ColumnCount - 1);
        await Assert.That(grid.Columns[ColumnCount - 1].DisplayIndex).IsEqualTo(0);
        await Assert.That(grid.ColumnFromDisplayIndex(0)).IsSameReferenceAs(grid.Columns[ColumnCount - 1]);
        await Assert.That(changed.Count).IsEqualTo(ColumnCount);
        await Assert.That(changed[0]).IsEqualTo("C");
    }

    /// <summary>Moving a column keeps the realized cells, in their new order, so that a cell that is being edited stays in edit mode.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MovingAColumnKeepsTheRealizedCellsAndAnEditInProgress()
    {
        var (grid, _) = CreateGrid();
        grid.CurrentCell = new(grid.Items[0], grid.Columns[1]);
        var began = grid.BeginEdit();
        var before = CellsOf(grid, 0);

        grid.Columns[ColumnCount - 1].DisplayIndex = 0;
        Layout(grid);
        var after = CellsOf(grid, 0);

        await Assert.That(began).IsTrue();
        await Assert.That(before.Count).IsEqualTo(ColumnCount);
        await Assert.That(after.Count).IsEqualTo(ColumnCount);
        await Assert.That(after[0]).IsSameReferenceAs(before[Two]);
        await Assert.That(after[1]).IsSameReferenceAs(before[0]);
        await Assert.That(after[Two]).IsSameReferenceAs(before[1]);
        await Assert.That(after[Two].IsEditing).IsTrue();
        await Assert.That(after[0].Column).IsSameReferenceAs(grid.Columns[ColumnCount - 1]);
    }

    /// <summary>Hiding a column removes only its cell, so the cells of the other columns and an edit in them stay.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HidingAColumnKeepsTheCellsOfTheOtherColumns()
    {
        var (grid, _) = CreateGrid();
        grid.CurrentCell = new(grid.Items[0], grid.Columns[1]);
        var began = grid.BeginEdit();
        var before = CellsOf(grid, 0);

        grid.Columns[0].Visibility = Visibility.Collapsed;
        Layout(grid);
        var after = CellsOf(grid, 0);

        await Assert.That(began).IsTrue();
        await Assert.That(after.Count).IsEqualTo(Two);
        await Assert.That(after[0]).IsSameReferenceAs(before[1]);
        await Assert.That(after[1]).IsSameReferenceAs(before[Two]);
        await Assert.That(after[0].IsEditing).IsTrue();
    }

    /// <summary>A display index outside the columns of the grid is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisplayIndexOutsideTheColumnsThrows()
    {
        var (grid, _) = CreateGrid();

        await Assert.That(() => grid.Columns[0].DisplayIndex = ColumnCount).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => grid.Columns[0].DisplayIndex = InvalidIndex).Throws<ArgumentOutOfRangeException>();
        await Assert.That(grid.Columns[0].DisplayIndex).IsEqualTo(0);
    }

    /// <summary>Inserting a column in front of the others moves their display indices up.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InsertedColumnShiftsTheDisplayIndices()
    {
        var (grid, _) = CreateGrid();
        var inserted = new DataGridTextColumn { Header = "X", Binding = new Binding("Name") };

        grid.Columns.Insert(0, inserted);

        await Assert.That(inserted.DisplayIndex).IsEqualTo(0);
        await Assert.That(grid.Columns[1].DisplayIndex).IsEqualTo(1);
        await Assert.That(grid.Columns[ColumnCount].DisplayIndex).IsEqualTo(ColumnCount);
    }

    /// <summary>The frozen column count freezes the first columns in display order and cannot exceed the number of columns.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FrozenColumnCountFreezesTheFirstColumns()
    {
        var (grid, _) = CreateGrid();

        grid.FrozenColumnCount = 1;
        var first = grid.Columns[0].IsFrozen;
        grid.Columns[1].DisplayIndex = 0;
        grid.FrozenColumnCount = ColumnCount + 1;

        await Assert.That(first).IsTrue();
        await Assert.That(grid.Columns[0].IsFrozen).IsTrue();
        await Assert.That(grid.Columns[1].IsFrozen).IsTrue();
        await Assert.That(grid.FrozenColumnCount).IsEqualTo(ColumnCount);
        await Assert.That(() => grid.FrozenColumnCount = -1).Throws<ArgumentException>();
    }

    /// <summary>Dragging a header past the middle of the next one moves the column behind it, and the cells follow.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DraggingAHeaderMovesTheColumn()
    {
        var (grid, presenter) = CreateGrid();
        var reordered = new List<object?>();
        var changed = 0;
        grid.ColumnReordered += (_, e) => reordered.Add(e.Column.Header);
        grid.ColumnDisplayIndexChanged += (_, _) => changed++;
        var first = HeaderAt(presenter, 0);
        var target = CenterIn(HeaderAt(presenter, 1), presenter);

        Drag(presenter, first, CenterIn(first, presenter), new(target.X + (ColumnWidth * Half * Half), target.Y));
        Layout(grid);

        await Assert.That(grid.Columns[0].DisplayIndex).IsEqualTo(1);
        await Assert.That(grid.Columns[1].DisplayIndex).IsEqualTo(0);
        await Assert.That(grid.Columns[ColumnCount - 1].DisplayIndex).IsEqualTo(ColumnCount - 1);
        await Assert.That(reordered.Count).IsEqualTo(1);
        await Assert.That(reordered[0]).IsEqualTo("A");
        await Assert.That(changed).IsEqualTo(Two);
        await Assert.That(HeaderAt(presenter, 0).Column).IsSameReferenceAs(grid.Columns[1]);
        await Assert.That(CellsOf(grid, 0)[0].Column).IsSameReferenceAs(grid.Columns[1]);
        await Assert.That(CellsOf(grid, 0)[1].Column).IsSameReferenceAs(grid.Columns[0]);
    }

    /// <summary>While a header is dragged the floating header and the drop indicator show with the styles of the grid and the events are raised.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndicatorsShowWhileDragging()
    {
        var (grid, presenter) = CreateGrid();
        var dragStyle = new Style(typeof(Control));
        dragStyle.Setters.Add(new Setter(UIElement.OpacityProperty, DragOpacity));
        var dropStyle = new Style(typeof(Separator));
        dropStyle.Setters.Add(new Setter(UIElement.OpacityProperty, DragOpacity));
        grid.DragIndicatorStyle = dragStyle;
        grid.DropLocationIndicatorStyle = dropStyle;
        var events = new List<string>();
        grid.ColumnHeaderDragStarted += (_, _) => events.Add("started");
        grid.ColumnHeaderDragDelta += (_, _) => events.Add("delta");
        List<Control?> indicators = [];
        grid.ColumnReordering += (_, e) =>
        {
            events.Add("reordering");
            indicators.Add(e.DragIndicator);
            indicators.Add(e.DropLocationIndicator);
        };
        grid.ColumnHeaderDragCompleted += (_, e) => events.Add(e.Canceled ? "canceled" : "completed");
        var first = HeaderAt(presenter, 0);
        var start = CenterIn(first, presenter);
        var idle = VisualTreeHelper.GetChildrenCount(presenter);

        Press(presenter, first, start);
        MoveTo(presenter, first, new(start.X + Threshold, start.Y));
        MoveTo(presenter, first, new(start.X + Threshold + 1, start.Y));
        Layout(grid);
        var drag = indicators[0];
        var drop = indicators[1];
        var during = VisualTreeHelper.GetChildrenCount(presenter);
        var attached = ReferenceEquals(VisualTreeHelper.GetParent(drag!), presenter) && ReferenceEquals(VisualTreeHelper.GetParent(drop!), presenter);
        var shown = (DragOpacity: drag?.Opacity, DropOpacity: drop?.Opacity, DragVisible: drag?.Visibility, DropVisible: drop?.Visibility);
        Release(presenter, first, new(start.X + Threshold + 1, start.Y));

        await Assert.That(during).IsEqualTo(idle + Two);
        await Assert.That(attached).IsTrue();
        await Assert.That(shown.DragOpacity).IsEqualTo(DragOpacity);
        await Assert.That(shown.DropOpacity).IsEqualTo(DragOpacity);
        await Assert.That(shown.DragVisible).IsEqualTo(Visibility.Visible);
        await Assert.That(shown.DropVisible).IsEqualTo(Visibility.Visible);
        await Assert.That(VisualTreeHelper.GetChildrenCount(presenter)).IsEqualTo(idle);
        await Assert.That(VisualTreeHelper.GetParent(drag!)).IsNull();
        await Assert.That(events[0]).IsEqualTo("started");
        await Assert.That(events[1]).IsEqualTo("reordering");
        await Assert.That(events).Contains("delta");
        await Assert.That(events[^1]).IsEqualTo("completed");
    }

    /// <summary>A cancelled ColumnReordering event stops the drag without moving the column.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReorderingCanBeCancelled()
    {
        var (grid, presenter) = CreateGrid();
        grid.ColumnReordering += static (_, e) => e.Cancel = true;
        var completed = new List<bool>();
        grid.ColumnHeaderDragCompleted += (_, e) => completed.Add(e.Canceled);
        var first = HeaderAt(presenter, 0);
        var target = CenterIn(HeaderAt(presenter, 1), presenter);
        var idle = VisualTreeHelper.GetChildrenCount(presenter);

        Drag(presenter, first, CenterIn(first, presenter), new(target.X + ColumnWidth, target.Y));

        await Assert.That(VisualTreeHelper.GetChildrenCount(presenter)).IsEqualTo(idle);
        await Assert.That(grid.Columns[0].DisplayIndex).IsEqualTo(0);
        await Assert.That(completed.Count).IsEqualTo(1);
        await Assert.That(completed[0]).IsTrue();
    }

    /// <summary>No drag starts when the grid or the column does not allow reordering.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NoDragStartsWhenReorderingIsNotAllowed()
    {
        var (grid, presenter) = CreateGrid();
        var first = HeaderAt(presenter, 0);
        var start = CenterIn(first, presenter);
        var target = new Point(start.X + ColumnWidth, start.Y);
        grid.CanUserReorderColumns = false;

        Drag(presenter, first, start, target);
        var gridOff = grid.Columns[0].DisplayIndex;
        grid.CanUserReorderColumns = true;
        grid.Columns[0].CanUserReorder = false;
        first = HeaderAt(presenter, 0);
        Drag(presenter, first, start, target);

        await Assert.That(gridOff).IsEqualTo(0);
        await Assert.That(grid.Columns[0].DisplayIndex).IsEqualTo(0);
    }

    /// <summary>A frozen column cannot be dropped among the other columns and another column cannot be dropped among the frozen ones.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ColumnsCannotCrossTheFrozenBoundary()
    {
        var (grid, presenter) = CreateGrid();
        grid.FrozenColumnCount = 1;
        Layout(grid);
        var frozen = HeaderAt(presenter, 0);
        var last = HeaderAt(presenter, ColumnCount - 1);
        var lastCenter = CenterIn(last, presenter);

        Drag(presenter, frozen, CenterIn(frozen, presenter), new(lastCenter.X, lastCenter.Y));
        var afterFrozenDrag = grid.Columns[0].DisplayIndex;
        last = HeaderAt(presenter, ColumnCount - 1);
        var frozenCenter = CenterIn(HeaderAt(presenter, 0), presenter);
        Drag(presenter, last, CenterIn(last, presenter), new(frozenCenter.X - Threshold, frozenCenter.Y));

        await Assert.That(afterFrozenDrag).IsEqualTo(0);
        await Assert.That(grid.Columns[ColumnCount - 1].DisplayIndex).IsEqualTo(ColumnCount - 1);
        await Assert.That(grid.Columns[0].DisplayIndex).IsEqualTo(0);
    }

    /// <summary>Escape cancels the drag and leaves the columns where they were.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EscapeCancelsTheDrag()
    {
        var (grid, presenter) = CreateGrid();
        var completed = new List<bool>();
        grid.ColumnHeaderDragCompleted += (_, e) => completed.Add(e.Canceled);
        var first = HeaderAt(presenter, 0);
        var start = CenterIn(first, presenter);
        var idle = VisualTreeHelper.GetChildrenCount(presenter);
        Press(presenter, first, start);
        MoveTo(presenter, first, new(start.X + Threshold, start.Y));
        MoveTo(presenter, first, new(start.X + ColumnWidth, start.Y));
        var during = VisualTreeHelper.GetChildrenCount(presenter);

        grid.RaiseEvent(new KeyEventArgs(Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent, Source = grid });
        Release(presenter, first, new(start.X + ColumnWidth, start.Y));

        await Assert.That(during).IsEqualTo(idle + Two);
        await Assert.That(VisualTreeHelper.GetChildrenCount(presenter)).IsEqualTo(idle);
        await Assert.That(completed.Count).IsEqualTo(1);
        await Assert.That(completed[0]).IsTrue();
        await Assert.That(grid.Columns[0].DisplayIndex).IsEqualTo(0);
    }

    /// <summary>Creates a laid out grid of three columns and two rows.</summary>
    /// <returns>The grid and the presenter of its column headers.</returns>
    private static (DataGrid Grid, DataGridColumnHeadersPresenter Presenter) CreateGrid()
    {
        var grid = new DataGrid { AutoGenerateColumns = false, CanUserAddRows = false, Width = ColumnWidth * (ColumnCount + ExtraColumns) };
        foreach (var header in new[] { "A", "B", "C" })
        {
            grid.Columns.Add(new DataGridTextColumn { Header = header, Binding = new Binding("Name"), Width = new(ColumnWidth) });
        }

        grid.ItemsSource = new[] { new Person("Ada"), new Person("Bob") };
        var host = new StackPanel();
        _ = host.Children.Add(grid);
        ItemsLayout.Run(host);
        return (grid, Find<DataGridColumnHeadersPresenter>(grid)!);
    }

    /// <summary>Lays a grid out again.</summary>
    /// <param name="grid">The grid.</param>
    private static void Layout(DataGrid grid)
    {
        grid.InvalidateMeasure();
        ItemsLayout.Run((UIElement)VisualTreeHelper.GetParent(grid)!);
    }

    /// <summary>Gets the realized header at a position of the presenter.</summary>
    /// <param name="presenter">The presenter.</param>
    /// <param name="index">The position.</param>
    /// <returns>The header.</returns>
    private static DataGridColumnHeader HeaderAt(DataGridColumnHeadersPresenter presenter, int index) =>
        (DataGridColumnHeader)presenter.ItemContainerGenerator.ContainerFromIndex(index)!;

    /// <summary>Gets the realized cells of a row in the order they are shown.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="row">The index of the row.</param>
    /// <returns>The cells.</returns>
    private static List<DataGridCell> CellsOf(DataGrid grid, int row)
    {
        var presenter = Find<DataGridCellsPresenter>((DataGridRow)grid.ItemContainerGenerator.ContainerFromIndex(row)!)!;
        var cells = new List<DataGridCell>();
        for (var index = 0; index < presenter.Items.Count; index++)
        {
            cells.Add((DataGridCell)presenter.ItemContainerGenerator.ContainerFromIndex(index)!);
        }

        return cells;
    }

    /// <summary>Finds the first element of a type in the visual tree below an element.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="root">The root of the search.</param>
    /// <returns>The element, or null.</returns>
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

    /// <summary>Gets the center of an element in the coordinates of an ancestor.</summary>
    /// <param name="element">The element.</param>
    /// <param name="ancestor">The ancestor.</param>
    /// <returns>The point.</returns>
    private static Point CenterIn(FrameworkElement element, UIElement ancestor) =>
        element.TranslatePoint(new(element.ActualWidth * Half, element.ActualHeight * Half), ancestor);

    /// <summary>Presses the left button on a header.</summary>
    /// <param name="presenter">The presenter.</param>
    /// <param name="header">The header.</param>
    /// <param name="point">The point in the coordinates of the presenter.</param>
    private static void Press(UIElement presenter, DataGridColumnHeader header, Point point)
    {
        header.DispatchPointerMoved(presenter.TranslatePoint(point, header));
        header.DispatchPointerPressed(presenter.TranslatePoint(point, header));
    }

    /// <summary>Moves the pointer while the button is down on a header.</summary>
    /// <param name="presenter">The presenter.</param>
    /// <param name="header">The header that received the press.</param>
    /// <param name="point">The point in the coordinates of the presenter.</param>
    private static void MoveTo(UIElement presenter, DataGridColumnHeader header, Point point) =>
        header.DispatchPointerMoved(presenter.TranslatePoint(point, header));

    /// <summary>Releases the left button after it was pressed on a header.</summary>
    /// <param name="presenter">The presenter.</param>
    /// <param name="header">The header that received the press.</param>
    /// <param name="point">The point in the coordinates of the presenter.</param>
    private static void Release(UIElement presenter, DataGridColumnHeader header, Point point) =>
        header.DispatchPointerReleased(presenter.TranslatePoint(point, header));

    /// <summary>Presses at a point, moves in two steps and releases.</summary>
    /// <param name="presenter">The presenter.</param>
    /// <param name="header">The header that is pressed.</param>
    /// <param name="start">The point where the button is pressed.</param>
    /// <param name="end">The point where the button is released.</param>
    private static void Drag(UIElement presenter, DataGridColumnHeader header, Point start, Point end)
    {
        Press(presenter, header, start);
        MoveTo(presenter, header, new(start.X + Threshold, start.Y));
        MoveTo(presenter, header, end);
        Release(presenter, header, end);
    }

    /// <summary>A row item.</summary>
    /// <param name="Name">The name.</param>
    private sealed record Person(string Name);
}
