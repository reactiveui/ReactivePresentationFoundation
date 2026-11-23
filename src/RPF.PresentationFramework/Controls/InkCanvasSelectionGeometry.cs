// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Geometry helpers for the selection of an <see cref="InkCanvas"/>.</summary>
internal static class InkCanvasSelectionGeometry
{
    /// <summary>The smallest width or height a resize may produce.</summary>
    private const double MinimumExtent = 16;

    /// <summary>The distance below which two extents are the same.</summary>
    private const double SizeEpsilon = 0.0000001;

    /// <summary>The handle position at the start of an extent.</summary>
    private const int Near = 0;

    /// <summary>The handle position in the middle of an extent.</summary>
    private const int Middle = 1;

    /// <summary>The handle position at the end of an extent.</summary>
    private const int Far = 2;

    /// <summary>The handles by row and column.</summary>
    private static readonly InkCanvasSelectionHitResult[][] Handles =
    [
        [InkCanvasSelectionHitResult.TopLeft, InkCanvasSelectionHitResult.Top, InkCanvasSelectionHitResult.TopRight],
        [InkCanvasSelectionHitResult.Left, InkCanvasSelectionHitResult.Selection, InkCanvasSelectionHitResult.Right],
        [InkCanvasSelectionHitResult.BottomLeft, InkCanvasSelectionHitResult.Bottom, InkCanvasSelectionHitResult.BottomRight],
    ];

    /// <summary>Freezes a drawing resource that is shared by all ink canvases, so that any thread can use it.</summary>
    /// <typeparam name="T">The type of the resource.</typeparam>
    /// <param name="freezable">The resource.</param>
    /// <returns>The frozen resource.</returns>
    internal static T Frozen<T>(T freezable)
        where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }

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
        if (VisualTreeHelper.GetParent(element) is InkCanvasInnerCanvas canvas && element.IsArrangeValid && element.IsMeasureValid)
        {
            var extent = element is FrameworkElement frameworkElement ? new Size(frameworkElement.ActualWidth, frameworkElement.ActualHeight) : element.RenderSize;
            return element.TransformToAncestor(canvas).TransformBounds(new(default, extent));
        }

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

    /// <summary>Applies a transform to the position and the size of an element, keeping the sides it is anchored to.</summary>
    /// <param name="original">The element that is transformed.</param>
    /// <param name="updated">The element that receives the position and size, which is the original or a copy of it.</param>
    /// <param name="transform">The transform in the coordinates of the canvas.</param>
    internal static void UpdateElementBounds(UIElement original, UIElement updated, Matrix transform)
    {
        var elementBounds = GetElementBounds(original);
        var margin = (original as FrameworkElement)?.Margin ?? default;
        var newBounds = Rect.Transform(elementBounds, transform);
        if (updated is FrameworkElement resizable)
        {
            if (Math.Abs(elementBounds.Width - newBounds.Width) > SizeEpsilon)
            {
                resizable.Width = newBounds.Width;
            }

            if (Math.Abs(elementBounds.Height - newBounds.Height) > SizeEpsilon)
            {
                resizable.Height = newBounds.Height;
            }
        }

        var left = InkCanvas.GetLeft(original);
        var top = InkCanvas.GetTop(original);
        var right = InkCanvas.GetRight(original);
        var bottom = InkCanvas.GetBottom(original);
        Point originalPosition = new(Anchor(left, right), Anchor(top, bottom));
        var newPosition = transform.Transform(originalPosition);
        if (double.IsNaN(left) && !double.IsNaN(right))
        {
            InkCanvas.SetRight(updated, right - (newPosition.X - originalPosition.X));
        }
        else
        {
            InkCanvas.SetLeft(updated, newPosition.X - margin.Left);
        }

        if (double.IsNaN(top) && !double.IsNaN(bottom))
        {
            InkCanvas.SetBottom(updated, bottom - (newPosition.Y - originalPosition.Y));
        }
        else
        {
            InkCanvas.SetTop(updated, newPosition.Y - margin.Top);
        }
    }

    /// <summary>Computes the bounds produced by dragging a handle.</summary>
    /// <param name="bounds">The original bounds.</param>
    /// <param name="handle">The handle being dragged.</param>
    /// <param name="offset">The distance the pointer moved since the drag began.</param>
    /// <returns>The new bounds.</returns>
    internal static Rect Resize(Rect bounds, InkCanvasSelectionHitResult handle, Vector offset)
    {
        var (column, row) = Locate(handle);
        var (left, right) = ResizeAxis(bounds.Left, bounds.Right, offset.X, column);
        var (top, bottom) = ResizeAxis(bounds.Top, bounds.Bottom, offset.Y, row);
        return new(left, top, right - left, bottom - top);
    }

    /// <summary>Gets the distance that an element is positioned by, which is the first of two distances that is set, or zero.</summary>
    /// <param name="near">The distance from the near side.</param>
    /// <param name="far">The distance from the far side.</param>
    /// <returns>The distance.</returns>
    private static double Anchor(double near, double far)
    {
        if (!double.IsNaN(near))
        {
            return near;
        }

        return double.IsNaN(far) ? 0 : far;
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
    /// <param name="delta">The distance the pointer moved along this axis.</param>
    /// <param name="position">The position of the dragged handle on this axis.</param>
    /// <returns>The new start and end.</returns>
    private static (double Start, double End) ResizeAxis(double start, double end, double delta, int position) => position switch
    {
        Near => (Math.Min(start + delta, end - MinimumExtent), end),
        Far => (start, Math.Max(end + delta, start + MinimumExtent)),
        _ => (start, end),
    };
}
