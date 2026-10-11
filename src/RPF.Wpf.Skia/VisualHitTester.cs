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

        if (!TryGetLocalPoint(root, point, out var local))
        {
            return null;
        }

        var outsideBounds = IsOutsideBounds(root, local);
        if (IsOutsideClip(root, local))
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

        // The layer that holds the adorners of a window covers its content but is no hit target itself.
        return outsideBounds || root is System.Windows.Documents.AdornerLayer ? null : root;
    }

    /// <summary>Converts a parent-space pointer through a visual's affine placement.</summary>
    /// <param name="visual">The visual whose coordinates are requested.</param>
    /// <param name="point">The parent-space pointer.</param>
    /// <param name="local">The converted local pointer.</param>
    /// <returns>Whether the affine placement is invertible.</returns>
    private static bool TryGetLocalPoint(Visual visual, Point point, out Point local)
    {
        local = new(point.X - visual.Bounds.X, point.Y - visual.Bounds.Y);
        return VisualTreeHelper.GetTransform(visual) is not { } transform ||
            (transform.Inverse is { } inverse && inverse.TryTransform(local, out local));
    }

    /// <summary>Checks whether a point lies outside the layout or retained geometry clip.</summary>
    /// <param name="visual">The visual supplying the clip.</param>
    /// <param name="point">The element-local pointer position.</param>
    /// <returns>Whether a clip excludes the point.</returns>
    private static bool IsOutsideClip(Visual visual, Point point) =>
        (RPF.Presentation.IVisualLayoutClipProvider.GetSupplementalLayoutClip(visual) is { } clip &&
            (point.X < clip.X || point.Y < clip.Y || point.X >= clip.Right || point.Y >= clip.Bottom)) ||
        (VisualTreeHelper.GetClip(visual) is { } geometry && !geometry.FillContains(point));

    /// <summary>Checks the element-local render bounds without excluding overflow descendants.</summary>
    /// <param name="visual">The visual whose bounds are inspected.</param>
    /// <param name="point">The element-local pointer position.</param>
    /// <returns>Whether the point lies outside the visual's own bounds.</returns>
    private static bool IsOutsideBounds(Visual visual, Point point) => visual is DrawingVisual drawing
        ? VisualTreeHelper.HitTest(drawing, point) is null
        : point.X < 0 || point.Y < 0 || point.X >= visual.Bounds.Width || point.Y >= visual.Bounds.Height;
}
