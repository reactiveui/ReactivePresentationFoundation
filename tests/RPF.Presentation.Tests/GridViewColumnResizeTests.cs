// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the gripper of a column header resizes the column, that a double click sizes it to its content, and that the rows follow.</summary>
[NotInParallel]
public sealed class GridViewColumnResizeTests
{
    /// <summary>The distance the gripper is dragged.</summary>
    private const double Drag = 20;

    /// <summary>A drag that is longer than any column.</summary>
    private const double HugeDrag = -1000;

    /// <summary>The width of a column that is wider than its content.</summary>
    private const double WideColumn = 300;

    /// <summary>An item that is much longer than the others.</summary>
    private const string LongItem = "an item that is much longer than the others";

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

    /// <summary>Dragging the gripper widens the column and the cells of the rows follow at once.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GripperDragWidensTheColumnAndTheRowsFollow()
    {
        var listView = GridViewTestHost.Create();
        var column = ((GridView)listView.View!).Columns[0];
        var gripper = GridViewTestHost.Gripper(GridViewTestHost.Headers(listView)[0]);
        var local = GridViewTestHost.Center(gripper);

        gripper.DispatchPointerMoved(local);
        gripper.DispatchPointerPressed(local);
        gripper.DispatchPointerMoved(new(local.X + Drag, local.Y));
        var duringDrag = column.Width;
        gripper.DispatchPointerReleased(new(local.X + Drag, local.Y));
        GridViewTestHost.Layout(listView);

        await Assert.That(duringDrag).IsEqualTo(GridViewTestHost.ColumnWidth + Drag);
        await Assert.That(column.ActualWidth).IsEqualTo(GridViewTestHost.ColumnWidth + Drag);
        await Assert.That(GridViewTestHost.Headers(listView)[0].ActualWidth).IsEqualTo(GridViewTestHost.ColumnWidth + Drag);
        await Assert.That(GridViewTestHost.FirstRowOffsets(listView)[1]).IsEqualTo(GridViewTestHost.ColumnWidth + Drag);
    }

    /// <summary>The width of a column never goes below zero while the gripper is dragged to the left.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GripperDragCannotMakeTheWidthNegative()
    {
        var listView = GridViewTestHost.Create();
        var column = ((GridView)listView.View!).Columns[0];
        var gripper = GridViewTestHost.Gripper(GridViewTestHost.Headers(listView)[0]);
        var local = GridViewTestHost.Center(gripper);

        gripper.DispatchPointerMoved(local);
        gripper.DispatchPointerPressed(local);
        gripper.DispatchPointerMoved(new(local.X + HugeDrag, local.Y));
        gripper.DispatchPointerReleased(new(local.X + HugeDrag, local.Y));

        await Assert.That(column.Width).IsEqualTo(0);
        await Assert.That(column.ActualWidth).IsEqualTo(0);
    }

    /// <summary>Escape cancels a gripper drag that is under way and restores the width the column had.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EscapeCancelsAGripperDragOfTheListView()
    {
        var listView = GridViewTestHost.Create();
        var column = ((GridView)listView.View!).Columns[0];
        var gripper = GridViewTestHost.Gripper(GridViewTestHost.Headers(listView)[0]);
        var local = GridViewTestHost.Center(gripper);

        gripper.DispatchPointerMoved(local);
        gripper.DispatchPointerPressed(local);
        gripper.DispatchPointerMoved(new(local.X + Drag, local.Y));
        var widened = column.Width;
        var dragging = gripper.IsDragging;
        listView.RaiseEvent(new KeyEventArgs(Key.Escape) { RoutedEvent = UIElement.KeyDownEvent });

        await Assert.That(widened).IsEqualTo(GridViewTestHost.ColumnWidth + Drag);
        await Assert.That(dragging).IsTrue();
        await Assert.That(gripper.IsDragging).IsFalse();
        await Assert.That(column.Width).IsEqualTo(GridViewTestHost.ColumnWidth);
    }

    /// <summary>A double click on the gripper makes the width automatic and sizes the column to its widest cell, which is narrower than the old width.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DoubleClickOnTheGripperSizesTheColumnToItsContent()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var listView = GridViewTestHost.CreateShown(WideColumn, null, out var window);
            var column = ((GridView)listView.View!).Columns[0];
            var gripper = GridViewTestHost.Gripper(GridViewTestHost.Headers(listView)[0]);
            var local = GridViewTestHost.Center(gripper);
            gripper.DispatchPointerMoved(local);
            gripper.DispatchPointerPressed(local);
            gripper.DispatchPointerReleased(local);
            gripper.DispatchPointerPressed(local);
            gripper.DispatchPointerReleased(local);
            GridViewTestHost.Layout(listView);
            var outcome = (column.Width, column.ActualWidth, Next: GridViewTestHost.FirstRowOffsets(listView)[1]);
            window.Close();
            return outcome;
        });

        await Assert.That(double.IsNaN(result.Width)).IsTrue();
        await Assert.That(result.ActualWidth).IsGreaterThan(0);
        await Assert.That(result.ActualWidth).IsLessThan(WideColumn);
        await Assert.That(result.Next).IsEqualTo(result.ActualWidth);
    }

    /// <summary>An automatic column is as wide as the widest of its header and its cells, and reports it as the actual width.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AutomaticColumnReportsTheWidestContentAsActualWidth()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var listView = GridViewTestHost.CreateShown(double.NaN, LongItem, out var window);
            var view = (GridView)listView.View!;
            var outcome = (First: view.Columns[0].ActualWidth, Second: view.Columns[1].ActualWidth, Header: GridViewTestHost.Headers(listView)[1].ActualWidth);
            window.Close();
            return outcome;
        });

        await Assert.That(result.First).IsGreaterThan(0);
        await Assert.That(result.Second).IsGreaterThan(result.First);
        await Assert.That(result.Header).IsEqualTo(result.Second);
    }

    /// <summary>Setting the width of a column in code resizes the header and the cells.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SettingTheWidthInCodeResizesHeaderAndCells()
    {
        var listView = GridViewTestHost.Create();
        var column = ((GridView)listView.View!).Columns[0];

        column.Width = WideColumn;
        GridViewTestHost.Layout(listView);

        await Assert.That(column.ActualWidth).IsEqualTo(WideColumn);
        await Assert.That(GridViewTestHost.Headers(listView)[0].ActualWidth).IsEqualTo(WideColumn);
        await Assert.That(GridViewTestHost.FirstRowOffsets(listView)[1]).IsEqualTo(WideColumn);
    }
}
