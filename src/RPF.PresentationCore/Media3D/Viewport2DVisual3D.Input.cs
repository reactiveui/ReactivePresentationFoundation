// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Maps points between the hosted visual and the surface so that input reaches elements on the surface.</summary>
public sealed partial class Viewport2DVisual3D
{
    /// <summary>Gets the viewport that shows this surface, or null while the surface is detached.</summary>
    internal Viewport3DVisual? OwningViewport => SceneTree.Viewport(this);

    /// <summary>Reads the texture coordinates of the point where a ray hit the surface mesh.</summary>
    /// <param name="rayHitResult">The ray hit test result.</param>
    /// <param name="outputPoint">The interpolated texture coordinates.</param>
    /// <returns>Whether the result names a mesh with texture coordinates for the hit triangle.</returns>
    internal static bool GetIntersectionInfo(RayHitTestResult rayHitResult, out Point outputPoint)
    {
        outputPoint = default;
        if (rayHitResult is not RayMeshGeometry3DHitTestResult hit)
        {
            return false;
        }

        var coordinates = hit.MeshHit.TextureCoordinates;
        if (hit.VertexIndex1 < 0 || hit.VertexIndex2 < 0 || hit.VertexIndex3 < 0
            || hit.VertexIndex1 >= coordinates.Count || hit.VertexIndex2 >= coordinates.Count || hit.VertexIndex3 >= coordinates.Count)
        {
            return false;
        }

        var first = coordinates[hit.VertexIndex1];
        var second = coordinates[hit.VertexIndex2];
        var third = coordinates[hit.VertexIndex3];
        outputPoint = new(
            (first.X * hit.VertexWeight1) + (second.X * hit.VertexWeight2) + (third.X * hit.VertexWeight3),
            (first.Y * hit.VertexWeight1) + (second.Y * hit.VertexWeight2) + (third.Y * hit.VertexWeight3));
        return true;
    }

    /// <summary>Maps the point where a ray hit the surface into the coordinate space of the hosted visual.</summary>
    /// <param name="hit">The ray hit on this surface.</param>
    /// <param name="hostedPoint">The point in the local coordinates of the hosted visual.</param>
    /// <returns>Whether the hit lies on a triangle with texture coordinates and a visual is hosted.</returns>
    internal bool TryMapRayHit(RayHitTestResult hit, out Point hostedPoint)
    {
        hostedPoint = default;
        var bounds = GetHostedBounds();
        if (Visual is not { } visual || bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0 || !GetIntersectionInfo(hit, out var uv))
        {
            return false;
        }

        hostedPoint = OuterToLocal(visual, new(bounds.X + (uv.X * bounds.Width), bounds.Y + (uv.Y * bounds.Height)));
        return true;
    }

    /// <summary>Maps a point of the viewport that shows this surface into the coordinate space of the hosted visual.</summary>
    /// <param name="viewportPoint">The point in the coordinates of the viewport.</param>
    /// <param name="hostedPoint">The point in the local coordinates of the hosted visual.</param>
    /// <returns>Whether the ray through the point meets the surface.</returns>
    internal bool TryMapViewportPoint(Point viewportPoint, out Point hostedPoint)
    {
        hostedPoint = default;
        if (OwningViewport is not { } viewport || !SceneHitTester.TryCreateRay(viewport, viewportPoint, out var ray))
        {
            return false;
        }

        foreach (var result in SceneHitTester.Query(viewport, ray, null))
        {
            if (ReferenceEquals(result.VisualHit, this) && TryMapRayHit(result, out hostedPoint))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Projects a point of the hosted visual onto the viewport that shows this surface.</summary>
    /// <param name="hostedPoint">The point in the local coordinates of the hosted visual.</param>
    /// <param name="viewportPoint">The point in the coordinates of the viewport.</param>
    /// <returns>Whether the point lies on the surface and the surface is projected.</returns>
    internal bool TryProjectHostedPoint(Point hostedPoint, out Point viewportPoint)
    {
        viewportPoint = default;
        var bounds = GetHostedBounds();
        if (Visual is not { } visual || Geometry is not MeshGeometry3D mesh || OwningViewport is not { } viewport
            || TransformToAncestor(viewport) is not { } projection)
        {
            return false;
        }

        var outer = LocalToOuter(visual, hostedPoint);
        var surface = new GeneralTransform2DTo3D(new MatrixTransform(Matrix.Identity), mesh, bounds);
        return surface.TryTransform(outer, out var point) && projection.TryTransform(point, out viewportPoint);
    }

    /// <summary>Finds the matrix that maps the surface to a three-dimensional ancestor of this visual.</summary>
    /// <param name="ancestor">The ancestor, which may be this visual.</param>
    /// <param name="matrix">The matrix that maps the coordinates of the surface into those of the ancestor.</param>
    /// <returns>Whether the ancestor is this visual or one of its ancestors.</returns>
    internal bool TryCreateTransformToAncestor(Visual3D ancestor, out Matrix3D matrix)
    {
        matrix = Matrix3D.Identity;
        for (var node = (Visual3D?)this; node is not null; node = node.Parent3D as Visual3D)
        {
            if (ReferenceEquals(node, ancestor))
            {
                return true;
            }

            if (node.Transform is { } transform)
            {
                matrix.Append(transform.Value);
            }
        }

        return false;
    }

    /// <summary>Creates the mapping from points of the hosted visual to points of the surface in the coordinates of an ancestor.</summary>
    /// <param name="toOuter">The mapping from the points of a visual below the hosted root to the outer coordinates of the root.</param>
    /// <param name="toAncestor">The matrix that maps the surface into the coordinates of the ancestor.</param>
    /// <returns>The mapping.</returns>
    internal GeneralTransform2DTo3D CreateTransformTo3D(GeneralTransform toOuter, Matrix3D toAncestor) =>
        new(toOuter, Geometry as MeshGeometry3D ?? new MeshGeometry3D(), GetHostedBounds(), toAncestor);

    /// <summary>Converts a point from the coordinates of the parent of a visual into its own coordinates.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="point">The point in the outer coordinates.</param>
    /// <returns>The point in the local coordinates.</returns>
    private static Point OuterToLocal(Visual visual, Point point)
    {
        var local = new Point(point.X - visual.Bounds.X, point.Y - visual.Bounds.Y);
        if (visual.LocalTransform is { } transform && transform.Value.HasInverse)
        {
            var inverse = transform.Value;
            inverse.Invert();
            local = inverse.Transform(local);
        }

        return local;
    }

    /// <summary>Converts a point from the local coordinates of a visual into the coordinates of its parent.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="point">The point in the local coordinates.</param>
    /// <returns>The point in the outer coordinates.</returns>
    private static Point LocalToOuter(Visual visual, Point point)
    {
        var outer = visual.LocalTransform is { } transform ? transform.Value.Transform(point) : point;
        return new(outer.X + visual.Bounds.X, outer.Y + visual.Bounds.Y);
    }
}
