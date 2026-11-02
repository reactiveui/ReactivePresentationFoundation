// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Windows.Input;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Tests strokes against points that arrive one batch at a time, until the testing ends.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF exposes an abstract incremental hit test base whose contract is supplied by the framework.")]
public abstract class IncrementalHitTester
{
    /// <summary>Stores whether points can still be added.</summary>
    private bool _isValid = true;

    /// <summary>Initializes a new instance of the <see cref="IncrementalHitTester"/> class.</summary>
    internal IncrementalHitTester()
    {
    }

    /// <summary>Gets whether points can still be added, which is false once testing has ended.</summary>
    public bool IsValid => _isValid;

    /// <summary>Adds a point to the hit test.</summary>
    /// <param name="point">The point to add.</param>
    public void AddPoint(Point point) => AddPoints([point]);

    /// <summary>Adds points to the hit test.</summary>
    /// <param name="points">The points to add, which must not be null.</param>
    public void AddPoints(IEnumerable<Point> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (!_isValid)
        {
            throw new InvalidOperationException("The hit test has ended, so no more points can be added.");
        }

        AddPointsCore(points);
    }

    /// <summary>Adds the points of stylus points to the hit test.</summary>
    /// <param name="stylusPoints">The stylus points to add, which must not be null.</param>
    public void AddPoints(StylusPointCollection stylusPoints)
    {
        ArgumentNullException.ThrowIfNull(stylusPoints);
        var points = new Point[stylusPoints.Count];
        for (var index = 0; index < points.Length; index++)
        {
            points[index] = new(stylusPoints[index].X, stylusPoints[index].Y);
        }

        AddPoints(points);
    }

    /// <summary>Ends the hit test, after which no more points can be added.</summary>
    public void EndHitTesting() => _isValid = false;

    /// <summary>Adds points to the hit test, which the derived type handles.</summary>
    /// <param name="points">The points to add.</param>
    protected abstract void AddPointsCore(IEnumerable<Point> points);
}

#nullable restore annotations
