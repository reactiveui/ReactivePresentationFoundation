// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Pins Grid.ShowGridLines to dotnet/wpf v11.0.0 Grid.cs: the GridLinesRenderer is the last visual child while the property is on and the grid
/// has definitions, and it draws a blue and a yellow dashed line at every definition offset.
/// </summary>
public sealed class GridShowGridLinesTests
{
    /// <summary>The width of the grid.</summary>
    private const double GridWidth = 300;

    /// <summary>The height of the grid.</summary>
    private const double GridHeight = 100;

    /// <summary>The width of the first column.</summary>
    private const double FirstColumn = 50;

    /// <summary>The width of the second column.</summary>
    private const double SecondColumn = 70;

    /// <summary>The offset of the second column.</summary>
    private const double SecondColumnOffset = 120;

    /// <summary>The height of the first row.</summary>
    private const double FirstRow = 30;

    /// <summary>The number of lines of the grid: two column lines and one row line.</summary>
    private const int LineCount = 3;

    /// <summary>Every line is drawn once per pen.</summary>
    private const int PensPerLine = 2;

    /// <summary>The thickness of the pens.</summary>
    private const double PenThickness = 1;

    /// <summary>The dash length.</summary>
    private const double DashLength = 4;

    /// <summary>The grid has no renderer while the property is off.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoRendererWhilePropertyIsOff()
    {
        var grid = CreateGrid(false);

        await Assert.That(VisualTreeHelper.GetChildrenCount(grid)).IsEqualTo(1);
        await Assert.That(grid.ShowGridLines).IsFalse();
    }

    /// <summary>The renderer is the last visual child after the elements while the property is on (Grid.GetVisualChild, VisualChildrenCount).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RendererIsTheLastVisualChild()
    {
        var grid = CreateGrid(true);

        await Assert.That(VisualTreeHelper.GetChildrenCount(grid)).IsEqualTo(PensPerLine);
        await Assert.That(VisualTreeHelper.GetChild(grid, 0)).IsTypeOf<FrameworkElement>();
        var renderer = VisualTreeHelper.GetChild(grid, 1);
        await Assert.That(renderer).IsTypeOf<DrawingVisual>();
        await Assert.That(renderer.GetType().Name).IsEqualTo("GridLinesRenderer");
        await Assert.That(VisualTreeHelper.GetParent(renderer)).IsEqualTo(grid);
    }

    /// <summary>Turning the property off removes the renderer on the next arrange and turning it on adds it again (Grid.EnsureGridLinesRenderer).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RendererFollowsTheProperty()
    {
        var grid = CreateGrid(true);

        grid.ShowGridLines = false;
        await Assert.That(grid.IsArrangeValid).IsFalse();
        Arrange(grid);
        await Assert.That(VisualTreeHelper.GetChildrenCount(grid)).IsEqualTo(1);

        grid.ShowGridLines = true;
        Arrange(grid);
        await Assert.That(VisualTreeHelper.GetChildrenCount(grid)).IsEqualTo(PensPerLine);
    }

    /// <summary>A grid that never used definitions has no lines to show.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GridWithoutDefinitionsHasNoRenderer()
    {
        var grid = new Grid { ShowGridLines = true };
        _ = grid.Children.Add(new FrameworkElement());
        Arrange(grid);

        await Assert.That(VisualTreeHelper.GetChildrenCount(grid)).IsEqualTo(1);
    }

    /// <summary>The renderer draws a blue and a yellow dashed line at every offset of the definitions (GridLinesRenderer.UpdateRenderBounds).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinesAreDrawnAtTheDefinitionOffsets()
    {
        var grid = CreateGrid(true);
        var renderer = (DrawingVisual)VisualTreeHelper.GetChild(grid, 1);
        var lines = renderer.Drawing!.Children;

        await Assert.That(lines.Count).IsEqualTo(LineCount * PensPerLine);
        await AssertLine(lines[0], FirstColumn, 0, FirstColumn, GridHeight, Brushes.Blue, 0);
        await AssertLine(lines[1], FirstColumn, 0, FirstColumn, GridHeight, Brushes.Yellow, DashLength);
        await AssertLine(lines[PensPerLine], SecondColumnOffset, 0, SecondColumnOffset, GridHeight, Brushes.Blue, 0);
        await AssertLine(lines[PensPerLine * PensPerLine], 0, FirstRow, GridWidth, FirstRow, Brushes.Blue, 0);
        await AssertLine(lines[(PensPerLine * PensPerLine) + 1], 0, FirstRow, GridWidth, FirstRow, Brushes.Yellow, DashLength);
    }

    /// <summary>Asserts a line drawing.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <param name="x1">The expected first x.</param>
    /// <param name="y1">The expected first y.</param>
    /// <param name="x2">The expected second x.</param>
    /// <param name="y2">The expected second y.</param>
    /// <param name="brush">The expected brush.</param>
    /// <param name="dashOffset">The expected dash offset.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertLine(Drawing drawing, double x1, double y1, double x2, double y2, Brush brush, double dashOffset)
    {
        var geometry = (GeometryDrawing)drawing;
        var line = (LineGeometry)geometry.Geometry!;
        Point start = new(x1, y1);
        Point end = new(x2, y2);
        await Assert.That(line.StartPoint).IsEqualTo(start);
        await Assert.That(line.EndPoint).IsEqualTo(end);
        await Assert.That(geometry.Pen!.Brush).IsEqualTo(brush);
        await Assert.That(geometry.Pen.Thickness).IsEqualTo(PenThickness);
        await Assert.That(geometry.Pen.DashStyle.Offset).IsEqualTo(dashOffset);
        await Assert.That(geometry.Pen.DashStyle.Dashes[0]).IsEqualTo(DashLength);
        await Assert.That(geometry.Pen.DashCap).IsEqualTo(PenLineCap.Flat);
    }

    /// <summary>Builds and arranges a grid of three columns and two rows.</summary>
    /// <param name="showGridLines">Whether the grid shows its lines.</param>
    /// <returns>The arranged grid.</returns>
    private static Grid CreateGrid(bool showGridLines)
    {
        var grid = new Grid { ShowGridLines = showGridLines };
        grid.ColumnDefinitions.Add(new() { Width = new(FirstColumn) });
        grid.ColumnDefinitions.Add(new() { Width = new(SecondColumn) });
        grid.ColumnDefinitions.Add(new());
        grid.RowDefinitions.Add(new() { Height = new(FirstRow) });
        grid.RowDefinitions.Add(new());
        _ = grid.Children.Add(new FrameworkElement());
        Arrange(grid);
        return grid;
    }

    /// <summary>Lays the grid out in its fixed size.</summary>
    /// <param name="grid">The grid.</param>
    private static void Arrange(Grid grid)
    {
        grid.Measure(new(GridWidth, GridHeight));
        grid.Arrange(new(0, 0, GridWidth, GridHeight));
    }
}
