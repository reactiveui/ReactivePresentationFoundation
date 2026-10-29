// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Provides visual hit tester behavior.</summary>
public static class VisualHitTester
{
    /// <summary>Performs the hit test operation.</summary>
    /// <param name = "root">The root value.</param>
    /// <param name = "point">The point value.</param>
    /// <returns>The operation result.</returns>
    public static Visual? HitTest(Visual root, Point point)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (root is UIElement { Visibility: not Visibility.Visible } or UIElement { IsHitTestVisible: false })
        {
            return null;
        }

        var local = new Point(point.X - root.Bounds.X, point.Y - root.Bounds.Y);
        var outsideBounds = IsOutsideBounds(root, local);
        if (outsideBounds && root is UIElement { ClipToBounds: true })
        {
            return null;
        }

        if (IsOutsideLayoutClip(root, local))
        {
            return null;
        }

        var drawingChildren = root.DrawingChildren;
        for (var index = drawingChildren.Count - 1; index >= 0; index--)
        {
            var child = HitTest(drawingChildren[index], local);
            if (child is not null)
            {
                return child;
            }
        }

        return outsideBounds ? null : root;
    }

    /// <summary>Checks whether a point lies outside a supplied layout clip.</summary>
    /// <param name="visual">The visual supplying the clip.</param>
    /// <param name="point">The element-local pointer position.</param>
    /// <returns>Whether layout excludes the point.</returns>
    private static bool IsOutsideLayoutClip(Visual visual, Point point) =>
        visual is RPF.Presentation.IVisualLayoutClipProvider { LayoutClip: { } clip } &&
        (point.X < clip.X || point.Y < clip.Y || point.X >= clip.Right || point.Y >= clip.Bottom);

    /// <summary>Checks the element-local render bounds without excluding overflow descendants.</summary>
    /// <param name="visual">The visual whose bounds are inspected.</param>
    /// <param name="point">The element-local pointer position.</param>
    /// <returns>Whether the point lies outside the visual's own bounds.</returns>
    private static bool IsOutsideBounds(Visual visual, Point point) => visual is DrawingVisual drawing
        ? VisualTreeHelper.HitTest(drawing, point) is null
        : point.X < 0 || point.Y < 0 || point.X >= visual.Bounds.Width || point.Y >= visual.Bounds.Height;
}
