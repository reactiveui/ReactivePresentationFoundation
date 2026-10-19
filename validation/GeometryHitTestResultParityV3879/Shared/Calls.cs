// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace GeometryHitTestResultParityV3879.Callers;

/// <summary>Exercises every selected public declaration through ordinary consumer calls.</summary>
public static class Calls
{
    /// <summary>Constructs the result and observes both property views plus an undefined enum value.</summary>
    /// <returns>A stable observation vector.</returns>
    public static object[] Exercise()
    {
        Visual visual = new DrawingVisual();
        var result = new GeometryHitTestResult(visual, (IntersectionDetail)(-1));
        HitTestResult asBase = result;

        return
        [
            result,
            result.IntersectionDetail,
            result.VisualHit,
            asBase.VisualHit,
            ReferenceEquals(result.VisualHit, asBase.VisualHit),
        ];
    }
}
