// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies star tracks remain bounded by finite grid constraints.</summary>
public sealed class GridStarOverflowTests
{
    /// <summary>The fixed edge track extent.</summary>
    private const double EdgeExtent = 20;

    /// <summary>The natural content extent.</summary>
    private const double NaturalContentExtent = 1000;

    /// <summary>The finite grid extent.</summary>
    private const double FiniteExtent = 100;

    /// <summary>The expected remaining star track extent.</summary>
    private const double StarExtent = 60;

    /// <summary>The width of the auto-row sibling.</summary>
    private const double AutoSiblingWidth = 40;

    /// <summary>The number of fixed edge tracks.</summary>
    private const int FixedTrackCount = 2;

    /// <summary>Verifies a finite star row does not retain oversized natural content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FiniteStarRowDoesNotOverflowForTallContent()
    {
        var grid = CreateVerticalGrid(out var child);
        grid.Measure(new(FiniteExtent, FiniteExtent));
        grid.Arrange(new(0, 0, FiniteExtent, FiniteExtent));

        await Assert.That(grid.DesiredSize.Height).IsEqualTo(FiniteExtent);
        await Assert.That(grid.RowDefinitions[1].ActualHeight).IsEqualTo(StarExtent);
        await Assert.That(child.LastMeasureConstraint.Height).IsEqualTo(StarExtent);
        await Assert.That(child.DesiredSize.Height).IsEqualTo(StarExtent);
    }

    /// <summary>Verifies a finite star column does not retain oversized natural content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FiniteStarColumnDoesNotOverflowForWideContent()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = new(EdgeExtent) });
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new() { Width = new(EdgeExtent) });
        var child = new NaturalSizeElement(new(NaturalContentExtent, EdgeExtent));
        Grid.SetColumn(child, 1);
        _ = grid.Children.Add(child);

        grid.Measure(new(FiniteExtent, FiniteExtent));
        grid.Arrange(new(0, 0, FiniteExtent, FiniteExtent));

        await Assert.That(grid.DesiredSize.Width).IsEqualTo(FiniteExtent);
        await Assert.That(grid.ColumnDefinitions[1].ActualWidth).IsEqualTo(StarExtent);
        await Assert.That(child.LastMeasureConstraint.Width).IsEqualTo(StarExtent);
        await Assert.That(child.DesiredSize.Width).IsEqualTo(StarExtent);
    }

    /// <summary>Verifies a child spanning auto and star rows remains within finite grid height.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FiniteAutoAndStarSpanDoesNotOverflowForTallContent()
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new());
        var child = new NaturalSizeElement(new(StarExtent, NaturalContentExtent));
        Grid.SetRowSpan(child, FixedTrackCount);
        _ = grid.Children.Add(child);

        grid.Measure(new(FiniteExtent, FiniteExtent));
        grid.Arrange(new(0, 0, FiniteExtent, FiniteExtent));

        await Assert.That(grid.DesiredSize.Height).IsEqualTo(FiniteExtent);
        await Assert.That(grid.RowDefinitions[0].ActualHeight).IsEqualTo(0D);
        await Assert.That(grid.RowDefinitions[1].ActualHeight).IsEqualTo(FiniteExtent);
        await Assert.That(child.LastMeasureConstraint.Height).IsEqualTo(FiniteExtent);
    }

    /// <summary>Verifies auto content takes precedence before distributing finite star space.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AutoSiblingTakesItsDesiredHeightBeforeStarSpaceIsDistributed()
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new());
        var spanningChild = new NaturalSizeElement(new(StarExtent, NaturalContentExtent));
        Grid.SetRowSpan(spanningChild, FixedTrackCount);
        _ = grid.Children.Add(spanningChild);
        _ = grid.Children.Add(new Border { Width = AutoSiblingWidth, Height = EdgeExtent });

        grid.Measure(new(FiniteExtent, FiniteExtent));
        grid.Arrange(new(0, 0, FiniteExtent, FiniteExtent));

        await Assert.That(grid.DesiredSize.Height).IsEqualTo(FiniteExtent);
        await Assert.That(grid.RowDefinitions[0].ActualHeight).IsEqualTo(EdgeExtent);
        await Assert.That(grid.RowDefinitions[1].ActualHeight).IsEqualTo(FiniteExtent - EdgeExtent);
        await Assert.That(spanningChild.LastMeasureConstraint.Height).IsEqualTo(FiniteExtent);
    }

    /// <summary>Verifies star rows restore natural sizing after an infinite measure; the actual height follows the arrange pass (Grid.cs, GetFinalRowDefinitionHeight).</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FiniteStarRowRestoresItsConstraintAfterInfiniteMeasure()
    {
        var grid = CreateVerticalGrid(out _);
        grid.Measure(new(FiniteExtent, FiniteExtent));
        grid.Arrange(new(0, 0, FiniteExtent, FiniteExtent));
        grid.Measure(new(FiniteExtent, double.PositiveInfinity));
        grid.Arrange(new(0, 0, FiniteExtent, (EdgeExtent * FixedTrackCount) + NaturalContentExtent));

        await Assert.That(grid.DesiredSize.Height).IsEqualTo((EdgeExtent * FixedTrackCount) + NaturalContentExtent);
        await Assert.That(grid.RowDefinitions[1].ActualHeight).IsEqualTo(NaturalContentExtent);

        grid.Measure(new(FiniteExtent, FiniteExtent));
        grid.Arrange(new(0, 0, FiniteExtent, FiniteExtent));

        await Assert.That(grid.DesiredSize.Height).IsEqualTo(FiniteExtent);
        await Assert.That(grid.RowDefinitions[1].ActualHeight).IsEqualTo(StarExtent);
    }

    /// <summary>Creates a grid with fixed edge rows around a natural-size child.</summary>
    /// <param name="child">The child in the star row.</param>
    /// <returns>The configured grid.</returns>
    private static Grid CreateVerticalGrid(out NaturalSizeElement child)
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = new(EdgeExtent) });
        grid.RowDefinitions.Add(new());
        grid.RowDefinitions.Add(new() { Height = new(EdgeExtent) });
        child = new(new(EdgeExtent, NaturalContentExtent));
        Grid.SetRow(child, 1);
        _ = grid.Children.Add(child);
        return grid;
    }

    /// <summary>Returns a fixed natural size and records each measurement constraint.</summary>
    /// <param name="naturalSize">The natural content size.</param>
    private sealed class NaturalSizeElement(Size naturalSize) : FrameworkElement
    {
        /// <summary>Gets the most recent measurement constraint.</summary>
        public Size LastMeasureConstraint { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize)
        {
            LastMeasureConstraint = availableSize;
            return naturalSize;
        }
    }
}
