// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Reports a double-precision ray/triangle intersection and barycentric coordinates.</summary>
public sealed class RayMeshGeometry3DHitTestResult : RayHitTestResult
{
    /// <summary>Initializes a new instance of the <see cref="RayMeshGeometry3DHitTestResult"/> class.</summary>
    /// <param name="visual">The visual containing the intersected model.</param>
    /// <param name="model">The intersected model.</param>
    /// <param name="mesh">The intersected mesh.</param>
    /// <param name="triangle">The intersected triangle's source indices.</param>
    /// <param name="localPoint">The mesh-local intersection.</param>
    /// <param name="rootPoint">The intersection in query-root coordinates.</param>
    /// <param name="intersection">The ray distance and barycentric weights.</param>
    internal RayMeshGeometry3DHitTestResult(
        Visual3D visual,
        GeometryModel3D model,
        MeshGeometry3D mesh,
        in RayTriangle triangle,
        Point3D localPoint,
        Point3D rootPoint,
        in RayIntersectionMath.Intersection intersection)
    {
        HitVisual = visual;
        HitModel = model;
        MeshHit = mesh;
        PointHit = localPoint;
        RootPoint = rootPoint;
        DistanceToRayOrigin = intersection.Distance;
        VertexIndex1 = triangle.A;
        VertexIndex2 = triangle.B;
        VertexIndex3 = triangle.C;
        VertexWeight1 = 1 - intersection.U - intersection.V;
        VertexWeight2 = intersection.U;
        VertexWeight3 = intersection.V;
    }

    /// <inheritdoc/>
    public override double DistanceToRayOrigin { get; }

    /// <summary>Gets the intersected mesh resource.</summary>
    public MeshGeometry3D MeshHit { get; }

    /// <inheritdoc/>
    public override Point3D PointHit { get; }

    /// <summary>Gets the first vertex's mesh index.</summary>
    public int VertexIndex1 { get; }

    /// <summary>Gets the second vertex's mesh index.</summary>
    public int VertexIndex2 { get; }

    /// <summary>Gets the third vertex's mesh index.</summary>
    public int VertexIndex3 { get; }

    /// <summary>Gets the first vertex's barycentric weight.</summary>
    public double VertexWeight1 { get; }

    /// <summary>Gets the second vertex's barycentric weight.</summary>
    public double VertexWeight2 { get; }

    /// <summary>Gets the third vertex's barycentric weight.</summary>
    public double VertexWeight3 { get; }

    /// <summary>Gets the intersection in query-root coordinates.</summary>
    internal Point3D RootPoint { get; }
}
