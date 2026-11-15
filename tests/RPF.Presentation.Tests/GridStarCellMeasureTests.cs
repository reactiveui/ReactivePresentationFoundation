// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a grid measures a cell in proportional tracks once, with the size of its resolved tracks, as WPF does.</summary>
public sealed class GridStarCellMeasureTests
{
    /// <summary>The width and height the grid is measured with.</summary>
    private const double Available = 300;

    /// <summary>The width of the element in an auto column.</summary>
    private const double AutoWidth = 40;

    /// <summary>The number of columns of the spanning scene.</summary>
    private const int ColumnCount = 3;

    /// <summary>Verifies a cell that spans auto columns and a star column is never measured without a limit: it gets the width of all its columns.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CellSpanningAutoAndStarColumnsGetsTheirWidth()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        var spanning = new Probe();
        Grid.SetColumnSpan(spanning, ColumnCount);
        var left = new Border { Width = AutoWidth };
        var right = new Border { Width = AutoWidth };
        Grid.SetColumn(right, ColumnCount - 1);
        _ = grid.Children.Add(spanning);
        _ = grid.Children.Add(left);
        _ = grid.Children.Add(right);

        grid.Measure(new(Available, Available));

        await Assert.That(spanning.Constraints).IsEquivalentTo([new Size(Available, Available)]);
    }

    /// <summary>Verifies a cell in a star row and a star column is measured once per measure of the grid, with the size of its tracks.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StarCellIsMeasuredOnce()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) });
        var star = new Probe();
        Grid.SetColumn(star, 1);
        _ = grid.Children.Add(new Border { Width = AutoWidth });
        _ = grid.Children.Add(star);

        grid.Measure(new(Available, Available));

        await Assert.That(star.Constraints).IsEquivalentTo([new Size(Available - AutoWidth, Available)]);
    }

    /// <summary>Verifies a cell in a star column and an auto row still sizes its row.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StarColumnCellStillSizesItsAutoRow()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) });
        _ = grid.Children.Add(new Border { Height = AutoWidth });

        grid.Measure(new(Available, Available));
        grid.Arrange(new(0, 0, Available, Available));

        await Assert.That(grid.RowDefinitions[0].ActualHeight).IsEqualTo(AutoWidth);
        await Assert.That(grid.RowDefinitions[1].ActualHeight).IsEqualTo(Available - AutoWidth);
    }

    /// <summary>Records the constraints an element is measured with.</summary>
    private sealed class Probe : FrameworkElement
    {
        /// <summary>Gets the constraints of the measure passes, in order.</summary>
        public List<Size> Constraints { get; } = [];

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Constraints.Add(availableSize);
            return default;
        }
    }
}
