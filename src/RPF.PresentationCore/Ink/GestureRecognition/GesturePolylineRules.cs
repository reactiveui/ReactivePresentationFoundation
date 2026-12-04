// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>
/// Recognizes the gestures that are made of one, two or three straight legs: the four strokes, the strokes that turn back, the corners with their short and long forms,
/// the chevrons and the check. The path is simplified to its corners first, so the rules measure legs and angles and not the noise of the hand.
/// </summary>
internal static class GesturePolylineRules
{
    /// <summary>The number of positions the path is resampled to.</summary>
    private const int SampleCount = 64;

    /// <summary>The factor that takes the middle of two values.</summary>
    private const double Half = 0.5;

    /// <summary>The distance of a position from the simplified path, as a share of the diagonal of the stroke, up to which a position is not a corner.</summary>
    private const double SimplifyTolerance = 0.1;

    /// <summary>The angle in degrees from an axis that a leg can have and still be a perfect stroke along it.</summary>
    private const double AxisIdealDegrees = 12;

    /// <summary>The angle in degrees from an axis at which a leg is no longer a stroke along it.</summary>
    private const double AxisHardDegrees = 32;

    /// <summary>The deviation from the straight line, as a share of its length, up to which a stroke is perfectly straight.</summary>
    private const double StraightIdeal = 0.03;

    /// <summary>The deviation from the straight line, as a share of its length, at which a stroke is no longer straight.</summary>
    private const double StraightHard = 0.1;

    /// <summary>The angle in degrees at a corner up to which the stroke turns back on itself.</summary>
    private const double ReversalMaxAngle = 45;

    /// <summary>The angle in degrees at a corner up to which a stroke that turns back is perfect.</summary>
    private const double ReversalIdealAngle = 15;

    /// <summary>The share of the longer leg that the shorter leg of a stroke that turns back has when it is perfect.</summary>
    private const double ReversalRatioIdeal = 0.7;

    /// <summary>The share of the longer leg that the shorter leg of a stroke that turns back has at the limit.</summary>
    private const double ReversalRatioHard = 0.3;

    /// <summary>The lowest angle in degrees at a perfect right angle corner.</summary>
    private const double RightIdealLow = 80;

    /// <summary>The highest angle in degrees at a perfect right angle corner.</summary>
    private const double RightIdealHigh = 100;

    /// <summary>The lowest angle in degrees at which a corner is still a right angle.</summary>
    private const double RightHardLow = 55;

    /// <summary>The highest angle in degrees at which a corner is still a right angle.</summary>
    private const double RightHardHigh = 125;

    /// <summary>The lowest ratio of the second leg to the first of a perfect corner with equal sides.</summary>
    private const double ShortRatioIdealLow = 0.7;

    /// <summary>The highest ratio of the second leg to the first of a perfect corner with equal sides.</summary>
    private const double ShortRatioIdealHigh = 1.4;

    /// <summary>The lowest ratio of the second leg to the first at which a corner still has equal sides.</summary>
    private const double ShortRatioHardLow = 0.4;

    /// <summary>The highest ratio of the second leg to the first at which a corner still has equal sides.</summary>
    private const double ShortRatioHardHigh = 2.2;

    /// <summary>The lowest ratio of the second leg to the first of a perfect corner whose second leg is twice as long.</summary>
    private const double LongRatioIdealLow = 1.7;

    /// <summary>The highest ratio of the second leg to the first of a perfect corner whose second leg is twice as long.</summary>
    private const double LongRatioIdealHigh = 2.6;

    /// <summary>The lowest ratio of the second leg to the first at which a corner still has a second leg twice as long.</summary>
    private const double LongRatioHardLow = 1.2;

    /// <summary>The highest ratio of the second leg to the first at which a corner still has a second leg twice as long.</summary>
    private const double LongRatioHardHigh = 3.6;

    /// <summary>The lowest angle in degrees at the point of a perfect chevron.</summary>
    private const double ChevronIdealLow = 20;

    /// <summary>The highest angle in degrees at the point of a perfect chevron.</summary>
    private const double ChevronIdealHigh = 75;

    /// <summary>The lowest angle in degrees at the point of a chevron.</summary>
    private const double ChevronHardLow = 8;

    /// <summary>The highest angle in degrees at the point of a chevron, which makes it sharp.</summary>
    private const double ChevronHardHigh = 105;

    /// <summary>The lowest ratio of the legs of a perfect chevron.</summary>
    private const double ChevronRatioIdealLow = 0.7;

    /// <summary>The highest ratio of the legs of a perfect chevron.</summary>
    private const double ChevronRatioIdealHigh = 1.43;

    /// <summary>The lowest ratio of the legs of a chevron.</summary>
    private const double ChevronRatioHardLow = 0.45;

    /// <summary>The highest ratio of the legs of a chevron.</summary>
    private const double ChevronRatioHardHigh = 2.2;

    /// <summary>The angle in degrees from an axis that the point of a perfect chevron has from the middle between the ends.</summary>
    private const double ChevronAxisIdeal = 15;

    /// <summary>The angle in degrees from an axis at which a chevron does not point along it any more.</summary>
    private const double ChevronAxisHard = 38;

    /// <summary>The lowest ratio of the upward leg to the downward leg of a perfect check.</summary>
    private const double CheckRatioIdealLow = 1.8;

    /// <summary>The highest ratio of the upward leg to the downward leg of a perfect check.</summary>
    private const double CheckRatioIdealHigh = 2.8;

    /// <summary>The lowest ratio of the upward leg to the downward leg of a check.</summary>
    private const double CheckRatioHardLow = 1.4;

    /// <summary>The highest ratio of the upward leg to the downward leg of a check.</summary>
    private const double CheckRatioHardHigh = 3.8;

    /// <summary>The lowest angle in degrees at the bottom of a perfect check.</summary>
    private const double CheckAngleIdealLow = 30;

    /// <summary>The highest angle in degrees at the bottom of a perfect check.</summary>
    private const double CheckAngleIdealHigh = 80;

    /// <summary>The lowest angle in degrees at the bottom of a check.</summary>
    private const double CheckAngleHardLow = 12;

    /// <summary>The highest angle in degrees at the bottom of a check.</summary>
    private const double CheckAngleHardHigh = 100;

    /// <summary>The angle in degrees at a corner beyond which no chevron or check is looked for.</summary>
    private const double SharpestCorner = 105;

    /// <summary>Looks for gestures made of straight legs in a stroke.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <param name="candidates">Receives the gestures that match.</param>
    internal static void Evaluate(GestureStroke stroke, List<GestureCandidate> candidates)
    {
        var samples = stroke.Resample(SampleCount);
        var corners = Simplify(samples, SimplifyTolerance * stroke.Diagonal);
        if (corners.Length == 2)
        {
            EvaluateLine(samples, candidates);
        }
        else if (corners.Length == 3)
        {
            EvaluateCorner(samples[corners[0]], samples[corners[1]], samples[corners[2]], candidates);
        }
    }

    /// <summary>Finds the corners of a path with the Ramer-Douglas-Peucker method.</summary>
    /// <param name="points">The positions of the path.</param>
    /// <param name="tolerance">The distance from the simplified path up to which a position is dropped.</param>
    /// <returns>The indices of the positions that are kept, in order, which include the first and the last.</returns>
    internal static int[] Simplify(GesturePoint[] points, double tolerance)
    {
        var keep = new bool[points.Length];
        keep[0] = true;
        keep[^1] = true;
        var ranges = new Stack<(int Low, int High)>();
        ranges.Push((0, points.Length - 1));
        var kept = 2;
        while (ranges.TryPop(out var range))
        {
            var farthest = -1;
            var maximum = tolerance;
            for (var index = range.Low + 1; index < range.High; index++)
            {
                var distance = GestureGeometry.DistanceToSegment(points[index], points[range.Low], points[range.High]);
                if (distance > maximum)
                {
                    maximum = distance;
                    farthest = index;
                }
            }

            if (farthest < 0)
            {
                continue;
            }

            keep[farthest] = true;
            kept++;
            ranges.Push((range.Low, farthest));
            ranges.Push((farthest, range.High));
        }

        var corners = new int[kept];
        var next = 0;
        for (var index = 0; index < keep.Length; index++)
        {
            if (keep[index])
            {
                corners[next] = index;
                next++;
            }
        }

        return corners;
    }

    /// <summary>Looks for one of the four strokes in a path that has no corner.</summary>
    /// <param name="samples">The positions of the path.</param>
    /// <param name="candidates">Receives the gesture.</param>
    private static void EvaluateLine(GesturePoint[] samples, List<GestureCandidate> candidates)
    {
        var start = samples[0];
        var end = samples[^1];
        var chord = GestureGeometry.Distance(start, end);
        var deviation = 0.0;
        for (var index = 1; index < samples.Length - 1; index++)
        {
            deviation = Math.Max(deviation, GestureGeometry.DistanceToSegment(samples[index], start, end));
        }

        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var error = Math.Max(
            GestureGeometry.RangeError(GestureGeometry.AxisDeviation(dx, dy), 0, AxisIdealDegrees, 0, AxisHardDegrees),
            GestureGeometry.RangeError(deviation / chord, 0, StraightIdeal, 0, StraightHard));
        GestureCandidate.Add(candidates, StrokeGesture(GestureGeometry.DirectionOf(dx, dy)), error);
    }

    /// <summary>Looks for the gestures of a path with one corner.</summary>
    /// <param name="first">The start of the path.</param>
    /// <param name="corner">The corner.</param>
    /// <param name="last">The end of the path.</param>
    /// <param name="candidates">Receives the gestures.</param>
    private static void EvaluateCorner(GesturePoint first, GesturePoint corner, GesturePoint last, List<GestureCandidate> candidates)
    {
        var interior = GestureGeometry.InteriorAngle(corner, first, last);
        if (interior <= ReversalMaxAngle)
        {
            EvaluateReversal(first, corner, last, interior, candidates);
            return;
        }

        EvaluateRightAngle(first, corner, last, interior, candidates);
        if (interior <= SharpestCorner)
        {
            EvaluateChevron(first, corner, last, interior, candidates);
            EvaluateCheck(first, corner, last, interior, candidates);
        }
    }

    /// <summary>Looks for a stroke that goes one way and comes back along itself.</summary>
    /// <param name="first">The start of the path.</param>
    /// <param name="corner">The turning point.</param>
    /// <param name="last">The end of the path.</param>
    /// <param name="interior">The angle at the corner in degrees.</param>
    /// <param name="candidates">Receives the gesture.</param>
    private static void EvaluateReversal(GesturePoint first, GesturePoint corner, GesturePoint last, double interior, List<GestureCandidate> candidates)
    {
        var dx = corner.X - first.X;
        var dy = corner.Y - first.Y;
        var outward = GestureGeometry.Distance(first, corner);
        var back = GestureGeometry.Distance(corner, last);
        var error = Math.Max(
            GestureGeometry.RangeError(GestureGeometry.AxisDeviation(dx, dy), 0, AxisIdealDegrees, 0, AxisHardDegrees),
            Math.Max(
                GestureGeometry.RangeError(interior, 0, ReversalIdealAngle, 0, ReversalMaxAngle),
                GestureGeometry.RangeError(Math.Min(outward, back) / Math.Max(outward, back), ReversalRatioIdeal, 1, ReversalRatioHard, 1)));
        var gesture = GestureGeometry.DirectionOf(dx, dy) switch
        {
            GestureDirection.Up => ApplicationGesture.UpDown,
            GestureDirection.Down => ApplicationGesture.DownUp,
            GestureDirection.Left => ApplicationGesture.LeftRight,
            _ => ApplicationGesture.RightLeft,
        };
        GestureCandidate.Add(candidates, gesture, error);
    }

    /// <summary>Looks for a stroke along one axis that turns a right angle into the other axis, in its short form and its long form.</summary>
    /// <param name="first">The start of the path.</param>
    /// <param name="corner">The corner.</param>
    /// <param name="last">The end of the path.</param>
    /// <param name="interior">The angle at the corner in degrees.</param>
    /// <param name="candidates">Receives the gestures.</param>
    private static void EvaluateRightAngle(GesturePoint first, GesturePoint corner, GesturePoint last, double interior, List<GestureCandidate> candidates)
    {
        var dx1 = corner.X - first.X;
        var dy1 = corner.Y - first.Y;
        var dx2 = last.X - corner.X;
        var dy2 = last.Y - corner.Y;
        var firstDirection = GestureGeometry.DirectionOf(dx1, dy1);
        var secondDirection = GestureGeometry.DirectionOf(dx2, dy2);
        if (GestureGeometry.IsVertical(firstDirection) == GestureGeometry.IsVertical(secondDirection))
        {
            return;
        }

        var error = Math.Max(
            GestureGeometry.RangeError(interior, RightIdealLow, RightIdealHigh, RightHardLow, RightHardHigh),
            Math.Max(
                GestureGeometry.RangeError(GestureGeometry.AxisDeviation(dx1, dy1), 0, AxisIdealDegrees, 0, AxisHardDegrees),
                GestureGeometry.RangeError(GestureGeometry.AxisDeviation(dx2, dy2), 0, AxisIdealDegrees, 0, AxisHardDegrees)));
        var ratio = GestureGeometry.Distance(corner, last) / GestureGeometry.Distance(first, corner);
        GestureCandidate.Add(
            candidates,
            CornerGesture(firstDirection, secondDirection),
            Math.Max(error, GestureGeometry.RangeError(ratio, ShortRatioIdealLow, ShortRatioIdealHigh, ShortRatioHardLow, ShortRatioHardHigh)));
        if (GestureGeometry.IsVertical(firstDirection))
        {
            GestureCandidate.Add(
                candidates,
                LongCornerGesture(firstDirection, secondDirection),
                Math.Max(error, GestureGeometry.RangeError(ratio, LongRatioIdealLow, LongRatioIdealHigh, LongRatioHardLow, LongRatioHardHigh)));
        }
    }

    /// <summary>Looks for a chevron: a sharp point with two legs of the same length.</summary>
    /// <param name="first">The start of the path.</param>
    /// <param name="point">The point of the chevron.</param>
    /// <param name="last">The end of the path.</param>
    /// <param name="interior">The angle at the point in degrees.</param>
    /// <param name="candidates">Receives the gesture.</param>
    private static void EvaluateChevron(GesturePoint first, GesturePoint point, GesturePoint last, double interior, List<GestureCandidate> candidates)
    {
        var ux = point.X - ((first.X + last.X) * Half);
        var uy = point.Y - ((first.Y + last.Y) * Half);
        var ratio = GestureGeometry.Distance(first, point) / GestureGeometry.Distance(point, last);
        var error = Math.Max(
            GestureGeometry.RangeError(interior, ChevronIdealLow, ChevronIdealHigh, ChevronHardLow, ChevronHardHigh),
            Math.Max(
                GestureGeometry.RangeError(ratio, ChevronRatioIdealLow, ChevronRatioIdealHigh, ChevronRatioHardLow, ChevronRatioHardHigh),
                GestureGeometry.RangeError(GestureGeometry.AxisDeviation(ux, uy), 0, ChevronAxisIdeal, 0, ChevronAxisHard)));
        var gesture = GestureGeometry.DirectionOf(ux, uy) switch
        {
            GestureDirection.Up => ApplicationGesture.ChevronUp,
            GestureDirection.Down => ApplicationGesture.ChevronDown,
            GestureDirection.Left => ApplicationGesture.ChevronLeft,
            _ => ApplicationGesture.ChevronRight,
        };
        GestureCandidate.Add(candidates, gesture, error);
    }

    /// <summary>Looks for a check: a short stroke down to the right followed by a stroke up to the right that is about twice as long.</summary>
    /// <param name="first">The start of the path.</param>
    /// <param name="bottom">The bottom of the check.</param>
    /// <param name="last">The end of the path.</param>
    /// <param name="interior">The angle at the bottom in degrees.</param>
    /// <param name="candidates">Receives the gesture.</param>
    private static void EvaluateCheck(GesturePoint first, GesturePoint bottom, GesturePoint last, double interior, List<GestureCandidate> candidates)
    {
        if (bottom.X <= first.X || bottom.Y <= first.Y || last.X <= bottom.X || last.Y >= bottom.Y)
        {
            return;
        }

        var ratio = GestureGeometry.Distance(bottom, last) / GestureGeometry.Distance(first, bottom);
        var error = Math.Max(
            GestureGeometry.RangeError(ratio, CheckRatioIdealLow, CheckRatioIdealHigh, CheckRatioHardLow, CheckRatioHardHigh),
            GestureGeometry.RangeError(interior, CheckAngleIdealLow, CheckAngleIdealHigh, CheckAngleHardLow, CheckAngleHardHigh));
        GestureCandidate.Add(candidates, ApplicationGesture.Check, error);
    }

    /// <summary>Names the stroke along an axis.</summary>
    /// <param name="direction">The direction of the stroke.</param>
    /// <returns>The gesture.</returns>
    private static ApplicationGesture StrokeGesture(GestureDirection direction) => direction switch
    {
        GestureDirection.Up => ApplicationGesture.Up,
        GestureDirection.Down => ApplicationGesture.Down,
        GestureDirection.Left => ApplicationGesture.Left,
        _ => ApplicationGesture.Right,
    };

    /// <summary>Names a corner with equal sides.</summary>
    /// <param name="first">The direction of the first leg.</param>
    /// <param name="second">The direction of the second leg, which is on the other axis.</param>
    /// <returns>The gesture.</returns>
    private static ApplicationGesture CornerGesture(GestureDirection first, GestureDirection second) => (first, second) switch
    {
        (GestureDirection.Up, GestureDirection.Left) => ApplicationGesture.UpLeft,
        (GestureDirection.Up, _) => ApplicationGesture.UpRight,
        (GestureDirection.Down, GestureDirection.Left) => ApplicationGesture.DownLeft,
        (GestureDirection.Down, _) => ApplicationGesture.DownRight,
        (GestureDirection.Left, GestureDirection.Up) => ApplicationGesture.LeftUp,
        (GestureDirection.Left, _) => ApplicationGesture.LeftDown,
        (_, GestureDirection.Up) => ApplicationGesture.RightUp,
        _ => ApplicationGesture.RightDown,
    };

    /// <summary>Names a corner that starts vertically and whose second leg is about twice as long.</summary>
    /// <param name="first">The direction of the first leg, which is up or down.</param>
    /// <param name="second">The direction of the second leg, which is left or right.</param>
    /// <returns>The gesture.</returns>
    private static ApplicationGesture LongCornerGesture(GestureDirection first, GestureDirection second) => (first, second) switch
    {
        (GestureDirection.Up, GestureDirection.Left) => ApplicationGesture.UpLeftLong,
        (GestureDirection.Up, _) => ApplicationGesture.UpRightLong,
        (_, GestureDirection.Left) => ApplicationGesture.DownLeftLong,
        _ => ApplicationGesture.DownRightLong,
    };
}
