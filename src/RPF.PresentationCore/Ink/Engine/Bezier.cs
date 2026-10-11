// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/Bezier.cs.
using System.Windows;
using System.Windows.Ink.Serialization;
using System.Windows.Input;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Fits a chain of cubic Bezier curves through the points of a stroke, and flattens it into points.</summary>
internal sealed class Bezier
{
    /// <summary>The fraction of the length of the stroke that is accepted as the error when no error is given.</summary>
    private const double DefaultErrorFraction = 0.03F;

    /// <summary>The fraction of the error that is the distance between the points the tangents are measured over.</summary>
    private const double TangentDistanceFraction = 0.5F;

    /// <summary>The smallest number of points that a curve can be fitted to.</summary>
    private const int MinimumPointCount = 2;

    /// <summary>The number of points that are fitted by a parabola.</summary>
    private const int ParabolaPointCount = 3;

    /// <summary>The number of points that a segment spans at the start.</summary>
    private const int InitialSegmentLength = 3;

    /// <summary>The divisor that gives the distance between the points that are tested for lying on a cubic.</summary>
    private const int CubicProbeDivisor = 4;

    /// <summary>The share of a unit that two nodes may differ by before a parabola becomes a line.</summary>
    private const double ParabolaTolerance = .001;

    /// <summary>The smallest scale that a tangent may have for a least squares fit to be accepted.</summary>
    private const double MinimumTangentScale = 1.0e-6;

    /// <summary>The weight of the nearer end of a line when its control points are placed at thirds.</summary>
    private const double NearWeight = 2;

    /// <summary>The weight that turns a binomial term into the weight of a cubic Bezier point.</summary>
    private const double CubicWeight = 3;

    /// <summary>The third of a segment.</summary>
    private const double Third = 1.0D / 3.0D;

    /// <summary>The half of a distance.</summary>
    private const double Half = 0.5;

    /// <summary>The degree of the curves.</summary>
    private const int Degree = 3;

    /// <summary>The largest number of points that one curve is flattened to.</summary>
    private const int MaxFlattenPoints = 1000;

    /// <summary>The divisor that gives the middle of two indices.</summary>
    private const int MidpointDivisor = 2;

    /// <summary>The offset from the first point of a parabola to its last point.</summary>
    private const int ParabolaSpan = 2;

    /// <summary>The offset from the first control point of a curve to its third control point.</summary>
    private const int ThirdPointOffset = 2;

    /// <summary>The number of points that a flattened curve has at least.</summary>
    private const int MinimumFlattenPoints = 3;

    /// <summary>Stores the control points of the curves, which are the end points and two inner points of each curve.</summary>
    private readonly List<Point> _bezierControlPoints = [];

    /// <summary>Gets the number of control points.</summary>
    private int BezierPointCount => _bezierControlPoints.Count;

    /// <summary>Fits curves through the points of a stroke.</summary>
    /// <param name="stylusPoints">The points of the stroke.</param>
    /// <param name="fitError">The error that the curves may have, or zero for the default.</param>
    /// <returns>Whether the curves were fitted.</returns>
    internal bool ConstructBezierState(StylusPointCollection stylusPoints, double fitError)
    {
        if (stylusPoints is null || stylusPoints.Count == 0)
        {
            return false;
        }

        var data = new CuspData();
        data.Analyze(stylusPoints, fitError);
        return ConstructFromData(data, fitError);
    }

    /// <summary>Flattens the fitted curves into points.</summary>
    /// <param name="tolerance">The distance that the polyline may lie from the curves.</param>
    /// <returns>The points of the polyline, in the units of the stroke.</returns>
    internal List<Point> Flatten(double tolerance)
    {
        var points = new List<Point>();
        var vector = GetBezierPoint(0);
        points.Add(new(vector.X, vector.Y));
        var last = BezierPointCount - Degree - 1;
        if (last >= 0)
        {
            var effectiveTolerance = Math.Max(tolerance, DoubleUtil.DblEpsilon);
            for (var i = 0; i <= last; i += Degree)
            {
                FlattenSegment(i, effectiveTolerance, points);
            }
        }

        for (var x = 0; x < points.Count; x++)
        {
            points[x] = new(points[x].X * StrokeCollectionSerializer.HimetricToAvalonMultiplier, points[x].Y * StrokeCollectionSerializer.HimetricToAvalonMultiplier);
        }

        return points;
    }

    /// <summary>Determines whether five points lie on one cubic, within an error.</summary>
    /// <param name="data">The analysed points.</param>
    /// <param name="i">The indices of the five points.</param>
    /// <param name="fitError">The squared error.</param>
    /// <returns>Whether the points lie on a cubic.</returns>
    private static bool CoCubic(CuspData data, int[] i, double fitError)
    {
        var d04 = data.Node(i[4]) - data.Node(i[0]);
        var d01 = d04 / (data.Node(i[1]) - data.Node(i[0]));
        var d02 = d04 / (data.Node(i[2]) - data.Node(i[0]));
        var d03 = d04 / (data.Node(i[3]) - data.Node(i[0]));
        var d12 = d04 / (data.Node(i[2]) - data.Node(i[1]));
        var d13 = d04 / (data.Node(i[3]) - data.Node(i[1]));
        var d14 = d04 / (data.Node(i[4]) - data.Node(i[1]));
        var d23 = d04 / (data.Node(i[3]) - data.Node(i[2]));
        var d24 = d04 / (data.Node(i[4]) - data.Node(i[2]));
        var d34 = d04 / (data.Node(i[4]) - data.Node(i[3]));
        var p = (d01 * d02 * d03 * data.XY(i[0]))
            - (d01 * d12 * d13 * d14 * data.XY(i[1]))
            + (d02 * d12 * d23 * d24 * data.XY(i[2]))
            - (d03 * d13 * d23 * d34 * data.XY(i[3]))
            + (d14 * d24 * d34 * data.XY(i[4]));
        return p * p < fitError;
    }

    /// <summary>Extends the range of points that one curve fits by one point.</summary>
    /// <param name="error">The squared error.</param>
    /// <param name="data">The analysed points.</param>
    /// <param name="from">The first point of the range.</param>
    /// <param name="nextCusp">The next cusp.</param>
    /// <param name="to">The last point of the range, which is extended.</param>
    /// <param name="cusp">Whether the range ends at a cusp.</param>
    /// <param name="done">Whether the range ends at the last point.</param>
    /// <returns>Whether the range can be extended further.</returns>
    private static bool ExtendingRange(double error, CuspData data, int from, int nextCusp, ref int to, ref bool cusp, ref bool done)
    {
        to++;
        done = to >= data.Count - 1;
        if (done)
        {
            to = data.Count - 1;
            cusp = true;
            return false;
        }

        cusp = to >= nextCusp;
        if (cusp)
        {
            to = nextCusp;
            return false;
        }

        var d = (to - from) / CubicProbeDivisor;
        return CoCubic(data, [from, from + d, (to + from) / MidpointDivisor, to - d, to], error);
    }

    /// <summary>Gets the point of a cubic Bezier curve by repeated interpolation.</summary>
    /// <param name="segment">The curve.</param>
    /// <param name="t">The parameter from zero to one.</param>
    /// <returns>The point.</returns>
    private static Vector DeCasteljau(Vector[] segment, double t)
    {
        var s = 1.0 - t;
        var q0 = (s * segment[0]) + (t * segment[1]);
        var q1 = (s * segment[1]) + (t * segment[2]);
        var q2 = (s * segment[2]) + (t * segment[3]);
        q0 = (s * q0) + (t * q1);
        q1 = (s * q1) + (t * q2);
        return (s * q0) + (t * q1);
    }

    /// <summary>Adds a curve through the points of a range.</summary>
    /// <param name="data">The analysed points.</param>
    /// <param name="from">The first point.</param>
    /// <param name="tanStart">The tangent at the first point.</param>
    /// <param name="to">The last point.</param>
    /// <param name="tanEnd">The tangent at the last point.</param>
    /// <returns>Whether the curve was added.</returns>
    private bool AddBezierSegment(CuspData data, int from, ref Vector tanStart, int to, ref Vector tanEnd)
    {
        var length = to - from;
        if (length == 1)
        {
            AddLine(data, from, to);
            return true;
        }

        if (length == MinimumPointCount)
        {
            AddParabola(data, from);
            return true;
        }

        return AddLeastSquares(data, from, ref tanStart, to, ref tanEnd);
    }

    /// <summary>Fits curves to analysed points.</summary>
    /// <param name="data">The analysed points.</param>
    /// <param name="fitError">The error that the curves may have, or zero for the default.</param>
    /// <returns>Whether the curves were fitted.</returns>
    private bool ConstructFromData(CuspData data, double fitError)
    {
        if (data.Count < MinimumPointCount)
        {
            return false;
        }

        AddBezierPoint(data.XY(0));
        if (data.Count == ParabolaPointCount)
        {
            AddParabola(data, 0);
            return true;
        }

        if (data.Count == MinimumPointCount)
        {
            AddLine(data, 0, 1);
            return true;
        }

        if (fitError < DoubleUtil.DblEpsilon)
        {
            fitError = DefaultErrorFraction * (data.Distance() * StrokeCollectionSerializer.HimetricToAvalonMultiplier);
        }

        data.SetTanLinks(TangentDistanceFraction * fitError);
        return FitSegments(data, fitError * fitError);
    }

    /// <summary>Adds one curve after the other until the last point is reached.</summary>
    /// <param name="data">The analysed points.</param>
    /// <param name="squaredError">The squared error.</param>
    /// <returns>Whether the curves were added.</returns>
    private bool FitSegments(CuspData data, double squaredError)
    {
        var done = false;
        var to = 0;
        var nextCusp = 0;
        var prevCusp = 0;
        var isCusp = true;
        Vector tanEnd = default;
        Vector tanStart = default;
        for (var from = 0; !done; from = to)
        {
            if (isCusp)
            {
                prevCusp = nextCusp;
                nextCusp = data.GetNextCusp(from);
                if (!data.Tangent(ref tanStart, from, prevCusp, nextCusp, false, true))
                {
                    return false;
                }
            }
            else
            {
                tanStart = -tanEnd;
            }

            to = from + InitialSegmentLength;
            bool extend;
            do
            {
                extend = ExtendingRange(squaredError, data, from, nextCusp, ref to, ref isCusp, ref done);
            }
            while (extend);

            if (!data.Tangent(ref tanEnd, to, prevCusp, nextCusp, true, isCusp) || !AddBezierSegment(data, from, ref tanStart, to, ref tanEnd))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Adds the curve of a parabola through three points.</summary>
    /// <param name="data">The analysed points.</param>
    /// <param name="from">The first of the three points.</param>
    private void AddParabola(CuspData data, int from)
    {
        var t = (data.Node(from + 1) - data.Node(from)) / (data.Node(from + ParabolaSpan) - data.Node(from));
        var s = 1 - t;
        if (t < ParabolaTolerance || s < ParabolaTolerance)
        {
            AddLine(data, from, from + ParabolaSpan);
            return;
        }

        var tt = 1 / t;
        var ss = 1 / s;
        var p = tt * ss * data.XY(from + 1);
        AddBezierPoint(Third * (p + ((1 - (s * tt)) * data.XY(from)) - (t * ss * data.XY(from + 1))));
        AddBezierPoint(Third * (p - (s * tt * data.XY(from)) + ((1 - (t * ss)) * data.XY(from + ParabolaSpan))));
        AddSegmentPoint(data, from + ParabolaSpan);
    }

    /// <summary>Adds the curve of a straight line between two points, with its control points at the thirds.</summary>
    /// <param name="data">The analysed points.</param>
    /// <param name="from">The first point.</param>
    /// <param name="to">The last point.</param>
    private void AddLine(CuspData data, int from, int to)
    {
        AddBezierPoint(((NearWeight * data.XY(from)) + data.XY(to)) * Third);
        AddBezierPoint((data.XY(from) + (NearWeight * data.XY(to))) * Third);
        AddSegmentPoint(data, to);
    }

    /// <summary>Adds the curve that fits the points of a range best, for given tangents at its ends.</summary>
    /// <param name="data">The analysed points.</param>
    /// <param name="from">The first point.</param>
    /// <param name="v">The tangent at the first point.</param>
    /// <param name="to">The last point.</param>
    /// <param name="w">The tangent at the last point.</param>
    /// <returns>Always true.</returns>
    private bool AddLeastSquares(CuspData data, int from, ref Vector v, int to, ref Vector w)
    {
        var a11 = 0.0;
        var a12 = 0.0;
        var a22 = 0.0;
        var b1 = 0.0;
        var b2 = 0.0;
        var b11 = 0.0;
        var b12 = 0.0;
        var b21 = 0.0;
        var b22 = 0.0;
        for (var j = from + 1; j < to; j++)
        {
            var tj = (data.Node(j) - data.Node(from)) / (data.Node(to) - data.Node(from));
            var tj2 = tj * tj;
            var rj = 1 - tj;
            var rj2 = rj * rj;
            var f0j = rj2 * rj;
            var f1j = CubicWeight * rj2 * tj;
            var f2j = CubicWeight * rj * tj2;
            var f3j = tj2 * tj;
            a11 += f1j * f1j;
            a22 += f2j * f2j;
            a12 += f1j * f2j;
            b11 -= (f0j + f1j) * f1j;
            b12 -= (f2j + f3j) * f1j;
            b1 += f1j * (data.XY(j) * v);
            b21 -= (f0j + f1j) * f2j;
            b22 -= (f2j + f3j) * f2j;
            b2 += f2j * (data.XY(j) * w);
        }

        a12 *= v * w;
        b1 += (v * data.XY(from) * b11) + (v * data.XY(to) * b12);
        b2 += (w * data.XY(from) * b21) + (w * data.XY(to) * b22);
        var s = (b1 * a22) - (b2 * a12);
        var u = (b2 * a11) - (b1 * a12);
        var det = (a11 * a22) - (a12 * a12);
        var accept = Math.Abs(det) > Math.Abs(s) * DoubleUtil.DblEpsilon && Math.Abs(det) > Math.Abs(u) * DoubleUtil.DblEpsilon;
        if (accept)
        {
            s /= det;
            u /= det;
            accept = s > MinimumTangentScale && u > MinimumTangentScale;
        }

        if (!accept)
        {
            s = (data.Node(to) - data.Node(from)) / CubicWeight;
            u = s;
        }

        AddBezierPoint(data.XY(from) + (s * v));
        AddBezierPoint(data.XY(to) + (u * w));
        AddSegmentPoint(data, to);
        return true;
    }

    /// <summary>Adds a control point.</summary>
    /// <param name="point">The point.</param>
    private void AddBezierPoint(Vector point) => _bezierControlPoints.Add((Point)point);

    /// <summary>Adds the end point of a curve.</summary>
    /// <param name="data">The analysed points.</param>
    /// <param name="index">The index of the point.</param>
    private void AddSegmentPoint(CuspData data, int index) => _bezierControlPoints.Add((Point)data.XY(index));

    /// <summary>Gets the larger distance of an inner control point of a curve from the midpoint of its neighbours.</summary>
    /// <param name="firstIndex">The index of the first control point of the curve.</param>
    /// <returns>The distance.</returns>
    private double GetMaximumCurvature(int firstIndex)
    {
        var curvature = 0.0;
        for (var i = firstIndex + 1; i <= firstIndex + ThirdPointOffset; i++)
        {
            var offset = ((GetBezierPoint(i - 1) + GetBezierPoint(i + 1)) * Half) - GetBezierPoint(i);
            curvature = Math.Max(curvature, offset.Length);
        }

        return curvature;
    }

    /// <summary>Adds the points that flatten one curve.</summary>
    /// <param name="firstIndex">The index of the first control point of the curve.</param>
    /// <param name="tolerance">The distance that the polyline may lie from the curve.</param>
    /// <param name="points">The list that the points are added to.</param>
    private void FlattenSegment(int firstIndex, double tolerance, List<Point> points)
    {
        var curvature = GetMaximumCurvature(firstIndex);
        if (curvature <= Half * tolerance)
        {
            var end = GetBezierPoint(firstIndex + Degree);
            points.Add(new(end.X, end.Y));
            return;
        }

        var pointCount = Math.Min((int)Math.Sqrt(curvature / tolerance) + MinimumFlattenPoints, MaxFlattenPoints);
        var step = 1.0 / pointCount;
        var q = new Vector[Degree + 1];
        q[0] = GetBezierPoint(firstIndex);
        var segment = new[] { q[0], GetBezierPoint(firstIndex + 1), GetBezierPoint(firstIndex + ThirdPointOffset), GetBezierPoint(firstIndex + Degree) };
        for (var i = 1; i <= Degree; i++)
        {
            q[i] = DeCasteljau(segment, i * step);
            points.Add(new(q[i].X, q[i].Y));
        }

        for (var i = 1; i <= Degree; i++)
        {
            for (var k = 0; k <= Degree - i; k++)
            {
                q[k] = q[k + 1] - q[k];
            }
        }

        for (var i = Degree + 1; i <= pointCount; i++)
        {
            for (var k = 1; k <= Degree; k++)
            {
                q[k] += q[k - 1];
            }

            points.Add(new(q[Degree].X, q[Degree].Y));
        }
    }

    /// <summary>Gets a control point as a vector.</summary>
    /// <param name="index">The index of the control point.</param>
    /// <returns>The control point.</returns>
    private Vector GetBezierPoint(int index) => (Vector)_bezierControlPoints[index];
}

#nullable restore annotations
