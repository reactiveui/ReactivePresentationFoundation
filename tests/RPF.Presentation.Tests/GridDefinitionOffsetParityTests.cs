// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF grid definition offset API and retained arrange state.</summary>
public sealed class GridDefinitionOffsetParityTests
{
    /// <summary>The initial available grid width.</summary>
    private const double GridWidth = 200;

    /// <summary>The initial available grid height.</summary>
    private const double GridHeight = 120;

    /// <summary>The first column's width.</summary>
    private const double FirstColumnWidth = 30;

    /// <summary>The last column's width.</summary>
    private const double LastColumnWidth = 20;

    /// <summary>The first row's height.</summary>
    private const double FirstRowHeight = 25;

    /// <summary>The last row's height.</summary>
    private const double LastRowHeight = 15;

    /// <summary>The revised first column's width.</summary>
    private const double RevisedColumnWidth = 50;

    /// <summary>The revised first row's height.</summary>
    private const double RevisedRowHeight = 40;

    /// <summary>The revised grid width.</summary>
    private const double RevisedGridWidth = 240;

    /// <summary>The revised grid height.</summary>
    private const double RevisedGridHeight = 160;

    /// <summary>The maximum wait for a sequential foreign-thread read.</summary>
    private const int WorkerJoinSeconds = 5;

    /// <summary>Both definition types expose a public read-only double offset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetApiMatchesWpf()
    {
        var column = typeof(ColumnDefinition).GetProperty(nameof(ColumnDefinition.Offset), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var row = typeof(RowDefinition).GetProperty(nameof(RowDefinition.Offset), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

        await Assert.That(column).IsNotNull();
        await Assert.That(column!.PropertyType).IsEqualTo(typeof(double));
        await Assert.That(column.GetMethod!.IsPublic).IsTrue();
        await Assert.That(column.SetMethod).IsNull();
        await Assert.That(column.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(row).IsNotNull();
        await Assert.That(row!.PropertyType).IsEqualTo(typeof(double));
        await Assert.That(row.GetMethod!.IsPublic).IsTrue();
        await Assert.That(row.SetMethod).IsNull();
        await Assert.That(row.GetCustomAttributesData().Count).IsEqualTo(0);
    }

    /// <summary>Offsets are calculated during arrange and retained until a later arrange.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetsTrackFinalArrangedSizesOnBothAxes()
    {
        var grid = CreateGrid(out var columns, out var rows);
        var initialColumn = columns[1].Offset;
        var initialRow = rows[1].Offset;
        Arrange(grid, GridWidth, GridHeight);
        var firstColumn = columns[0].Offset;
        var secondColumn = columns[1].Offset;
        var thirdColumn = columns[2].Offset;
        var firstRow = rows[0].Offset;
        var secondRow = rows[1].Offset;
        var thirdRow = rows[2].Offset;
        columns[0].Width = new(RevisedColumnWidth);
        rows[0].Height = new(RevisedRowHeight);
        var columnAfterChange = columns[1].Offset;
        var rowAfterChange = rows[1].Offset;
        grid.Measure(new(RevisedGridWidth, RevisedGridHeight));
        var columnAfterMeasure = columns[1].Offset;
        var rowAfterMeasure = rows[1].Offset;
        grid.Arrange(new(0, 0, RevisedGridWidth, RevisedGridHeight));
        var revisedColumn = columns[1].Offset;
        var revisedLastColumn = columns[2].Offset;
        var revisedRow = rows[1].Offset;
        var revisedLastRow = rows[2].Offset;

        await Assert.That(initialColumn).IsEqualTo(0D);
        await Assert.That(initialRow).IsEqualTo(0D);
        await Assert.That(firstColumn).IsEqualTo(0D);
        await Assert.That(secondColumn).IsEqualTo(FirstColumnWidth);
        await Assert.That(thirdColumn).IsEqualTo(GridWidth - LastColumnWidth);
        await Assert.That(firstRow).IsEqualTo(0D);
        await Assert.That(secondRow).IsEqualTo(FirstRowHeight);
        await Assert.That(thirdRow).IsEqualTo(GridHeight - LastRowHeight);
        await Assert.That(columnAfterChange).IsEqualTo(FirstColumnWidth);
        await Assert.That(columnAfterMeasure).IsEqualTo(FirstColumnWidth);
        await Assert.That(rowAfterChange).IsEqualTo(FirstRowHeight);
        await Assert.That(rowAfterMeasure).IsEqualTo(FirstRowHeight);
        await Assert.That(revisedColumn).IsEqualTo(RevisedColumnWidth);
        await Assert.That(revisedLastColumn).IsEqualTo(RevisedGridWidth - LastColumnWidth);
        await Assert.That(revisedRow).IsEqualTo(RevisedRowHeight);
        await Assert.That(revisedLastRow).IsEqualTo(RevisedGridHeight - LastRowHeight);
    }

    /// <summary>First-index changes expose stored cyclic offsets; detachment clears them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InsertingAndRemovingFirstTracksPreservesStoredOffsets()
    {
        var grid = CreateGrid(out var columns, out var rows);
        Arrange(grid, GridWidth, GridHeight);
        var insertedColumn = new ColumnDefinition { Width = new(FirstColumnWidth) };
        var insertedRow = new RowDefinition { Height = new(FirstRowHeight) };
        grid.ColumnDefinitions.Insert(0, insertedColumn);
        grid.RowDefinitions.Insert(0, insertedRow);
        var insertedColumnOffset = insertedColumn.Offset;
        var insertedRowOffset = insertedRow.Offset;
        var formerFirstColumnOffset = columns[0].Offset;
        var formerFirstRowOffset = rows[0].Offset;
        _ = grid.ColumnDefinitions.Remove(insertedColumn);
        _ = grid.RowDefinitions.Remove(insertedRow);
        var firstColumnAgain = columns[0].Offset;
        var firstRowAgain = rows[0].Offset;
        _ = grid.ColumnDefinitions.Remove(columns[0]);
        _ = grid.RowDefinitions.Remove(rows[0]);
        var detachedColumn = columns[0].Offset;
        var detachedRow = rows[0].Offset;
        var newFirstColumn = columns[1].Offset;
        var newFirstRow = rows[1].Offset;
        var retainedColumn = columns[2].Offset;
        var retainedRow = rows[2].Offset;
        var other = new Grid();
        other.ColumnDefinitions.Add(columns[0]);
        other.RowDefinitions.Add(rows[0]);
        var attachedColumn = columns[0].Offset;
        var attachedRow = rows[0].Offset;

        await Assert.That(insertedColumnOffset).IsEqualTo(0D);
        await Assert.That(insertedRowOffset).IsEqualTo(0D);
        await Assert.That(formerFirstColumnOffset).IsEqualTo(GridWidth);
        await Assert.That(formerFirstRowOffset).IsEqualTo(GridHeight);
        await Assert.That(firstColumnAgain).IsEqualTo(0D);
        await Assert.That(firstRowAgain).IsEqualTo(0D);
        await Assert.That(detachedColumn).IsEqualTo(0D);
        await Assert.That(detachedRow).IsEqualTo(0D);
        await Assert.That(newFirstColumn).IsEqualTo(0D);
        await Assert.That(newFirstRow).IsEqualTo(0D);
        await Assert.That(retainedColumn).IsEqualTo(GridWidth - LastColumnWidth);
        await Assert.That(retainedRow).IsEqualTo(GridHeight - LastRowHeight);
        await Assert.That(attachedColumn).IsEqualTo(0D);
        await Assert.That(attachedRow).IsEqualTo(0D);
    }

    /// <summary>Final offsets are available when the grid arranges its children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildArrangeObservesPublishedOffsets()
    {
        var grid = CreateGrid(out var columns, out var rows);
        var child = new ArrangeProbe(columns[1], rows[1]);
        Grid.SetColumn(child, 1);
        Grid.SetRow(child, 1);
        _ = grid.Children.Add(child);
        Arrange(grid, GridWidth, GridHeight);
        var calls = child.Calls;
        var column = child.ColumnOffset;
        var row = child.RowOffset;
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(column).IsEqualTo(FirstColumnWidth);
        await Assert.That(row).IsEqualTo(FirstRowHeight);
    }

    /// <summary>Sequential foreign reads observe cached offsets without dispatcher verification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignThreadCanReadRetainedOffsets()
    {
        var grid = CreateGrid(out var columns, out var rows);
        Arrange(grid, GridWidth, GridHeight);
        var column = 0D;
        var row = 0D;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                column = columns[1].Offset;
                row = rows[1].Offset;
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(WorkerJoinSeconds));
        if (!joined)
        {
            throw new TimeoutException("The foreign-thread offset reads did not finish.");
        }

        await Assert.That(joined).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(column).IsEqualTo(FirstColumnWidth);
        await Assert.That(row).IsEqualTo(FirstRowHeight);
    }

    /// <summary>Creates fixed, star, and fixed definitions on each axis.</summary>
    /// <param name="columns">The column definitions.</param>
    /// <param name="rows">The row definitions.</param>
    /// <returns>The owning grid.</returns>
    private static Grid CreateGrid(out ColumnDefinition[] columns, out RowDefinition[] rows)
    {
        columns = [new() { Width = new(FirstColumnWidth) }, new(), new() { Width = new(LastColumnWidth) }];
        rows = [new() { Height = new(FirstRowHeight) }, new(), new() { Height = new(LastRowHeight) }];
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
    private sealed class ArrangeProbe(ColumnDefinition column, RowDefinition row) : UIElement
    {
        /// <summary>Gets the number of arrange calls.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the captured column offset.</summary>
        internal double ColumnOffset { get; private set; }

        /// <summary>Gets the captured row offset.</summary>
        internal double RowOffset { get; private set; }

        /// <inheritdoc/>
        protected override void ArrangeCore(Size finalSize)
        {
            Calls++;
            ColumnOffset = column.Offset;
            RowOffset = row.Offset;
        }
    }
}
