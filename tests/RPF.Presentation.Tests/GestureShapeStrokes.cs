// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Converts the positions of <see cref="GestureShapes"/> to strokes.</summary>
public static class GestureShapeStrokes
{
    /// <summary>Gets the gestures that have a shape.</summary>
    /// <returns>The gestures, one per test case.</returns>
    public static IEnumerable<Func<ApplicationGesture>> AllGestures()
    {
        foreach (var gesture in GestureShapes.Perfect.Keys)
        {
            yield return () => gesture;
        }
    }

    /// <summary>Creates a stroke through positions.</summary>
    /// <param name="positions">The positions.</param>
    /// <returns>The stroke.</returns>
    internal static Stroke ToStroke((double X, double Y)[] positions)
    {
        var points = new StylusPointCollection();
        for (var index = 0; index < positions.Length; index++)
        {
            points.Add(new StylusPoint(positions[index].X, positions[index].Y));
        }

        return new(points);
    }

    /// <summary>Creates a collection of strokes.</summary>
    /// <param name="shape">The positions of each stroke.</param>
    /// <returns>The strokes.</returns>
    internal static StrokeCollection ToStrokes((double X, double Y)[][] shape)
    {
        var strokes = new StrokeCollection();
        for (var index = 0; index < shape.Length; index++)
        {
            strokes.Add(ToStroke(shape[index]));
        }

        return strokes;
    }
}
