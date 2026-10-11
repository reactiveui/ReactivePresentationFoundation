// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Ink/LassoSelectionBehavior.cs.
using System.Runtime.InteropServices;

namespace System.Windows.Controls;

/// <summary>Finds the children of an ink canvas that a lasso encloses by testing a grid of points over each child against the lasso.</summary>
internal sealed class InkCanvasLassoElementHitTester
{
    /// <summary>The percentage of the grid points of an element that have to be inside the lasso.</summary>
    internal const int PercentIntersectForElements = 60;

    /// <summary>The largest distance between two grid points.</summary>
    private const double MaxThreshold = 50;

    /// <summary>The smallest distance between two grid points.</summary>
    private const double MinThreshold = 15;

    /// <summary>The fraction of the size of an element that is the distance between two grid points.</summary>
    private const double GridFraction = 0.25;

    /// <summary>The fraction of an extent that is its middle.</summary>
    private const double Middle = 0.5;

    /// <summary>The initial capacity of the list of grid points.</summary>
    private const int InitialCapacity = 4;

    /// <summary>The horizontal distance at which two grid points are close enough.</summary>
    private double _horizontalGap;

    /// <summary>The vertical distance at which two grid points are close enough.</summary>
    private double _verticalGap;

    /// <summary>Finds the children that are inside a lasso.</summary>
    /// <param name="canvas">The inner canvas that hosts the children.</param>
    /// <param name="lasso">The lasso.</param>
    /// <returns>The enclosed children.</returns>
    internal static List<UIElement> HitTestForElements(InkCanvasInnerCanvas canvas, InkCanvasLassoHelper lasso)
    {
        List<UIElement> selected = [];
        var tester = new InkCanvasLassoElementHitTester();
        foreach (UIElement element in canvas.InternalChildren)
        {
            if (element is null || !TryGetCorners(canvas, element, out var corners))
            {
                continue;
            }

            if (lasso.ArePointsInLasso(tester.GeneratePointGrid(corners), PercentIntersectForElements))
            {
                selected.Add(element);
            }
        }

        return selected;
    }

    /// <summary>Gets the corners of an element in the coordinates of the canvas.</summary>
    /// <param name="canvas">The inner canvas.</param>
    /// <param name="element">The element.</param>
    /// <param name="corners">The upper left, upper right, lower left and lower right corners.</param>
    /// <returns><see langword="false"/> when the element is not visible.</returns>
    private static bool TryGetCorners(InkCanvasInnerCanvas canvas, UIElement element, out (Point UpperLeft, Point UpperRight, Point LowerLeft, Point LowerRight) corners)
    {
        corners = default;
        if (element.Visibility != Visibility.Visible)
        {
            return false;
        }

        var transform = element.TransformToAncestor(canvas);
        var size = element.RenderSize;
        _ = transform.TryTransform(new(0, 0), out corners.UpperLeft);
        _ = transform.TryTransform(new(size.Width, 0), out corners.UpperRight);
        _ = transform.TryTransform(new(0, size.Height), out corners.LowerLeft);
        _ = transform.TryTransform(new(size.Width, size.Height), out corners.LowerRight);
        return true;
    }

    /// <summary>Gets the point between two points.</summary>
    /// <param name="point1">The first point.</param>
    /// <param name="point2">The second point.</param>
    /// <returns>The middle.</returns>
    private static Point GeneratePointBetweenPoints(Point point1, Point point2) => new(
        Math.Min(point1.X, point2.X) + (Math.Abs(point1.X - point2.X) * Middle),
        Math.Min(point1.Y, point2.Y) + (Math.Abs(point1.Y - point2.Y) * Middle));

    /// <summary>Clamps a grid distance.</summary>
    /// <param name="extent">The extent of the element.</param>
    /// <returns>A quarter of the extent between the thresholds.</returns>
    private static double GridDistance(double extent) => Math.Clamp(Math.Abs(extent) * GridFraction, MinThreshold, MaxThreshold);

    /// <summary>Generates the points that are tested: the corners, the points along the top and bottom edges and a grid between them.</summary>
    /// <param name="corners">The corners of the element.</param>
    /// <returns>The points.</returns>
    private ReadOnlySpan<Point> GeneratePointGrid((Point UpperLeft, Point UpperRight, Point LowerLeft, Point LowerRight) corners)
    {
        _horizontalGap = GridDistance(corners.UpperLeft.X - corners.UpperRight.X);
        _verticalGap = GridDistance(corners.UpperLeft.Y - corners.LowerLeft.Y);
        List<Point> points = [with(InitialCapacity), corners.UpperLeft, corners.UpperRight];
        FillInPoints(points, corners.UpperLeft, corners.UpperRight);
        points.Add(corners.LowerLeft);
        points.Add(corners.LowerRight);
        FillInPoints(points, corners.LowerLeft, corners.LowerRight);
        FillInGrid(points, corners.UpperLeft, corners.UpperRight, corners.LowerRight, corners.LowerLeft);
        return CollectionsMarshal.AsSpan(points);
    }

    /// <summary>Adds the points between two points until they are close enough.</summary>
    /// <param name="points">The points.</param>
    /// <param name="point1">The first point.</param>
    /// <param name="point2">The second point.</param>
    private void FillInPoints(List<Point> points, Point point1, Point point2)
    {
        if (PointsAreCloseEnough(point1, point2))
        {
            return;
        }

        var middle = GeneratePointBetweenPoints(point1, point2);
        points.Add(middle);
        if (!PointsAreCloseEnough(point1, middle))
        {
            FillInPoints(points, point1, middle);
        }

        if (PointsAreCloseEnough(middle, point2))
        {
            return;
        }

        FillInPoints(points, middle, point2);
    }

    /// <summary>Adds the rows of points between the top and the bottom edge.</summary>
    /// <param name="points">The points.</param>
    /// <param name="upperLeft">The upper left corner.</param>
    /// <param name="upperRight">The upper right corner.</param>
    /// <param name="lowerRight">The lower right corner.</param>
    /// <param name="lowerLeft">The lower left corner.</param>
    private void FillInGrid(List<Point> points, Point upperLeft, Point upperRight, Point lowerRight, Point lowerLeft)
    {
        if (PointsAreCloseEnough(upperLeft, lowerLeft))
        {
            return;
        }

        var middleLeft = GeneratePointBetweenPoints(upperLeft, lowerLeft);
        var middleRight = GeneratePointBetweenPoints(upperRight, lowerRight);
        points.Add(middleLeft);
        points.Add(middleRight);
        FillInPoints(points, middleLeft, middleRight);
        if (!PointsAreCloseEnough(upperLeft, middleLeft))
        {
            FillInGrid(points, upperLeft, upperRight, middleRight, middleLeft);
        }

        if (PointsAreCloseEnough(middleLeft, lowerLeft))
        {
            return;
        }

        FillInGrid(points, middleLeft, middleRight, lowerRight, lowerLeft);
    }

    /// <summary>Determines whether two points are closer than the grid distance.</summary>
    /// <param name="point1">The first point.</param>
    /// <param name="point2">The second point.</param>
    /// <returns><see langword="true"/> when no more points are needed between them.</returns>
    private bool PointsAreCloseEnough(Point point1, Point point2)
    {
        var x = point1.X - point2.X;
        var y = point1.Y - point2.Y;
        return x < _horizontalGap && x > -_horizontalGap && y < _verticalGap && y > -_verticalGap;
    }
}
