// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Geometry helpers for the selection of an <see cref="InkCanvas"/>.</summary>
internal static class InkCanvasSelectionGeometry
{
    /// <summary>The distance within which a handle is hit.</summary>
    internal const double HandleSize = 8;

    /// <summary>The smallest width or height a resize may produce.</summary>
    private const double MinimumExtent = 1;

    /// <summary>The handle position at the start of an extent.</summary>
    private const int Near = 0;

    /// <summary>The handle position in the middle of an extent.</summary>
    private const int Middle = 1;

    /// <summary>The handle position at the end of an extent.</summary>
    private const int Far = 2;

    /// <summary>The divisor that yields the middle of an extent.</summary>
    private const double HalvingDivisor = 2;

    /// <summary>The handles by row and column.</summary>
    private static readonly InkCanvasSelectionHitResult[][] Handles =
    [
        [InkCanvasSelectionHitResult.TopLeft, InkCanvasSelectionHitResult.Top, InkCanvasSelectionHitResult.TopRight],
        [InkCanvasSelectionHitResult.Left, InkCanvasSelectionHitResult.Selection, InkCanvasSelectionHitResult.Right],
        [InkCanvasSelectionHitResult.BottomLeft, InkCanvasSelectionHitResult.Bottom, InkCanvasSelectionHitResult.BottomRight],
    ];

    /// <summary>Moves a rectangle by an offset.</summary>
    /// <param name="bounds">The rectangle.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The moved rectangle.</returns>
    internal static Rect Move(Rect bounds, Vector offset) => new(bounds.X + offset.X, bounds.Y + offset.Y, bounds.Width, bounds.Height);

    /// <summary>Gets the bounds of an element relative to its canvas.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The bounds.</returns>
    internal static Rect GetElementBounds(UIElement element)
    {
        var size = element.RenderSize;
        if (size.Width <= 0 && size.Height <= 0)
        {
            size = element.DesiredSize;
        }

        var offset = VisualTreeHelper.GetOffset(element);
        var left = InkCanvas.GetLeft(element);
        var top = InkCanvas.GetTop(element);
        return new(double.IsNaN(left) ? offset.X : left, double.IsNaN(top) ? offset.Y : top, size.Width, size.Height);
    }

    /// <summary>Hit tests the selection bounds and its handles.</summary>
    /// <param name="bounds">The selection bounds.</param>
    /// <param name="point">The point to test.</param>
    /// <returns>The part of the selection hit.</returns>
    internal static InkCanvasSelectionHitResult HitTest(Rect bounds, Point point)
    {
        if (bounds.IsEmpty)
        {
            return InkCanvasSelectionHitResult.None;
        }

        var column = Classify(point.X, bounds.Left, bounds.Right);
        var row = Classify(point.Y, bounds.Top, bounds.Bottom);
        if (column >= 0 && row >= 0)
        {
            return Handles[row][column];
        }

        return bounds.Contains(point) ? InkCanvasSelectionHitResult.Selection : InkCanvasSelectionHitResult.None;
    }

    /// <summary>Computes the bounds produced by dragging a handle.</summary>
    /// <param name="bounds">The original bounds.</param>
    /// <param name="handle">The handle being dragged.</param>
    /// <param name="point">The current pointer position.</param>
    /// <returns>The new bounds.</returns>
    internal static Rect Resize(Rect bounds, InkCanvasSelectionHitResult handle, Point point)
    {
        var (column, row) = Locate(handle);
        var (left, right) = ResizeAxis(bounds.Left, bounds.Right, point.X, column);
        var (top, bottom) = ResizeAxis(bounds.Top, bounds.Bottom, point.Y, row);
        return new(left, top, right - left, bottom - top);
    }

    /// <summary>Finds the column and row of a handle.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The column and row, both in the middle for anything but a border handle.</returns>
    private static (int Column, int Row) Locate(InkCanvasSelectionHitResult handle)
    {
        for (var row = Near; row <= Far; row++)
        {
            for (var column = Near; column <= Far; column++)
            {
                if (Handles[row][column] == handle)
                {
                    return (column, row);
                }
            }
        }

        return (Middle, Middle);
    }

    /// <summary>Moves one edge of an extent while keeping the minimum extent.</summary>
    /// <param name="start">The start of the extent.</param>
    /// <param name="end">The end of the extent.</param>
    /// <param name="value">The pointer coordinate.</param>
    /// <param name="position">The position of the dragged handle on this axis.</param>
    /// <returns>The new start and end.</returns>
    private static (double Start, double End) ResizeAxis(double start, double end, double value, int position) => position switch
    {
        Near => (Math.Min(value, end - MinimumExtent), end),
        Far => (start, Math.Max(value, start + MinimumExtent)),
        _ => (start, end),
    };

    /// <summary>Classifies a coordinate against the start, end and middle of an extent.</summary>
    /// <param name="value">The coordinate.</param>
    /// <param name="start">The start of the extent.</param>
    /// <param name="end">The end of the extent.</param>
    /// <returns>The near, far or middle position, or -1.</returns>
    private static int Classify(double value, double start, double end)
    {
        if (Math.Abs(value - start) <= HandleSize)
        {
            return Near;
        }

        if (Math.Abs(value - end) <= HandleSize)
        {
            return Far;
        }

        return Math.Abs(value - ((start + end) / HalvingDivisor)) <= HandleSize ? Middle : -1;
    }
}
