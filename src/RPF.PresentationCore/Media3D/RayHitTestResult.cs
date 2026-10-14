// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Identifies a model and visual intersected by a ray.</summary>
public abstract class RayHitTestResult : HitTestResult
{
    /// <summary>Initializes a new instance of the <see cref="RayHitTestResult"/> class.</summary>
    internal RayHitTestResult()
    {
    }

    /// <summary>Gets the distance from the ray origin in the query root's coordinate space.</summary>
    public abstract double DistanceToRayOrigin { get; }

    /// <summary>Gets the model intersected by the ray.</summary>
    public Model3D ModelHit => HitModel!;

    /// <summary>Gets the mesh-local intersection point.</summary>
    public abstract Point3D PointHit { get; }

    /// <summary>Gets the visual containing the intersected model.</summary>
    public new Visual3D VisualHit => (Visual3D)base.VisualHit;

    /// <summary>Gets or sets the model retained by this result.</summary>
    internal Model3D? HitModel { get; set; }
}
