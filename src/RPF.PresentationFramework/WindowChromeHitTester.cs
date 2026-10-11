// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/WindowChromeWorker.cs (_HandleNCHitTest, _HitTestNca, _GetHTFromResizeGripDirection).
using System.Windows.Shell;

namespace RPF.Presentation;

/// <summary>Decides which part of a window with a <see cref="WindowChrome"/> a point belongs to. This class is an RPF addition to WPF.</summary>
public static class WindowChromeHitTester
{
    /// <summary>The first row or column of the grid of regions.</summary>
    private const int First = 0;

    /// <summary>The middle row or column of the grid of regions.</summary>
    private const int Middle = 1;

    /// <summary>The last row or column of the grid of regions.</summary>
    private const int Last = 2;

    /// <summary>Finds the part of a window that a point belongs to.</summary>
    /// <param name="window">The window.</param>
    /// <param name="position">The point in the coordinates of the window.</param>
    /// <param name="direction">Receives the direction of the resize when the point belongs to a resize border.</param>
    /// <returns>The region. A window without a <see cref="WindowChrome"/> has a client region, and the resize border of its resize grip.</returns>
    public static WindowChromeRegion HitTest(Window window, Point position, out ResizeGripDirection direction)
    {
        ArgumentNullException.ThrowIfNull(window);
        direction = ResizeGripDirection.None;
        if (WindowChrome.GetWindowChrome(window) is not { } chrome)
        {
            return HitTestResizeGrip(window, position, out direction);
        }

        // An element that asks to be client area wins over everything, even over the caption, as in WPF.
        if (window.InputHitTest(position) is { } element)
        {
            if (WindowChrome.GetIsHitTestVisibleInChrome(element))
            {
                return WindowChromeRegion.Client;
            }

            var grip = WindowChrome.GetResizeGripDirection(element);
            if (grip != ResizeGripDirection.None)
            {
                direction = window.FlowDirection == FlowDirection.RightToLeft ? Mirror(grip) : grip;
                return WindowChromeRegion.ResizeBorder;
            }
        }

        return HitTestFrame(chrome, new(default, window.RenderSize), position, out direction);
    }

    /// <summary>Finds whether a point of a window without chrome is on the resize grip of its template, which resizes it from the bottom corner.</summary>
    /// <param name="window">The window.</param>
    /// <param name="position">The point in the coordinates of the window.</param>
    /// <param name="direction">Receives the corner when the point is on the grip.</param>
    /// <returns>The resize border region when the point is on the grip, otherwise the client region.</returns>
    private static WindowChromeRegion HitTestResizeGrip(Window window, Point position, out ResizeGripDirection direction)
    {
        direction = ResizeGripDirection.None;
        if (!window.IsOnResizeGrip(position))
        {
            return WindowChromeRegion.Client;
        }

        direction = window.FlowDirection == FlowDirection.RightToLeft ? ResizeGripDirection.BottomLeft : ResizeGripDirection.BottomRight;
        return WindowChromeRegion.ResizeBorder;
    }

    /// <summary>Mirrors a resize direction for a window whose content flows from right to left.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The direction on the opposite side.</returns>
    private static ResizeGripDirection Mirror(ResizeGripDirection direction) => direction switch
    {
        ResizeGripDirection.BottomLeft => ResizeGripDirection.BottomRight,
        ResizeGripDirection.BottomRight => ResizeGripDirection.BottomLeft,
        ResizeGripDirection.Left => ResizeGripDirection.Right,
        ResizeGripDirection.Right => ResizeGripDirection.Left,
        ResizeGripDirection.TopLeft => ResizeGripDirection.TopRight,
        ResizeGripDirection.TopRight => ResizeGripDirection.TopLeft,
        _ => direction,
    };

    /// <summary>Finds the row of the grid of regions that a vertical position is in.</summary>
    /// <param name="chrome">The chrome.</param>
    /// <param name="window">The bounds of the window.</param>
    /// <param name="y">The vertical position.</param>
    /// <param name="onResizeBorder">Receives whether the position is on the top resize border.</param>
    /// <returns>The row: first for the top border and the caption, last for the bottom border, else the middle.</returns>
    private static int RowOf(WindowChrome chrome, Rect window, double y, out bool onResizeBorder)
    {
        var border = chrome.ResizeBorderThickness;
        onResizeBorder = false;
        if (y >= window.Top && y < window.Top + border.Top + chrome.CaptionHeight)
        {
            onResizeBorder = y < window.Top + border.Top;
            return First;
        }

        return y < window.Bottom && y >= window.Bottom - border.Bottom ? Last : Middle;
    }

    /// <summary>Finds the column of the grid of regions that a horizontal position is in.</summary>
    /// <param name="border">The thickness of the resize border.</param>
    /// <param name="window">The bounds of the window.</param>
    /// <param name="x">The horizontal position.</param>
    /// <returns>The column: first for the left border, last for the right border, else the middle.</returns>
    private static int ColumnOf(Thickness border, Rect window, double x)
    {
        if (x >= window.Left && x < window.Left + border.Left)
        {
            return First;
        }

        return x < window.Right && x >= window.Right - border.Right ? Last : Middle;
    }

    /// <summary>Names the resize direction of a cell of the grid of regions.</summary>
    /// <param name="row">The row.</param>
    /// <param name="column">The column.</param>
    /// <returns>The direction, or none for the middle cell.</returns>
    private static ResizeGripDirection DirectionAt(int row, int column) => (row, column) switch
    {
        (First, First) => ResizeGripDirection.TopLeft,
        (First, Middle) => ResizeGripDirection.Top,
        (First, Last) => ResizeGripDirection.TopRight,
        (Middle, First) => ResizeGripDirection.Left,
        (Middle, Last) => ResizeGripDirection.Right,
        (Last, First) => ResizeGripDirection.BottomLeft,
        (Last, Middle) => ResizeGripDirection.Bottom,
        (Last, Last) => ResizeGripDirection.BottomRight,
        _ => ResizeGripDirection.None,
    };

    /// <summary>Finds the region of a point from the caption height and the resize border of a chrome.</summary>
    /// <param name="chrome">The chrome.</param>
    /// <param name="window">The bounds of the window.</param>
    /// <param name="position">The point.</param>
    /// <param name="direction">Receives the direction of the resize.</param>
    /// <returns>The region.</returns>
    private static WindowChromeRegion HitTestFrame(WindowChrome chrome, Rect window, Point position, out ResizeGripDirection direction)
    {
        var border = chrome.ResizeBorderThickness;
        var row = RowOf(chrome, window, position.Y, out var onResizeBorder);
        var column = ColumnOf(border, window, position.X);

        // Next to the caption, below the top border, the window resizes left or right, not diagonally.
        if (row == First && column != Middle && !onResizeBorder)
        {
            row = Middle;
        }

        direction = DirectionAt(row, column);
        if (direction == ResizeGripDirection.Top && !onResizeBorder)
        {
            direction = ResizeGripDirection.None;
            return WindowChromeRegion.Caption;
        }

        return direction == ResizeGripDirection.None ? WindowChromeRegion.Client : WindowChromeRegion.ResizeBorder;
    }
}
