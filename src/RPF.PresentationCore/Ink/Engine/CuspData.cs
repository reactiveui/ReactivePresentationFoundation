// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/CuspData.cs.
using System.Windows;
using System.Windows.Ink.Serialization;
using System.Windows.Input;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Analyses the points of a stroke for curve fitting: the distance along the stroke, the cusps where it turns sharply, and the points that tangents are measured between.</summary>
internal sealed class CuspData
{
    /// <summary>The smallest distance between the points that tangents are measured between.</summary>
    private const double MinimumTangentError = 1.0;

    /// <summary>The curvature above which a point is a candidate for a cusp.</summary>
    private const double CuspCurvature = 0.80;

    /// <summary>The curvature below which the stroke is flat enough to skip to the next probe.</summary>
    private const double FlatCurvature = 0.035;

    /// <summary>The share of the squared length of the stroke over its extent that gives the default span.</summary>
    private const double DefaultSpanFactor = 0.75F;

    /// <summary>The weight of the second point in the tangent at a cusp.</summary>
    private const double CuspSecondWeight = 0.5;

    /// <summary>The weight of the point itself in the tangent at a cusp.</summary>
    private const double CuspSelfWeight = 1.5;

    /// <summary>The weight of the third point in the tangent at a smooth point.</summary>
    private const double SmoothThirdWeight = 0.5;

    /// <summary>The weight of the point after the point itself in the tangent at a smooth point.</summary>
    private const double SmoothNextWeight = 2.5;

    /// <summary>The smallest number of points that has a stroke length.</summary>
    private const int MinimumPointCount = 2;

    /// <summary>The divisor that gives the middle of two indices.</summary>
    private const int MidpointDivisor = 2;

    /// <summary>Stores the indices of the cusps.</summary>
    private readonly List<int> _cusps = [];

    /// <summary>Stores the distinct points of the stroke, in the units of the serialized format.</summary>
    private List<CDataPoint> _points;

    /// <summary>Stores the length of the stroke up to each point.</summary>
    private List<double> _nodes;

    /// <summary>Stores the extent of the stroke.</summary>
    private double _dist;

    /// <summary>Stores the distance between the points that curvature is measured over.</summary>
    private double _span = 3;

    /// <summary>Gets the number of distinct points.</summary>
    internal int Count => _points.Count;

    /// <summary>Takes the distinct points of a stroke and finds its cusps.</summary>
    /// <param name="stylusPoints">The points of the stroke.</param>
    /// <param name="span">The distance that curvature is measured over, or zero for a default.</param>
    internal void Analyze(StylusPointCollection stylusPoints, double span)
    {
        if (stylusPoints is null || stylusPoints.Count == 0)
        {
            return;
        }

        _points = [with(stylusPoints.Count)];
        _nodes = [0];
        _points.Add(new CDataPoint { Index = 0, Point = ToHimetric(stylusPoints[0]) });
        var index = 0;
        for (var i = 1; i < stylusPoints.Count; i++)
        {
            if (DoubleUtil.AreClose(stylusPoints[i].X, stylusPoints[i - 1].X) && DoubleUtil.AreClose(stylusPoints[i].Y, stylusPoints[i - 1].Y))
            {
                continue;
            }

            index++;
            _points.Insert(index, new CDataPoint { Index = index, Point = ToHimetric(stylusPoints[i]) });
            _nodes.Insert(index, _nodes[index - 1] + (XY(index) - XY(index - 1)).Length);
        }

        SetLinks(span);
    }

    /// <summary>Links each point to the points before and after it that are at least a distance away, for the computation of tangents.</summary>
    /// <param name="minimumError">The shortest distance between the linked points.</param>
    internal void SetTanLinks(double minimumError)
    {
        var count = Count;
        var error = Math.Max(minimumError, MinimumTangentError);
        for (var i = 0; i < count; ++i)
        {
            LinkNext(i, error);
            if (_points[i].TanPrev < 0)
            {
                LinkPrevious(i, error);
            }

            if (_points[i].TanNext < 0)
            {
                _points[i] = _points[i] with { TanNext = count - 1 };
            }

            if (_points[i].TanPrev < 0)
            {
                _points[i] = _points[i] with { TanPrev = 0 };
            }
        }
    }

    /// <summary>Gets the index of the cusp after a point.</summary>
    /// <param name="currentIndex">The index of the point.</param>
    /// <returns>The index of the next cusp, which is the last point after the last cusp.</returns>
    internal int GetNextCusp(int currentIndex)
    {
        var last = Count - 1;
        if (currentIndex < 0)
        {
            return 0;
        }

        if (currentIndex >= last)
        {
            return last;
        }

        var s = 0;
        var e = _cusps.Count;
        var m = (s + e) / MidpointDivisor;
        while (s < m)
        {
            if (_cusps[m] <= currentIndex)
            {
                s = m;
            }
            else
            {
                e = m;
            }

            m = (s + e) / MidpointDivisor;
        }

        return _cusps[m + 1];
    }

    /// <summary>Gets the position of a point as a vector.</summary>
    /// <param name="i">The index of the point.</param>
    /// <returns>The position in the units of the serialized format.</returns>
    internal Vector XY(int i) => new(_points[i].Point.X, _points[i].Point.Y);

    /// <summary>Gets the length of the stroke up to a point.</summary>
    /// <param name="i">The index of the point.</param>
    /// <returns>The length.</returns>
    internal double Node(int i) => _nodes[i];

    /// <summary>Gets the extent of the stroke, which is the width plus the height of its bounds.</summary>
    /// <returns>The extent.</returns>
    internal double Distance() => _dist;

    /// <summary>Gets the unit tangent at a point.</summary>
    /// <param name="tangent">The tangent.</param>
    /// <param name="index">The index of the point.</param>
    /// <param name="prevCusp">The index of the cusp before the point.</param>
    /// <param name="nextCusp">The index of the cusp after the point.</param>
    /// <param name="reverse">Whether the tangent points backwards.</param>
    /// <param name="isCusp">Whether the point is a cusp.</param>
    /// <returns>Whether the tangent has a direction.</returns>
    internal bool Tangent(ref Vector tangent, int index, int prevCusp, int nextCusp, bool reverse, bool isCusp)
    {
        tangent = isCusp ? GetCuspTangent(index, prevCusp, nextCusp, reverse) : GetSmoothTangent(index, prevCusp, nextCusp);
        if (DoubleUtil.IsZero(tangent.LengthSquared))
        {
            return false;
        }

        tangent.Normalize();
        return true;
    }

    /// <summary>Converts a stylus point into the units of the serialized format.</summary>
    /// <param name="stylusPoint">The stylus point.</param>
    /// <returns>The position.</returns>
    private static Point ToHimetric(StylusPoint stylusPoint) =>
        new(stylusPoint.X * StrokeCollectionSerializer.AvalonToHimetricMultiplier, stylusPoint.Y * StrokeCollectionSerializer.AvalonToHimetricMultiplier);

    /// <summary>Gets how sharply the stroke turns at a point: zero when it continues straight on, one when it turns at a right angle, and two when it turns back.</summary>
    /// <param name="a">The vector from the previous point to the point.</param>
    /// <param name="b">The vector from the point to the next point.</param>
    /// <returns>The curvature.</returns>
    private static double GetCurvature(Vector a, Vector b)
    {
        var r = a.Length * b.Length;
        return DoubleUtil.IsZero(r) ? 0 : 1 - (a * b / r);
    }

    /// <summary>Links a point to the first later point that is at least a distance away.</summary>
    /// <param name="i">The index of the point.</param>
    /// <param name="error">The distance.</param>
    private void LinkNext(int i, double error)
    {
        for (var j = i + 1; j < Count; j++)
        {
            if (_nodes[j] - _nodes[i] >= error)
            {
                _points[i] = _points[i] with { TanNext = j };
                _points[j] = _points[j] with { TanPrev = i };
                return;
            }
        }
    }

    /// <summary>Links a point to the first earlier point that is at least a distance away.</summary>
    /// <param name="i">The index of the point.</param>
    /// <param name="error">The distance.</param>
    private void LinkPrevious(int i, double error)
    {
        for (var j = i - 1; j >= 0; --j)
        {
            if (_nodes[i] - _nodes[j] >= error)
            {
                _points[i] = _points[i] with { TanPrev = j };
                return;
            }
        }
    }

    /// <summary>Gets the tangent, not normalized, at a cusp, which looks along the stroke to one side only.</summary>
    /// <param name="index">The index of the cusp.</param>
    /// <param name="prevCusp">The index of the cusp before it.</param>
    /// <param name="nextCusp">The index of the cusp after it.</param>
    /// <param name="reverse">Whether the tangent points backwards.</param>
    /// <returns>The tangent.</returns>
    private Vector GetCuspTangent(int index, int prevCusp, int nextCusp, bool reverse)
    {
        int i1;
        int i2;
        if (reverse)
        {
            i1 = _points[index].TanPrev;
            if (i1 < prevCusp || i1 < 0)
            {
                i2 = prevCusp;
                i1 = (i2 + index) / MidpointDivisor;
            }
            else
            {
                i2 = Math.Max(_points[i1].TanPrev, prevCusp);
            }
        }
        else
        {
            i1 = _points[index].TanNext;
            if (i1 > nextCusp || i1 < 0)
            {
                i2 = nextCusp;
                i1 = (i2 + index) / MidpointDivisor;
            }
            else
            {
                i2 = Math.Min(_points[i1].TanNext, nextCusp);
            }
        }

        return XY(i1) + (CuspSecondWeight * XY(i2)) - (CuspSelfWeight * XY(index));
    }

    /// <summary>Gets the tangent, not normalized, at a point that is not a cusp, which looks along the stroke to both sides.</summary>
    /// <param name="index">The index of the point.</param>
    /// <param name="prevCusp">The index of the cusp before it.</param>
    /// <param name="nextCusp">The index of the cusp after it.</param>
    /// <returns>The tangent.</returns>
    private Vector GetSmoothTangent(int index, int prevCusp, int nextCusp)
    {
        var i2 = _points[index].TanPrev;
        int i3;
        if (i2 < prevCusp)
        {
            i3 = prevCusp;
            i2 = (i3 + index) / MidpointDivisor;
        }
        else
        {
            i3 = Math.Max(_points[i2].TanPrev, prevCusp);
        }

        var next = Math.Min(_points[index].TanNext, nextCusp);
        return XY(index) + XY(i2) + (SmoothThirdWeight * XY(i3)) - (SmoothNextWeight * XY(next));
    }

    /// <summary>Gets the curvature of the stroke at a point.</summary>
    /// <param name="prevIndex">The index of the previous point.</param>
    /// <param name="currentIndex">The index of the point.</param>
    /// <param name="nextIndex">The index of the next point.</param>
    /// <returns>The curvature.</returns>
    private double GetCurvature(int prevIndex, int currentIndex, int nextIndex) => GetCurvature(XY(currentIndex) - XY(prevIndex), XY(nextIndex) - XY(currentIndex));

    /// <summary>Finds the cusps of the stroke: the first point, the points of sharpest turns, and the last point.</summary>
    private void FindAllCusps()
    {
        _cusps.Clear();
        if (Count < 1)
        {
            return;
        }

        _cusps.Add(0);
        var prevIndex = 0;
        var nextIndex = 0;
        var prevCuspIndex = 0;
        if (!FindNextAndPrev(0, prevCuspIndex, ref prevIndex, ref nextIndex))
        {
            if (Count > 1)
            {
                _cusps.Add(nextIndex);
            }

            return;
        }

        var pointIndex = nextIndex;
        while (FindNextAndPrev(pointIndex, prevCuspIndex, ref prevIndex, ref nextIndex))
        {
            var curvature = GetCurvature(prevIndex, pointIndex, nextIndex);
            if (curvature > CuspCurvature)
            {
                if (!AddSharpestCusp(ref pointIndex, ref prevCuspIndex, prevIndex, nextIndex, curvature))
                {
                    break;
                }
            }
            else if (curvature < FlatCurvature)
            {
                pointIndex = nextIndex;
            }
            else
            {
                ++pointIndex;
            }
        }

        _cusps.Add(Count - 1);
    }

    /// <summary>Adds the point of sharpest turn within the stretch that follows a candidate cusp.</summary>
    /// <param name="pointIndex">The index of the candidate, which moves past the stretch.</param>
    /// <param name="prevCuspIndex">The index of the cusp before, which becomes the new cusp.</param>
    /// <param name="prevIndex">The index of the point before the candidate, at a span.</param>
    /// <param name="nextIndex">The index of the point after the candidate, at a span.</param>
    /// <param name="curvature">The curvature at the candidate.</param>
    /// <returns>Whether the stretch was within the stroke.</returns>
    private bool AddSharpestCusp(ref int pointIndex, ref int prevCuspIndex, int prevIndex, int nextIndex, double curvature)
    {
        var maxCurvature = curvature;
        var maxIndex = pointIndex;
        var m = 0;
        var k = 0;
        if (!FindNextAndPrev(nextIndex, prevCuspIndex, ref k, ref m))
        {
            return false;
        }

        for (var i = prevIndex + 1; i <= m && FindNextAndPrev(i, prevCuspIndex, ref prevIndex, ref nextIndex); ++i)
        {
            var current = GetCurvature(prevIndex, i, nextIndex);
            if (current > maxCurvature)
            {
                maxCurvature = current;
                maxIndex = i;
            }
        }

        _cusps.Add(maxIndex);
        pointIndex = m + 1;
        prevCuspIndex = maxIndex;
        return true;
    }

    /// <summary>Finds the points at a span before and after a point.</summary>
    /// <param name="pointIndex">The index of the point.</param>
    /// <param name="prevCuspIndex">The index of the cusp before, which the previous point does not go beyond.</param>
    /// <param name="prevIndex">The index of the point at a span before.</param>
    /// <param name="nextIndex">The index of the point at a span after.</param>
    /// <returns>Whether the point has a point after it at a span.</returns>
    private bool FindNextAndPrev(int pointIndex, int prevCuspIndex, ref int prevIndex, ref int nextIndex)
    {
        var hasMore = true;
        if (pointIndex >= Count)
        {
            hasMore = false;
            pointIndex = Count - 1;
        }

        for (nextIndex = pointIndex + 1; nextIndex < Count; ++nextIndex)
        {
            if (_nodes[nextIndex] - _nodes[pointIndex] >= _span)
            {
                break;
            }
        }

        if (nextIndex >= Count)
        {
            hasMore = false;
            nextIndex = Count - 1;
        }

        for (prevIndex = pointIndex - 1; prevCuspIndex <= prevIndex; --prevIndex)
        {
            if (_nodes[pointIndex] - _nodes[prevIndex] >= _span)
            {
                break;
            }
        }

        prevIndex = Math.Max(prevIndex, 0);
        return hasMore;
    }

    /// <summary>Calculates the extent of the stroke and the span, and finds the cusps.</summary>
    /// <param name="span">The distance that curvature is measured over, or zero for a default.</param>
    private void SetLinks(double span)
    {
        var count = Count;
        if (count < MinimumPointCount)
        {
            return;
        }

        var bounds = Rect.Empty;
        for (var i = 0; i < count; ++i)
        {
            bounds.Union(new Point(XY(i).X, XY(i).Y));
        }

        _dist = Math.Abs(bounds.Width) + Math.Abs(bounds.Height);
        if (!DoubleUtil.IsZero(span))
        {
            _span = span;
        }
        else if (_dist > 0)
        {
            _span = DefaultSpanFactor * (_nodes[count - 1] * _nodes[count - 1]) / (count * _dist);
        }

        if (_span < 1.0)
        {
            _span = 1.0F;
        }

        FindAllCusps();
    }

    /// <summary>Holds a distinct point of the stroke and the points that its tangent is measured between.</summary>
    /// <param name="Point">The position of the point.</param>
    /// <param name="Index">The index of the point among the distinct points.</param>
    /// <param name="TanPrev">The index of the point before it that its tangent is measured to.</param>
    /// <param name="TanNext">The index of the point after it that its tangent is measured to.</param>
    private readonly record struct CDataPoint(Point Point, int Index, int TanPrev, int TanNext);
}

#nullable restore annotations
