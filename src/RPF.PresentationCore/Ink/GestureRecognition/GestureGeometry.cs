// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Ink.GestureRecognition;

/// <summary>The geometry and the error scale that the managed gesture recognizer shares. An error is zero for a perfect gesture and one at the limit of what is accepted.</summary>
internal static class GestureGeometry
{
    /// <summary>The error of a value that is outside every accepted range.</summary>
    internal const double RejectError = 2;

    /// <summary>The number of degrees in a radian.</summary>
    private const double DegreesPerRadian = 180.0 / Math.PI;

    /// <summary>The number of degrees in a right angle.</summary>
    private const double RightAngle = 90;

    /// <summary>The length below which two points are the same.</summary>
    private const double Epsilon = 1e-9;

    /// <summary>Measures the distance between two points.</summary>
    /// <param name="first">The first point.</param>
    /// <param name="second">The second point.</param>
    /// <returns>The distance.</returns>
    internal static double Distance(GesturePoint first, GesturePoint second) => Math.Sqrt(DistanceSquared(first, second));

    /// <summary>Measures the squared distance between two points.</summary>
    /// <param name="first">The first point.</param>
    /// <param name="second">The second point.</param>
    /// <returns>The squared distance.</returns>
    internal static double DistanceSquared(GesturePoint first, GesturePoint second)
    {
        var dx = second.X - first.X;
        var dy = second.Y - first.Y;
        return (dx * dx) + (dy * dy);
    }

    /// <summary>Measures the distance of a point from a line segment.</summary>
    /// <param name="point">The point.</param>
    /// <param name="start">The start of the segment.</param>
    /// <param name="end">The end of the segment.</param>
    /// <returns>The distance to the nearest point of the segment.</returns>
    internal static double DistanceToSegment(GesturePoint point, GesturePoint start, GesturePoint end)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var lengthSquared = (dx * dx) + (dy * dy);
        if (lengthSquared < Epsilon)
        {
            return Distance(point, start);
        }

        var t = Math.Clamp((((point.X - start.X) * dx) + ((point.Y - start.Y) * dy)) / lengthSquared, 0, 1);
        return Distance(point, new(start.X + (t * dx), start.Y + (t * dy)));
    }

    /// <summary>Scores a value against a range that is ideal and a wider range that is the limit: zero inside the ideal range, one at the limit, growing linearly in between.</summary>
    /// <param name="value">The value.</param>
    /// <param name="idealLow">The lowest ideal value.</param>
    /// <param name="idealHigh">The highest ideal value.</param>
    /// <param name="hardLow">The lowest accepted value, which scores one.</param>
    /// <param name="hardHigh">The highest accepted value, which scores one.</param>
    /// <returns>The error, which is <see cref="RejectError"/> outside the limits.</returns>
    internal static double RangeError(double value, double idealLow, double idealHigh, double hardLow, double hardHigh)
    {
        if (value >= idealLow && value <= idealHigh)
        {
            return 0;
        }

        var error = value < idealLow ? (idealLow - value) / (idealLow - hardLow) : (value - idealHigh) / (hardHigh - idealHigh);
        return double.IsNaN(error) || error > RejectError ? RejectError : error;
    }

    /// <summary>Measures how far the direction of a vector is from the nearest axis.</summary>
    /// <param name="dx">The horizontal part of the vector.</param>
    /// <param name="dy">The vertical part of the vector.</param>
    /// <returns>The angle in degrees, from zero to forty-five.</returns>
    internal static double AxisDeviation(double dx, double dy)
    {
        var angle = Math.Atan2(Math.Abs(dy), Math.Abs(dx)) * DegreesPerRadian;
        return Math.Min(angle, RightAngle - angle);
    }

    /// <summary>Finds the axis direction that a vector points to.</summary>
    /// <param name="dx">The horizontal part of the vector.</param>
    /// <param name="dy">The vertical part of the vector.</param>
    /// <returns>The direction of the longer part of the vector.</returns>
    internal static GestureDirection DirectionOf(double dx, double dy)
    {
        if (Math.Abs(dx) >= Math.Abs(dy))
        {
            return dx > 0 ? GestureDirection.Right : GestureDirection.Left;
        }

        return dy < 0 ? GestureDirection.Up : GestureDirection.Down;
    }

    /// <summary>Determines whether a direction runs along the vertical axis.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns><see langword="true"/> for up and down.</returns>
    internal static bool IsVertical(GestureDirection direction) => direction is GestureDirection.Up or GestureDirection.Down;

    /// <summary>Measures the angle at a vertex between the lines to two points.</summary>
    /// <param name="vertex">The vertex.</param>
    /// <param name="first">The point at the end of the first line.</param>
    /// <param name="second">The point at the end of the second line.</param>
    /// <returns>The angle in degrees, from zero to one hundred and eighty, or one hundred and eighty when a line has no length.</returns>
    internal static double InteriorAngle(GesturePoint vertex, GesturePoint first, GesturePoint second)
    {
        var ax = first.X - vertex.X;
        var ay = first.Y - vertex.Y;
        var bx = second.X - vertex.X;
        var by = second.Y - vertex.Y;
        var lengths = Math.Sqrt(((ax * ax) + (ay * ay)) * ((bx * bx) + (by * by)));
        return lengths < Epsilon
            ? RightAngle + RightAngle
            : Math.Acos(Math.Clamp(((ax * bx) + (ay * by)) / lengths, -1, 1)) * DegreesPerRadian;
    }
}
