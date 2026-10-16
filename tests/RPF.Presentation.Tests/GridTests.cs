// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies defined grid tracks and their invalidation.</summary>
public sealed class GridTests
{
    /// <summary>The ContentExtent test value.</summary>
    private const double ContentExtent = 10;

    /// <summary>The FixedRowHeight test value.</summary>
    private const double FixedRowHeight = 20;

    /// <summary>The SecondRowHeight test value.</summary>
    private const double SecondRowHeight = 30;

    /// <summary>The FooterHeight test value.</summary>
    private const double FooterHeight = 15;

    /// <summary>The MinimumExtent test value.</summary>
    private const double MinimumExtent = 40;

    /// <summary>The DashboardExtent test value.</summary>
    private const double DashboardExtent = 200;

    /// <summary>The RemainingHeight test value.</summary>
    private const double RemainingHeight = 155;

    /// <summary>The FooterOffset test value.</summary>
    private const double FooterOffset = 185;

    /// <summary>The DesiredHeight test value.</summary>
    private const double DesiredHeight = 75;

    /// <summary>The FixedColumnWidth test value.</summary>
    private const double FixedColumnWidth = 50;

    /// <summary>The GridWidth test value.</summary>
    private const double GridWidth = 300;

    /// <summary>The GridHeight test value.</summary>
    private const double GridHeight = 100;

    /// <summary>The RemainingWidth test value.</summary>
    private const double RemainingWidth = 210;

    /// <summary>The SpanWidth test value.</summary>
    private const double SpanWidth = 250;

    /// <summary>The TwoTracks test value.</summary>
    private const int TwoTracks = 2;

    /// <summary>Verifies content rows leave remaining space for the star row.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AutoRowsLeaveRemainingSpaceForStarRow()
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new());
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var heights = new double[] { ContentExtent, FixedRowHeight, SecondRowHeight, FooterHeight };
        for (var index = 0; index < heights.Length; index++)
        {
            var child = new TrackElement(new(MinimumExtent, heights[index]));
            Grid.SetRow(child, index);
            _ = grid.Children.Add(child);
        }

        grid.Measure(new(DashboardExtent, DashboardExtent));
        grid.Arrange(new(0, 0, DashboardExtent, DashboardExtent));
        await Assert.That(grid.RowDefinitions[TwoTracks].ActualHeight).IsEqualTo(RemainingHeight);
        await Assert.That(grid.Children[3].Bounds.Y).IsEqualTo(FooterOffset);
        await Assert.That(grid.DesiredSize.Height).IsEqualTo(DesiredHeight);
    }

    /// <summary>Verifies fixed and constrained weighted star columns.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StarColumnsRedistributeAtMaximum()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = new(FixedColumnWidth) });
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star), MaxWidth = MinimumExtent });
        grid.ColumnDefinitions.Add(new() { Width = new(TwoTracks, GridUnitType.Star) });
        var child = new TrackElement(new(ContentExtent, ContentExtent));
        Grid.SetColumn(child, 1);
        Grid.SetColumnSpan(child, TwoTracks);
        _ = grid.Children.Add(child);
        grid.Measure(new(GridWidth, GridHeight));
        grid.Arrange(new(0, 0, GridWidth, GridHeight));
        await Assert.That(grid.ColumnDefinitions[1].ActualWidth).IsEqualTo(MinimumExtent);
        await Assert.That(grid.ColumnDefinitions[TwoTracks].ActualWidth).IsEqualTo(RemainingWidth);
        await Assert.That(child.Bounds).IsEqualTo(new(FixedColumnWidth, 0, SpanWidth, GridHeight));
    }

    /// <summary>Verifies definition changes and cell changes invalidate cached layout.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefinitionAndCellChangesInvalidateLayout()
    {
        var grid = new Grid();
        var first = new RowDefinition { Height = new(FixedRowHeight) };
        grid.RowDefinitions.Add(first);
        grid.RowDefinitions.Add(new() { Height = new(SecondRowHeight) });
        var child = new TrackElement(new(ContentExtent, ContentExtent));
        _ = grid.Children.Add(child);
        grid.Measure(new(GridHeight, GridHeight));
        grid.Arrange(new(0, 0, GridHeight, GridHeight));
        first.Height = new(MinimumExtent);
        Grid.SetRow(child, 1);
        grid.Measure(new(GridHeight, GridHeight));
        grid.Arrange(new(0, 0, GridHeight, GridHeight));
        await Assert.That(child.Bounds.Y).IsEqualTo(MinimumExtent);
        _ = grid.RowDefinitions.Remove(first);
        grid.Measure(new(GridHeight, GridHeight));
        grid.Arrange(new(0, 0, GridHeight, GridHeight));
        await Assert.That(child.Bounds.Y).IsEqualTo(0D);
        var another = new Grid();
        another.RowDefinitions.Add(first);
        await Assert.That(another.RowDefinitions.Count).IsEqualTo(1);
    }

    /// <summary>Verifies minima take precedence and definitions reject invalid ownership.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstraintsAndOwnershipAreValidated()
    {
        var grid = new Grid();
        var row = new RowDefinition { MinHeight = MinimumExtent, MaxHeight = FixedRowHeight };
        grid.RowDefinitions.Add(row);
        grid.Measure(new(GridHeight, GridHeight));
        grid.Arrange(new(0, 0, GridHeight, GridHeight));
        await Assert.That(row.ActualHeight).IsEqualTo(MinimumExtent);
        await Assert.That(() => grid.RowDefinitions.Add(row)).Throws<InvalidOperationException>();
        await Assert.That(() => row.MinHeight = double.NaN).Throws<ArgumentException>();
        await Assert.That(static () => Grid.SetRowSpan(new TrackElement(new(1, 1)), 0)).Throws<ArgumentException>();
        await Assert.That(default(GridLength).IsAuto).IsTrue();
        await Assert.That(default(GridLength).Value).IsEqualTo(1D);
        await Assert.That(default(GridLength).IsAbsolute).IsFalse();
    }

    /// <summary>Returns a deterministic desired content size.</summary>
    /// <param name="desired">The desired extent.</param>
    private sealed class TrackElement(Size desired) : UIElement
    {
        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => desired;
    }
}
