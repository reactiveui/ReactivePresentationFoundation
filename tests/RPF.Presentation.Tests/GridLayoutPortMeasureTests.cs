// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>
/// Pins the measure pass of the Grid to dotnet/wpf v11.0.0 Grid.cs: the order of the four cell groups in MeasureOverride, the constraint
/// MeasureCell passes to each group, the span distribution of EnsureMinSizeInDefinitionRange, and the single measure of star cells.
/// </summary>
public sealed class GridLayoutPortMeasureTests
{
    /// <summary>The finite grid width.</summary>
    private const double GridWidth = 200;

    /// <summary>The finite grid height.</summary>
    private const double GridHeight = 100;

    /// <summary>The natural width of the first child.</summary>
    private const double FirstWidth = 50;

    /// <summary>The natural height of the first child.</summary>
    private const double FirstHeight = 30;

    /// <summary>The natural width of the second child.</summary>
    private const double SecondWidth = 40;

    /// <summary>The natural height of the second child.</summary>
    private const double SecondHeight = 20;

    /// <summary>The width of the track a star column leaves after one auto column of the second child's width.</summary>
    private const double StarAfterAuto = 160;

    /// <summary>The height a star row leaves after an auto row of the first child's height.</summary>
    private const double StarRowAfterAuto = 70;

    /// <summary>The width of a first track in the span tests.</summary>
    private const double SpanFirst = 10;

    /// <summary>The width of a second track in the span tests.</summary>
    private const double SpanSecond = 30;

    /// <summary>The width a spanning child requests.</summary>
    private const double SpanRequest = 100;

    /// <summary>The maximum width of the second track of the capped span test.</summary>
    private const double SpanCap = 35;

    /// <summary>The width a spanning child requests over an auto and a star column.</summary>
    private const double MixedSpanRequest = 50;

    /// <summary>The width the first track receives when the span is spread evenly (Grid.cs, EnsureMinSizeInDefinitionRange, second branch).</summary>
    private const double SpanFirstEven = 40;

    /// <summary>The width the second track receives when the span is spread evenly.</summary>
    private const double SpanSecondEven = 60;

    /// <summary>The width the first track receives when the second track is capped.</summary>
    private const double SpanFirstCapped = 65;

    /// <summary>The number of children the sum tests place.</summary>
    private const int TwoMeasures = 2;

    /// <summary>The summed desired width of the two children.</summary>
    private const double SummedWidth = FirstWidth + SecondWidth;

    /// <summary>The summed desired height of the circular case.</summary>
    private const double CircularHeight = FirstHeight + SecondHeight;

    /// <summary>The half of the grid width one of two star columns receives.</summary>
    private const double HalfWidth = GridWidth / 2;

    /// <summary>Each star cell of a grid with only star tracks on finite axes is measured once with its resolved track size (Grid.cs, group 4 in MeasureOverride).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StarCellsOnFiniteAxesAreMeasuredOnce()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new());
        var first = Place(grid, FirstWidth, FirstHeight, 0, 0);
        var second = Place(grid, SecondWidth, SecondHeight, 0, 1);
        grid.Measure(new(GridWidth, GridHeight));

        await Assert.That(first.Measures.Count).IsEqualTo(1);
        await Assert.That(first.Measures[0]).IsEqualTo(new(HalfWidth, GridHeight));
        await Assert.That(second.Measures.Count).IsEqualTo(1);
        await Assert.That(second.Measures[0]).IsEqualTo(new(HalfWidth, GridHeight));
        await Assert.That(grid.DesiredSize).IsEqualTo(new(SummedWidth, FirstHeight));
    }

    /// <summary>A cell in an auto row and a star column is measured to content in height with the resolved star width (Grid.cs, group 3, MeasureCell).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutoRowStarColumnCellGetsResolvedWidthAndInfiniteHeight()
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new());
        var child = Place(grid, FirstWidth, FirstHeight, 0, 0);
        grid.Measure(new(GridWidth, GridHeight));

        await Assert.That(child.Measures.Count).IsEqualTo(1);
        await Assert.That(child.Measures[0]).IsEqualTo(new(GridWidth, double.PositiveInfinity));
        await Assert.That(grid.DesiredSize).IsEqualTo(new(FirstWidth, FirstHeight));
    }

    /// <summary>A cell in a star row and an auto column is measured to content in width with the resolved star height (Grid.cs, group 2, MeasureCell).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StarRowAutoColumnCellGetsInfiniteWidthAndResolvedHeight()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        var child = Place(grid, SecondWidth, SecondHeight, 0, 0);
        grid.Measure(new(GridWidth, GridHeight));

        await Assert.That(child.Measures.Count).IsEqualTo(1);
        await Assert.That(child.Measures[0]).IsEqualTo(new(double.PositiveInfinity, GridHeight));
        await Assert.That(grid.DesiredSize).IsEqualTo(new(SecondWidth, SecondHeight));
    }

    /// <summary>A cell in an auto row and an auto column is measured to content on both axes (Grid.cs, group 1, MeasureCell).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutoRowAutoColumnCellIsMeasuredToContent()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var child = Place(grid, SecondWidth, SecondHeight, 0, 0);
        grid.Measure(new(GridWidth, GridHeight));

        await Assert.That(child.Measures.Count).IsEqualTo(1);
        await Assert.That(child.Measures[0]).IsEqualTo(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(grid.DesiredSize).IsEqualTo(new(SecondWidth, SecondHeight));
    }

    /// <summary>A cell spanning an auto and a star column belongs to group 3: it is measured with the sum of the auto minimum and the resolved star (Grid.cs, GetMeasureSizeForRange).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SpanOverAutoAndStarIsMeasuredWithTheResolvedRangeAndFitsTheStar()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new());
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        _ = Place(grid, SpanFirst, SpanFirst, 0, 0);
        var span = Place(grid, MixedSpanRequest, SpanFirst, 0, 0);
        Grid.SetColumnSpan(span, TwoMeasures);
        grid.Measure(new(GridWidth, GridHeight));
        grid.Arrange(new(0, 0, GridWidth, GridHeight));

        // Auto column 10 (its own child) + star 190 = 200 (group 3 runs after ResolveStar of the columns).
        await Assert.That(span.Measures.Count).IsEqualTo(1);
        await Assert.That(span.Measures[0]).IsEqualTo(new(GridWidth, double.PositiveInfinity));

        // The request of 50 fits the preferred size of the range, so only the star track grows (auto tracks stay tight): 10 + 40.
        await Assert.That(grid.DesiredSize.Width).IsEqualTo(MixedSpanRequest);
        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(SpanFirst);
    }

    /// <summary>
    /// Auto rows with star-column cells and star rows with auto-column cells depend on each other: the loop measures the group 2 cell to
    /// infinity first, then with the resolved row (Grid.cs, the c_layoutLoopMaxCount branch).
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CircularAutoStarCaseConvergesAfterTheDocumentedMeasures()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new());
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new());
        var autoRowStarColumn = Place(grid, FirstWidth, FirstHeight, 0, 1);
        var starRowAutoColumn = Place(grid, SecondWidth, SecondHeight, 1, 0);
        grid.Measure(new(GridWidth, GridHeight));

        await Assert.That(autoRowStarColumn.Measures.Count).IsEqualTo(1);
        await Assert.That(autoRowStarColumn.Measures[0]).IsEqualTo(new(StarAfterAuto, double.PositiveInfinity));
        await Assert.That(starRowAutoColumn.Measures.Count).IsEqualTo(TwoMeasures);
        await Assert.That(starRowAutoColumn.Measures[0]).IsEqualTo(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(starRowAutoColumn.Measures[1]).IsEqualTo(new(double.PositiveInfinity, StarRowAfterAuto));
        await Assert.That(grid.DesiredSize).IsEqualTo(new(SummedWidth, CircularHeight));
    }

    /// <summary>
    /// A span over two auto columns grows both of them evenly beyond their own content (Grid.cs, EnsureMinSizeInDefinitionRange, the
    /// branch where the request is bigger than the preferred size).
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SpanOverAutoColumnsIsSpreadEvenlyOnTopOfTheirContent()
    {
        var grid = SpanGrid(double.PositiveInfinity);
        grid.Measure(new(GridWidth, GridHeight));
        grid.Arrange(new(0, 0, GridWidth, GridHeight));

        await Assert.That(grid.DesiredSize.Width).IsEqualTo(SpanRequest);
        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(SpanFirstEven);
        await Assert.That(grid.ColumnDefinitions[1].ActualWidth).IsEqualTo(SpanSecondEven);
    }

    /// <summary>A track with a maximum is filled up to that maximum and the rest of the span goes to the other tracks (Grid.cs, EnsureMinSizeInDefinitionRange sorted by SizeCache).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SpanOverAutoColumnsRespectsTheMaximumOfATrack()
    {
        var grid = SpanGrid(SpanCap);
        grid.Measure(new(GridWidth, GridHeight));
        grid.Arrange(new(0, 0, GridWidth, GridHeight));

        await Assert.That(grid.DesiredSize.Width).IsEqualTo(SpanRequest);
        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(SpanFirstCapped);
        await Assert.That(grid.ColumnDefinitions[1].ActualWidth).IsEqualTo(SpanCap);
    }

    /// <summary>Star tracks on an infinite axis are treated as auto: cells are measured to content and the grid desires the sum (Grid.cs, ValidateDefinitionsLayout with treatStarAsAuto).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StarTracksAtInfinityMeasureToContentAndDesireTheSum()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new());
        var first = Place(grid, FirstWidth, FirstHeight, 0, 0);
        var second = Place(grid, SecondWidth, SecondHeight, 0, 1);
        grid.Measure(new(double.PositiveInfinity, double.PositiveInfinity));

        await Assert.That(first.Measures.Count).IsEqualTo(1);
        await Assert.That(first.Measures[0]).IsEqualTo(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(second.Measures[0]).IsEqualTo(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(grid.DesiredSize).IsEqualTo(new(SummedWidth, FirstHeight));
    }

    /// <summary>A grid that never touched its definitions measures every child with the constraint and desires the maximum (Grid.cs, MeasureOverride with ExtData == null).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GridWithoutDefinitionsMeasuresChildrenWithTheConstraint()
    {
        var grid = new Grid();
        var first = new GridRecordingElement(new(FirstWidth, SecondHeight));
        var second = new GridRecordingElement(new(SecondWidth, FirstHeight));
        _ = grid.Children.Add(first);
        _ = grid.Children.Add(second);
        grid.Measure(new(GridWidth, GridHeight));
        grid.Arrange(new(0, 0, GridWidth, GridHeight));

        await Assert.That(first.Measures.Count).IsEqualTo(1);
        await Assert.That(first.Measures[0]).IsEqualTo(new(GridWidth, GridHeight));
        await Assert.That(second.Measures[0]).IsEqualTo(new(GridWidth, GridHeight));
        await Assert.That(grid.DesiredSize).IsEqualTo(new(FirstWidth, FirstHeight));
        await Assert.That(first.LastArrange).IsEqualTo(new(GridWidth, GridHeight));
    }

    /// <summary>Creates a recording child in a cell.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="width">The natural width.</param>
    /// <param name="height">The natural height.</param>
    /// <param name="row">The row.</param>
    /// <param name="column">The column.</param>
    /// <returns>The child.</returns>
    private static GridRecordingElement Place(Grid grid, double width, double height, int row, int column)
    {
        var child = new GridRecordingElement(new(width, height));
        Grid.SetRow(child, row);
        Grid.SetColumn(child, column);
        _ = grid.Children.Add(child);
        return child;
    }

    /// <summary>Creates two auto columns with one child each and one child spanning both.</summary>
    /// <param name="secondMaximum">The maximum width of the second column.</param>
    /// <returns>The grid.</returns>
    private static Grid SpanGrid(double secondMaximum)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto, MaxWidth = secondMaximum });
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        _ = Place(grid, SpanFirst, SpanFirst, 0, 0);
        _ = Place(grid, SpanSecond, SpanFirst, 0, 1);
        var span = Place(grid, SpanRequest, SpanFirst, 0, 0);
        Grid.SetColumnSpan(span, TwoMeasures);
        return grid;
    }
}
