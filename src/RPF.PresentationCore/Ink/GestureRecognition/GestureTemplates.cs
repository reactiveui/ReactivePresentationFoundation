// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>The templates of the gestures that the managed recognizer matches by shape. Each template is built once, on first use, and never changes.</summary>
internal static class GestureTemplates
{
    /// <summary>The number of starting points of a polygon.</summary>
    private const int PolygonStarts = 24;

    /// <summary>The number of starting points of a star.</summary>
    private const int StarStarts = 20;

    /// <summary>The number of starting points of a circle or a spiral.</summary>
    private const int RoundStarts = 64;

    /// <summary>The number of corners of a star.</summary>
    private const int StarCorners = 5;

    /// <summary>The number of positions on the outline of a circle.</summary>
    private const int CirclePositions = 96;

    /// <summary>The number of positions on a semicircle.</summary>
    private const int ArcPositions = 32;

    /// <summary>The number of positions along a stroke that makes a loop, for each full turn of the loop.</summary>
    private const int LoopPositions = 64;

    /// <summary>The radius of a circle in the unit square.</summary>
    private const double Radius = 0.5;

    /// <summary>The share of its radius that the second circle of a double circle is smaller than the first at the end of the stroke.</summary>
    private const double SpiralShrink = 0.12;

    /// <summary>The depth of the loop of a curlicue, as a multiple of the advance of the stroke for each radian.</summary>
    private const double LoopDepth = 1.8;

    /// <summary>The angle at which the parameter of a curlicue starts.</summary>
    private const double CurlicueStart = -Math.PI;

    /// <summary>The angle in radians of one full turn.</summary>
    private const double FullTurn = 2 * Math.PI;

    /// <summary>The angle in radians of two full turns.</summary>
    private const double TwoTurns = 4 * Math.PI;

    /// <summary>The number of directions a closed shape is drawn in.</summary>
    private const int Directions = 2;

    /// <summary>The number of variants of a curlicue: with the loop above or below the stroke, and going either way.</summary>
    private const int CurlicueVariants = 4;

    /// <summary>The bit of a curlicue variant that mirrors it horizontally.</summary>
    private const int MirrorHorizontal = 1;

    /// <summary>The bit of a curlicue variant that mirrors it vertically.</summary>
    private const int MirrorVertical = 2;

    /// <summary>The number of positions of a path that goes twice around a circle.</summary>
    private const int SpiralPositions = (CirclePositions * 2) + 1;

    /// <summary>The number of turns of the loops of a double curlicue.</summary>
    private const double DoubleLoopTurns = 2;

    /// <summary>The angle in radians of the first corner of a star, which points up.</summary>
    private const double StarStartAngle = -Math.PI / 2;

    /// <summary>The distance in corners between two corners of a star that are joined.</summary>
    private const int StarStep = 2;

    /// <summary>The lowest ratio of width to height of a square or a circle.</summary>
    private const double RoundMinAspect = 0.5;

    /// <summary>The highest ratio of width to height of a square or a circle.</summary>
    private const double RoundMaxAspect = 2;

    /// <summary>The lowest ratio of width to height of a triangle.</summary>
    private const double TriangleMinAspect = 0.45;

    /// <summary>The highest ratio of width to height of a triangle.</summary>
    private const double TriangleMaxAspect = 2.2;

    /// <summary>The lowest ratio of width to height of a star.</summary>
    private const double StarMinAspect = 0.7;

    /// <summary>The highest ratio of width to height of a star.</summary>
    private const double StarMaxAspect = 1.45;

    /// <summary>The lowest ratio of width to height of a semicircle.</summary>
    private const double SemicircleMinAspect = 1;

    /// <summary>The highest ratio of width to height of a semicircle.</summary>
    private const double SemicircleMaxAspect = 4;

    /// <summary>The lowest ratio of width to height of a curlicue.</summary>
    private const double CurlicueMinAspect = 1;

    /// <summary>The highest ratio of width to height of a curlicue.</summary>
    private const double CurlicueMaxAspect = 4.5;

    /// <summary>The lowest ratio of width to height of a double curlicue.</summary>
    private const double DoubleCurlicueMinAspect = 2;

    /// <summary>The highest ratio of width to height of a double curlicue.</summary>
    private const double DoubleCurlicueMaxAspect = 9;

    /// <summary>The lowest ratio of the longer side to the shorter side of an arrow.</summary>
    private const double ArrowMinAspect = 1.1;

    /// <summary>The highest ratio of the longer side to the shorter side of an arrow.</summary>
    private const double ArrowMaxAspect = 6;

    /// <summary>The corners of a triangle that points up.</summary>
    private static readonly double[] TriangleUp = [0.5, 0, 1, 1, 0, 1];

    /// <summary>The corners of a triangle that points down.</summary>
    private static readonly double[] TriangleDown = [0, 0, 1, 0, 0.5, 1];

    /// <summary>The corners of a square, clockwise from the top left.</summary>
    private static readonly double[] Square = [0, 0, 1, 0, 1, 1, 0, 1];

    /// <summary>The path of an arrow that points right: the shaft to the tip, then back along one side of the head and to the tip again, then back along the other side.</summary>
    private static readonly double[] ArrowRightPath = [0, 0.5, 1, 0.5, 0.7, 0.25, 1, 0.5, 0.7, 0.75];

    /// <summary>The path of an arrow that points right, with the other side of the head drawn first.</summary>
    private static readonly double[] ArrowRightSwapped = [0, 0.5, 1, 0.5, 0.7, 0.75, 1, 0.5, 0.7, 0.25];

    /// <summary>Gets the templates.</summary>
    internal static GestureTemplate[] All { get; } = Build();

    /// <summary>Builds every template.</summary>
    /// <returns>The templates.</returns>
    private static GestureTemplate[] Build() =>
    [
        Polygons(ApplicationGesture.Triangle, [TriangleUp, TriangleDown], TriangleMinAspect, TriangleMaxAspect, false),
        Polygons(ApplicationGesture.Square, [Square], RoundMinAspect, RoundMaxAspect, true),
        Star(),
        Circle(),
        DoubleCircle(),
        Semicircle(ApplicationGesture.SemicircleLeft, false),
        Semicircle(ApplicationGesture.SemicircleRight, true),
        Curlicue(ApplicationGesture.Curlicue, 1, CurlicueMinAspect, CurlicueMaxAspect),
        Curlicue(ApplicationGesture.DoubleCurlicue, DoubleLoopTurns, DoubleCurlicueMinAspect, DoubleCurlicueMaxAspect),
        Arrow(ApplicationGesture.ArrowUp, GestureDirection.Up),
        Arrow(ApplicationGesture.ArrowDown, GestureDirection.Down),
        Arrow(ApplicationGesture.ArrowLeft, GestureDirection.Left),
        Arrow(ApplicationGesture.ArrowRight, GestureDirection.Right),
    ];

    /// <summary>Builds the template of a polygon that is drawn in one stroke, or in two when it is a square.</summary>
    /// <param name="gesture">The gesture.</param>
    /// <param name="outlines">The corners of each orientation of the polygon, as flat pairs of coordinates.</param>
    /// <param name="minAspect">The lowest ratio of width to height.</param>
    /// <param name="maxAspect">The highest ratio of width to height.</param>
    /// <param name="allowsTwoStrokes">Whether the polygon can be drawn in two strokes.</param>
    /// <returns>The template.</returns>
    private static GestureTemplate Polygons(ApplicationGesture gesture, double[][] outlines, double minAspect, double maxAspect, bool allowsTwoStrokes)
    {
        var variants = new List<GesturePoint[]>();
        foreach (var outline in outlines)
        {
            variants.AddRange(GestureTemplateBuilder.RingVariants(GestureTemplateBuilder.Polyline(outline), PolygonStarts));
        }

        return new(gesture, variants.ToArray(), true, minAspect, maxAspect, allowsTwoStrokes);
    }

    /// <summary>Builds the template of a five pointed star drawn in one stroke.</summary>
    /// <returns>The template.</returns>
    private static GestureTemplate Star()
    {
        var pentagon = new GesturePoint[StarCorners];
        for (var index = 0; index < StarCorners; index++)
        {
            var angle = StarStartAngle + (index * FullTurn / StarCorners);
            pentagon[index] = new(Math.Cos(angle), Math.Sin(angle));
        }

        var ring = new GesturePoint[StarCorners];
        for (var index = 0; index < StarCorners; index++)
        {
            ring[index] = pentagon[index * StarStep % StarCorners];
        }

        return new(ApplicationGesture.Star, GestureTemplateBuilder.RingVariants(ring, StarStarts), true, StarMinAspect, StarMaxAspect, false);
    }

    /// <summary>Builds the template of a circle drawn in one stroke.</summary>
    /// <returns>The template.</returns>
    private static GestureTemplate Circle()
    {
        var ring = new GesturePoint[CirclePositions];
        for (var index = 0; index < CirclePositions; index++)
        {
            var angle = index * FullTurn / CirclePositions;
            ring[index] = new(Radius + (Radius * Math.Cos(angle)), Radius + (Radius * Math.Sin(angle)));
        }

        return new(ApplicationGesture.Circle, GestureTemplateBuilder.RingVariants(ring, RoundStarts), true, RoundMinAspect, RoundMaxAspect, false);
    }

    /// <summary>Builds the template of two overlapping circles drawn in one stroke.</summary>
    /// <returns>The template.</returns>
    private static GestureTemplate DoubleCircle()
    {
        var variants = new GesturePoint[RoundStarts * Directions][];
        for (var start = 0; start < RoundStarts; start++)
        {
            var phase = start * FullTurn / RoundStarts;
            variants[start] = GestureTemplateBuilder.Sample(Spiral(phase, 1));
            variants[RoundStarts + start] = GestureTemplateBuilder.Sample(Spiral(phase, -1));
        }

        return new(ApplicationGesture.DoubleCircle, variants, true, RoundMinAspect, RoundMaxAspect, false);
    }

    /// <summary>Creates a path that goes twice around a circle, slightly inside the first turn on the second.</summary>
    /// <param name="phase">The angle in radians at which the path starts.</param>
    /// <param name="direction">One for clockwise on a screen, minus one for counterclockwise.</param>
    /// <returns>The path.</returns>
    private static GesturePoint[] Spiral(double phase, int direction)
    {
        var path = new GesturePoint[SpiralPositions];
        for (var index = 0; index < SpiralPositions; index++)
        {
            var progress = index / (double)(SpiralPositions - 1);
            var angle = phase + (direction * progress * TwoTurns);
            var radius = Radius * (1 - (SpiralShrink * progress));
            path[index] = new(Radius + (radius * Math.Cos(angle)), Radius + (radius * Math.Sin(angle)));
        }

        return path;
    }

    /// <summary>Builds the template of a semicircle that is drawn from one end to the other. The ends are on the same level and the arch can bulge up or down.</summary>
    /// <param name="gesture">The gesture.</param>
    /// <param name="fromRight">Whether the stroke starts at the right end.</param>
    /// <returns>The template.</returns>
    private static GestureTemplate Semicircle(ApplicationGesture gesture, bool fromRight)
    {
        var up = new GesturePoint[ArcPositions + 1];
        var down = new GesturePoint[ArcPositions + 1];
        for (var index = 0; index <= ArcPositions; index++)
        {
            var angle = index * Math.PI / ArcPositions;
            var x = Radius - (Radius * Math.Cos(angle));
            up[index] = new(x, 1 - Math.Sin(angle));
            down[index] = new(x, Math.Sin(angle));
        }

        var variants = fromRight
            ? new[] { GestureTemplateBuilder.Sample(GestureTemplateBuilder.Reverse(up)), GestureTemplateBuilder.Sample(GestureTemplateBuilder.Reverse(down)) }
            : new[] { GestureTemplateBuilder.Sample(up), GestureTemplateBuilder.Sample(down) };
        return new(gesture, variants, false, SemicircleMinAspect, SemicircleMaxAspect, false);
    }

    /// <summary>Builds the template of a loop, or of two loops, in a stroke that advances while it loops. The loop can be above or below the stroke and the stroke can go either way.</summary>
    /// <param name="gesture">The gesture.</param>
    /// <param name="loops">The number of loops.</param>
    /// <param name="minAspect">The lowest ratio of width to height.</param>
    /// <param name="maxAspect">The highest ratio of width to height.</param>
    /// <returns>The template.</returns>
    private static GestureTemplate Curlicue(ApplicationGesture gesture, double loops, double minAspect, double maxAspect)
    {
        var steps = (int)(loops * LoopPositions);
        var to = CurlicueStart + (loops * FullTurn);
        var variants = new GesturePoint[CurlicueVariants][];
        for (var variant = 0; variant < variants.Length; variant++)
        {
            var path = new GesturePoint[steps + 1];
            for (var index = 0; index <= steps; index++)
            {
                var t = CurlicueStart + ((to - CurlicueStart) * index / steps);
                var x = t - (LoopDepth * Math.Sin(t));
                var y = -LoopDepth * Math.Cos(t);
                path[index] = new((variant & MirrorHorizontal) == 0 ? x : -x, (variant & MirrorVertical) == 0 ? y : -y);
            }

            variants[variant] = GestureTemplateBuilder.Sample(path);
        }

        return new(gesture, variants, false, minAspect, maxAspect, false);
    }

    /// <summary>Builds the template of an arrow, drawn in one stroke or in two: the shaft, then the head.</summary>
    /// <param name="gesture">The gesture.</param>
    /// <param name="direction">The direction the arrow points to.</param>
    /// <returns>The template.</returns>
    private static GestureTemplate Arrow(ApplicationGesture gesture, GestureDirection direction)
    {
        var variants = new[]
        {
            GestureTemplateBuilder.Sample(Orient(ArrowRightPath, direction)),
            GestureTemplateBuilder.Sample(Orient(ArrowRightSwapped, direction)),
        };
        var vertical = GestureGeometry.IsVertical(direction);
        return new(gesture, variants, false, vertical ? 1 / ArrowMaxAspect : ArrowMinAspect, vertical ? 1 / ArrowMinAspect : ArrowMaxAspect, true);
    }

    /// <summary>Turns a path of an arrow that points right so that it points in a direction.</summary>
    /// <param name="rightPath">The flat coordinates of the path of an arrow that points right.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The turned path.</returns>
    private static GesturePoint[] Orient(double[] rightPath, GestureDirection direction)
    {
        var path = GestureTemplateBuilder.Polyline(rightPath);
        for (var index = 0; index < path.Length; index++)
        {
            var point = path[index];
            path[index] = direction switch
            {
                GestureDirection.Left => new(1 - point.X, point.Y),
                GestureDirection.Down => new(point.Y, point.X),
                GestureDirection.Up => new(point.Y, 1 - point.X),
                _ => point,
            };
        }

        return path;
    }
}
