// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies desktop control behavior through retained raster output.</summary>
public sealed partial class DesktopControlRenderingTests
{
    /// <summary>Column splitters paint at their new star-grid boundary and respect both adjacent constraints.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ColumnSplitterMovesPaintedBoundaryAndClampsBothTracks()
    {
        const int Width = 206;
        const int Height = 40;
        const int Grip = 6;
        const double GripCenter = Grip / 2D;
        const int InitialBoundary = 100;
        const int MaximumBoundary = 130;
        const int MinimumBoundary = 60;
        const int RightMinimum = 70;
        const int RightMaximum = 140;
        const int RightColumn = 2;
        const int InteriorY = Height / 2;
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star), MinWidth = MinimumBoundary, MaxWidth = MaximumBoundary });
        grid.ColumnDefinitions.Add(new() { Width = new(Grip) });
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star), MinWidth = RightMinimum, MaxWidth = RightMaximum });
        var left = new Border { Background = Brushes.Red };
        var right = new Border { Background = Brushes.Blue };
        var splitter = new GridSplitter
        {
            Background = Brushes.Black,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ResizeDirection = GridResizeDirection.Columns,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext,
        };
        Grid.SetColumn(splitter, 1);
        Grid.SetColumn(right, RightColumn);
        _ = grid.Children.Add(left);
        _ = grid.Children.Add(right);
        _ = grid.Children.Add(splitter);
        using var initial = Render(grid, Width, Height);
        splitter.DispatchPointerPressed(new(GripCenter, InteriorY));
        splitter.DispatchPointerMoved(new(Width, InteriorY));
        using var maximum = Render(grid, Width, Height);
        splitter.DispatchPointerReleased(new(GripCenter, InteriorY));
        splitter.DispatchPointerPressed(new(GripCenter, InteriorY));
        splitter.DispatchPointerMoved(new(-Width, InteriorY));
        using var minimum = Render(grid, Width, Height);
        splitter.DispatchPointerReleased(new(GripCenter, InteriorY));
        await AssertBoundary(initial, InitialBoundary, Grip, InteriorY);
        await AssertBoundary(maximum, MaximumBoundary, Grip, InteriorY);
        await AssertBoundary(minimum, MinimumBoundary, Grip, InteriorY);
        await Assert.That(grid.ColumnDefinitions[0].Width.IsStar).IsTrue();
        await Assert.That(grid.ColumnDefinitions[RightColumn].Width.IsStar).IsTrue();
    }

    /// <summary>Row splitters preserve a full-width painted grip while clamping the vertical star tracks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RowSplitterMovesPaintedBoundaryAndClampsBothTracks()
    {
        const int Width = 40;
        const int Height = 206;
        const int Grip = 6;
        const double GripCenter = Grip / 2D;
        const int InitialBoundary = 100;
        const int MaximumBoundary = 130;
        const int MinimumBoundary = 60;
        const int BottomMinimum = 70;
        const int BottomMaximum = 140;
        const int BottomRow = 2;
        const int InteriorX = Width / 2;
        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star), MinHeight = MinimumBoundary, MaxHeight = MaximumBoundary });
        grid.RowDefinitions.Add(new() { Height = new(Grip) });
        grid.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star), MinHeight = BottomMinimum, MaxHeight = BottomMaximum });
        var top = new Border { Background = Brushes.Red };
        var bottom = new Border { Background = Brushes.Blue };
        var splitter = new GridSplitter
        {
            Background = Brushes.Black,
            VerticalAlignment = VerticalAlignment.Stretch,
            ResizeDirection = GridResizeDirection.Rows,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext,
        };
        Grid.SetRow(splitter, 1);
        Grid.SetRow(bottom, BottomRow);
        _ = grid.Children.Add(top);
        _ = grid.Children.Add(bottom);
        _ = grid.Children.Add(splitter);
        using var initial = Render(grid, Width, Height);
        splitter.DispatchPointerPressed(new(InteriorX, GripCenter));
        splitter.DispatchPointerMoved(new(InteriorX, Height));
        using var maximum = Render(grid, Width, Height);
        splitter.DispatchPointerReleased(new(InteriorX, GripCenter));
        splitter.DispatchPointerPressed(new(InteriorX, GripCenter));
        splitter.DispatchPointerMoved(new(InteriorX, -Height));
        using var minimum = Render(grid, Width, Height);
        splitter.DispatchPointerReleased(new(InteriorX, GripCenter));
        await AssertRowBoundary(initial, InitialBoundary, Grip, InteriorX);
        await AssertRowBoundary(maximum, MaximumBoundary, Grip, InteriorX);
        await AssertRowBoundary(minimum, MinimumBoundary, Grip, InteriorX);
        await Assert.That(grid.RowDefinitions[0].Height.IsStar).IsTrue();
        await Assert.That(grid.RowDefinitions[BottomRow].Height.IsStar).IsTrue();
    }
}
