// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Defines a ray by an origin and a direction in the query visual's coordinates.</summary>
public sealed class RayHitTestParameters : HitTestParameters3D
{
    /// <summary>Initializes a new instance of the <see cref="RayHitTestParameters"/> class.</summary>
    /// <param name="origin">The origin in the query visual's coordinates.</param>
    /// <param name="direction">The direction, whose supplied magnitude is preserved.</param>
    public RayHitTestParameters(Point3D origin, Vector3D direction)
    {
        Origin = origin;
        Direction = direction;
    }

    /// <summary>Gets the origin of the query ray.</summary>
    public Point3D Origin { get; }

    /// <summary>Gets the direction of the query ray.</summary>
    public Vector3D Direction { get; }

    /// <summary>Gets or sets the maximum accepted distance in the query root's coordinates.</summary>
    internal double MaximumDistance { get; set; } = double.PositiveInfinity;
}
