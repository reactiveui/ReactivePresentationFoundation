// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace OperationsDashboard.App;

/// <summary>Retains the visible values of one 3D mathematics calculation.</summary>
/// <param name="Center">The center of the affine transformation.</param>
/// <param name="Point">The transformed point.</param>
/// <param name="Vector">The transformed direction vector.</param>
/// <param name="Batch">The transformed point array.</param>
/// <param name="Halfway">The interpolated rotation.</param>
/// <param name="Projected">The projective homogeneous point.</param>
/// <param name="Restored">The point after applying the inverse.</param>
/// <param name="HasInverse">Whether the projective matrix reports an inverse.</param>
/// <param name="PerspectivePoint">The perspective-divided three-dimensional point.</param>
/// <param name="HomogeneousPoint">The corresponding four-dimensional point before division.</param>
internal sealed record Math3DResult(
    Point3D Center,
    Point3D Point,
    Vector3D Vector,
    Point3D[] Batch,
    Quaternion Halfway,
    Point4D Projected,
    Point4D Restored,
    bool HasInverse,
    Point3D PerspectivePoint,
    Point4D HomogeneousPoint);
