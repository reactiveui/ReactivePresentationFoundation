// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StrokeRenderer.cs.
using System.Windows;
using System.Windows.Media;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Adds the nodes of a stroke to a stream geometry: the contour of a node where the stroke turns or changes size, and one ribbon of the quads that connect all nodes.</summary>
internal sealed class StrokeGeometryBuilder
{
    /// <summary>The angle in degrees that a turn must exceed to be a change of direction when the tip is turned by a general transform.</summary>
    private const double TransformedTipTolerance = 10;

    /// <summary>The angle in degrees that a turn must exceed to be a change of direction when the tip is small.</summary>
    private const double SmallTipTolerance = 45;

    /// <summary>The angle in degrees that a turn must exceed to be a change of direction when the tip is large.</summary>
    private const double LargeTipTolerance = 20;

    /// <summary>The size above which a tip is large.</summary>
    private const double LargeTipSize = 40;

    /// <summary>The smallest share of its area that the smaller of two neighbouring nodes may have before the nodes count as different sizes.</summary>
    private const double AreaChangeRatio = 0.70;

    /// <summary>The number of nodes at each end of the stroke that always get their contour drawn.</summary>
    private const int EdgeNodeCount = 2;

    /// <summary>The factor that makes the angle comparison ignore differences below a thousandth of a unit.</summary>
    private const double PositionScale = 1000;

    /// <summary>The number of degrees of a full turn.</summary>
    private const double FullTurn = 360;

    /// <summary>The number of degrees of a quarter turn.</summary>
    private const double QuarterTurn = 90;

    /// <summary>The number of degrees of three quarters of a turn.</summary>
    private const double ThreeQuarterTurn = 270;

    /// <summary>The number of degrees of half a turn.</summary>
    private const double HalfTurn = 180;

    /// <summary>The number of radians of a full turn.</summary>
    private const double FullTurnRadians = Math.PI * 2;

    /// <summary>The number of points that each node adds to the sides of the ribbon of connecting quads.</summary>
    private const int SidePointsPerNode = 2;

    /// <summary>Stores the context that the figures are written to.</summary>
    private readonly StreamGeometryContext _context;

    /// <summary>Stores whether the tip is turned by a transform that is not a scale.</summary>
    private readonly bool _generalTransform;

    /// <summary>Stores the first and second corner of every connecting quad.</summary>
    private readonly List<Point> _firstSide;

    /// <summary>Stores the fourth and third corner of every connecting quad.</summary>
    private readonly List<Point> _secondSide = [];

    /// <summary>Stores the buffer that the contour of a node is read into.</summary>
    private readonly List<Point> _contour = [];

    /// <summary>Stores the direction of the last segment in degrees.</summary>
    private double _lastAngle;

    /// <summary>Stores the bounds of the node that was added last.</summary>
    private Rect _lastRect = new(0, 0, 0, 0);

    /// <summary>Stores whether the contour of the node before the current one was drawn already.</summary>
    private bool _previousNodeRendered;

    /// <summary>Initializes a new instance of the <see cref="StrokeGeometryBuilder"/> class.</summary>
    /// <param name="context">The context that the figures are written to.</param>
    /// <param name="nodeCount">The number of nodes of the stroke.</param>
    /// <param name="generalTransform">Whether the tip is turned by a transform that is not a scale.</param>
    internal StrokeGeometryBuilder(StreamGeometryContext context, int nodeCount, bool generalTransform)
    {
        _context = context;
        _generalTransform = generalTransform;
        _firstSide = [with(nodeCount * SidePointsPerNode)];
    }

    /// <summary>Adds a node, and finishes the ribbon when it is the last node.</summary>
    /// <param name="node">The node to add.</param>
    /// <param name="index">The index of the node.</param>
    /// <param name="count">The number of nodes of the stroke.</param>
    /// <returns>The bounds of the node.</returns>
    internal Rect AddNode(in StrokeNode node, int index, int count)
    {
        var nodeBounds = node.GetBounds();
        var delta = Math.Abs(GetAngleDeltaFromLast(node.PreviousPosition, node.Position, ref _lastAngle));
        var tolerance = GetAngleTolerance(nodeBounds);
        var directionChanged = delta > tolerance && delta < FullTurn - tolerance;
        var sizeChanged = HasSizeChanged(nodeBounds);
        _lastRect = nodeBounds;
        if (index < EdgeNodeCount || index >= count - EdgeNodeCount || directionChanged || sizeChanged)
        {
            AddContours(node, directionChanged && index >= EdgeNodeCount && index < count - 1);
        }

        if (!directionChanged)
        {
            _previousNodeRendered = false;
        }

        AddConnectingQuad(node);
        if (node.IsLastNode)
        {
            FlushRibbon();
        }

        return nodeBounds;
    }

    /// <summary>Gets the signed change of direction from the last segment to the segment between two positions.</summary>
    /// <param name="previousPosition">The position the segment starts at.</param>
    /// <param name="currentPosition">The position the segment ends at.</param>
    /// <param name="lastAngle">The direction of the last segment, which becomes the direction of this segment.</param>
    /// <returns>The change of direction in degrees, or zero when the segment is shorter than a thousandth of a unit.</returns>
    private static double GetAngleDeltaFromLast(Point previousPosition, Point currentPosition, ref double lastAngle)
    {
        if (IsTooShort(previousPosition, currentPosition))
        {
            return 0;
        }

        var angle = GetAngleBetween(previousPosition, currentPosition);
        var delta = lastAngle - angle + GetWrapOffset(lastAngle, angle);
        lastAngle = angle;
        return delta;
    }

    /// <summary>Gets the correction that makes the difference of two directions the short way round when the turn crosses the horizontal axis.</summary>
    /// <param name="lastAngle">The direction of the last segment in degrees.</param>
    /// <param name="angle">The direction of the new segment in degrees.</param>
    /// <returns>Minus a full turn, a full turn, or zero.</returns>
    private static double GetWrapOffset(double lastAngle, double angle)
    {
        if (lastAngle >= ThreeQuarterTurn && angle <= QuarterTurn)
        {
            return -FullTurn;
        }

        return lastAngle <= QuarterTurn && angle >= ThreeQuarterTurn ? FullTurn : 0;
    }

    /// <summary>Gets the direction of the segment between two positions, counted clockwise from the horizontal axis.</summary>
    /// <param name="previousPosition">The position the segment starts at.</param>
    /// <param name="currentPosition">The position the segment ends at.</param>
    /// <returns>The direction in degrees from zero up to but excluding 360, or zero when the segment is shorter than a thousandth of a unit.</returns>
    private static double GetAngleBetween(Point previousPosition, Point currentPosition)
    {
        if (IsTooShort(previousPosition, currentPosition))
        {
            return 0;
        }

        var radians = Math.Atan2((currentPosition.Y * PositionScale) - (previousPosition.Y * PositionScale), (currentPosition.X * PositionScale) - (previousPosition.X * PositionScale));
        if (radians < 0)
        {
            radians += FullTurnRadians;
        }

        return radians * HalfTurn / Math.PI;
    }

    /// <summary>Determines whether two positions differ by less than a thousandth of a unit on both axes.</summary>
    /// <param name="previousPosition">The first position.</param>
    /// <param name="currentPosition">The second position.</param>
    /// <returns>Whether the segment between the positions is too short to have a direction.</returns>
    private static bool IsTooShort(Point previousPosition, Point currentPosition) =>
        (long)((currentPosition.X * PositionScale) - (previousPosition.X * PositionScale)) == 0
        && (long)((currentPosition.Y * PositionScale) - (previousPosition.Y * PositionScale)) == 0;

    /// <summary>Gets the angle that a turn must exceed to count as a change of direction.</summary>
    /// <param name="nodeBounds">The bounds of the node.</param>
    /// <returns>The angle in degrees.</returns>
    private double GetAngleTolerance(Rect nodeBounds)
    {
        if (_generalTransform)
        {
            return TransformedTipTolerance;
        }

        return nodeBounds.Height > LargeTipSize || nodeBounds.Width > LargeTipSize ? LargeTipTolerance : SmallTipTolerance;
    }

    /// <summary>Determines whether a node is much smaller or larger than the node before it.</summary>
    /// <param name="nodeBounds">The bounds of the node.</param>
    /// <returns>Whether the areas of the nodes differ by more than the permitted ratio.</returns>
    private bool HasSizeChanged(Rect nodeBounds)
    {
        var previousArea = _lastRect.Height * _lastRect.Width;
        var currentArea = nodeBounds.Height * nodeBounds.Width;
        return Math.Min(previousArea, currentArea) / Math.Max(previousArea, currentArea) <= AreaChangeRatio;
    }

    /// <summary>Adds the contour of a node, and the contour of the node before it when the stroke turns there.</summary>
    /// <param name="node">The node.</param>
    /// <param name="includePrevious">Whether the contour of the previous node is added too, when it was not added yet.</param>
    private void AddContours(in StrokeNode node, bool includePrevious)
    {
        if (includePrevious && !_previousNodeRendered)
        {
            _contour.Clear();
            node.GetPreviousContourPoints(_contour);
            AddFigure(_contour, node.IsEllipse);
            _previousNodeRendered = true;
        }

        _contour.Clear();
        node.GetContourPoints(_contour);
        AddFigure(_contour, node.IsEllipse);
    }

    /// <summary>Adds the quad that connects a node to its predecessor to the ribbon.</summary>
    /// <param name="node">The node.</param>
    private void AddConnectingQuad(in StrokeNode node)
    {
        var quad = node.GetConnectingQuad();
        if (quad.IsEmpty)
        {
            return;
        }

        _firstSide.Add(quad.A);
        _firstSide.Add(quad.B);
        _secondSide.Add(quad.D);
        _secondSide.Add(quad.C);
    }

    /// <summary>Adds the ribbon of all connecting quads as one figure, which follows the first side forwards and the second side backwards.</summary>
    private void FlushRibbon()
    {
        if (_firstSide.Count == 0)
        {
            return;
        }

        _secondSide.Reverse();
        _firstSide.AddRange(_secondSide);
        AddFigure(_firstSide, false);
    }

    /// <summary>Adds a closed figure that follows points.</summary>
    /// <param name="points">The points of the figure, of which the last one is where the figure starts.</param>
    /// <param name="isBezierFigure">Whether the points are the control points of Bezier curves instead of the corners of a polygon.</param>
    private void AddFigure(List<Point> points, bool isBezierFigure)
    {
        _context.BeginFigure(points[^1], true, true);
        if (isBezierFigure)
        {
            _context.PolyBezierTo(points, true, true);
            return;
        }

        _context.PolyLineTo(points, true, true);
    }
}

#nullable restore annotations
