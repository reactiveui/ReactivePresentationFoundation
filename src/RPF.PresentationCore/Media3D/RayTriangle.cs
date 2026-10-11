// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Stores independently cached triangle indices and local-space bounds.</summary>
/// <param name="A">The first vertex index.</param>
/// <param name="B">The second vertex index.</param>
/// <param name="C">The third vertex index.</param>
/// <param name="Order">The source triangle order.</param>
/// <param name="Bounds">The mesh-local triangle bounds.</param>
/// <param name="Center">The centroid used to partition the hierarchy.</param>
internal readonly record struct RayTriangle(int A, int B, int C, int Order, Rect3D Bounds, Point3D Center);
