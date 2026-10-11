// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks source-backed grid final-size publication order under RPF read hooks.</summary>
public sealed class GridDefinitionOffsetParityOrderingTests
{
    /// <summary>The initial grid width.</summary>
    private const double InitialWidth = 200;

    /// <summary>The initial grid height.</summary>
    private const double InitialHeight = 120;

    /// <summary>The revised grid width.</summary>
    private const double RevisedWidth = 240;

    /// <summary>The revised grid height.</summary>
    private const double RevisedHeight = 160;

    /// <summary>The initial first column width.</summary>
    private const double InitialColumnWidth = 30;

    /// <summary>The revised first column width.</summary>
    private const double RevisedColumnWidth = 50;

    /// <summary>The initial first row height.</summary>
    private const double InitialRowHeight = 25;

    /// <summary>The revised first row height.</summary>
    private const double RevisedRowHeight = 40;

    /// <summary>The child arrange count after two completed passes.</summary>
    private const int TwoArrangePasses = 2;

    /// <summary>Column offsets publish before row resolution and remain published if a row read fails.</summary>
    /// <param name="throwFromRow">Whether the row read should throw.</param>
    /// <returns>The asynchronous assertions.</returns>
    /// <remarks>GetValueCore is an RPF extension used to observe the order established by WPF source.</remarks>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ColumnsPublishBeforeRowReadAndFailure(bool throwFromRow)
    {
        var result = CaptureRun(throwFromRow);
        await Assert.That(result.InitialColumn).IsEqualTo(InitialColumnWidth);
        await Assert.That(result.InitialRow).IsEqualTo(InitialRowHeight);
        await Assert.That(result.InitialChildCalls).IsEqualTo(1);
        await Assert.That(result.BeforeColumn).IsEqualTo(InitialColumnWidth);
        await Assert.That(result.BeforeRow).IsEqualTo(InitialRowHeight);
        await Assert.That(result.ReadCalls).IsEqualTo(1);
        await Assert.That(result.ObservedColumn).IsEqualTo(RevisedColumnWidth);
        await Assert.That(result.ObservedRow).IsEqualTo(InitialRowHeight);
        await Assert.That(result.ObservedChildCalls).IsEqualTo(1);
        await Assert.That(result.FinalColumn).IsEqualTo(RevisedColumnWidth);
        if (throwFromRow)
        {
            await Assert.That(result.Failure).IsSameReferenceAs(result.ExpectedFailure);
            await Assert.That(result.FinalRow).IsEqualTo(InitialRowHeight);
            await Assert.That(result.FinalChildCalls).IsEqualTo(1);
            return;
        }

        await Assert.That(result.Failure).IsNull();
        await Assert.That(result.FinalRow).IsEqualTo(RevisedRowHeight);
        await Assert.That(result.FinalChildCalls).IsEqualTo(TwoArrangePasses);
    }

    /// <summary>Captures arrange observations before any asynchronous assertions.</summary>
    /// <param name="throwFromRow">Whether the row read should throw.</param>
    /// <returns>The initial, intermediate, and final observations.</returns>
    private static (double InitialColumn, double InitialRow, int InitialChildCalls, double BeforeColumn, double BeforeRow,
        int ReadCalls, double ObservedColumn, double ObservedRow, int ObservedChildCalls, double FinalColumn, double FinalRow,
        int FinalChildCalls, Exception? Failure, Exception ExpectedFailure) CaptureRun(bool throwFromRow)
    {
        var (grid, firstColumn, secondColumn, firstRow, secondRow, child) = CreateGrid();
        grid.Measure(new(InitialWidth, InitialHeight));
        grid.Arrange(new(0, 0, InitialWidth, InitialHeight));
        var initialColumn = secondColumn.Offset;
        var initialRow = secondRow.Offset;
        var initialChildCalls = child.Calls;
        firstColumn.Width = new(RevisedColumnWidth);
        firstRow.Height = new(RevisedRowHeight);
        grid.Measure(new(RevisedWidth, RevisedHeight));
        var beforeColumn = secondColumn.Offset;
        var beforeRow = secondRow.Offset;
        var observedColumn = 0D;
        var observedRow = 0D;
        var observedChildCalls = 0;
        var readCalls = 0;
        var expectedFailure = new InvalidOperationException("row resolution failed");
        firstRow.NextHeightRead = () =>
        {
            readCalls++;
            observedColumn = secondColumn.Offset;
            observedRow = secondRow.Offset;
            observedChildCalls = child.Calls;
            if (!throwFromRow)
            {
                return;
            }

            throw expectedFailure;
        };

        Exception? failure = null;
        try
        {
            grid.Arrange(new(0, 0, RevisedWidth, RevisedHeight));
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        return (initialColumn, initialRow, initialChildCalls, beforeColumn, beforeRow, readCalls, observedColumn,
            observedRow, observedChildCalls, secondColumn.Offset, secondRow.Offset, child.Calls, failure, expectedFailure);
    }

    /// <summary>Creates two tracks on each axis and a child that counts arrangements.</summary>
    /// <returns>The grid and its observed definitions and child.</returns>
    private static (Grid Grid, ColumnDefinition FirstColumn, ColumnDefinition SecondColumn, ReadProbeRow FirstRow,
        RowDefinition SecondRow, ArrangeProbe Child) CreateGrid()
    {
        var grid = new Grid();
        var firstColumn = new ColumnDefinition { Width = new(InitialColumnWidth) };
        var secondColumn = new ColumnDefinition();
        var firstRow = new ReadProbeRow { Height = new(InitialRowHeight) };
        var secondRow = new RowDefinition();
        var child = new ArrangeProbe();
        grid.ColumnDefinitions.Add(firstColumn);
        grid.ColumnDefinitions.Add(secondColumn);
        grid.RowDefinitions.Add(firstRow);
        grid.RowDefinitions.Add(secondRow);
        Grid.SetColumn(child, 1);
        Grid.SetRow(child, 1);
        _ = grid.Children.Add(child);
        return (grid, firstColumn, secondColumn, firstRow, secondRow, child);
    }

    /// <summary>Observes an RPF dependency-property read without changing the returned value.</summary>
    private sealed class ReadProbeRow : RowDefinition
    {
        /// <summary>Gets or sets the callback for the next height read.</summary>
        internal Action? NextHeightRead { get; set; }

        /// <inheritdoc/>
        protected override object? GetValueCore(DependencyProperty dp)
        {
            var value = base.GetValueCore(dp);
            if (ReferenceEquals(dp, HeightProperty) && NextHeightRead is { } callback)
            {
                NextHeightRead = null;
                callback();
            }

            return value;
        }
    }

    /// <summary>Counts arrangements of the child cell.</summary>
    private sealed class ArrangeProbe : UIElement
    {
        /// <summary>Gets the completed and in-progress arrange count.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        protected override void ArrangeCore(Size finalSize) => Calls++;
    }
}
