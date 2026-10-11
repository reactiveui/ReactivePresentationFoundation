// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>Recognizes the gestures that are defined by counts and by the placement of strokes and not by one shape: the tap, the double tap, the exclamation mark and the scratch out.</summary>
internal static class GestureCompoundRules
{
    /// <summary>The diagonal in device independent units up to which a stroke is a tap.</summary>
    internal const double TapSize = 6;

    /// <summary>The diagonal in device independent units below which a stroke is too small for any shape.</summary>
    internal const double MinimumShapeSize = 12;

    /// <summary>The number of positions the path of a scratch out is resampled to.</summary>
    private const int ScratchSamples = 128;

    /// <summary>The share of a tap that its error is when the stroke has the size of a tap.</summary>
    private const double TapErrorShare = 0.4;

    /// <summary>The distance in device independent units between two taps at which a double tap is perfect.</summary>
    private const double DoubleTapIdealDistance = 12;

    /// <summary>The distance in device independent units between two taps beyond which they are not a double tap.</summary>
    private const double DoubleTapHardDistance = 30;

    /// <summary>The share of the extent of a scratch out that a back and forth motion must cover to count.</summary>
    private const double ScratchSwing = 0.3;

    /// <summary>The number of reversals that a perfect scratch out has.</summary>
    private const int ScratchIdealReversals = 5;

    /// <summary>The number of reversals that a scratch out has at least, which are four legs.</summary>
    private const int ScratchMinimumReversals = 3;

    /// <summary>The error of a scratch out with the lowest number of reversals.</summary>
    private const double ScratchMinimumError = 0.6;

    /// <summary>The error of a scratch out with one reversal more than the lowest number.</summary>
    private const double ScratchMiddleError = 0.35;

    /// <summary>The error of a scratch out with the ideal number of reversals.</summary>
    private const double ScratchIdealError = 0.1;

    /// <summary>The largest share of its extent that the width of a scratch out can have across the direction of its motion, for a perfect scratch out.</summary>
    private const double ScratchWidthIdeal = 0.5;

    /// <summary>The largest share of its extent that the width of a scratch out can have across the direction of its motion.</summary>
    private const double ScratchWidthHard = 0.85;

    /// <summary>The largest diagonal in device independent units of the dot of an exclamation mark.</summary>
    private const double DotSize = 10;

    /// <summary>The largest share of the length of the line that the dot of an exclamation mark can have as its diagonal.</summary>
    private const double DotShare = 0.4;

    /// <summary>The largest angle in degrees from the vertical that the line of an exclamation mark can have, for a perfect line.</summary>
    private const double LineAxisIdeal = 12;

    /// <summary>The largest angle in degrees from the vertical that the line of an exclamation mark can have.</summary>
    private const double LineAxisHard = 32;

    /// <summary>The share of the path of the line of an exclamation mark that its chord has at least.</summary>
    private const double LineStraightLow = 0.8;

    /// <summary>The share of the path of the line of an exclamation mark that its chord has when it is perfectly straight.</summary>
    private const double LineStraightIdeal = 0.95;

    /// <summary>The lowest gap of the dot below the line, as a share of the line, at which the dot is perfect.</summary>
    private const double GapIdealLow = 0.05;

    /// <summary>The highest gap of the dot below the line, as a share of the line, at which the dot is perfect.</summary>
    private const double GapIdealHigh = 0.5;

    /// <summary>The lowest gap of the dot below the line, as a share of the line, that is accepted.</summary>
    private const double GapHardLow = -0.1;

    /// <summary>The highest gap of the dot below the line, as a share of the line, that is accepted.</summary>
    private const double GapHardHigh = 0.9;

    /// <summary>The largest sideways offset of the dot from the end of the line, as a share of the line, for a perfect exclamation mark.</summary>
    private const double OffsetIdeal = 0.2;

    /// <summary>The largest sideways offset of the dot from the end of the line, as a share of the line.</summary>
    private const double OffsetHard = 0.5;

    /// <summary>Recognizes a tap: a stroke that stays within a small area.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <param name="candidates">Receives the gesture when the stroke is a tap.</param>
    internal static void EvaluateTap(GestureStroke stroke, List<GestureCandidate> candidates)
    {
        if (stroke.Diagonal <= TapSize)
        {
            GestureCandidate.Add(candidates, ApplicationGesture.Tap, stroke.Diagonal / TapSize * TapErrorShare);
        }
    }

    /// <summary>Recognizes a double tap: two taps close to each other. The strokes carry no time, so the time between the taps cannot be checked.</summary>
    /// <param name="first">The first stroke.</param>
    /// <param name="second">The second stroke.</param>
    /// <param name="candidates">Receives the gesture.</param>
    internal static void EvaluateDoubleTap(GestureStroke first, GestureStroke second, List<GestureCandidate> candidates)
    {
        if (first.Diagonal > TapSize || second.Diagonal > TapSize)
        {
            return;
        }

        var distance = GestureGeometry.Distance(first.Center, second.Center);
        GestureCandidate.Add(candidates, ApplicationGesture.DoubleTap, GestureGeometry.RangeError(distance, 0, DoubleTapIdealDistance, 0, DoubleTapHardDistance));
    }

    /// <summary>Recognizes an exclamation mark: a vertical line followed by a dot below its lower end.</summary>
    /// <param name="line">The stroke that is drawn first.</param>
    /// <param name="dot">The stroke that is drawn second.</param>
    /// <param name="candidates">Receives the gesture.</param>
    internal static void EvaluateExclamation(GestureStroke line, GestureStroke dot, List<GestureCandidate> candidates)
    {
        if (line.Diagonal < MinimumShapeSize || dot.Diagonal > Math.Min(DotSize, line.Diagonal * DotShare))
        {
            return;
        }

        var chord = GestureGeometry.Distance(line.Start, line.End);
        var bottom = line.Start.Y > line.End.Y ? line.Start : line.End;
        var dx = line.End.X - line.Start.X;
        var dy = line.End.Y - line.Start.Y;
        var gap = (dot.Center.Y - bottom.Y) / chord;
        var offset = Math.Abs(dot.Center.X - bottom.X) / chord;
        var error = Math.Max(
            Math.Max(
                GestureGeometry.RangeError(GestureGeometry.AxisDeviation(dx, dy), 0, LineAxisIdeal, 0, LineAxisHard),
                GestureGeometry.RangeError(chord / line.Length, LineStraightIdeal, 1, LineStraightLow, 1)),
            Math.Max(
                GestureGeometry.RangeError(gap, GapIdealLow, GapIdealHigh, GapHardLow, GapHardHigh),
                GestureGeometry.RangeError(offset, 0, OffsetIdeal, 0, OffsetHard)));
        if (GestureGeometry.IsVertical(GestureGeometry.DirectionOf(dx, dy)))
        {
            GestureCandidate.Add(candidates, ApplicationGesture.Exclamation, error);
        }
    }

    /// <summary>Recognizes a scratch out: a stroke with at least three reversals of its motion along its longer side.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <param name="candidates">Receives the gesture.</param>
    internal static void EvaluateScratchOut(GestureStroke stroke, List<GestureCandidate> candidates)
    {
        var horizontal = stroke.Width >= stroke.Height;
        var extent = horizontal ? stroke.Width : stroke.Height;
        var across = horizontal ? stroke.Height : stroke.Width;
        var reversals = CountReversals(stroke.Resample(ScratchSamples), horizontal, extent * ScratchSwing);
        if (reversals < ScratchMinimumReversals)
        {
            return;
        }

        GestureCandidate.Add(
            candidates,
            ApplicationGesture.ScratchOut,
            Math.Max(ReversalError(reversals), GestureGeometry.RangeError(across / extent, 0, ScratchWidthIdeal, 0, ScratchWidthHard)));
    }

    /// <summary>Scores the number of reversals of a scratch out.</summary>
    /// <param name="reversals">The number of reversals, which is at least the lowest number of a scratch out.</param>
    /// <returns>The error.</returns>
    private static double ReversalError(int reversals)
    {
        if (reversals >= ScratchIdealReversals)
        {
            return ScratchIdealError;
        }

        return reversals == ScratchMinimumReversals ? ScratchMinimumError : ScratchMiddleError;
    }

    /// <summary>Counts how often a path reverses its motion along an axis by at least a swing.</summary>
    /// <param name="points">The positions of the path.</param>
    /// <param name="horizontal">Whether the motion is measured along the horizontal axis.</param>
    /// <param name="swing">The distance that a motion must cover before a reversal counts.</param>
    /// <returns>The number of reversals.</returns>
    private static int CountReversals(GesturePoint[] points, bool horizontal, double swing)
    {
        var reversals = 0;
        var direction = 0;
        var extreme = horizontal ? points[0].X : points[0].Y;
        for (var index = 1; index < points.Length; index++)
        {
            var value = horizontal ? points[index].X : points[index].Y;
            if (direction == 0)
            {
                if (Math.Abs(value - extreme) >= swing)
                {
                    direction = value > extreme ? 1 : -1;
                    extreme = value;
                }
            }
            else if ((value - extreme) * direction > 0)
            {
                extreme = value;
            }
            else if (Math.Abs(value - extreme) >= swing)
            {
                reversals++;
                direction = -direction;
                extreme = value;
            }
        }

        return reversals;
    }
}
