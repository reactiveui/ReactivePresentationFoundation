// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StrokeRenderer.cs.
using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Builds the outline of a stroke whose tip has no transform, as a few figures that follow both sides of the stroke, instead of one figure for each node.</summary>
internal sealed class PlainTipOutlineBuilder
{
    /// <summary>The percentage of overlap, before the size of the tip is added, at which a node counts as covered by a neighbour.</summary>
    private const double BaseOverlapPercent = 95;

    /// <summary>The most that the size of the tip adds to the percentage of overlap.</summary>
    private const double MaxOverlapIncrease = 4.99999;

    /// <summary>The size of the tip for which the percentage of overlap increases by five.</summary>
    private const double OverlapIncreaseSize = 20;

    /// <summary>The percentage of overlap that the nodes at the start of a segment must have to count as covered.</summary>
    private const double StartOverlapPercent = 99.99999;

    /// <summary>The percentage of overlap below which two nodes are connected by one outline instead of two figures.</summary>
    private const double JoinOverlapPercent = 70;

    /// <summary>The number of degrees of a full turn.</summary>
    private const double FullTurn = 360;

    /// <summary>The number of degrees of half a turn.</summary>
    private const double HalfTurn = 180;

    /// <summary>The number of degrees of a quarter turn.</summary>
    private const double QuarterTurn = 90;

    /// <summary>The number of degrees of three quarters of a turn.</summary>
    private const double ThreeQuarterTurn = 270;

    /// <summary>The turn, in degrees, above which the direction of the stroke has changed.</summary>
    private const double DirectionThreshold = 90;

    /// <summary>The turn, in degrees, above which the direction has changed when the nodes overlap and the pressure varies.</summary>
    private const double OverlapDirectionThreshold = 30;

    /// <summary>The share of its area that the smaller of two overlapping nodes may have before the size counts as changed.</summary>
    private const double OverlapAreaRatio = 0.90;

    /// <summary>The factor that makes the comparison of positions ignore differences below a thousandth of a unit.</summary>
    private const double PositionScale = 1000;

    /// <summary>The amount that the percentage of overlap grows by for a tip of the size that is given by <see cref="OverlapIncreaseSize"/>.</summary>
    private const double OverlapIncreaseAmount = 5;

    /// <summary>The divisor that turns the size of an ellipse into its radius.</summary>
    private const double RadiusDivisor = 2;

    /// <summary>The number of radians of a quarter turn.</summary>
    private const double QuarterTurnRadians = Math.PI / 2;

    /// <summary>The number of radians of three quarters of a turn.</summary>
    private const double ThreeQuarterTurnRadians = Math.PI * 3 / 2;

    /// <summary>The number of radians of a full turn.</summary>
    private const double FullTurnRadians = Math.PI * 2;

    /// <summary>The factor that turns a share into a percentage.</summary>
    private const double Percent = 100;

    /// <summary>The number of points that the buffer for a polyline starts with.</summary>
    private const int PolylineCapacity = 4;

    /// <summary>The offset from the marker of an arc to the point that the arc ends at, after the size of the ellipse.</summary>
    private const int ArcTargetOffset = 2;

    /// <summary>The number of points that an arc instruction takes: the marker, the size and the point to arc to.</summary>
    private const int ArcInstructionLength = 3;

    /// <summary>Stores the context that the figures are written to.</summary>
    private readonly StreamGeometryContext _context;

    /// <summary>Stores the nodes of the stroke.</summary>
    private readonly StrokeNodeIterator _iterator;

    /// <summary>Stores whether the bounds of the nodes are calculated.</summary>
    private readonly bool _calculateBounds;

    /// <summary>Stores whether the tip is an ellipse.</summary>
    private readonly bool _isEllipse;

    /// <summary>Stores whether the pressure is ignored, so that all nodes have the same size.</summary>
    private readonly bool _ignorePressure;

    /// <summary>Stores the percentage of overlap at which a node counts as covered, which grows with the size of the tip.</summary>
    private readonly double _percentIntersect;

    /// <summary>Stores the points of the first side of the outline that is being built.</summary>
    private readonly List<Point> _firstSide = [];

    /// <summary>Stores the points of the second side of the outline that is being built.</summary>
    private readonly List<Point> _secondSide = [];

    /// <summary>Stores the points of the polyline that is being added to a figure.</summary>
    private readonly List<Point> _polyLine = [with(capacity: PolylineCapacity)];

    /// <summary>Stores the node before the previous node.</summary>
    private StrokeNode _prevPrev;

    /// <summary>Stores the previous node.</summary>
    private StrokeNode _prev;

    /// <summary>Stores the current node.</summary>
    private StrokeNode _current;

    /// <summary>Stores the bounds of the node before the previous node.</summary>
    private Rect _prevPrevBounds = Rect.Empty;

    /// <summary>Stores the bounds of the previous node.</summary>
    private Rect _prevBounds = Rect.Empty;

    /// <summary>Stores the bounds of the current node.</summary>
    private Rect _currentBounds = Rect.Empty;

    /// <summary>Stores the union of the bounds of the nodes that were used.</summary>
    private Rect _bounds = Rect.Empty;

    /// <summary>Stores the direction of the last segment in degrees, or the minimum double when it has to be calculated.</summary>
    private double _prevAngle = double.MinValue;

    /// <summary>Stores whether the outline has not started a figure since the last node that was covered or the start of the stroke.</summary>
    private bool _isStartOfSegment = true;

    /// <summary>Stores the index of the next node to read.</summary>
    private int _index;

    /// <summary>Stores the index of the node that the next node is connected to.</summary>
    private int _previousIndex = -1;

    /// <summary>Initializes a new instance of the <see cref="PlainTipOutlineBuilder"/> class.</summary>
    /// <param name="context">The context that the figures are written to.</param>
    /// <param name="iterator">The nodes of the stroke.</param>
    /// <param name="drawingAttributes">The drawing attributes that give the tip its shape.</param>
    /// <param name="calculateBounds">Whether the bounds of the nodes are calculated.</param>
    internal PlainTipOutlineBuilder(StreamGeometryContext context, StrokeNodeIterator iterator, DrawingAttributes drawingAttributes, bool calculateBounds)
    {
        _context = context;
        _iterator = iterator;
        _calculateBounds = calculateBounds;
        _isEllipse = drawingAttributes.StylusTip == StylusTip.Ellipse;
        _ignorePressure = drawingAttributes.IgnorePressure;
        var maxExtent = Math.Max(drawingAttributes.Height, drawingAttributes.Width);
        _percentIntersect = BaseOverlapPercent + Math.Min(MaxOverlapIncrease, maxExtent / OverlapIncreaseSize * OverlapIncreaseAmount);
    }

    /// <summary>The result of the comparison of two rectangles.</summary>
    private enum RectCompareResult
    {
        /// <summary>The first rectangle covers the second.</summary>
        Rect1ContainsRect2,

        /// <summary>The second rectangle covers the first.</summary>
        Rect2ContainsRect1,

        /// <summary>Neither rectangle covers the other.</summary>
        NoIntersection,
    }

    /// <summary>Gets the union of the bounds of the nodes, which is empty when they were not calculated.</summary>
    internal Rect Bounds => _bounds;

    /// <summary>Writes the figures of the stroke to the context.</summary>
    internal void Build()
    {
        var count = _iterator.Count;
        while (_index < count)
        {
            if (!_prevPrev.IsValid && FillFirstNode())
            {
                continue;
            }

            if (!_prev.IsValid && FillSecondNode())
            {
                continue;
            }

            if (!_current.IsValid && FillThirdNode())
            {
                continue;
            }

            ProcessNodes(count);
        }

        RenderRemainder();
    }

    /// <summary>Determines which of two rectangles covers the other, when the part of the smaller one that they share is large enough.</summary>
    /// <param name="rect1">The first rectangle.</param>
    /// <param name="rect2">The second rectangle.</param>
    /// <param name="percentIntersect">The percentage of the smaller rectangle that the other must cover.</param>
    /// <returns>The result of the comparison.</returns>
    private static RectCompareResult FuzzyContains(Rect rect1, Rect rect2, double percentIntersect)
    {
        var intersectLeft = Math.Max(rect1.Left, rect2.Left);
        var intersectTop = Math.Max(rect1.Top, rect2.Top);
        var intersectWidth = Math.Max(Math.Min(rect1.Right, rect2.Right) - intersectLeft, 0);
        var intersectHeight = Math.Max(Math.Min(rect1.Bottom, rect2.Bottom) - intersectTop, 0);
        if (DoubleUtil.IsExactlyEqual(intersectWidth, 0) || DoubleUtil.IsExactlyEqual(intersectHeight, 0))
        {
            return RectCompareResult.NoIntersection;
        }

        var rect1Area = rect1.Height * rect1.Width;
        var rect2Area = rect2.Height * rect2.Width;
        var minArea = Math.Min(rect1Area, rect2Area);
        var intersectionArea = intersectWidth * intersectHeight;
        var intersect = intersectionArea / minArea * Percent;
        if (intersect < percentIntersect)
        {
            return RectCompareResult.NoIntersection;
        }

        return rect1Area >= rect2Area ? RectCompareResult.Rect1ContainsRect2 : RectCompareResult.Rect2ContainsRect1;
    }

    /// <summary>Gets the area of a rectangle.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <returns>The product of its height and width.</returns>
    private static double GetArea(Rect rect) => rect.Height * rect.Width;

    /// <summary>Determines whether two positions differ by less than a thousandth of a unit on both axes.</summary>
    /// <param name="previousPosition">The first position.</param>
    /// <param name="currentPosition">The second position.</param>
    /// <param name="dx">Receives the scaled difference of the X coordinates.</param>
    /// <param name="dy">Receives the scaled difference of the Y coordinates.</param>
    /// <returns>Whether the positions are close enough not to matter.</returns>
    private static bool IsTooShort(Point previousPosition, Point currentPosition, out double dx, out double dy)
    {
        dx = (currentPosition.X * PositionScale) - (previousPosition.X * PositionScale);
        dy = (currentPosition.Y * PositionScale) - (previousPosition.Y * PositionScale);
        return (long)dx == 0 && (long)dy == 0;
    }

    /// <summary>Gets the change of direction from the last segment to the segment between two positions.</summary>
    /// <param name="previousPosition">The position the segment starts at.</param>
    /// <param name="currentPosition">The position the segment ends at.</param>
    /// <param name="lastAngle">The direction of the last segment, which becomes the direction of this segment unless the segment is too short.</param>
    /// <returns>The change of direction in degrees.</returns>
    private static double GetAngleDeltaFromLast(Point previousPosition, Point currentPosition, ref double lastAngle)
    {
        if (IsTooShort(previousPosition, currentPosition, out _, out _))
        {
            return 0;
        }

        var angle = GetAngleBetween(previousPosition, currentPosition);
        var delta = GetAngleDelta(lastAngle, angle);
        lastAngle = angle;
        return delta;
    }

    /// <summary>Gets the change of direction between two directions, which is never more than half a turn away from zero because of the wrap at a full turn.</summary>
    /// <param name="lastAngle">The first direction in degrees.</param>
    /// <param name="angle">The second direction in degrees.</param>
    /// <returns>The change of direction in degrees.</returns>
    private static double GetAngleDelta(double lastAngle, double angle)
    {
        if (lastAngle >= ThreeQuarterTurn && angle <= QuarterTurn)
        {
            return lastAngle - (FullTurn + angle);
        }

        return lastAngle <= QuarterTurn && angle >= ThreeQuarterTurn ? FullTurn + lastAngle - angle : lastAngle - angle;
    }

    /// <summary>Gets the direction of the segment between two positions, counted clockwise from the horizontal axis.</summary>
    /// <param name="previousPosition">The position the segment starts at.</param>
    /// <param name="currentPosition">The position the segment ends at.</param>
    /// <returns>The direction in degrees, or zero when the positions are close enough not to matter.</returns>
    private static double GetAngleBetween(Point previousPosition, Point currentPosition)
    {
        return IsTooShort(previousPosition, currentPosition, out var dx, out var dy) ? 0 : GetAngleRadians(dx, dy) * HalfTurn / Math.PI;
    }

    /// <summary>Gets the direction of a vector in radians, counted clockwise from the horizontal axis.</summary>
    /// <param name="dx">The horizontal part of the vector.</param>
    /// <param name="dy">The vertical part of the vector.</param>
    /// <returns>The direction in radians, from zero up to a full turn.</returns>
    private static double GetAngleRadians(double dx, double dy)
    {
        if (DoubleUtil.IsExactlyEqual(dx, 0))
        {
            return dy > 0 ? QuarterTurnRadians : ThreeQuarterTurnRadians;
        }

        if (DoubleUtil.IsExactlyEqual(dy, 0))
        {
            return dx > 0 ? 0 : Math.PI;
        }

        if (dx < 0)
        {
            return Math.Atan(dy / dx) + Math.PI;
        }

        return dy < 0 ? Math.Atan(dy / dx) + FullTurnRadians : Math.Atan(dy / dx);
    }

    /// <summary>Adds a closed figure that follows points.</summary>
    /// <param name="context">The context to add the figure to.</param>
    /// <param name="points">The points of the figure, of which the last one is where the figure starts.</param>
    /// <param name="isBezierFigure">Whether the points are the control points of Bezier curves instead of the corners of a polygon.</param>
    private static void AddFigure(StreamGeometryContext context, List<Point> points, bool isBezierFigure)
    {
        context.BeginFigure(points[^1], true, true);
        if (isBezierFigure)
        {
            context.PolyBezierTo(points, true, true);
            return;
        }

        context.PolyLineTo(points, true, true);
    }

    /// <summary>Adds one figure that follows the first side forwards and the second side backwards.</summary>
    /// <param name="context">The context to add the figure to.</param>
    /// <param name="firstSide">The points of the first side.</param>
    /// <param name="secondSide">The points of the second side, in the order that they are drawn in.</param>
    private static void AddPolylineFigure(StreamGeometryContext context, List<Point> firstSide, List<Point> secondSide)
    {
        context.BeginFigure(firstSide[0], true, true);
        context.PolyLineTo(firstSide, true, true);
        context.PolyLineTo(secondSide, true, true);
    }

    /// <summary>Adds one figure for the outline of an elliptical tip, whose points hold polylines and instructions to arc.</summary>
    /// <param name="context">The context to add the figure to.</param>
    /// <param name="firstSide">The points of the first side.</param>
    /// <param name="secondSide">The points of the second side, in the order that they are drawn in.</param>
    /// <param name="polyLinePoints">The buffer for the points of a polyline.</param>
    private static void AddArcFigure(StreamGeometryContext context, List<Point> firstSide, List<Point> secondSide, List<Point> polyLinePoints)
    {
        if (firstSide.Count == 0 || secondSide.Count == 0)
        {
            return;
        }

        context.BeginFigure(firstSide[0], true, true);
        AddSide(context, firstSide, 1, polyLinePoints);
        AddSide(context, secondSide, 0, polyLinePoints);
    }

    /// <summary>Adds the polylines and the arcs of one side of an elliptical outline to the current figure.</summary>
    /// <param name="context">The context to add to.</param>
    /// <param name="points">The points of the side.</param>
    /// <param name="startIndex">The index of the first point to add.</param>
    /// <param name="polyLinePoints">The buffer for the points of a polyline.</param>
    private static void AddSide(StreamGeometryContext context, List<Point> points, int startIndex, List<Point> polyLinePoints)
    {
        var i = startIndex;
        while (i < points.Count)
        {
            var next = points[i];
            if (next != StrokeRenderer.ArcToMarker)
            {
                polyLinePoints.Add(next);
                i++;
                continue;
            }

            if (polyLinePoints.Count > 0)
            {
                context.PolyLineTo(polyLinePoints, true, true);
                polyLinePoints.Clear();
            }

            // The marker is followed by the size of the ellipse and the point to arc to.
            if (i + ArcTargetOffset < points.Count)
            {
                var sizePoint = points[i + 1];
                Size ellipseSize = new(sizePoint.X / RadiusDivisor, sizePoint.Y / RadiusDivisor);
                context.ArcTo(points[i + ArcTargetOffset], ellipseSize, 0D, false, SweepDirection.Clockwise, true, true);
            }

            i += ArcInstructionLength;
        }

        if (polyLinePoints.Count > 0)
        {
            context.PolyLineTo(polyLinePoints, true, true);
            polyLinePoints.Clear();
        }
    }

    /// <summary>Reads the first node of a run, or moves the previous node into its place.</summary>
    /// <returns>Whether the main loop has to start over.</returns>
    private bool FillFirstNode()
    {
        if (_prev.IsValid)
        {
            _prevPrev = _prev;
            _prevPrevBounds = _prevBounds;
            _prev = default;
            return false;
        }

        _prevPrev = _iterator[_index, _previousIndex];
        _index++;
        _previousIndex++;
        _prevPrevBounds = _prevPrev.GetBounds();
        return true;
    }

    /// <summary>Reads the second node of a run, or moves the current node into its place.</summary>
    /// <returns>Whether the main loop has to start over.</returns>
    private bool FillSecondNode()
    {
        if (_current.IsValid)
        {
            _prev = _current;
            _prevBounds = _currentBounds;
            _current = default;
            return false;
        }

        _prev = _iterator[_index, _previousIndex];
        _index++;
        _prevBounds = _prev.GetBounds();
        var result = FuzzyContains(_prevBounds, _prevPrevBounds, _isStartOfSegment ? StartOverlapPercent : _percentIntersect);
        if (result == RectCompareResult.Rect1ContainsRect2)
        {
            // This node covers the node before it, which is replaced by it.
            _prevPrev = _iterator[_index - 1, _prevPrev.Index - 1];
            _prevPrevBounds = Rect.Union(_prevBounds, _prevPrevBounds);
            _prev = default;
            _previousIndex = _index - 1;
            return true;
        }

        if (result == RectCompareResult.Rect2ContainsRect1)
        {
            // The node before it covers this node, which is ignored.
            _prev = default;
            return true;
        }

        _previousIndex = _index - 1;
        return true;
    }

    /// <summary>Reads the third node of a run, which decides how the first two are drawn.</summary>
    /// <returns>Whether the main loop has to start over.</returns>
    private bool FillThirdNode()
    {
        _current = _iterator[_index, _previousIndex];
        _index++;
        _currentBounds = _current.GetBounds();
        var overlapPercent = _isStartOfSegment ? StartOverlapPercent : _percentIntersect;
        var result = FuzzyContains(_currentBounds, _prevBounds, overlapPercent);
        var result2 = FuzzyContains(_currentBounds, _prevPrevBounds, overlapPercent);
        if (_isStartOfSegment && result == RectCompareResult.Rect1ContainsRect2 && result2 == RectCompareResult.Rect1ContainsRect2)
        {
            // This node covers both nodes before it, so the outline restarts at the first of them.
            if (_firstSide.Count > 0)
            {
                _prev.GetPointsAtEndOfSegment(_firstSide, _secondSide);
                RenderOutline(true);
            }

            _prevPrev = _iterator[_index - 1, _prevPrev.Index - 1];
            _prevPrevBounds = _prevPrev.GetBounds();
            _prev = default;
            _current = default;
            _previousIndex = _index - 1;
            return true;
        }

        if (result == RectCompareResult.Rect1ContainsRect2)
        {
            // This node covers the previous node, so a node that is connected to the one before the previous replaces it.
            _current = _iterator[_index - 1, _prev.Index - 1];
            if (!_current.GetConnectingQuad().IsEmpty)
            {
                _prev = _current;
                _prevBounds = Rect.Union(_currentBounds, _prevBounds);
                _previousIndex = _index - 1;
            }

            _current = default;
            _prevAngle = double.MinValue;
            return true;
        }

        if (result == RectCompareResult.Rect2ContainsRect1)
        {
            // The previous node covers this node, which is ignored.
            _current = default;
            return true;
        }

        _previousIndex = _index - 1;
        return false;
    }

    /// <summary>Adds what the three nodes contribute to the outline, and moves on.</summary>
    /// <param name="count">The number of nodes of the stroke.</param>
    private void ProcessNodes(int count)
    {
        var overlap = _prevPrevBounds.IntersectsWith(_currentBounds);
        if (_calculateBounds)
        {
            _bounds.Union(_prevBounds);
        }

        if (_firstSide.Count == 0)
        {
            StartOutline(overlap);
        }

        var delta = GetDeltaFromLast();
        var prevArea = GetArea(_prevBounds);
        var currArea = GetArea(_currentBounds);
        var areaChanged = HasAreaChanged(prevArea, currArea);
        var areaChangeOverThreshold = overlap && areaChanged && Math.Min(prevArea, currArea) / Math.Max(prevArea, currArea) <= OverlapAreaRatio;
        if (areaChanged || !DoubleUtil.IsExactlyEqual(delta, 0D) || _index >= count)
        {
            // The area changed between the nodes, or the stroke turned, or this is the end of the stroke: the node is significant.
            AddSignificantNode(delta, HasDirectionChanged(Math.Abs(delta), overlap) || areaChangeOverThreshold, areaChangeOverThreshold);
        }

        _prevPrev = default;
        _prevPrevBounds = Rect.Empty;
    }

    /// <summary>Gets the change of direction at the previous node, and sets the direction of the stroke first when it is not known yet.</summary>
    /// <returns>The change of direction in degrees.</returns>
    private double GetDeltaFromLast()
    {
        if (DoubleUtil.IsExactlyEqual(_prevAngle, double.MinValue))
        {
            _prevAngle = GetAngleBetween(_prevPrev.Position, _prev.Position);
        }

        return GetAngleDeltaFromLast(_prev.Position, _current.Position, ref _prevAngle);
    }

    /// <summary>Determines whether the areas of the three nodes differ.</summary>
    /// <param name="prevArea">The area of the previous node.</param>
    /// <param name="currArea">The area of the current node.</param>
    /// <returns>Whether the previous node differs in area from the current node or from the node before it.</returns>
    private bool HasAreaChanged(double prevArea, double currArea) =>
        !(DoubleUtil.IsExactlyEqual(prevArea, currArea) && DoubleUtil.IsExactlyEqual(prevArea, GetArea(_prevPrevBounds)));

    /// <summary>Determines whether the stroke turned so much at the previous node that the nodes cannot be followed by the quads.</summary>
    /// <param name="absDelta">The size of the change of direction in degrees.</param>
    /// <param name="overlap">Whether the first and the current node overlap.</param>
    /// <returns>Whether the direction changed over the threshold that applies.</returns>
    private bool HasDirectionChanged(double absDelta, bool overlap)
    {
        if (absDelta > DirectionThreshold && absDelta < FullTurn - DirectionThreshold)
        {
            return true;
        }

        return overlap
            && !(_ignorePressure || DoubleUtil.IsExactlyEqual(_current.PressureFactor, 1F))
            && absDelta > OverlapDirectionThreshold
            && absDelta < FullTurn - OverlapDirectionThreshold;
    }

    /// <summary>Adds a significant node to the outline: it either ends the outline at the previous node or continues it.</summary>
    /// <param name="delta">The change of direction in degrees.</param>
    /// <param name="stopsOutline">Whether the outline stops at the previous node.</param>
    /// <param name="drawsPrevious">Whether the previous node is also drawn as a whole.</param>
    private void AddSignificantNode(double delta, bool stopsOutline, bool drawsPrevious)
    {
        if (stopsOutline)
        {
            // The outline stops at the previous node, because the stroke turned too much to follow with the quads.
            _prev.GetPointsAtEndOfSegment(_firstSide, _secondSide);
            RenderOutline(true);
            if (drawsPrevious)
            {
                _prev.GetContourPoints(_polyLine);
                AddFigure(_context, _polyLine, _prev.IsEllipse);
                _polyLine.Clear();
            }

            return;
        }

        _current.GetPointsAtMiddleSegment(_prev, delta, _firstSide, _secondSide, out var endSegment);
        if (endSegment)
        {
            // The sides of the quads do not meet, so the outline ends at the previous node.
            _prev.GetPointsAtEndOfSegment(_firstSide, _secondSide);
            RenderOutline(true);
        }
    }

    /// <summary>Starts a new outline at the previous node.</summary>
    /// <param name="overlap">Whether the first and the current node overlap.</param>
    private void StartOutline(bool overlap)
    {
        if (_calculateBounds)
        {
            _bounds.Union(_prevPrevBounds);
        }

        if (_isStartOfSegment && overlap)
        {
            // The first node is drawn as a whole to avoid artifacts.
            _prevPrev.GetContourPoints(_polyLine);
            AddFigure(_context, _polyLine, _prevPrev.IsEllipse);
            _polyLine.Clear();
        }

        _prev.GetPointsAtStartOfSegment(_firstSide, _secondSide);
        _isStartOfSegment = false;
    }

    /// <summary>Draws what is left after the last node was read.</summary>
    private void RenderRemainder()
    {
        if (_prevPrev.IsValid)
        {
            RenderRemainderOfRun();
            return;
        }

        if (!_prev.IsValid || !_current.IsValid)
        {
            return;
        }

        // The usual end of a stroke: the outline ends at the current node, or the last two nodes are drawn.
        if (_calculateBounds)
        {
            _bounds.Union(_prevBounds);
            _bounds.Union(_currentBounds);
        }

        if (_firstSide.Count == 0)
        {
            RenderTwoNodes(_prev, _prevBounds, _current, _currentBounds);
            return;
        }

        _current.GetPointsAtEndOfSegment(_firstSide, _secondSide);
        RenderOutline(false);
        if (FuzzyContains(_currentBounds, _prevBounds, JoinOverlapPercent) != RectCompareResult.NoIntersection)
        {
            // The last node is drawn as a whole to avoid artifacts.
            _current.GetContourPoints(_polyLine);
            AddFigure(_context, _polyLine, _current.IsEllipse);
        }
    }

    /// <summary>Draws the nodes that remain when the first node of a run was read, but the run was not completed.</summary>
    private void RenderRemainderOfRun()
    {
        if (!_prev.IsValid)
        {
            // There is a single node to draw.
            if (_calculateBounds)
            {
                _bounds.Union(_prevPrevBounds);
            }

            _prevPrev.GetContourPoints(_firstSide);
            AddFigure(_context, _firstSide, _prevPrev.IsEllipse);
            return;
        }

        if (_calculateBounds)
        {
            _bounds.Union(_prevPrevBounds);
            _bounds.Union(_prevBounds);
        }

        if (_firstSide.Count > 0)
        {
            // The current node was a duplicate, so the outline ends at the previous node.
            _prev.GetPointsAtEndOfSegment(_firstSide, _secondSide);
            RenderOutline(false);
            return;
        }

        RenderTwoNodes(_prevPrev, _prevPrevBounds, _prev, _prevBounds);
    }

    /// <summary>Draws two nodes, as two figures and the quad between them when they overlap, and as one outline when they do not.</summary>
    /// <param name="previous">The first node.</param>
    /// <param name="previousBounds">The bounds of the first node.</param>
    /// <param name="current">The second node.</param>
    /// <param name="currentBounds">The bounds of the second node.</param>
    private void RenderTwoNodes(in StrokeNode previous, Rect previousBounds, in StrokeNode current, Rect currentBounds)
    {
        if (FuzzyContains(previousBounds, currentBounds, JoinOverlapPercent) == RectCompareResult.NoIntersection)
        {
            // The nodes overlap by less than 70 percent, so one outline that follows both is safe.
            current.GetPointsAtStartOfSegment(_firstSide, _secondSide);
            current.GetPointsAtEndOfSegment(_firstSide, _secondSide);
            RenderOutline(false, current.IsEllipse);
            return;
        }

        previous.GetContourPoints(_firstSide);
        AddFigure(_context, _firstSide, previous.IsEllipse);
        var quad = current.GetConnectingQuad();
        if (!quad.IsEmpty)
        {
            _polyLine.Add(quad.A);
            _polyLine.Add(quad.B);
            _polyLine.Add(quad.C);
            _polyLine.Add(quad.D);
            AddFigure(_context, _polyLine, false);
        }

        current.GetContourPoints(_secondSide);
        AddFigure(_context, _secondSide, current.IsEllipse);
    }

    /// <summary>Draws the outline of the points of both sides, and optionally empties the buffers.</summary>
    /// <param name="clear">Whether the buffers are emptied.</param>
    private void RenderOutline(bool clear) => RenderOutline(clear, _isEllipse);

    /// <summary>Draws the outline of the points of both sides, and optionally empties the buffers.</summary>
    /// <param name="clear">Whether the buffers are emptied.</param>
    /// <param name="isEllipse">Whether the tip is an ellipse, which is drawn with arcs.</param>
    private void RenderOutline(bool clear, bool isEllipse)
    {
        // The second side was collected from the start to the end of the stroke, but is drawn back from its end.
        for (int i = 0, j = _secondSide.Count - 1; i < j; i++, j--)
        {
            (_secondSide[i], _secondSide[j]) = (_secondSide[j], _secondSide[i]);
        }

        if (isEllipse)
        {
            AddArcFigure(_context, _firstSide, _secondSide, _polyLine);
        }
        else if (_firstSide.Count > 0 && _secondSide.Count > 0)
        {
            AddPolylineFigure(_context, _firstSide, _secondSide);
        }

        if (clear)
        {
            _firstSide.Clear();
            _secondSide.Clear();
        }
    }
}

#nullable restore annotations
