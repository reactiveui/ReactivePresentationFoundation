// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Ink.GestureRecognition;

/// <summary>Builds the paths of the gesture templates and normalizes strokes in the same way, so that both are compared in the unit square.</summary>
internal static class GestureTemplateBuilder
{
    /// <summary>The number of positions of a template path and of a normalized stroke.</summary>
    internal const int SampleCount = 64;

    /// <summary>The extent below which a side of a path counts as having no extent.</summary>
    private const double Epsilon = 1e-9;

    /// <summary>The number of values that describe one position, or the number of directions a closed shape is drawn in.</summary>
    private const int Pair = 2;

    /// <summary>Scales a path non-uniformly so that its bounds become the unit square. A side without extent is left as it is.</summary>
    /// <param name="points">The path.</param>
    /// <returns>The scaled path.</returns>
    internal static GesturePoint[] Normalize(GesturePoint[] points)
    {
        var minX = points[0].X;
        var maxX = minX;
        var minY = points[0].Y;
        var maxY = minY;
        for (var index = 1; index < points.Length; index++)
        {
            minX = Math.Min(minX, points[index].X);
            maxX = Math.Max(maxX, points[index].X);
            minY = Math.Min(minY, points[index].Y);
            maxY = Math.Max(maxY, points[index].Y);
        }

        var width = maxX - minX < Epsilon ? 1 : maxX - minX;
        var height = maxY - minY < Epsilon ? 1 : maxY - minY;
        var result = new GesturePoint[points.Length];
        for (var index = 0; index < points.Length; index++)
        {
            result[index] = new((points[index].X - minX) / width, (points[index].Y - minY) / height);
        }

        return result;
    }

    /// <summary>Normalizes a path and resamples it to <see cref="SampleCount"/> positions of equal steps.</summary>
    /// <param name="polyline">The path, which has at least two different positions.</param>
    /// <returns>The positions.</returns>
    internal static GesturePoint[] Sample(GesturePoint[] polyline) => GestureStroke.Create(Normalize(polyline)).Resample(SampleCount);

    /// <summary>Converts flat pairs of coordinates to positions.</summary>
    /// <param name="coordinates">The horizontal and vertical position of each point in turn.</param>
    /// <returns>The positions.</returns>
    internal static GesturePoint[] Polyline(double[] coordinates)
    {
        var points = new GesturePoint[coordinates.Length / Pair];
        for (var index = 0; index < points.Length; index++)
        {
            points[index] = new(coordinates[index * Pair], coordinates[(index * Pair) + 1]);
        }

        return points;
    }

    /// <summary>Reverses the order of a path.</summary>
    /// <param name="points">The path.</param>
    /// <returns>A path that runs the other way.</returns>
    internal static GesturePoint[] Reverse(GesturePoint[] points)
    {
        var result = new GesturePoint[points.Length];
        for (var index = 0; index < points.Length; index++)
        {
            result[index] = points[points.Length - 1 - index];
        }

        return result;
    }

    /// <summary>Creates the paths of a closed shape drawn from each of several starting points along its outline, in both directions.</summary>
    /// <param name="ring">The corners of the outline in order, without the first repeated at the end.</param>
    /// <param name="starts">The number of starting points, spread evenly along the outline.</param>
    /// <returns>The sampled paths, <paramref name="starts"/> in one direction followed by <paramref name="starts"/> in the other.</returns>
    internal static GesturePoint[][] RingVariants(GesturePoint[] ring, int starts)
    {
        var variants = new GesturePoint[starts * Pair][];
        var reversed = Reverse(ring);
        for (var index = 0; index < starts; index++)
        {
            var fraction = index / (double)starts;
            variants[index] = Sample(Cut(ring, fraction));
            variants[starts + index] = Sample(Cut(reversed, fraction));
        }

        return variants;
    }

    /// <summary>Opens a closed outline at a point and runs once around it.</summary>
    /// <param name="ring">The corners of the outline.</param>
    /// <param name="fraction">The share of the perimeter at which the path starts.</param>
    /// <returns>The path, which starts and ends at the same point.</returns>
    private static GesturePoint[] Cut(GesturePoint[] ring, double fraction)
    {
        var count = ring.Length;
        var perimeter = 0.0;
        for (var index = 0; index < count; index++)
        {
            perimeter += GestureGeometry.Distance(ring[index], ring[(index + 1) % count]);
        }

        var remaining = fraction * perimeter;
        var edge = 0;
        var length = GestureGeometry.Distance(ring[0], ring[1 % count]);
        while (edge < count - 1 && remaining > length)
        {
            remaining -= length;
            edge++;
            length = GestureGeometry.Distance(ring[edge], ring[(edge + 1) % count]);
        }

        var from = ring[edge];
        var to = ring[(edge + 1) % count];
        var t = length > 0 ? remaining / length : 0;
        var start = new GesturePoint(from.X + (t * (to.X - from.X)), from.Y + (t * (to.Y - from.Y)));
        var path = new GesturePoint[count + Pair];
        path[0] = start;
        for (var step = 1; step <= count; step++)
        {
            path[step] = ring[(edge + step) % count];
        }

        path[count + 1] = start;
        return path;
    }
}
