// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies splitter transactions, track constraints, and visual movement.</summary>
[NotInParallel]
public sealed class GridSplitterTests
{
    /// <summary>The width of the test grid.</summary>
    private const double GridWidth = 206;

    /// <summary>The height of the test grid.</summary>
    private const double GridHeight = 40;

    /// <summary>The splitter track width.</summary>
    private const double SplitterWidth = 6;

    /// <summary>The initial width of each neighboring track.</summary>
    private const double InitialWidth = 100;

    /// <summary>The tolerance of the sizes the star distribution of the grid computes (Grid.cs, SetFinalSizeMaxDiscrepancy phase 4 multiplies and divides weights).</summary>
    private const double LayoutTolerance = 1e-9;

    /// <summary>The requested pointer delta.</summary>
    private const double Movement = 20;

    /// <summary>The pointer inset inside the splitter.</summary>
    private const double Inset = 3;

    /// <summary>Star resizing preserves total space and moves the splitter's visual position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StarPairMovementAndStationaryRootPointerRemainStable()
    {
        var (grid, splitter) = CreateGrid();
        splitter.DispatchPointerPressed(new(Inset, Inset));
        splitter.DispatchPointerMoved(new(Inset + Movement, Inset));
        Arrange(grid);
        var first = grid.ColumnDefinitions[0].ActualWidth;
        var last = grid.ColumnDefinitions[2].ActualWidth;
        var x = splitter.Bounds.X;
        splitter.DispatchPointerMoved(new(Inset, Inset));
        Arrange(grid);
        var stationary = grid.ColumnDefinitions[0].ActualWidth;
        splitter.DispatchPointerReleased(new(Inset, Inset));
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(first).IsEqualTo(InitialWidth + Movement);
        await Assert.That(last).IsEqualTo(InitialWidth - Movement);
        await Assert.That(x).IsEqualTo(first);
        await Assert.That(stationary).IsEqualTo(first);
    }

    /// <summary>A constrained mixed pixel/star pair obeys the star minimum.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MixedPairClampsBothTracksAndPreservesStarUnits()
    {
        const double Minimum = 90;
        var (grid, splitter) = CreateGrid();
        grid.ColumnDefinitions[0].Width = new(InitialWidth);
        grid.ColumnDefinitions[2].MinWidth = Minimum;
        Arrange(grid);
        splitter.DispatchPointerPressed(new(Inset, Inset));
        splitter.DispatchPointerMoved(new(Inset + Movement, Inset));
        splitter.DispatchPointerReleased(new(Inset + Movement, Inset));
        Arrange(grid);
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(GridWidth - SplitterWidth - Minimum);
        await Assert.That(grid.ColumnDefinitions[2].ActualWidth).IsEqualTo(Minimum);
        await Assert.That(grid.ColumnDefinitions[2].Width.IsStar).IsTrue();
    }

    /// <summary>Escape restores original star weights after a live drag.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EscapeRollsBackOriginalUnitsAndWeights()
    {
        var (grid, splitter) = CreateGrid();
        var first = grid.ColumnDefinitions[0].Width;
        var last = grid.ColumnDefinitions[2].Width;
        splitter.DispatchPointerPressed(new(Inset, Inset));
        splitter.DispatchPointerMoved(new(Inset + Movement, Inset));
        var escape = new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Escape) { RoutedEvent = UIElement.KeyDownEvent };
        splitter.RaiseEvent(escape);
        Arrange(grid);
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(escape.Handled).IsTrue();
        await Assert.That(splitter.IsDragging).IsFalse();
        await Assert.That(grid.ColumnDefinitions[0].Width).IsEqualTo(first);
        await Assert.That(grid.ColumnDefinitions[2].Width).IsEqualTo(last);
        await Assert.That(splitter.Bounds.X).IsEqualTo(InitialWidth);
    }

    /// <summary>Preview dragging defers changes until release and honors pointer step size.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreviewDefersTrackWritesAndSnapsAccumulatedMotion()
    {
        const double Increment = 10;
        const double FirstDelta = 4;
        const double LastDelta = 6;
        var (grid, splitter) = CreateGrid();
        splitter.ShowsPreview = true;
        splitter.DragIncrement = Increment;
        splitter.DispatchPointerPressed(new(Inset, Inset));
        splitter.DispatchPointerMoved(new(Inset + FirstDelta, Inset));
        splitter.DispatchPointerMoved(new(Inset + LastDelta, Inset));
        var preview = grid.ColumnDefinitions[0].Width;
        splitter.DispatchPointerReleased(new(Inset + LastDelta, Inset));
        Arrange(grid);
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(preview).IsEqualTo(new(1, GridUnitType.Star));
        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(InitialWidth + Increment).Within(LayoutTolerance);
    }

    /// <summary>Keyboard resizing uses the axis derived from alignment and honors minimum bounds.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyboardUsesAutoAxisAndClampsPair()
    {
        const double Maximum = 105;
        var (grid, splitter) = CreateGrid();
        splitter.ResizeDirection = GridResizeDirection.Auto;
        grid.ColumnDefinitions[0].MaxWidth = Maximum;
        Arrange(grid);
        var right = new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Right) { RoutedEvent = UIElement.KeyDownEvent };
        splitter.RaiseEvent(right);
        Arrange(grid);
        await Assert.That(right.Handled).IsTrue();
        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(Maximum);
        await Assert.That(grid.ColumnDefinitions[2].ActualWidth).IsEqualTo(GridWidth - SplitterWidth - Maximum);
    }

    /// <summary>Invalid increments and enum values fail before changing dependency state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DependencyPropertiesRejectInvalidValues()
    {
        var splitter = new GridSplitter();
        await Assert.That(() => splitter.DragIncrement = 0).Throws<ArgumentException>();
        await Assert.That(() => splitter.KeyboardIncrement = double.NaN).Throws<ArgumentException>();
        await Assert.That(() => splitter.KeyboardIncrement = double.PositiveInfinity).Throws<ArgumentException>();
        await Assert.That(() => splitter.ResizeDirection = (GridResizeDirection)(-1)).Throws<ArgumentException>();
        await Assert.That(() => splitter.ResizeBehavior = (GridResizeBehavior)(-1)).Throws<ArgumentException>();
    }

    /// <summary>An Auto track becomes absolute during resizing and recovers Auto when canceled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AutoTrackResizesFromItsArrangedSizeAndRollsBack()
    {
        var (grid, splitter) = CreateGrid();
        grid.ColumnDefinitions[0].Width = GridLength.Auto;
        var content = new Border { Width = InitialWidth };
        _ = grid.Children.Add(content);
        Arrange(grid);
        splitter.DispatchPointerPressed(new(Inset, Inset));
        splitter.DispatchPointerMoved(new(Inset + Movement, Inset));
        var moved = grid.ColumnDefinitions[0].Width;
        splitter.CancelDrag();
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(moved.IsAbsolute).IsTrue();
        await Assert.That(moved.Value).IsEqualTo(InitialWidth + Movement);
        await Assert.That(grid.ColumnDefinitions[0].Width.IsAuto).IsTrue();
    }

    /// <summary>Normalizing stars preserves an unrelated track and cancellation restores all weights.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AdditionalStarTrackRetainsSizeAndRestoresOriginalWeight()
    {
        const double ExpandedWidth = 306;
        var (grid, splitter) = CreateGrid();
        grid.ColumnDefinitions.Add(new());
        grid.Measure(new(ExpandedWidth, GridHeight));
        grid.Arrange(new(0, 0, ExpandedWidth, GridHeight));
        splitter.DispatchPointerPressed(new(Inset, Inset));
        splitter.DispatchPointerMoved(new(Inset + Movement, Inset));
        grid.Measure(new(ExpandedWidth, GridHeight));
        grid.Arrange(new(0, 0, ExpandedWidth, GridHeight));
        var unaffected = grid.ColumnDefinitions[3].ActualWidth;
        splitter.CancelDrag();
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(unaffected).IsEqualTo(InitialWidth);
        await Assert.That(grid.ColumnDefinitions[0].Width).IsEqualTo(new(1, GridUnitType.Star));
        await Assert.That(grid.ColumnDefinitions[2].Width).IsEqualTo(new(1, GridUnitType.Star));
        await Assert.That(grid.ColumnDefinitions[3].Width).IsEqualTo(new(1, GridUnitType.Star));
    }

    /// <summary>Alignment selects the adjacent pair without an explicit resize behavior.</summary>
    /// <param name="leftAligned">Whether the splitter aligns to the leading edge of the second track.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BasedOnAlignmentSelectsAdjacentTracks(bool leftAligned)
    {
        const double TwoTrackWidth = 200;
        const double Increment = 10;
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new());
        var splitter = new GridSplitter
        {
            Width = SplitterWidth,
            HorizontalAlignment = leftAligned ? HorizontalAlignment.Left : HorizontalAlignment.Right,
        };
        Grid.SetColumn(splitter, leftAligned ? 1 : 0);
        _ = grid.Children.Add(splitter);
        grid.Measure(new(TwoTrackWidth, GridHeight));
        grid.Arrange(new(0, 0, TwoTrackWidth, GridHeight));
        splitter.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Right) { RoutedEvent = UIElement.KeyDownEvent });
        grid.Measure(new(TwoTrackWidth, GridHeight));
        grid.Arrange(new(0, 0, TwoTrackWidth, GridHeight));
        await Assert.That(grid.ColumnDefinitions[0].ActualWidth).IsEqualTo(InitialWidth + Increment).Within(LayoutTolerance);
        await Assert.That(grid.ColumnDefinitions[1].ActualWidth).IsEqualTo(InitialWidth - Increment).Within(LayoutTolerance);
    }

    /// <summary>Row resizing uses vertical keys and preserves the splitter row extent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AutoAxisResizesRowsWithVerticalInput()
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new());
        grid.RowDefinitions.Add(new() { Height = new(SplitterWidth) });
        grid.RowDefinitions.Add(new());
        var splitter = new GridSplitter { Height = SplitterWidth };
        Grid.SetRow(splitter, 1);
        _ = grid.Children.Add(splitter);
        grid.Measure(new(GridHeight, GridWidth));
        grid.Arrange(new(0, 0, GridHeight, GridWidth));
        splitter.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Down) { RoutedEvent = UIElement.KeyDownEvent });
        grid.Measure(new(GridHeight, GridWidth));
        grid.Arrange(new(0, 0, GridHeight, GridWidth));
        await Assert.That(grid.RowDefinitions[0].ActualHeight).IsEqualTo(InitialWidth + splitter.KeyboardIncrement).Within(LayoutTolerance);
        await Assert.That(grid.RowDefinitions[1].ActualHeight).IsEqualTo(SplitterWidth);
    }

    /// <summary>Definition callbacks cannot let the remaining drag writes overwrite rollback.</summary>
    /// <param name="removeDefinition">Whether the callback removes a track rather than explicitly canceling.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReentrantDefinitionCallbackStopsRemainingTrackWrites(bool removeDefinition)
    {
        const int LastColumn = 2;
        var (grid, splitter) = CreateGrid();
        var first = grid.ColumnDefinitions[0];
        var last = grid.ColumnDefinitions[2];
        var changed = false;
        using (first.ObserveValue(ColumnDefinition.WidthProperty).Subscribe(new Observer<object?>(value =>
        {
            if (changed || value is not GridLength length || length.Value <= 1)
            {
                return;
            }

            changed = true;
            if (removeDefinition)
            {
                grid.ColumnDefinitions.RemoveAt(LastColumn);
            }
            else
            {
                splitter.CancelDrag();
            }
        })))
        {
            splitter.DispatchPointerPressed(new(Inset, Inset));
            splitter.DispatchPointerMoved(new(Inset + Movement, Inset));
        }

        var active = splitter.IsDragging;
        var firstLength = first.Width;
        var lastLength = last.Width;
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(changed).IsTrue();
        await Assert.That(active).IsFalse();
        await Assert.That(firstLength).IsEqualTo(new(1, GridUnitType.Star));
        await Assert.That(lastLength).IsEqualTo(new(1, GridUnitType.Star));
    }

    /// <summary>The border of the template of the splitter paints the grip, and the splitter itself draws only the deferred preview.</summary>
    /// <param name="preview">Whether a deferred drag is active.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DefaultGripPaintsBackgroundWithAndWithoutPreview(bool preview)
    {
        var (grid, splitter) = CreateGrid();
        splitter.ShowsPreview = preview;
        Arrange(grid);
        splitter.Background = Brushes.Black;
        var measureValid = splitter.IsMeasureValid;
        var arrangeValid = splitter.IsArrangeValid;
        if (preview)
        {
            splitter.DispatchPointerPressed(new(Inset, Inset));
            splitter.DispatchPointerMoved(new(Inset + Movement, Inset));
        }

        using var drawing = new DrawingRecorder();
        splitter.RenderDrawing(drawing);
        var grip = Aero2ButtonThemeTests.Record((Border)VisualTreeHelper.GetChild(splitter, 0));
        var commands = drawing.Commands.Count;
        var expectedCommands = preview ? 1 : 0;
        splitter.CancelDrag();
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(measureValid).IsTrue();
        await Assert.That(arrangeValid).IsTrue();
        await Assert.That(grip.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(Brushes.Black));
        await Assert.That(grip.Rect).IsEqualTo(new(0, 0, SplitterWidth, GridHeight));
        await Assert.That(commands).IsEqualTo(expectedCommands);
    }

    /// <summary>A custom template owns the splitter's grip painting and suppresses default background chrome.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomTemplateSuppressesDefaultGripBackground()
    {
        var (grid, splitter) = CreateGrid();
        splitter.Background = Brushes.Black;
        splitter.Template = new ControlTemplate
        {
            Factory = static _ => new Border { Background = Brushes.Red, Width = SplitterWidth, Height = GridHeight },
        };
        Arrange(grid);
        using var fallbackDrawing = new DrawingRecorder();
        splitter.RenderDrawing(fallbackDrawing);
        var fallbackCommands = fallbackDrawing.Commands.Count;
        using var templateDrawing = new DrawingRecorder();
        splitter.VisualChildren[0].RenderDrawing(templateDrawing);
        var templateGrip = (RectangleDrawCommand)templateDrawing.Commands[0];
        await Assert.That(fallbackCommands).IsEqualTo(0);
        await Assert.That(((SolidColorBrush)templateGrip.Brush!).Color).IsEqualTo(Colors.Red);
        await Assert.That(templateGrip.Rect).IsEqualTo(new(0, 0, SplitterWidth, GridHeight));
    }

    /// <summary>Builds a three-track grid with a splitter in the middle track.</summary>
    /// <returns>The grid and splitter.</returns>
    private static (Grid Grid, GridSplitter Splitter) CreateGrid()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new() { Width = new(SplitterWidth) });
        grid.ColumnDefinitions.Add(new());
        var splitter = new GridSplitter { Width = SplitterWidth, ResizeDirection = GridResizeDirection.Columns, ResizeBehavior = GridResizeBehavior.PreviousAndNext };
        Grid.SetColumn(splitter, 1);
        _ = grid.Children.Add(splitter);
        Arrange(grid);
        return (grid, splitter);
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
