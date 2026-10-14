// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Defines a hit-test point in the query visual's local coordinates.</summary>
public class PointHitTestParameters : HitTestParameters
{
    /// <summary>Initializes a new instance of the <see cref="PointHitTestParameters"/> class.</summary>
    /// <param name="point">The point in the query visual's local coordinates.</param>
    public PointHitTestParameters(Point point) => HitPoint = point;

    /// <summary>Gets the point to test.</summary>
    public Point HitPoint { get; }
}
