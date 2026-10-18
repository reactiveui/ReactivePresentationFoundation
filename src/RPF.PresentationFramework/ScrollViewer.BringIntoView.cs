// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides descendant reveal behavior for the physical scroll viewport.</summary>
public partial class ScrollViewer
{
    /// <summary>Computes the smallest offset that reveals one interval.</summary>
    /// <param name="offset">The current scroll offset.</param>
    /// <param name="start">The target interval start.</param>
    /// <param name="end">The target interval end.</param>
    /// <param name="viewportStart">The visible interval start.</param>
    /// <param name="viewportEnd">The visible interval end.</param>
    /// <returns>The requested offset.</returns>
    private static double RevealOffset(double offset, double start, double end, double viewportStart, double viewportEnd)
    {
        var above = start < viewportStart && end < viewportEnd;
        var below = end > viewportEnd && start > viewportStart;
        var larger = end - start > viewportEnd - viewportStart;
        if ((above && !larger) || (below && larger))
        {
            return offset + start - viewportStart;
        }

        return above || below ? offset + end - viewportEnd : offset;
    }

    /// <summary>Gets absolute bounds for an element-relative target rectangle.</summary>
    /// <param name="target">The target element.</param>
    /// <param name="rectangle">The requested local rectangle.</param>
    /// <returns>The target rectangle in root coordinates.</returns>
    private static Rect AbsoluteTargetBounds(UIElement target, Rect rectangle)
    {
        var bounds = AbsoluteBounds(target);
        return rectangle.IsEmpty
            ? bounds
            : new(bounds.X + rectangle.X, bounds.Y + rectangle.Y, rectangle.Width, rectangle.Height);
    }

    /// <summary>Gets root-relative arranged bounds for one visual.</summary>
    /// <param name="visual">The arranged visual.</param>
    /// <returns>The root-relative bounds.</returns>
    private static Rect AbsoluteBounds(Visual visual)
    {
        var x = visual.Bounds.X;
        var y = visual.Bounds.Y;
        for (var parent = visual.VisualParent; parent is not null; parent = parent.VisualParent)
        {
            x += parent.Bounds.X;
            y += parent.Bounds.Y;
        }

        return new(x, y, visual.Bounds.Width, visual.Bounds.Height);
    }

    /// <summary>Reveals a descendant rectangle using the smallest physical offset change.</summary>
    /// <param name="sender">The scroll viewer receiving the bubbling request.</param>
    /// <param name="e">The requested target and target-relative rectangle.</param>
    private void OnRequestBringIntoView(object sender, RequestBringIntoViewEventArgs e)
    {
        if (!_hasViewport || Template is not null || e.TargetObject is not UIElement target || !IsDescendant(target))
        {
            return;
        }

        var targetBounds = AbsoluteTargetBounds(target, e.TargetRect);
        var viewportBounds = AbsoluteBounds(_viewport);
        var horizontal = RevealOffset(HorizontalOffset, targetBounds.Left, targetBounds.Right, viewportBounds.Left, viewportBounds.Right);
        var vertical = RevealOffset(VerticalOffset, targetBounds.Top, targetBounds.Bottom, viewportBounds.Top, viewportBounds.Bottom);
        ScrollToHorizontalOffset(horizontal);
        ScrollToVerticalOffset(vertical);
        e.Handled = true;
        ForwardVisibleRegion(target, e.TargetRect);
    }

    /// <summary>Checks whether a target belongs to this viewer's visual subtree.</summary>
    /// <param name="target">The proposed descendant.</param>
    /// <returns>Whether the target belongs to this viewer.</returns>
    private bool IsDescendant(Visual target)
    {
        for (var current = target.VisualParent; current is not null; current = current.VisualParent)
        {
            if (ReferenceEquals(current, this))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Forwards the revealed portion so an enclosing viewer can make this viewport visible.</summary>
    /// <param name="target">The original descendant.</param>
    /// <param name="rectangle">The requested target-relative rectangle.</param>
    private void ForwardVisibleRegion(UIElement target, Rect rectangle)
    {
        var visible = Rect.Intersect(AbsoluteTargetBounds(target, rectangle), AbsoluteBounds(_viewport));
        if (visible.IsEmpty)
        {
            return;
        }

        var ownBounds = AbsoluteBounds(this);
        BringIntoView(new(visible.X - ownBounds.X, visible.Y - ownBounds.Y, visible.Width, visible.Height));
    }
}
