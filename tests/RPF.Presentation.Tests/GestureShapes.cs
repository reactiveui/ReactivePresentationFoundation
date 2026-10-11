// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;

namespace RPF.Presentation.Tests;

/// <summary>Synthetic strokes of the application gestures, in device independent units with the vertical axis pointing down. The shapes are about a hundred units wide.</summary>
internal static class GestureShapes
{
    /// <summary>The number of two, for pairs of coordinates, two turns and two strokes.</summary>
    private const int Pair = 2;

    /// <summary>The number of degrees in half a turn.</summary>
    private const double HalfTurn = 180;

    /// <summary>The number of positions of a circle that is open by two fifths.</summary>
    private const int OpenPositions = 43;

    /// <summary>The phase step of the shake along the horizontal axis.</summary>
    private const double PhaseX = 2.1;

    /// <summary>The phase step of the shake along the vertical axis.</summary>
    private const double PhaseY = 3.7;

    /// <summary>The phase step of the shake from one stroke to the next.</summary>
    private const double PhaseStroke = 1.3;

    /// <summary>The distance between two positions of a stroke that is drawn along straight legs.</summary>
    private const double Step = 4;

    /// <summary>The radius of a circle and the half width of the shapes that are drawn round the centre.</summary>
    private const double Radius = 50;

    /// <summary>The centre of the shapes that are drawn round a centre, in both directions.</summary>
    private const double Center = 50;

    /// <summary>The number of positions in one turn of a circle.</summary>
    private const int TurnPositions = 72;

    /// <summary>The number of degrees in a turn.</summary>
    private const double FullTurn = 360;

    /// <summary>The angle of the top of a circle, where a stroke starts.</summary>
    private const double TopAngle = -90;

    /// <summary>The share of the radius that the second turn of a double circle is smaller than the first.</summary>
    private const double TurnShrink = 2;

    /// <summary>The number of positions of a half circle.</summary>
    private const int ArcPositions = 24;

    /// <summary>The number of corners of a star.</summary>
    private const int StarCorners = 5;

    /// <summary>The scale of the loops of a curlicue.</summary>
    private const double LoopScale = 12;

    /// <summary>The depth of the loops of a curlicue.</summary>
    private const double LoopDepth = 1.8;

    /// <summary>The number of positions in a turn of the loop of a curlicue.</summary>
    private const int LoopPositions = 48;

    /// <summary>The up stroke.</summary>
    private static readonly double[] UpPath = [50, 100, 50, 0];

    /// <summary>The down stroke.</summary>
    private static readonly double[] DownPath = [50, 0, 50, 100];

    /// <summary>The left stroke.</summary>
    private static readonly double[] LeftPath = [100, 50, 0, 50];

    /// <summary>The right stroke.</summary>
    private static readonly double[] RightPath = [0, 50, 100, 50];

    /// <summary>The up stroke followed by the down stroke next to it.</summary>
    private static readonly double[] UpDownPath = [50, 100, 50, 0, 56, 100];

    /// <summary>The down stroke followed by the up stroke next to it.</summary>
    private static readonly double[] DownUpPath = [50, 0, 50, 100, 56, 0];

    /// <summary>The left stroke followed by the right stroke next to it.</summary>
    private static readonly double[] LeftRightPath = [100, 50, 0, 50, 100, 56];

    /// <summary>The right stroke followed by the left stroke next to it.</summary>
    private static readonly double[] RightLeftPath = [0, 50, 100, 50, 0, 56];

    /// <summary>Up, then left, with legs of the same length.</summary>
    private static readonly double[] UpLeftPath = [100, 100, 100, 0, 0, 0];

    /// <summary>Up, then right, with legs of the same length.</summary>
    private static readonly double[] UpRightPath = [0, 100, 0, 0, 100, 0];

    /// <summary>Down, then left, with legs of the same length.</summary>
    private static readonly double[] DownLeftPath = [100, 0, 100, 100, 0, 100];

    /// <summary>Down, then right, with legs of the same length.</summary>
    private static readonly double[] DownRightPath = [0, 0, 0, 100, 100, 100];

    /// <summary>Left, then up, with legs of the same length.</summary>
    private static readonly double[] LeftUpPath = [100, 100, 0, 100, 0, 0];

    /// <summary>Left, then down, with legs of the same length.</summary>
    private static readonly double[] LeftDownPath = [100, 0, 0, 0, 0, 100];

    /// <summary>Right, then up, with legs of the same length.</summary>
    private static readonly double[] RightUpPath = [0, 100, 100, 100, 100, 0];

    /// <summary>Right, then down, with legs of the same length.</summary>
    private static readonly double[] RightDownPath = [0, 0, 100, 0, 100, 100];

    /// <summary>Up, then left for twice the length.</summary>
    private static readonly double[] UpLeftLongPath = [100, 100, 100, 50, 0, 50];

    /// <summary>Up, then right for twice the length.</summary>
    private static readonly double[] UpRightLongPath = [0, 100, 0, 50, 100, 50];

    /// <summary>Down, then left for twice the length.</summary>
    private static readonly double[] DownLeftLongPath = [100, 0, 100, 50, 0, 50];

    /// <summary>Down, then right for twice the length.</summary>
    private static readonly double[] DownRightLongPath = [0, 0, 0, 50, 100, 50];

    /// <summary>A chevron that points up.</summary>
    private static readonly double[] ChevronUpPath = [0, 60, 30, 0, 60, 60];

    /// <summary>A chevron that points down.</summary>
    private static readonly double[] ChevronDownPath = [0, 0, 30, 60, 60, 0];

    /// <summary>A chevron that points left.</summary>
    private static readonly double[] ChevronLeftPath = [60, 0, 0, 30, 60, 60];

    /// <summary>A chevron that points right.</summary>
    private static readonly double[] ChevronRightPath = [0, 0, 60, 30, 0, 60];

    /// <summary>A short stroke down to the right and a stroke up to the right that is about twice as long.</summary>
    private static readonly double[] CheckPath = [0, 45, 25, 80, 110, 0];

    /// <summary>A zigzag of six legs.</summary>
    private static readonly double[] ScratchOutPath = [0, 0, 100, 8, 0, 16, 100, 24, 0, 32, 100, 40, 0, 48];

    /// <summary>A tap: one position.</summary>
    private static readonly double[] TapPath = [50, 50];

    /// <summary>The position of the second tap of a double tap.</summary>
    private static readonly double[] SecondTapPath = [55, 52];

    /// <summary>The line of an exclamation mark.</summary>
    private static readonly double[] ExclamationLinePath = [50, 0, 50, 80];

    /// <summary>The dot of an exclamation mark.</summary>
    private static readonly double[] ExclamationDotPath = [50, 95];

    /// <summary>A triangle that points up, drawn from its top corner.</summary>
    private static readonly double[] TrianglePath = [50, 0, 100, 100, 0, 100, 50, 0];

    /// <summary>A square drawn from its top left corner.</summary>
    private static readonly double[] SquarePath = [0, 0, 100, 0, 100, 100, 0, 100, 0, 0];

    /// <summary>Three sides of a square.</summary>
    private static readonly double[] SquareThreeSides = [0, 0, 100, 0, 100, 100, 0, 100];

    /// <summary>The remaining side of a square, drawn after the three sides.</summary>
    private static readonly double[] SquareLastSide = [0, 100, 0, 0];

    /// <summary>The order in which the corners of a five pointed star are joined.</summary>
    private static readonly int[] StarOrder = [0, 2, 4, 1, 3, 0];

    /// <summary>An arrow that points right: the shaft, then the two sides of the head.</summary>
    private static readonly double[] ArrowRightPath = [0, 50, 100, 50, 70, 25, 100, 50, 70, 75];

    /// <summary>An arrow that points left.</summary>
    private static readonly double[] ArrowLeftPath = [100, 50, 0, 50, 30, 25, 0, 50, 30, 75];

    /// <summary>An arrow that points up.</summary>
    private static readonly double[] ArrowUpPath = [50, 100, 50, 0, 25, 30, 50, 0, 75, 30];

    /// <summary>An arrow that points down.</summary>
    private static readonly double[] ArrowDownPath = [50, 0, 50, 100, 25, 70, 50, 100, 75, 70];

    /// <summary>The shaft of an arrow that points right, drawn as a stroke of its own.</summary>
    private static readonly double[] ArrowShaft = [0, 50, 100, 50];

    /// <summary>The head of an arrow that points right, drawn as a stroke of its own.</summary>
    private static readonly double[] ArrowHead = [70, 25, 100, 50, 70, 75];

    /// <summary>Gets the strokes of every gesture that the recognizer can recognize in the strokes of one drawing.</summary>
    internal static IReadOnlyDictionary<ApplicationGesture, (double X, double Y)[][]> Perfect { get; } = Build();

    /// <summary>Gets the strokes of a square drawn in two strokes.</summary>
    internal static (double X, double Y)[][] TwoStrokeSquare { get; } = [Densify(SquareThreeSides), Densify(SquareLastSide)];

    /// <summary>Gets the strokes of an arrow that points right, drawn in two strokes: the shaft, then the head.</summary>
    internal static (double X, double Y)[][] TwoStrokeArrow { get; } = [Densify(ArrowShaft), Densify(ArrowHead)];

    /// <summary>Gets a circle that has a gap of two fifths of its turn.</summary>
    internal static (double X, double Y)[][] OpenCircle { get; } = [Circle(OpenPositions)];

    /// <summary>Gets three sides of a square, which are not a gesture.</summary>
    internal static (double X, double Y)[][] OpenSquare { get; } = [Densify(SquareThreeSides)];

    /// <summary>Turns a stroke about the centre of the shapes.</summary>
    /// <param name="strokes">The strokes.</param>
    /// <param name="degrees">The angle in degrees, positive clockwise on the screen.</param>
    /// <returns>The turned strokes.</returns>
    internal static (double X, double Y)[][] Rotate((double X, double Y)[][] strokes, double degrees)
    {
        var angle = degrees * Math.PI / HalfTurn;
        var cos = Math.Cos(angle);
        var sin = Math.Sin(angle);
        var result = new (double X, double Y)[strokes.Length][];
        for (var index = 0; index < strokes.Length; index++)
        {
            result[index] = new (double X, double Y)[strokes[index].Length];
            for (var point = 0; point < strokes[index].Length; point++)
            {
                var dx = strokes[index][point].X - Center;
                var dy = strokes[index][point].Y - Center;
                result[index][point] = (Center + (cos * dx) - (sin * dy), Center + (sin * dx) + (cos * dy));
            }
        }

        return result;
    }

    /// <summary>Moves every position by a small amount that is the same on every run, as the shake of a hand would.</summary>
    /// <param name="strokes">The strokes.</param>
    /// <param name="amplitude">The largest distance a position moves in each direction.</param>
    /// <returns>The shaken strokes.</returns>
    internal static (double X, double Y)[][] Shake((double X, double Y)[][] strokes, double amplitude)
    {
        var result = new (double X, double Y)[strokes.Length][];
        for (var index = 0; index < strokes.Length; index++)
        {
            result[index] = new (double X, double Y)[strokes[index].Length];
            for (var point = 0; point < strokes[index].Length; point++)
            {
                var dx = Math.Sin((point * PhaseX) + (index * PhaseStroke)) * amplitude;
                var dy = Math.Cos((point * PhaseY) + (index * PhaseStroke)) * amplitude;
                result[index][point] = (strokes[index][point].X + dx, strokes[index][point].Y + dy);
            }
        }

        return result;
    }

    /// <summary>Joins corners with positions that are a step apart.</summary>
    /// <param name="corners">The horizontal and vertical position of each corner in turn.</param>
    /// <returns>The positions.</returns>
    internal static (double X, double Y)[] Densify(double[] corners)
    {
        var points = new List<(double X, double Y)> { (corners[0], corners[1]) };
        for (var index = Pair; index < corners.Length; index += Pair)
        {
            var fromX = corners[index - Pair];
            var fromY = corners[index - 1];
            var dx = corners[index] - fromX;
            var dy = corners[index + 1] - fromY;
            var steps = Math.Max(1, (int)Math.Ceiling(Math.Sqrt((dx * dx) + (dy * dy)) / Step));
            for (var step = 1; step <= steps; step++)
            {
                points.Add((fromX + (dx * step / steps), fromY + (dy * step / steps)));
            }
        }

        return points.ToArray();
    }

    /// <summary>Draws a circle, or part of one, from its top clockwise; each turn is smaller than the one before.</summary>
    /// <param name="positions">The number of positions to draw.</param>
    /// <returns>The positions.</returns>
    internal static (double X, double Y)[] Circle(int positions)
    {
        var points = new (double X, double Y)[positions + 1];
        for (var index = 0; index <= positions; index++)
        {
            var turn = index / (double)TurnPositions;
            var angle = (TopAngle + (FullTurn * turn)) * Math.PI / HalfTurn;
            var radius = Radius - (TurnShrink * turn);
            points[index] = (Center + (radius * Math.Cos(angle)), Center + (radius * Math.Sin(angle)));
        }

        return points;
    }

    /// <summary>Builds the strokes of every gesture.</summary>
    /// <returns>The strokes of each gesture.</returns>
    private static Dictionary<ApplicationGesture, (double X, double Y)[][]> Build()
    {
        var shapes = new Dictionary<ApplicationGesture, (double X, double Y)[][]>
        {
            [ApplicationGesture.Up] = [Densify(UpPath)],
            [ApplicationGesture.Down] = [Densify(DownPath)],
            [ApplicationGesture.Left] = [Densify(LeftPath)],
            [ApplicationGesture.Right] = [Densify(RightPath)],
            [ApplicationGesture.UpDown] = [Densify(UpDownPath)],
            [ApplicationGesture.DownUp] = [Densify(DownUpPath)],
            [ApplicationGesture.LeftRight] = [Densify(LeftRightPath)],
            [ApplicationGesture.RightLeft] = [Densify(RightLeftPath)],
            [ApplicationGesture.UpLeft] = [Densify(UpLeftPath)],
            [ApplicationGesture.UpRight] = [Densify(UpRightPath)],
            [ApplicationGesture.DownLeft] = [Densify(DownLeftPath)],
            [ApplicationGesture.DownRight] = [Densify(DownRightPath)],
            [ApplicationGesture.LeftUp] = [Densify(LeftUpPath)],
            [ApplicationGesture.LeftDown] = [Densify(LeftDownPath)],
            [ApplicationGesture.RightUp] = [Densify(RightUpPath)],
            [ApplicationGesture.RightDown] = [Densify(RightDownPath)],
            [ApplicationGesture.UpLeftLong] = [Densify(UpLeftLongPath)],
            [ApplicationGesture.UpRightLong] = [Densify(UpRightLongPath)],
            [ApplicationGesture.DownLeftLong] = [Densify(DownLeftLongPath)],
            [ApplicationGesture.DownRightLong] = [Densify(DownRightLongPath)],
            [ApplicationGesture.ChevronUp] = [Densify(ChevronUpPath)],
            [ApplicationGesture.ChevronDown] = [Densify(ChevronDownPath)],
            [ApplicationGesture.ChevronLeft] = [Densify(ChevronLeftPath)],
            [ApplicationGesture.ChevronRight] = [Densify(ChevronRightPath)],
            [ApplicationGesture.Check] = [Densify(CheckPath)],
            [ApplicationGesture.ScratchOut] = [Densify(ScratchOutPath)],
            [ApplicationGesture.Tap] = [Densify(TapPath)],
            [ApplicationGesture.DoubleTap] = [Densify(TapPath), Densify(SecondTapPath)],
            [ApplicationGesture.Exclamation] = [Densify(ExclamationLinePath), Densify(ExclamationDotPath)],
            [ApplicationGesture.Circle] = [Circle(TurnPositions)],
            [ApplicationGesture.DoubleCircle] = [Circle(TurnPositions * Pair)],
            [ApplicationGesture.Triangle] = [Densify(TrianglePath)],
            [ApplicationGesture.Square] = [Densify(SquarePath)],
            [ApplicationGesture.Star] = [Star()],
            [ApplicationGesture.SemicircleLeft] = [Semicircle(false)],
            [ApplicationGesture.SemicircleRight] = [Semicircle(true)],
            [ApplicationGesture.Curlicue] = [Curlicue(1)],
            [ApplicationGesture.DoubleCurlicue] = [Curlicue(Pair)],
            [ApplicationGesture.ArrowRight] = [Densify(ArrowRightPath)],
            [ApplicationGesture.ArrowLeft] = [Densify(ArrowLeftPath)],
            [ApplicationGesture.ArrowUp] = [Densify(ArrowUpPath)],
            [ApplicationGesture.ArrowDown] = [Densify(ArrowDownPath)],
        };
        return shapes;
    }

    /// <summary>Draws a five pointed star in one stroke, from its top corner.</summary>
    /// <returns>The positions.</returns>
    private static (double X, double Y)[] Star()
    {
        var corners = new double[StarOrder.Length * Pair];
        for (var index = 0; index < StarOrder.Length; index++)
        {
            var angle = (TopAngle + (FullTurn * StarOrder[index] / StarCorners)) * Math.PI / HalfTurn;
            corners[index * Pair] = Center + (Radius * Math.Cos(angle));
            corners[(index * Pair) + 1] = Center + (Radius * Math.Sin(angle));
        }

        return Densify(corners);
    }

    /// <summary>Draws a half circle that bulges up, from one end to the other.</summary>
    /// <param name="fromRight">Whether the stroke starts at the right end.</param>
    /// <returns>The positions.</returns>
    private static (double X, double Y)[] Semicircle(bool fromRight)
    {
        var points = new (double X, double Y)[ArcPositions + 1];
        for (var index = 0; index <= ArcPositions; index++)
        {
            var angle = Math.PI * (fromRight ? ArcPositions - index : index) / ArcPositions;
            points[index] = (Center - (Radius * Math.Cos(angle)), Center - (Radius * Math.Sin(angle)));
        }

        return points;
    }

    /// <summary>Draws a stroke that advances while it makes loops.</summary>
    /// <param name="loops">The number of loops.</param>
    /// <returns>The positions.</returns>
    private static (double X, double Y)[] Curlicue(int loops)
    {
        var count = loops * LoopPositions;
        var points = new (double X, double Y)[count + 1];
        for (var index = 0; index <= count; index++)
        {
            var t = -Math.PI + (loops * Pair * Math.PI * index / count);
            points[index] = (LoopScale * (t - (LoopDepth * Math.Sin(t))), -LoopScale * LoopDepth * Math.Cos(t));
        }

        return points;
    }
}
