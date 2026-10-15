// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Rust.Tests;

/// <summary>Verifies splitter capture and cancellation through the native input coordinator.</summary>
[NotInParallel]
public sealed class GridSplitterInputTests
{
    /// <summary>The test grid width.</summary>
    private const double Width = 206;

    /// <summary>The test grid height.</summary>
    private const double Height = 40;

    /// <summary>The splitter width.</summary>
    private const double Grip = 6;

    /// <summary>The initial neighboring track width.</summary>
    private const double Initial = 100;

    /// <summary>The pointer inset.</summary>
    private const double Inset = 3;

    /// <summary>The pointer movement.</summary>
    private const double Movement = 20;

    /// <summary>A nonfocusable thumb receives native pointer capture and canceled completion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StandaloneThumbCapturesPointerWithoutKeyboardFocus()
    {
        var grid = new Grid();
        var thumb = new System.Windows.Controls.Primitives.Thumb { Width = Grip, Height = Height, HorizontalAlignment = HorizontalAlignment.Left };
        _ = grid.Children.Add(thumb);
        Arrange(grid);
        var input = new WindowInputDispatcher(grid);
        var moved = 0D;
        var canceled = false;
        thumb.DragDelta += (_, e) => moved += e.HorizontalChange;
        thumb.DragCompleted += (_, e) => canceled = e.Canceled;
        input.PointerPressed(new(Inset, Inset));
        input.PointerMoved(new(Inset + Movement, Inset));
        input.Deactivate();
        await Assert.That(thumb.Focusable).IsFalse();
        await Assert.That(moved).IsEqualTo(Movement);
        await Assert.That(canceled).IsTrue();
        await Assert.That(thumb.IsDragging).IsFalse();
    }

    /// <summary>Rearrangement during capture does not change the physical pointer delta.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CapturedRootCoordinatesSurviveMovingSplitter()
    {
        var (grid, splitter, input) = CreateGrid();
        var origin = new Point(Initial + Inset, Inset);
        var moved = new Point(origin.X + Movement, origin.Y);
        input.PointerPressed(origin);
        input.PointerMoved(moved);
        Arrange(grid);
        input.PointerMoved(moved);
        Arrange(grid);
        var dragged = grid.ColumnDefinitions[0].ActualWidth;
        input.PointerReleased(moved);
        input.PointerMoved(origin);
        input.Deactivate();
        await Assert.That(dragged).IsEqualTo(Initial + Movement);
        await Assert.That(splitter.IsDragging).IsFalse();
        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(dragged);
    }

    /// <summary>Deactivation cancels the gesture and restores original star weights.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeDeactivationRollsBackGesture()
    {
        var (grid, splitter, input) = CreateGrid();
        input.PointerPressed(new(Initial + Inset, Inset));
        input.PointerMoved(new(Initial + Inset + Movement, Inset));
        Arrange(grid);
        input.Deactivate();
        Arrange(grid);
        await Assert.That(splitter.IsDragging).IsFalse();
        await Assert.That(grid.ColumnDefinitions[0].Width).IsEqualTo(new(1, GridUnitType.Star));
        await Assert.That(splitter.Bounds.X).IsEqualTo(Initial);
    }

    /// <summary>Captured gestures cancel when an ancestor disables or hides input.</summary>
    /// <param name="hidden">Whether to hide rather than disable the ancestor.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task IneligibleAncestorCancelsBeforeNextInput(bool hidden)
    {
        var (grid, splitter, input) = CreateGrid();
        input.PointerPressed(new(Initial + Inset, Inset));
        input.PointerMoved(new(Initial + Inset + Movement, Inset));
        if (hidden)
        {
            grid.Visibility = Visibility.Hidden;
        }
        else
        {
            grid.IsEnabled = false;
        }

        input.PointerMoved(new(Initial + Inset + Movement, Inset));
        input.PointerReleased(new(Initial + Inset + Movement, Inset));
        input.Deactivate();
        await Assert.That(splitter.IsDragging).IsFalse();
        await Assert.That(grid.ColumnDefinitions[0].Width).IsEqualTo(new(1, GridUnitType.Star));
    }

    /// <summary>Replacing pointer capture cancels the earlier transaction even if the new point misses.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementPressCancelsEarlierGesture()
    {
        var (grid, splitter, input) = CreateGrid();
        input.PointerPressed(new(Initial + Inset, Inset));
        input.PointerMoved(new(Initial + Inset + Movement, Inset));
        input.PointerPressed(new(0, 0));
        input.Deactivate();
        Arrange(grid);
        await Assert.That(splitter.IsDragging).IsFalse();
        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(Initial);
    }

    /// <summary>Creates a root grid and input dispatcher.</summary>
    /// <returns>The grid, splitter, and dispatcher.</returns>
    private static (Grid Grid, GridSplitter Splitter, WindowInputDispatcher Input) CreateGrid()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new() { Width = new(Grip) });
        grid.ColumnDefinitions.Add(new());
        var splitter = new GridSplitter { Width = Grip, ResizeDirection = GridResizeDirection.Columns, ResizeBehavior = GridResizeBehavior.PreviousAndNext };
        Grid.SetColumn(splitter, 1);
        _ = grid.Children.Add(splitter);
        Arrange(grid);
        return (grid, splitter, new(grid));
    }

    /// <summary>Refreshes actual track sizes and splitter position.</summary>
    /// <param name="grid">The test grid.</param>
    private static void Arrange(Grid grid)
    {
        grid.Measure(new(Width, Height));
        grid.Arrange(new(0, 0, Width, Height));
    }
}
