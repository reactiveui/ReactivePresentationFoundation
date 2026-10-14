// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Reports a two-dimensional visual intersected by a point.</summary>
public class PointHitTestResult : HitTestResult
{
    /// <summary>Initializes a new instance of the <see cref="PointHitTestResult"/> class.</summary>
    /// <param name="visualHit">The intersected visual.</param>
    /// <param name="pointHit">The intersection point in the visual's local coordinates.</param>
    public PointHitTestResult(Visual visualHit, Point pointHit)
    {
        ArgumentNullException.ThrowIfNull(visualHit);
        HitVisual = visualHit;
        PointHit = pointHit;
    }

    /// <summary>Gets the visual intersected by the query.</summary>
    public new Visual VisualHit => (Visual)base.VisualHit;

    /// <summary>Gets the intersection point in the visual's local coordinates.</summary>
    public Point PointHit { get; }
}
