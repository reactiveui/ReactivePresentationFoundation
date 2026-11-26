// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Maps points between visual trees that are connected through the surface of a Viewport2DVisual3D.</summary>
internal static class HostedPointMapper
{
    /// <summary>Checks whether the path from a visual to an ancestor goes through the surface of a hosted visual.</summary>
    /// <param name="from">The visual where the path starts.</param>
    /// <param name="ancestor">The visual where the path ends.</param>
    /// <returns>Whether the ancestor is reached and the path crosses a surface.</returns>
    internal static bool CrossesSurface(Visual from, Visual ancestor)
    {
        var crossed = false;
        for (var current = from; current is not null; current = current.InputParentVisual)
        {
            if (ReferenceEquals(current, ancestor))
            {
                return crossed;
            }

            crossed |= current.ParentVisual is null && current.Host3D is not null;
        }

        return false;
    }

    /// <summary>Converts a point of a visual into the coordinates of an ancestor, projecting through every surface on the way.</summary>
    /// <param name="from">The visual that the point is local to.</param>
    /// <param name="ancestor">The ancestor to convert to, or null for the top of the tree.</param>
    /// <param name="point">The point in the local coordinates of <paramref name="from"/>.</param>
    /// <param name="result">The point where the path ended, which is the top of the tree when the ancestor is not found.</param>
    /// <returns>Whether the ancestor was reached, or for a null ancestor whether the top of the tree was reached.</returns>
    internal static bool TryToAncestor(Visual from, Visual? ancestor, Point point, out Point result)
    {
        var position = point;
        var current = from;
        while (true)
        {
            current = Ascend(current, ancestor, ref position);
            if (ReferenceEquals(current, ancestor))
            {
                result = position;
                return true;
            }

            // The root of a hosted visual is shown on a surface: project the position onto the viewport that shows it.
            var surface = current.Host3D;
            var viewport = surface?.OwningViewport;
            if (surface is null || viewport is null || !surface.TryProjectHostedPoint(position, out var projected))
            {
                result = position;
                return ancestor is null;
            }

            position = projected;
            current = viewport;
        }
    }

    /// <summary>Converts a point of an ancestor into the local coordinates of a visual, mapping through every surface on the way.</summary>
    /// <param name="target">The visual to convert to.</param>
    /// <param name="ancestor">The ancestor that the point is local to, or null for the top of the tree.</param>
    /// <param name="point">The point in the coordinates of the ancestor.</param>
    /// <param name="result">The point in the local coordinates of the visual.</param>
    /// <returns>Whether the point maps: it lies on every surface on the path and the placement can be inverted.</returns>
    internal static bool TryFromAncestor(Visual target, Visual? ancestor, Point point, out Point result)
    {
        result = default;
        var matrix = Matrix.Identity;
        var top = target;
        while (!ReferenceEquals(top, ancestor) && top.ParentVisual is { } parent)
        {
            if (top.LocalTransform is { } transform)
            {
                matrix *= transform.Value;
            }

            matrix.Translate(top.Bounds.X, top.Bounds.Y);
            top = parent;
        }

        if (!TryMapThroughSurface(top, ancestor, point, out var position) || !matrix.HasInverse)
        {
            return false;
        }

        matrix.Invert();
        result = matrix.Transform(position);
        return true;
    }

    /// <summary>Moves a point up the visual parents until the ancestor or the top of the tree is reached.</summary>
    /// <param name="start">The visual that the point is local to.</param>
    /// <param name="ancestor">The ancestor to stop at, or null.</param>
    /// <param name="position">The point, which is converted into the coordinates of the visual that is returned.</param>
    /// <returns>The ancestor or the top of the tree.</returns>
    private static Visual Ascend(Visual start, Visual? ancestor, ref Point position)
    {
        var current = start;
        while (!ReferenceEquals(current, ancestor) && current.ParentVisual is { } parent)
        {
            if (current.LocalTransform is { } transform)
            {
                position = transform.Transform(position);
            }

            position = new(position.X + current.Bounds.X, position.Y + current.Bounds.Y);
            current = parent;
        }

        return current;
    }

    /// <summary>Maps a point of an ancestor to the coordinates of the top of the tree that holds a visual, through the surface that shows that tree.</summary>
    /// <param name="top">The top of the tree that holds the visual.</param>
    /// <param name="ancestor">The ancestor that the point is local to, or null for the top of the whole tree.</param>
    /// <param name="point">The point in the coordinates of the ancestor.</param>
    /// <param name="position">The point in the local coordinates of <paramref name="top"/>.</param>
    /// <returns>Whether the point lies on the surface, or there is none to cross.</returns>
    private static bool TryMapThroughSurface(Visual top, Visual? ancestor, Point point, out Point position)
    {
        position = point;
        if (ReferenceEquals(top, ancestor))
        {
            return true;
        }

        var surface = top.Host3D;
        var viewport = surface?.OwningViewport;
        return surface is null || viewport is null
            ? ancestor is null
            : TryFromAncestor(viewport, ancestor, point, out var viewportPoint) && surface.TryMapViewportPoint(viewportPoint, out position);
    }
}
