// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Platform;

/// <summary>Follows the visual tree of a window through the surfaces of three-dimensional viewports.</summary>
internal sealed partial class WindowInputDispatcher
{
    /// <summary>Finds the next visual above a visual, continuing above the surface that shows the root of a hosted visual.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>The visual parent, the viewport that shows the surface of a hosted visual, or null at the top of the tree.</returns>
    private static Visual? VisualParent(Visual visual)
    {
        var parent = VisualTreeHelper.GetParent(visual);
        while (parent is not null and not Visual)
        {
            parent = VisualTreeHelper.GetParent(parent);
        }

        return parent as Visual;
    }

    /// <summary>Converts a root-relative point into target-relative coordinates; a point over a surface goes through the mapping of the surface.</summary>
    /// <param name="target">The target element.</param>
    /// <param name="position">The root-relative point.</param>
    /// <returns>The target-relative point.</returns>
    private Point LocalPosition(UIElement target, Point position)
    {
        var local = position;
        var crossed = false;
        var reached = false;
        for (Visual? current = target; current is not null; current = VisualParent(current))
        {
            reached |= ReferenceEquals(current, root);
            var parent = VisualTreeHelper.GetParent(current);
            if (parent is null)
            {
                break;
            }

            crossed |= parent is not Visual;
            local = new(local.X - current.Bounds.X, local.Y - current.Bounds.Y);
        }

        return crossed && reached && root.TransformToDescendant(target).TryTransform(position, out var mapped) ? mapped : local;
    }

    /// <summary>Continues a hit that ended in a viewport inside the visual that the surfaces of the viewport show at the point.</summary>
    /// <param name="hit">The deepest visual under the point found without looking into surfaces, or null.</param>
    /// <param name="position">The root-local point.</param>
    /// <returns>The visual below a surface that the point is over, or the unchanged hit.</returns>
    private Visual? ResolveSurfaceHit(Visual? hit, Point position)
    {
        Visual? viewport = null;
        for (var current = hit; current is not null && viewport is null; current = VisualParent(current))
        {
            viewport = current is Viewport3DVisual or System.Windows.Controls.Viewport3D ? current : null;
        }

        if (viewport is null)
        {
            return hit;
        }

        var inner = InputTargetTraversal.GetContainingVisual(root.InputHitTest(position));
        for (var current = inner; current is not null; current = VisualParent(current))
        {
            if (ReferenceEquals(current, viewport))
            {
                return inner;
            }
        }

        return hit;
    }
}
