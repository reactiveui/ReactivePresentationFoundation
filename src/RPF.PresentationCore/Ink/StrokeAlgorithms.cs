// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Media;
using MS.Internal.Ink;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Holds the checks and the incremental geometry that the stroke types share.</summary>
internal static class StrokeAlgorithms
{
    /// <summary>The percentage that covers the whole of a stroke.</summary>
    private const int FullPercentage = 100;

    /// <summary>Gets the geometry that new points add to a stroke: the tip at each point and the contour of each segment, starting at the previous point.</summary>
    /// <param name="previous">The last point that was drawn before, or none when the stroke starts with the new points.</param>
    /// <param name="points">The new stylus points.</param>
    /// <param name="attributes">The drawing attributes that give the tip its shape; the pressure of the points scales the tip unless they ignore pressure.</param>
    /// <returns>The geometry.</returns>
    internal static Geometry IncrementalGeometry(StylusPoint? previous, IList<StylusPoint> points, DrawingAttributes attributes)
    {
        var description = previous?.Description ?? (points.Count > 0 ? points[0].Description : new());
        var collection = new StylusPointCollection(description, points.Count + 1);
        if (previous is { } start)
        {
            collection.Add(start);
        }

        for (var i = 0; i < points.Count; i++)
        {
            collection.Add(points[i]);
        }

        var iterator = StrokeNodeIterator.GetIterator(collection, attributes);
        StrokeRenderer.CalcGeometryAndBounds(iterator, attributes, calculateBounds: false, out var geometry, out _);
        return geometry;
    }

    /// <summary>Checks that a stroke has stylus points, and returns them.</summary>
    /// <param name="stylusPoints">The stylus points to check.</param>
    /// <returns>The stylus points.</returns>
    internal static StylusPointCollection RequireStylusPoints(StylusPointCollection stylusPoints)
    {
        ArgumentNullException.ThrowIfNull(stylusPoints);
        if (stylusPoints.Count == 0)
        {
            throw new ArgumentException("StylusPointCollection cannot be empty when attached to a Stroke.", nameof(stylusPoints));
        }

        return stylusPoints;
    }

    /// <summary>Checks that a percentage is from zero to 100.</summary>
    /// <param name="percentage">The percentage to check.</param>
    internal static void RequirePercentage(int percentage)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(percentage);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(percentage, FullPercentage);
    }
}

#nullable restore annotations
