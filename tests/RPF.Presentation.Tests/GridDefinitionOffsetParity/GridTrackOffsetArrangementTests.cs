// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks retained row and column offsets through arrange, measure, detach and reparent transitions.</summary>
public sealed class GridTrackOffsetArrangementTests
{
    /// <summary>The initial grid width.</summary>
    private const double GridWidth = 200;

    /// <summary>The initial grid height.</summary>
    private const double GridHeight = 120;

    /// <summary>The revised grid width.</summary>
    private const double RevisedGridWidth = 240;

    /// <summary>The revised grid height.</summary>
    private const double RevisedGridHeight = 160;

    /// <summary>The index of the last track on each axis.</summary>
    private const int LastTrack = 2;

    /// <summary>The first column and row fixed length.</summary>
    private const double LeadingTrack = 30;

    /// <summary>The first row fixed height.</summary>
    private const double LeadingRowHeight = 25;

    /// <summary>The last column fixed width.</summary>
    private const double TrailingColumn = 20;

    /// <summary>The last row fixed height.</summary>
    private const double TrailingRowHeight = 15;

    /// <summary>The star column's arranged width at the initial grid width.</summary>
    private const double InitialStarColumn = GridWidth - LeadingTrack - TrailingColumn;

    /// <summary>The star row's arranged height at the initial grid height.</summary>
    private const double InitialStarRow = GridHeight - LeadingRowHeight - TrailingRowHeight;

    /// <summary>The width of a single-column grid's star column at the initial grid width.</summary>
    private const double SingleTrackExtent = 50;

    /// <summary>The replacement first column's width.</summary>
    private const double ReplacementColumn = 40;

    /// <summary>The width of the other grid's leading column in the reparent scenario.</summary>
    private const double ReparentLeadingColumn = 10;

    /// <summary>The width available to the other grid in the reparent scenario.</summary>
    private const double ReparentWidth = 100;

    /// <summary>The height available to the other grid in the reparent scenario.</summary>
    private const double ReparentHeight = 50;

    /// <summary>Offsets accumulate arranged sizes from the first track on both axes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetsAndActualSizesFollowArrangedTracksOnBothAxes()
    {
        var grid = CreateGrid(out var columns, out var rows);
        var beforeArrangeColumn = columns[2].Offset;
        var beforeArrangeRow = rows[2].Offset;
        Arrange(grid, GridWidth, GridHeight);

        await Assert.That(beforeArrangeColumn).IsEqualTo(0D);
        await Assert.That(beforeArrangeRow).IsEqualTo(0D);
        await Assert.That(columns[0].Offset).IsEqualTo(0D);
        await Assert.That(columns[1].Offset).IsEqualTo(LeadingTrack);
        await Assert.That(columns[2].Offset).IsEqualTo(GridWidth - TrailingColumn);
        await Assert.That(rows[0].Offset).IsEqualTo(0D);
        await Assert.That(rows[1].Offset).IsEqualTo(LeadingRowHeight);
        await Assert.That(rows[2].Offset).IsEqualTo(GridHeight - TrailingRowHeight);
        await Assert.That(columns[0].ActualWidth).IsEqualTo(LeadingTrack);
        await Assert.That(columns[1].ActualWidth).IsEqualTo(InitialStarColumn);
        await Assert.That(columns[2].ActualWidth).IsEqualTo(TrailingColumn);
        await Assert.That(rows[0].ActualHeight).IsEqualTo(LeadingRowHeight);
        await Assert.That(rows[1].ActualHeight).IsEqualTo(InitialStarRow);
        await Assert.That(rows[2].ActualHeight).IsEqualTo(TrailingRowHeight);
    }

    /// <summary>Measuring without arranging keeps the previously published offsets until the next arrange.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MeasureDoesNotReplaceRetainedOffsets()
    {
        var grid = CreateGrid(out var columns, out var rows);
        Arrange(grid, GridWidth, GridHeight);
        grid.Measure(new(RevisedGridWidth, RevisedGridHeight));
        var columnOffset = columns[1].Offset;
        var rowOffset = rows[1].Offset;
        var lastColumnOffset = columns[LastTrack].Offset;
        var lastRowOffset = rows[LastTrack].Offset;
        grid.Arrange(new(0, 0, RevisedGridWidth, RevisedGridHeight));

        await Assert.That(columnOffset).IsEqualTo(LeadingTrack);
        await Assert.That(rowOffset).IsEqualTo(LeadingRowHeight);
        await Assert.That(lastColumnOffset).IsEqualTo(GridWidth - TrailingColumn);
        await Assert.That(lastRowOffset).IsEqualTo(GridHeight - TrailingRowHeight);
        await Assert.That(columns[LastTrack].Offset).IsEqualTo(RevisedGridWidth - TrailingColumn);
        await Assert.That(rows[LastTrack].Offset).IsEqualTo(RevisedGridHeight - TrailingRowHeight);
    }

    /// <summary>Repeated arrangement at one size publishes the same offsets without drift.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepeatedArrangeAtSameSizeRepublishesIdenticalOffsets()
    {
        var grid = CreateGrid(out var columns, out var rows);
        Arrange(grid, GridWidth, GridHeight);
        var firstColumn = columns[2].Offset;
        var firstRow = rows[2].Offset;
        Arrange(grid, GridWidth, GridHeight);

        await Assert.That(columns[2].Offset).IsEqualTo(firstColumn);
        await Assert.That(rows[2].Offset).IsEqualTo(firstRow);
        await Assert.That(columns[1].ActualWidth).IsEqualTo(InitialStarColumn);
        await Assert.That(rows[1].ActualHeight).IsEqualTo(InitialStarRow);
    }

    /// <summary>A child arranged in the last cell observes the published offsets of its tracks on both axes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildInLastCellObservesPublishedOffsetsOnBothAxes()
    {
        var grid = CreateGrid(out var columns, out var rows);
        var probe = new OffsetProbe(columns[LastTrack], rows[LastTrack]);
        Grid.SetColumn(probe, LastTrack);
        Grid.SetRow(probe, LastTrack);
        _ = grid.Children.Add(probe);
        Arrange(grid, GridWidth, GridHeight);

        await Assert.That(probe.ColumnOffset).IsEqualTo(GridWidth - TrailingColumn);
        await Assert.That(probe.RowOffset).IsEqualTo(GridHeight - TrailingRowHeight);
    }

    /// <summary>Replacing the first column detaches the old definition and gives the new first column a zero offset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacingFirstColumnZeroesDetachedAndNewFirstOffsets()
    {
        var grid = CreateGrid(out var columns, out _);
        Arrange(grid, GridWidth, GridHeight);
        var replacement = new ColumnDefinition { Width = new(ReplacementColumn) };
        grid.ColumnDefinitions[0] = replacement;
        var replacementOffset = replacement.Offset;
        var detachedOffset = columns[0].Offset;
        var detachedWidth = columns[0].ActualWidth;
        Arrange(grid, GridWidth, GridHeight);

        await Assert.That(replacementOffset).IsEqualTo(0D);
        await Assert.That(detachedOffset).IsEqualTo(0D);
        await Assert.That(detachedWidth).IsEqualTo(0D);
        await Assert.That(replacement.Offset).IsEqualTo(0D);
        await Assert.That(replacement.ActualWidth).IsEqualTo(ReplacementColumn);
        await Assert.That(columns[1].Offset).IsEqualTo(ReplacementColumn);
        await Assert.That(columns[2].Offset).IsEqualTo(GridWidth - TrailingColumn);
    }

    /// <summary>Removing a definition clears its retained offset and its actual size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovedDefinitionReportsZeroOffsetAndActualWidth()
    {
        var grid = CreateGrid(out var columns, out var rows);
        Arrange(grid, GridWidth, GridHeight);
        var removedColumnOffset = columns[1].Offset;
        var removedRowOffset = rows[1].Offset;
        _ = grid.ColumnDefinitions.Remove(columns[1]);
        _ = grid.RowDefinitions.Remove(rows[1]);

        await Assert.That(removedColumnOffset).IsEqualTo(LeadingTrack);
        await Assert.That(removedRowOffset).IsEqualTo(LeadingRowHeight);
        await Assert.That(columns[1].Offset).IsEqualTo(0D);
        await Assert.That(columns[1].ActualWidth).IsEqualTo(0D);
        await Assert.That(rows[1].Offset).IsEqualTo(0D);
        await Assert.That(rows[1].ActualHeight).IsEqualTo(0D);
    }

    /// <summary>A reparented definition reports zero until the new grid arranges it, then reports the new grid's offset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReparentedDefinitionReportsZeroUntilArrangedByNewGrid()
    {
        var grid = CreateGrid(out var columns, out var rows);
        Arrange(grid, GridWidth, GridHeight);
        var moved = columns[1];
        _ = grid.ColumnDefinitions.Remove(moved);
        var detachedOffset = moved.Offset;
        var other = new Grid();
        other.ColumnDefinitions.Add(new ColumnDefinition { Width = new(ReparentLeadingColumn) });
        other.ColumnDefinitions.Add(moved);
        var reparentedOffset = moved.Offset;
        var reparentedWidth = moved.ActualWidth;
        Arrange(other, ReparentWidth, ReparentHeight);

        await Assert.That(detachedOffset).IsEqualTo(0D);
        await Assert.That(reparentedOffset).IsEqualTo(0D);
        await Assert.That(reparentedWidth).IsEqualTo(0D);
        await Assert.That(moved.Offset).IsEqualTo(ReparentLeadingColumn);
        await Assert.That(moved.ActualWidth).IsEqualTo(ReparentWidth - ReparentLeadingColumn);
        await Assert.That(rows[1].Offset).IsEqualTo(LeadingRowHeight);
    }

    /// <summary>A single star track fills the grid with zero offset on both axes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SingleStarTrackOnEachAxisHasZeroOffsetAndFullExtent()
    {
        var grid = new Grid();
        var column = new ColumnDefinition();
        var row = new RowDefinition();
        grid.ColumnDefinitions.Add(column);
        grid.RowDefinitions.Add(row);
        Arrange(grid, GridWidth, GridHeight);

        await Assert.That(column.Offset).IsEqualTo(0D);
        await Assert.That(column.ActualWidth).IsEqualTo(GridWidth);
        await Assert.That(row.Offset).IsEqualTo(0D);
        await Assert.That(row.ActualHeight).IsEqualTo(GridHeight);
    }

    /// <summary>A fixed-length single column keeps its declared extent as its actual size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FixedSingleTrackKeepsDeclaredExtentAsActualSize()
    {
        var grid = new Grid();
        var column = new ColumnDefinition { Width = new(SingleTrackExtent) };
        grid.ColumnDefinitions.Add(column);
        Arrange(grid, GridWidth, GridHeight);

        await Assert.That(column.Offset).IsEqualTo(0D);
        await Assert.That(column.ActualWidth).IsEqualTo(SingleTrackExtent);
    }

    /// <summary>Creates fixed, star, and fixed definitions on each axis.</summary>
    /// <param name="columns">The column definitions.</param>
    /// <param name="rows">The row definitions.</param>
    /// <returns>The owning grid.</returns>
    private static Grid CreateGrid(out ColumnDefinition[] columns, out RowDefinition[] rows)
    {
        columns = [new() { Width = new(LeadingTrack) }, new(), new() { Width = new(TrailingColumn) }];
        rows = [new() { Height = new(LeadingRowHeight) }, new(), new() { Height = new(TrailingRowHeight) }];
        var grid = new Grid();
        foreach (var column in columns)
        {
            grid.ColumnDefinitions.Add(column);
        }

        foreach (var row in rows)
        {
            grid.RowDefinitions.Add(row);
        }

        return grid;
    }

    /// <summary>Runs a complete grid layout pass.</summary>
    /// <param name="grid">The grid to lay out.</param>
    /// <param name="width">The available width.</param>
    /// <param name="height">The available height.</param>
    private static void Arrange(Grid grid, double width, double height)
    {
        grid.Measure(new(width, height));
        grid.Arrange(new(0, 0, width, height));
    }

    /// <summary>Captures definition offsets inside child arrangement.</summary>
    /// <param name="column">The column to observe.</param>
    /// <param name="row">The row to observe.</param>
    private sealed class OffsetProbe(ColumnDefinition column, RowDefinition row) : UIElement
    {
        /// <summary>Gets the column offset observed during arrangement.</summary>
        internal double ColumnOffset { get; private set; }

        /// <summary>Gets the row offset observed during arrangement.</summary>
        internal double RowOffset { get; private set; }

        /// <inheritdoc/>
        protected override void ArrangeCore(Size finalSize)
        {
            ColumnOffset = column.Offset;
            RowOffset = row.Offset;
        }
    }
}
