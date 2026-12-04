// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Ink/Stroke.cs and Stroke2.cs.
using System.Windows.Ink.Serialization;
using System.Windows.Input;
using System.Windows.Media;
using MS.Internal.Ink;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Represents a single stroke of ink, with the part that measures and hit tests it.</summary>
public partial class Stroke
{
    /// <summary>The length, relative to the length of the stroke, that a hit test forgives when it compares the covered length with the required one.</summary>
    internal const double PercentageTolerance = 0.0001;

    /// <summary>The percentage of the stroke that a hit test must cover at the most.</summary>
    private const int MaximumPercentage = 100;

    /// <summary>The size of the tip that tests a single point, in the units of the stroke.</summary>
    private const double TapHitPointSize = 1.0;

    /// <summary>The rotation of the tip that tests a single point.</summary>
    private const double TapHitRotation = 0;

    /// <summary>The smallest tolerance that flattens the fitted Bezier curve.</summary>
    private const double MinimumFlattenTolerance = 0.5;

    /// <summary>The number of stylus points a stroke needs to be fitted to a curve.</summary>
    private const int MinimumFittedPointCount = 2;

    /// <summary>The factor that turns the size of the smallest side of the tip into a flattening tolerance.</summary>
    private const double ToleranceDivisor = 2;

    /// <summary>The message of the exception that reports a diameter that is out of range.</summary>
    private const string InvalidDiameterMessage = "The diameter is out of range.";

    /// <summary>Stores the geometry that was last calculated for the drawing attributes of the stroke.</summary>
    private Geometry _cachedGeometry;

    /// <summary>Stores the bounds that were last calculated for the drawing attributes of the stroke.</summary>
    private Rect _cachedBounds = Rect.Empty;

    /// <summary>Stores whether the invalidated event is held back until a bulk change finishes.</summary>
    private bool _delayRaiseInvalidated;

    /// <summary>Gets the bounds that the stroke covers, as the union of the bounds of its nodes.</summary>
    /// <returns>The bounds, or <see cref="Rect.Empty"/> when the stroke has no points.</returns>
    public virtual Rect GetBounds()
    {
        if (!_cachedBounds.IsEmpty)
        {
            return _cachedBounds;
        }

        var iterator = StrokeNodeIterator.GetIterator(this, _drawingAttributes);
        for (var i = 0; i < iterator.Count; i++)
        {
            _cachedBounds.Union(iterator[i].GetBounds());
        }

        return _cachedBounds;
    }

    /// <summary>Gets the geometry that the stroke covers, using its drawing attributes.</summary>
    /// <returns>The geometry.</returns>
    public Geometry GetGeometry() => GetGeometry(_drawingAttributes);

    /// <summary>Gets the geometry that the stroke covers, using the drawing attributes provided.</summary>
    /// <param name="drawingAttributes">The drawing attributes that give the stroke its shape.</param>
    /// <returns>The geometry.</returns>
    public Geometry GetGeometry(DrawingAttributes drawingAttributes)
    {
        ArgumentNullException.ThrowIfNull(drawingAttributes);
        var geometricallyEqual = DrawingAttributes.GeometricallyEqual(drawingAttributes, _drawingAttributes);
        if (geometricallyEqual && _cachedGeometry is not null)
        {
            return _cachedGeometry;
        }

        var iterator = StrokeNodeIterator.GetIterator(this, drawingAttributes);
        StrokeRenderer.CalcGeometryAndBounds(iterator, drawingAttributes, calculateBounds: true, out var geometry, out var bounds);
        if (!geometricallyEqual)
        {
            return geometry;
        }

        _cachedGeometry = geometry;
        _cachedBounds = bounds;
        return geometry;
    }

    /// <summary>Gets the points of the curve that the stroke is fitted to, as stylus points that carry the pressure and the additional data of the points they lie between.</summary>
    /// <returns>The stylus points of the fitted curve, or the stylus points of the stroke when it cannot be fitted.</returns>
    public StylusPointCollection GetBezierStylusPoints()
    {
        if (_stylusPoints.Count < MinimumFittedPointCount)
        {
            return _stylusPoints;
        }

        var bezier = new Bezier();
        if (!bezier.ConstructBezierState(_stylusPoints, _drawingAttributes.FittingError))
        {
            return _stylusPoints.Clone();
        }

        var box = _drawingAttributes.StylusShape.BoundingBox;
        var smallestSide = Math.Min(box.Width, box.Height);
        var tolerance = Math.Log10(smallestSide + smallestSide) * (StrokeCollectionSerializer.AvalonToHimetricMultiplier / ToleranceDivisor);
        return GetInterpolatedStylusPoints(bezier.Flatten(Math.Max(tolerance, MinimumFlattenTolerance)));
    }

    /// <summary>Gets the parts of the stroke that lie inside a lasso.</summary>
    /// <param name="lassoPoints">The vertices of the lasso, in order.</param>
    /// <returns>The clipped strokes.</returns>
    public StrokeCollection GetClipResult(IEnumerable<Point> lassoPoints) =>
        SplitByPredicate(InsideLasso(StrokeAlgorithms.ToPolygon(lassoPoints)));

    /// <summary>Gets the parts of the stroke that lie inside bounds.</summary>
    /// <param name="bounds">The bounds to clip to.</param>
    /// <returns>The clipped strokes.</returns>
    public StrokeCollection GetClipResult(Rect bounds) => SplitByBounds(bounds, inside: true);

    /// <summary>Gets the parts of the stroke that remain after erasing the parts inside a lasso.</summary>
    /// <param name="lassoPoints">The vertices of the lasso, in order.</param>
    /// <returns>The remaining strokes.</returns>
    public StrokeCollection GetEraseResult(IEnumerable<Point> lassoPoints)
    {
        var polygon = StrokeAlgorithms.ToPolygon(lassoPoints);
        return SplitByPredicate(index => !StrokeAlgorithms.InsidePolygon(polygon, _stylusPoints[index].X, _stylusPoints[index].Y));
    }

    /// <summary>Gets the parts of the stroke that remain after an eraser passes along a path.</summary>
    /// <param name="eraserPath">The path the eraser follows.</param>
    /// <param name="eraserShape">The shape of the eraser.</param>
    /// <returns>The remaining strokes.</returns>
    public StrokeCollection GetEraseResult(IEnumerable<Point> eraserPath, StylusShape eraserShape)
    {
        ArgumentNullException.ThrowIfNull(eraserShape);
        ArgumentNullException.ThrowIfNull(eraserPath);
        if (IEnumerablePointHelper.GetCount(eraserPath) == 0)
        {
            return SplitByPredicate(static _ => true);
        }

        var erasing = new ErasingStroke(eraserShape, eraserPath);
        return SplitByPredicate(index => !erasing.HitTest(StrokeNodeIterator.GetIterator(new StylusPointCollection([_stylusPoints[index]]), _drawingAttributes)));
    }

    /// <summary>Gets the parts of the stroke that remain after erasing the parts inside bounds.</summary>
    /// <param name="bounds">The bounds to erase.</param>
    /// <returns>The remaining strokes.</returns>
    public StrokeCollection GetEraseResult(Rect bounds) => SplitByBounds(bounds, inside: false);

    /// <summary>Reports whether a point lies within the stroke.</summary>
    /// <param name="point">The point to test.</param>
    /// <returns>Whether the stroke is hit.</returns>
    public bool HitTest(Point point) => HitTest([point], new EllipseStylusShape(TapHitPointSize, TapHitPointSize, TapHitRotation));

    /// <summary>Reports whether a circle of a diameter around a point lies within the stroke.</summary>
    /// <param name="point">The centre of the circle.</param>
    /// <param name="diameter">The diameter of the circle.</param>
    /// <returns>Whether the stroke is hit.</returns>
    public bool HitTest(Point point, double diameter)
    {
        if (double.IsNaN(diameter) || diameter < DrawingAttributes.MinWidth || diameter > DrawingAttributes.MaxWidth)
        {
            throw new ArgumentOutOfRangeException(nameof(diameter), InvalidDiameterMessage);
        }

        return HitTest([point], new EllipseStylusShape(diameter, diameter, TapHitRotation));
    }

    /// <summary>Reports whether the stroke has at least a percentage of its length within bounds.</summary>
    /// <param name="bounds">The bounds to test.</param>
    /// <param name="percentageWithinBounds">The percentage of the stroke that must be within the bounds, from zero to 100.</param>
    /// <returns>Whether the stroke is hit.</returns>
    public bool HitTest(Rect bounds, int percentageWithinBounds)
    {
        if (percentageWithinBounds is < 0 or > MaximumPercentage)
        {
            throw new ArgumentOutOfRangeException(nameof(percentageWithinBounds));
        }

        if (percentageWithinBounds == 0)
        {
            return true;
        }

        var info = new StrokeInfo(this);
        try
        {
            var points = info.StylusPoints;
            var target = (info.TotalWeight * percentageWithinBounds / MaximumPercentage) - PercentageTolerance;
            for (var i = 0; i < points.Count; i++)
            {
                if (!bounds.Contains(new Point(points[i].X, points[i].Y)))
                {
                    continue;
                }

                target -= info.GetPointWeight(i);
                if (DoubleUtil.LessThanOrClose(target, 0))
                {
                    return true;
                }
            }

            return false;
        }
        finally
        {
            info.Detach();
        }
    }

    /// <summary>Reports whether the stroke has at least a percentage of its length within a lasso.</summary>
    /// <param name="lassoPoints">The vertices of the lasso, in order.</param>
    /// <param name="percentageWithinLasso">The percentage of the stroke that must be inside the lasso, from zero to 100.</param>
    /// <returns>Whether the stroke is hit.</returns>
    public bool HitTest(IEnumerable<Point> lassoPoints, int percentageWithinLasso)
    {
        ArgumentNullException.ThrowIfNull(lassoPoints);
        if (percentageWithinLasso is < 0 or > MaximumPercentage)
        {
            throw new ArgumentOutOfRangeException(nameof(percentageWithinLasso));
        }

        if (percentageWithinLasso == 0)
        {
            return true;
        }

        var info = new StrokeInfo(this);
        try
        {
            var points = info.StylusPoints;
            var target = (info.TotalWeight * percentageWithinLasso / MaximumPercentage) - PercentageTolerance;
            var lasso = new SingleLoopLasso();
            lasso.AddPoints(lassoPoints);
            for (var i = 0; i < points.Count; i++)
            {
                if (!lasso.Contains(new(points[i].X, points[i].Y)))
                {
                    continue;
                }

                target -= info.GetPointWeight(i);
                if (DoubleUtil.LessThan(target, 0))
                {
                    return true;
                }
            }

            return false;
        }
        finally
        {
            info.Detach();
        }
    }

    /// <summary>Reports whether an eraser path with a shape passes over the stroke.</summary>
    /// <param name="path">The path of the eraser.</param>
    /// <param name="stylusShape">The shape of the eraser.</param>
    /// <returns>Whether the stroke is hit.</returns>
    public bool HitTest(IEnumerable<Point> path, StylusShape stylusShape)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(stylusShape);
        if (IEnumerablePointHelper.GetCount(path) == 0)
        {
            return false;
        }

        var erasingStroke = new ErasingStroke(stylusShape);
        erasingStroke.MoveTo(path);
        var erasingBounds = erasingStroke.Bounds;
        return !erasingBounds.IsEmpty
            && erasingBounds.IntersectsWith(GetBounds())
            && erasingStroke.HitTest(StrokeNodeIterator.GetIterator(this, _drawingAttributes));
    }

    /// <summary>Gets the distance between two points.</summary>
    /// <param name="first">The first point.</param>
    /// <param name="second">The second point.</param>
    /// <returns>The distance.</returns>
    private static double GetDistanceBetweenPoints(Point first, Point second) => Math.Sqrt((second - first).LengthSquared);

    /// <summary>Adds a point of the fitted curve to a collection, clamped to the range of stylus points.</summary>
    /// <param name="stylusPoints">The collection to add to.</param>
    /// <param name="bezierPoint">The point of the curve.</param>
    /// <param name="additionalData">The additional data of the point that the new point follows.</param>
    /// <param name="pressure">The pressure of the new point.</param>
    private static void AddInterpolatedBezierPoint(StylusPointCollection stylusPoints, Point bezierPoint, int[] additionalData, float pressure)
    {
        var x = Math.Clamp(bezierPoint.X, StylusPoint.MinXY, StylusPoint.MaxXY);
        var y = Math.Clamp(bezierPoint.Y, StylusPoint.MinXY, StylusPoint.MaxXY);
        stylusPoints.Add(new StylusPoint(x, y, pressure, stylusPoints.Description, additionalData, false, false));
    }

    /// <summary>Gets the stylus points of the fitted curve, with a pressure that follows the pressure of the original points along the length of the stroke.</summary>
    /// <param name="bezierPoints">The flattened points of the curve.</param>
    /// <returns>The stylus points.</returns>
    private StylusPointCollection GetInterpolatedStylusPoints(List<Point> bezierPoints)
    {
        var result = new StylusPointCollection(_stylusPoints.Description, bezierPoints.Count);
        AddInterpolatedBezierPoint(result, bezierPoints[0], _stylusPoints[0].GetAdditionalData(), _stylusPoints[0].PressureFactor);
        if (bezierPoints.Count == 1)
        {
            return result;
        }

        var count = _stylusPoints.Count;
        var bezierLength = 0.0;
        var previousLength = 0.0;
        var nextLength = GetDistanceBetweenPoints(PointOf(0), PointOf(1));
        var index = 1;
        for (var x = 1; x < bezierPoints.Count - 1; x++)
        {
            bezierLength += GetDistanceBetweenPoints(bezierPoints[x - 1], bezierPoints[x]);
            while (count > index)
            {
                if (bezierLength >= previousLength && bezierLength < nextLength)
                {
                    var previous = _stylusPoints[index - 1];
                    var fraction = ((float)bezierLength - (float)previousLength) / ((float)nextLength - (float)previousLength);
                    var pressure = (fraction * (_stylusPoints[index].PressureFactor - previous.PressureFactor)) + previous.PressureFactor;
                    AddInterpolatedBezierPoint(result, bezierPoints[x], previous.GetAdditionalData(), pressure);
                    break;
                }

                index++;
                if (count > index)
                {
                    previousLength = nextLength;
                    nextLength += GetDistanceBetweenPoints(PointOf(index - 1), PointOf(index));
                }
            }
        }

        var last = _stylusPoints[count - 1];
        AddInterpolatedBezierPoint(result, bezierPoints[^1], last.GetAdditionalData(), last.PressureFactor);
        return result;
    }

    /// <summary>Gets the position of a stylus point of the stroke.</summary>
    /// <param name="index">The index of the stylus point.</param>
    /// <returns>The position.</returns>
    private Point PointOf(int index) => new(_stylusPoints[index].X, _stylusPoints[index].Y);

    /// <summary>Gets a predicate that reports whether the stylus point at an index lies inside a polygon.</summary>
    /// <param name="polygon">The polygon.</param>
    /// <returns>The predicate.</returns>
    private Func<int, bool> InsideLasso(List<Point> polygon) =>
        index => StrokeAlgorithms.InsidePolygon(polygon, _stylusPoints[index].X, _stylusPoints[index].Y);

    /// <summary>Splits the stroke into the runs of points inside or outside bounds.</summary>
    /// <param name="bounds">The bounds.</param>
    /// <param name="inside">Whether the runs are inside the bounds, or outside them.</param>
    /// <returns>The strokes of the runs.</returns>
    private StrokeCollection SplitByBounds(Rect bounds, bool inside) =>
        SplitByPredicate(index => bounds.Contains(_stylusPoints[index].X, _stylusPoints[index].Y) == inside);

    /// <summary>Splits the stroke into strokes of the runs of points that a predicate keeps.</summary>
    /// <param name="keep">Reports whether the point at an index is kept.</param>
    /// <returns>The strokes of the runs, each with a copy of the attributes of this stroke.</returns>
    private StrokeCollection SplitByPredicate(Func<int, bool> keep)
    {
        var result = new StrokeCollection();
        foreach (var run in StrokeAlgorithms.Runs(_stylusPoints, keep))
        {
            var stroke = new Stroke(new StylusPointCollection(run), _drawingAttributes.Clone());
            stroke._properties = _properties.Clone();
            result.Add(stroke);
        }

        return result;
    }
}

#nullable restore annotations
