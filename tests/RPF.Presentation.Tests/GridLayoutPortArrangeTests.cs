// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>
/// Pins the arrange pass of the Grid to dotnet/wpf v11.0.0 Grid.cs: SetFinalSizeMaxDiscrepancy (star distribution with minimum and
/// maximum, weights, overflow, layout rounding) and the offsets ArrangeOverride publishes.
/// </summary>
public sealed class GridLayoutPortArrangeTests
{
    /// <summary>The height used by every grid.</summary>
    private const double Height = 40;

    /// <summary>The minimum width of a constrained star column.</summary>
    private const double MinimumWidth = 80;

    /// <summary>The width of the narrow grid, which is smaller than the sum of the minimum widths.</summary>
    private const double NarrowWidth = 150;

    /// <summary>The width a star column receives next to a column held at its minimum in the narrow grid.</summary>
    private const double NarrowStar = 35;

    /// <summary>The width of the wide grid, where the minimum is not binding.</summary>
    private const double WideWidth = 300;

    /// <summary>The width every column of the wide grid receives.</summary>
    private const double WideThird = 100;

    /// <summary>The maximum width of a constrained star column.</summary>
    private const double MaximumWidth = 50;

    /// <summary>The width a column receives next to a column held at its maximum in the wide grid.</summary>
    private const double AfterMaximum = 125;

    /// <summary>The width of the fractional-weight grid.</summary>
    private const double FractionalWidth = 200;

    /// <summary>The minimum width that overrides a fractional weight.</summary>
    private const double FractionalMinimum = 150;

    /// <summary>The width that is left for a fractional weight.</summary>
    private const double FractionalRest = 50;

    /// <summary>The star weight that overflows when summed.</summary>
    private const double HugeWeight = 1e308;

    /// <summary>The width of the rounded grid.</summary>
    private const double RoundedWidth = 100;

    /// <summary>The first rounded column width after the remainder was handed out.</summary>
    private const double RoundedFirst = 34;

    /// <summary>The other rounded column width.</summary>
    private const double RoundedOther = 33;

    /// <summary>The offset of the third rounded column.</summary>
    private const double RoundedThirdOffset = 67;

    /// <summary>The fixed column width of the cell test.</summary>
    private const double FixedColumn = 30;

    /// <summary>The width of the cell test grid.</summary>
    private const double CellGridWidth = 100;

    /// <summary>The number of digits the overflow test rounds its sizes to.</summary>
    private const int Digits = 6;

    /// <summary>The tolerance of a third of the width, which the star distribution computes by sorted partial sums (Grid.cs, phase 4).</summary>
    private const double FractionalTolerance = 1e-9;

    /// <summary>The number of columns the fractional test splits the width into.</summary>
    private const int ThirdsCount = 3;

    /// <summary>The weight of a fractional star.</summary>
    private const double HalfWeight = 0.5;

    /// <summary>A star column with a minimum is held at its minimum when its proportion is smaller (Grid.cs, SetFinalSizeMaxDiscrepancy phase 3, min list).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StarColumnWithMinimumIsHeldAtItsMinimumInANarrowGrid()
    {
        var grid = ThreeStars(MinimumWidth, double.PositiveInfinity);
        Layout(grid, NarrowWidth);

        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(MinimumWidth);
        await Assert.That(grid.ColumnDefinitions[1].ActualWidth).IsEqualTo(NarrowStar);
        await Assert.That(grid.ColumnDefinitions[2].ActualWidth).IsEqualTo(NarrowStar);
        await Assert.That(grid.ColumnDefinitions[1].Offset).IsEqualTo(MinimumWidth);
        await Assert.That(grid.ColumnDefinitions[2].Offset).IsEqualTo(MinimumWidth + NarrowStar);
    }

    /// <summary>A minimum that the proportion already satisfies does not change the distribution (Grid.cs, Choose returns null).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StarColumnMinimumDoesNotBindInAWideGrid()
    {
        var grid = ThreeStars(MinimumWidth, double.PositiveInfinity);
        Layout(grid, WideWidth);

        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(WideThird);
        await Assert.That(grid.ColumnDefinitions[1].ActualWidth).IsEqualTo(WideThird);
        await Assert.That(grid.ColumnDefinitions[2].ActualWidth).IsEqualTo(WideThird);
    }

    /// <summary>A star column with a maximum is capped and the others share the rest (Grid.cs, SetFinalSizeMaxDiscrepancy phase 3, max list).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StarColumnWithMaximumIsCappedAndTheOthersShareTheRest()
    {
        var grid = ThreeStars(0, MaximumWidth);
        Layout(grid, WideWidth);

        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(MaximumWidth);
        await Assert.That(grid.ColumnDefinitions[1].ActualWidth).IsEqualTo(AfterMaximum);
        await Assert.That(grid.ColumnDefinitions[2].ActualWidth).IsEqualTo(AfterMaximum);
    }

    /// <summary>Weights smaller than one distribute in proportion, and a minimum can still take its share first (Grid.cs, StarWeight and phase 4).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FractionalWeightsDistributeInProportionAndHonourAMinimum()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = new(HalfWeight, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = new(HalfWeight, GridUnitType.Star), MinWidth = FractionalMinimum });
        Layout(grid, FractionalWidth);

        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(FractionalRest);
        await Assert.That(grid.ColumnDefinitions[1].ActualWidth).IsEqualTo(FractionalMinimum);
    }

    /// <summary>Weights whose sum would overflow are scaled by a power of two and still divide the space evenly (Grid.cs, phase 1 scale).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HugeStarWeightsAreScaledAndDivideTheSpaceEvenly()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = new(HugeWeight, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = new(HugeWeight, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = new(HugeWeight, GridUnitType.Star) });
        Layout(grid, WideWidth);

        await Assert.That(Math.Round(grid.ColumnDefinitions[0].ActualWidth, Digits)).IsEqualTo(WideThird);
        await Assert.That(Math.Round(grid.ColumnDefinitions[1].ActualWidth, Digits)).IsEqualTo(WideThird);
        await Assert.That(Math.Round(grid.ColumnDefinitions[2].ActualWidth, Digits)).IsEqualTo(WideThird);
    }

    /// <summary>A grid arranged smaller than the sum of its minimums still gives every star column its minimum (Grid.cs, phase 3 until no space remains).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GridSmallerThanTheMinimumsKeepsEveryMinimum()
    {
        var grid = new Grid { Width = RoundedWidth };
        grid.ColumnDefinitions.Add(new() { MinWidth = MinimumWidth });
        grid.ColumnDefinitions.Add(new() { MinWidth = MinimumWidth });
        grid.Measure(new(WideWidth, Height));
        grid.Arrange(new(0, 0, RoundedWidth, Height));

        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(MinimumWidth);
        await Assert.That(grid.ColumnDefinitions[1].ActualWidth).IsEqualTo(MinimumWidth);
    }

    /// <summary>With layout rounding the rounded columns still add up to the final size, the remainder going to the first column (Grid.cs, phase 5).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LayoutRoundingKeepsTheColumnsSummingToTheFinalSize()
    {
        var grid = new Grid { UseLayoutRounding = true };
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new());
        Layout(grid, RoundedWidth);

        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(RoundedFirst);
        await Assert.That(grid.ColumnDefinitions[1].ActualWidth).IsEqualTo(RoundedOther);
        await Assert.That(grid.ColumnDefinitions[2].ActualWidth).IsEqualTo(RoundedOther);
        await Assert.That(grid.ColumnDefinitions[2].Offset).IsEqualTo(RoundedThirdOffset);
    }

    /// <summary>Without layout rounding the columns keep their fractional sizes (Grid.cs, phase 5 only runs with UseLayoutRounding).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutLayoutRoundingTheColumnsStayFractional()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new());
        Layout(grid, RoundedWidth);

        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(RoundedWidth / ThirdsCount).Within(FractionalTolerance);
    }

    /// <summary>ArrangeOverride hands each child the size of its cell (Grid.cs, ArrangeOverride and GetFinalSizeForRange).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildrenAreArrangedInTheirCells()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = new(FixedColumn) });
        grid.ColumnDefinitions.Add(new());
        var child = new GridRecordingElement(new(1, 1));
        Grid.SetColumn(child, 1);
        _ = grid.Children.Add(child);
        Layout(grid, CellGridWidth);

        await Assert.That(child.LastArrange).IsEqualTo(new(CellGridWidth - FixedColumn, Height));
    }

    /// <summary>Creates three star columns, the first with a minimum and a maximum.</summary>
    /// <param name="minimum">The minimum of the first column.</param>
    /// <param name="maximum">The maximum of the first column.</param>
    /// <returns>The grid.</returns>
    private static Grid ThreeStars(double minimum, double maximum)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { MinWidth = minimum, MaxWidth = maximum });
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new());
        return grid;
    }

    /// <summary>Measures and arranges a grid at a width.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="width">The width.</param>
    private static void Layout(Grid grid, double width)
    {
        grid.Measure(new(width, Height));
        grid.Arrange(new(0, 0, width, Height));
    }
}
