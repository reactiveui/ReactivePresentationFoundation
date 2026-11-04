// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Converts real on/off-curve points into closed exact line/quadratic commands.</summary>
internal sealed partial class OpenTypeGlyphOutline
{
    /// <summary>Converts each assembled contour without flattening quadratic curves to line approximations.</summary>
    /// <param name="shape">The assembled root points and contour endpoints.</param>
    /// <param name="budget">The remaining output command budget.</param>
    /// <returns>The complete closed contours.</returns>
    private static Contour[] ConvertContours(Shape shape, ExpansionBudget budget)
    {
        var contours = new Contour[shape.Ends.Length];
        var start = 0;
        for (var i = 0; i < contours.Length; i++)
        {
            contours[i] = ConvertContour(shape.Points, start, shape.Ends[i], budget);
            start = shape.Ends[i] + 1;
        }

        return contours;
    }

    /// <summary>Handles all contour start/end on-curve combinations and implied midpoint closure.</summary>
    /// <param name="points">The assembled real points.</param>
    /// <param name="first">The first point index of this contour.</param>
    /// <param name="last">The last point index of this contour.</param>
    /// <param name="budget">The remaining segment budget.</param>
    /// <returns>The exact closed contour.</returns>
    private static Contour ConvertContour(RealPoint[] points, int first, int last, ExpansionBudget budget)
    {
        Require(first <= last && last < points.Length);
        var firstPoint = points[first];
        var lastPoint = points[last];
        var start = firstPoint.Position;
        var index = first + 1;
        var end = last + 1;
        if (!firstPoint.OnCurve)
        {
            start = lastPoint.OnCurve ? lastPoint.Position : Midpoint(lastPoint.Position, firstPoint.Position);
            index = first;
            end = lastPoint.OnCurve ? last : last + 1;
        }

        var segments = new List<OutlineSegment>();
        OutlinePoint? control = null;
        for (; index < end; index++)
        {
            var point = points[index];
            if (point.OnCurve)
            {
                AddSegment(segments, control, point.Position, budget);
                control = null;
            }
            else
            {
                if (control.HasValue)
                {
                    AddSegment(segments, control, Midpoint(control.Value, point.Position), budget);
                }

                control = point.Position;
            }
        }

        if (control.HasValue)
        {
            AddSegment(segments, control, start, budget);
        }

        return new(start, segments.ToArray(), last - first + 1);
    }

    /// <summary>Charges an emitted line or quadratic segment before adding it to output storage.</summary>
    /// <param name="segments">The currently emitted commands.</param>
    /// <param name="control">The optional quadratic control.</param>
    /// <param name="end">The checked endpoint.</param>
    /// <param name="budget">The remaining command budget.</param>
    private static void AddSegment(List<OutlineSegment> segments, OutlinePoint? control, OutlinePoint end, ExpansionBudget budget)
    {
        budget.ChargeSegment();
        segments.Add(control.HasValue ? new(SegmentKind.Quadratic, control.Value, end) : new(SegmentKind.Line, default, end));
    }

    /// <summary>Computes an implied on-curve midpoint without overflowing a finite coordinate sum.</summary>
    /// <param name="first">The first control point.</param>
    /// <param name="second">The second control point.</param>
    /// <returns>The finite midpoint.</returns>
    private static OutlinePoint Midpoint(OutlinePoint first, OutlinePoint second) => FinitePoint(Average(first.X, second.X), Average(first.Y, second.Y));

    /// <summary>Averages finite coordinates while retaining tiny equal subnormal values.</summary>
    /// <param name="first">The first coordinate.</param>
    /// <param name="second">The second coordinate.</param>
    /// <returns>The finite average.</returns>
    private static double Average(double first, double second)
    {
        var sum = first + second;
        return double.IsFinite(sum) ? sum / MidpointDivisor : (first / MidpointDivisor) + (second / MidpointDivisor);
    }
}
