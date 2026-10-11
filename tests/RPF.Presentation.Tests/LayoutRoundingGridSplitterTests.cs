// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Pins the layout rounding of GridSplitter to dotnet/wpf v11.0.0 GridSplitter.cs, where the drag delta is rounded to a device pixel.</summary>
[NotInParallel]
public sealed class LayoutRoundingGridSplitterTests
{
    /// <summary>The tolerance of the expected values.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The width of the grid, which is a whole number of pixels at scale 1.25.</summary>
    private const double GridWidth = 208;

    /// <summary>The height of the grid.</summary>
    private const double GridHeight = 40;

    /// <summary>The width of the splitter column, which is 10 pixels at scale 1.25.</summary>
    private const double SplitterWidth = 8;

    /// <summary>The width of each star column before the drag.</summary>
    private const double InitialWidth = 100;

    /// <summary>The scale of a 120 DPI screen.</summary>
    private const double Scale125 = 1.25;

    /// <summary>The offset of the pointer inside the splitter.</summary>
    private const double Inset = 3;

    /// <summary>The pointer movement, 25.5 pixels at scale 1.25.</summary>
    private const double Movement = 20.4;

    /// <summary>The drag increment that keeps the movement unsnapped.</summary>
    private const double Increment = 0.1;

    /// <summary>The movement after rounding: 25.5 pixels round to the even 26 pixels.</summary>
    private const double RoundedMovement = 20.8;

    /// <summary>The drag delta is rounded to a device pixel with layout rounding and kept fractional without (GridSplitter.MoveSplitter).</summary>
    /// <param name="rounding">Whether layout rounding is on.</param>
    /// <param name="expected">The expected movement of the first column.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, RoundedMovement)]
    [Arguments(false, Movement)]
    public async Task DragDeltaIsRoundedToAPixel(bool rounding, double expected)
    {
        var grid = new Grid { UseLayoutRounding = rounding };
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new() { Width = new(SplitterWidth) });
        grid.ColumnDefinitions.Add(new());
        var splitter = new GridSplitter
        {
            Width = SplitterWidth,
            DragIncrement = Increment,
            ResizeDirection = GridResizeDirection.Columns,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext,
        };
        Grid.SetColumn(splitter, 1);
        _ = grid.Children.Add(splitter);
        VisualTreeHelper.SetRootDpi(grid, new(Scale125, Scale125));
        Arrange(grid);

        splitter.DispatchPointerPressed(new(Inset, Inset));
        splitter.DispatchPointerMoved(new(Inset + Movement, Inset));
        Arrange(grid);
        splitter.DispatchPointerReleased(new(Inset + Movement, Inset));
        _ = System.Windows.Input.Keyboard.Focus(null);

        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(InitialWidth + expected).Within(Tolerance);
    }

    /// <summary>Updates the grid's measured and arranged positions.</summary>
    /// <param name="grid">The test grid.</param>
    private static void Arrange(Grid grid)
    {
        grid.Measure(new(GridWidth, GridHeight));
        grid.Arrange(new(0, 0, GridWidth, GridHeight));
        grid.UpdateLayout();
    }
}
