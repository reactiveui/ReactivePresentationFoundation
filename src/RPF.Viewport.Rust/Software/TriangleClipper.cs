// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Rust.Software;

/// <summary>Clips a triangle against the view volume (depth zero through one, and the left, right, top and bottom planes) in clip space.</summary>
internal static class TriangleClipper
{
    /// <summary>The most vertices a triangle clipped against all planes can have.</summary>
    internal const int MaximumVertices = 16;

    /// <summary>The smallest w that still divides safely.</summary>
    private const float MinimumW = 1e-6F;

    /// <summary>The number of vertices in a triangle.</summary>
    private const int TriangleVertices = 3;

    /// <summary>The planes in application order.</summary>
    private static readonly ClipPlane[] Planes = Enum.GetValues<ClipPlane>();

    /// <summary>Clips a triangle.</summary>
    /// <param name="a">The first vertex.</param>
    /// <param name="b">The second vertex.</param>
    /// <param name="c">The third vertex.</param>
    /// <param name="polygon">Receives the clipped polygon; must hold <see cref="MaximumVertices"/> vertices.</param>
    /// <param name="scratch">Working space of the same size.</param>
    /// <returns>The number of vertices in the polygon, zero when nothing is visible.</returns>
    internal static int Clip(in ClipVertex a, in ClipVertex b, in ClipVertex c, Span<ClipVertex> polygon, Span<ClipVertex> scratch)
    {
        polygon[0] = a;
        polygon[1] = b;
        polygon[2] = c;
        var count = TriangleVertices;
        foreach (var plane in Planes)
        {
            if (count < TriangleVertices)
            {
                return 0;
            }

            count = ClipAgainst(polygon[..count], plane, scratch);
            scratch[..count].CopyTo(polygon);
        }

        return count < TriangleVertices ? 0 : count;
    }

    /// <summary>Measures how far inside a plane a vertex is; negative values are outside.</summary>
    /// <param name="v">The vertex.</param>
    /// <param name="plane">The plane.</param>
    /// <returns>The signed distance.</returns>
    private static float Distance(in ClipVertex v, ClipPlane plane) => plane switch
    {
        ClipPlane.Near => v.Clip.Z,
        ClipPlane.Far => v.Clip.W - v.Clip.Z,
        ClipPlane.Left => v.Clip.W + v.Clip.X,
        ClipPlane.Right => v.Clip.W - v.Clip.X,
        ClipPlane.Bottom => v.Clip.W + v.Clip.Y,
        ClipPlane.Top => v.Clip.W - v.Clip.Y,
        _ => v.Clip.W - MinimumW,
    };

    /// <summary>Clips a convex polygon against one plane (Sutherland-Hodgman).</summary>
    /// <param name="input">The polygon.</param>
    /// <param name="plane">The plane.</param>
    /// <param name="output">Receives the clipped polygon.</param>
    /// <returns>The vertex count of the result.</returns>
    private static int ClipAgainst(ReadOnlySpan<ClipVertex> input, ClipPlane plane, Span<ClipVertex> output)
    {
        var count = 0;
        var previous = input[^1];
        var previousDistance = Distance(previous, plane);
        foreach (var current in input)
        {
            var currentDistance = Distance(current, plane);
            if ((currentDistance >= 0) != (previousDistance >= 0))
            {
                output[count] = ClipVertex.Lerp(previous, current, previousDistance / (previousDistance - currentDistance));
                count++;
            }

            if (currentDistance >= 0)
            {
                output[count] = current;
                count++;
            }

            previous = current;
            previousDistance = currentDistance;
        }

        return count;
    }
}
