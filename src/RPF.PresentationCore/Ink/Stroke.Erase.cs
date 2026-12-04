// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Ink/Stroke.cs and Stroke2.cs.
using System.Windows.Input;
using MS.Internal.Ink;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Represents a single stroke of ink, with the part that erases and clips it at fractional indices.</summary>
public partial class Stroke
{
    /// <summary>The message of the exception that reports an empty array.</summary>
    private const string EmptyArrayMessage = "Empty arrays are not a valid argument value.";

    /// <summary>The offset from the end of the stylus points to the point before the last point.</summary>
    private const int SecondLastOffset = 2;

    /// <summary>Stores whether a clone copies the stylus points, which the copy of a part of a stroke does not need.</summary>
    private bool _cloneStylusPoints = true;

    /// <summary>Gets the parts of the stroke that lie inside a lasso.</summary>
    /// <param name="lassoPoints">The vertices of the lasso, in order.</param>
    /// <returns>The clipped strokes, which are copies.</returns>
    public StrokeCollection GetClipResult(IEnumerable<Point> lassoPoints)
    {
        var lasso = CreateLasso(lassoPoints);
        return Clip(HitTest(lasso));
    }

    /// <summary>Gets the parts of the stroke that lie inside bounds.</summary>
    /// <param name="bounds">The bounds to clip to.</param>
    /// <returns>The clipped strokes, which are copies.</returns>
    public StrokeCollection GetClipResult(Rect bounds) => GetClipResult(GetCorners(bounds));

    /// <summary>Gets the parts of the stroke that remain after erasing the parts inside a lasso.</summary>
    /// <param name="lassoPoints">The vertices of the lasso, in order.</param>
    /// <returns>The remaining strokes, which are copies.</returns>
    public StrokeCollection GetEraseResult(IEnumerable<Point> lassoPoints)
    {
        var lasso = CreateLasso(lassoPoints);
        return Erase(HitTest(lasso));
    }

    /// <summary>Gets the parts of the stroke that remain after an eraser passes along a path.</summary>
    /// <param name="eraserPath">The path the eraser follows.</param>
    /// <param name="eraserShape">The shape of the eraser.</param>
    /// <returns>The remaining strokes, which are copies.</returns>
    public StrokeCollection GetEraseResult(IEnumerable<Point> eraserPath, StylusShape eraserShape)
    {
        ArgumentNullException.ThrowIfNull(eraserShape);
        ArgumentNullException.ThrowIfNull(eraserPath);
        return Erase(EraseTest(eraserPath, eraserShape));
    }

    /// <summary>Gets the parts of the stroke that remain after erasing the parts inside bounds.</summary>
    /// <param name="bounds">The bounds to erase.</param>
    /// <returns>The remaining strokes, which are copies.</returns>
    public StrokeCollection GetEraseResult(Rect bounds) => GetEraseResult(GetCorners(bounds));

    /// <summary>Finds the parts of the stroke that an eraser touches.</summary>
    /// <param name="path">The path of the eraser.</param>
    /// <param name="shape">The shape of the eraser.</param>
    /// <returns>The intersections, in the order of the stroke.</returns>
    internal StrokeIntersection[] EraseTest(IEnumerable<Point> path, StylusShape shape)
    {
        if (IEnumerablePointHelper.GetCount(path) == 0)
        {
            return [];
        }

        var erasingStroke = new ErasingStroke(shape, path);
        var intersections = new List<StrokeIntersection>();
        _ = erasingStroke.EraseTest(StrokeNodeIterator.GetIterator(this, _drawingAttributes), intersections);
        return [.. intersections];
    }

    /// <summary>Finds the parts of the stroke that lie inside a lasso and the parts that its outline crosses.</summary>
    /// <param name="lasso">The lasso.</param>
    /// <returns>The intersections, in the order of the stroke.</returns>
    internal StrokeIntersection[] HitTest(Lasso lasso)
    {
        return lasso.IsEmpty || !lasso.Bounds.IntersectsWith(GetBounds()) ? [] : lasso.HitTest(StrokeNodeIterator.GetIterator(this, _drawingAttributes));
    }

    /// <summary>Gets what remains of the stroke when the parts that were hit are removed.</summary>
    /// <param name="cutAt">The intersections that were found, which are none when nothing was hit.</param>
    /// <returns>The remaining strokes, which are copies.</returns>
    internal StrokeCollection Erase(StrokeIntersection[] cutAt)
    {
        // Nothing is erased when nothing was hit, and erase and clip always return clones.
        return cutAt.Length == 0 ? [Clone()] : Erase(StrokeIntersection.GetHitSegments(cutAt));
    }

    /// <summary>Gets the parts of the stroke that lie inside the lasso.</summary>
    /// <param name="cutAt">The intersections that were found, which are none when nothing is inside.</param>
    /// <returns>The clipped strokes, which are copies.</returns>
    internal StrokeCollection Clip(StrokeIntersection[] cutAt)
    {
        if (cutAt.Length == 0)
        {
            return [];
        }

        var insideSegments = StrokeIntersection.GetInSegments(cutAt);

        // An intersection such as (BeforeFirst, AfterLast, BeforeFirst, 0.67) has no part inside.
        return insideSegments.Length == 0 ? [] : Clip(insideSegments);
    }

    /// <summary>Gets the corners of bounds, clockwise from the top left.</summary>
    /// <param name="bounds">The bounds.</param>
    /// <returns>The corners.</returns>
    private static Point[] GetCorners(Rect bounds) => [bounds.TopLeft, bounds.TopRight, bounds.BottomRight, bounds.BottomLeft];

    /// <summary>Gets the point between two stylus points at a fraction of the way from the first.</summary>
    /// <param name="p1">The first stylus point.</param>
    /// <param name="p2">The second stylus point.</param>
    /// <param name="findex">The fraction.</param>
    /// <returns>The point.</returns>
    private static Point GetIntermediatePoint(StylusPoint p1, StylusPoint p2, double findex)
    {
        var deltaX = p2.X - p1.X;
        var deltaY = p2.Y - p1.Y;
        var offsetX = deltaX * findex;
        var offsetY = deltaY * findex;
        return new(p1.X + offsetX, p1.Y + offsetY);
    }

    /// <summary>Moves the first and the last stylus point of a part of the stroke to the fractional indices where the part begins and ends.</summary>
    /// <param name="stylusPoints">The copied points, of which there are at least two.</param>
    /// <param name="beginFIndex">The index where the part begins, relative to the first copied point.</param>
    /// <param name="endFIndex">The index where the part ends, relative to the first copied point.</param>
    /// <param name="beginIndex">The index of the first copied point in the source.</param>
    /// <param name="endIndex">The index of the last copied point in the source.</param>
    private static void MoveEndPoints(StylusPointCollection stylusPoints, double beginFIndex, double endFIndex, int beginIndex, int endIndex)
    {
        var begPoint = (Point)stylusPoints[0];
        var endPoint = (Point)stylusPoints[^1];

        // For an end index of 1.7, the last point moves back by 0.3 = 2 - 1.7 towards the point before it.
        if (!DoubleUtil.AreClose(endFIndex, StrokeFIndices.AfterLast) && !DoubleUtil.AreClose(endIndex, endFIndex))
        {
            var fraction = Math.Ceiling(endFIndex) - endFIndex;
            endPoint = GetIntermediatePoint(stylusPoints[^1], stylusPoints[^SecondLastOffset], fraction);
        }

        if (!DoubleUtil.AreClose(beginFIndex, StrokeFIndices.BeforeFirst) && !DoubleUtil.AreClose(beginIndex, beginFIndex))
        {
            begPoint = GetIntermediatePoint(stylusPoints[0], stylusPoints[1], beginFIndex);
        }

        var tempEnd = stylusPoints[^1];
        tempEnd.X = endPoint.X;
        tempEnd.Y = endPoint.Y;
        stylusPoints[^1] = tempEnd;
        var tempBegin = stylusPoints[0];
        tempBegin.X = begPoint.X;
        tempBegin.Y = begPoint.Y;
        stylusPoints[0] = tempBegin;
    }

    /// <summary>Creates the lasso for a polygon, and checks it.</summary>
    /// <param name="lassoPoints">The vertices of the lasso.</param>
    /// <returns>The lasso.</returns>
    private static SingleLoopLasso CreateLasso(IEnumerable<Point> lassoPoints)
    {
        ArgumentNullException.ThrowIfNull(lassoPoints);
        if (IEnumerablePointHelper.GetCount(lassoPoints) == 0)
        {
            throw new ArgumentException(EmptyArrayMessage, nameof(lassoPoints));
        }

        var lasso = new SingleLoopLasso();
        lasso.AddPoints(lassoPoints);
        return lasso;
    }

    /// <summary>Gets the parts of the stroke that lie inside ranges of fractional indices.</summary>
    /// <param name="cutAt">The ranges, which are sorted and do not overlap.</param>
    /// <returns>The strokes of the parts.</returns>
    private StrokeCollection Clip(StrokeFIndices[] cutAt)
    {
        var leftovers = new StrokeCollection();
        if (cutAt.Length == 0)
        {
            return leftovers;
        }

        if (cutAt.Length == 1 && cutAt[0].IsFull)
        {
            leftovers.Add(Clone());
            return leftovers;
        }

        var sourceStylusPoints = _drawingAttributes.FitToCurve ? GetBezierStylusPoints() : _stylusPoints;
        for (var i = 0; i < cutAt.Length; i++)
        {
            var fragment = cutAt[i];

            // Upstream drops invalid ranges, which point erasing can produce.
            if (DoubleUtil.GreaterThanOrClose(fragment.BeginFIndex, fragment.EndFIndex))
            {
                continue;
            }

            leftovers.Add(Copy(sourceStylusPoints, fragment.BeginFIndex, fragment.EndFIndex));
        }

        return leftovers;
    }

    /// <summary>Gets what remains of the stroke when ranges of fractional indices are removed.</summary>
    /// <param name="cutAt">The ranges to remove, which are sorted and do not overlap.</param>
    /// <returns>The strokes of the parts between the ranges.</returns>
    private StrokeCollection Erase(StrokeFIndices[] cutAt)
    {
        var leftovers = new StrokeCollection();

        // The whole stroke is erased.
        if (cutAt.Length == 0 || (cutAt.Length == 1 && cutAt[0].IsFull))
        {
            return leftovers;
        }

        var sourceStylusPoints = _drawingAttributes.FitToCurve ? GetBezierStylusPoints() : _stylusPoints;
        var i = 0;
        var beginFIndex = StrokeFIndices.BeforeFirst;
        if (DoubleUtil.IsExactlyEqual(cutAt[0].BeginFIndex, StrokeFIndices.BeforeFirst))
        {
            beginFIndex = cutAt[0].EndFIndex;
            i++;
        }

        for (; i < cutAt.Length; i++)
        {
            var fragment = cutAt[i];

            // Upstream drops invalid ranges, which point erasing can produce.
            if (DoubleUtil.GreaterThanOrClose(beginFIndex, fragment.BeginFIndex))
            {
                continue;
            }

            leftovers.Add(Copy(sourceStylusPoints, beginFIndex, fragment.BeginFIndex));
            beginFIndex = fragment.EndFIndex;
        }

        if (!DoubleUtil.IsExactlyEqual(beginFIndex, StrokeFIndices.AfterLast))
        {
            leftovers.Add(Copy(sourceStylusPoints, beginFIndex, StrokeFIndices.AfterLast));
        }

        return leftovers;
    }

    /// <summary>Copies the part of the stroke between two fractional indices into a new stroke whose first and last stylus point lie at the indices.</summary>
    /// <param name="sourceStylusPoints">The points that the indices refer to.</param>
    /// <param name="beginFIndex">The index where the part begins, or the index before the first point.</param>
    /// <param name="endFIndex">The index where the part ends, or the index after the last point.</param>
    /// <returns>The new stroke.</returns>
    private Stroke Copy(StylusPointCollection sourceStylusPoints, double beginFIndex, double endFIndex)
    {
        // The floor and the ceiling of the indices are copied, and the ends are moved to the indices below.
        var beginIndex = DoubleUtil.AreClose(StrokeFIndices.BeforeFirst, beginFIndex) ? 0 : (int)Math.Floor(beginFIndex);
        var endIndex = DoubleUtil.AreClose(StrokeFIndices.AfterLast, endFIndex) ? sourceStylusPoints.Count - 1 : (int)Math.Ceiling(endFIndex);
        var pointCount = endIndex - beginIndex + 1;
        var stylusPoints = new StylusPointCollection(_stylusPoints.Description, pointCount);
        for (var i = 0; i < pointCount; i++)
        {
            stylusPoints.Add(sourceStylusPoints[i + beginIndex]);
        }

        // The part now starts at its first point, so the indices count from it: 1.1 and 2.7 of points 1 to 3 become 0.1 and 1.7.
        if (!DoubleUtil.AreClose(beginFIndex, StrokeFIndices.BeforeFirst))
        {
            beginFIndex -= beginIndex;
        }

        if (!DoubleUtil.AreClose(endFIndex, StrokeFIndices.AfterLast))
        {
            endFIndex -= beginIndex;
        }

        if (stylusPoints.Count > 1)
        {
            MoveEndPoints(stylusPoints, beginFIndex, endFIndex, beginIndex, endIndex);
        }

        return CloneWithStylusPoints(stylusPoints);
    }

    /// <summary>Clones the stroke without cloning its stylus points, and gives the clone other stylus points, which are not fitted to a curve again.</summary>
    /// <param name="stylusPoints">The stylus points of the clone.</param>
    /// <returns>The clone.</returns>
    private Stroke CloneWithStylusPoints(StylusPointCollection stylusPoints)
    {
        Stroke stroke;
        try
        {
            // The flag is reset in the finally block even when a derived Clone throws.
            _cloneStylusPoints = false;
            stroke = Clone();
            if (stroke.DrawingAttributes.FitToCurve)
            {
                // The new points are the points of the curve already, so they must not be fitted again.
                stroke.DrawingAttributes.FitToCurve = false;
            }

            stroke.StylusPoints = stylusPoints;
        }
        finally
        {
            _cloneStylusPoints = true;
        }

        return stroke;
    }
}

#nullable restore annotations
